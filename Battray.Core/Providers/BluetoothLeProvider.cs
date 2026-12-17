using System.Runtime.InteropServices;

namespace Battray.Providers;

/// <summary>
/// Lê a bateria de dispositivos Bluetooth LE (serviço GATT Battery, 0x180F) pelo
/// que o próprio Windows já guarda no nó do dispositivo (BTHLE\DEV_xxxx):
///   {104EA319-6EE2-4701-BD47-8DDBF425BBE5}, 2  = nível (byte, 0-100)
///   {83DA6326-97A6-4088-9453-A1923F573B29}, 15 = conectado agora
///   {104EA319-6EE2-4701-BD47-8DDBF425BBE5}, 3  = visto como True com nível 0 no Rapoo logo ao
///                                                 conectar no cabo; trato como "nível indisponível"
/// Só leitura de propriedades: nada é enviado ao dispositivo. Serve para qualquer
/// teclado/mouse em modo Bluetooth (testado com RK100-5.0 e Rapoo MT760 Pro).
///
/// O Windows não expõe se o aparelho está carregando: ligando e desligando o carregador,
/// só o nível mudou (oscilando ±1). Por isso o status é sempre desconhecido. Em carga o
/// firmware também mostra níveis falsos (Rapoo 0%, RK100 100%).
/// </summary>
public sealed class BluetoothLeProvider : IBatteryProvider
{
    private static readonly Guid BatteryFmtid = new("104EA319-6EE2-4701-BD47-8DDBF425BBE5");
    private static readonly Guid InvalidFmtid = BatteryFmtid;
    private static readonly Guid ConnFmtid = new("83DA6326-97A6-4088-9453-A1923F573B29");
    private static readonly Guid NameFmtid = new("A45C254E-DF1C-4EFD-8020-67D146A850E0");

    private readonly string _namePrefix;
    /// <param name="name">Nome mostrado na bandeja.</param>
    /// <param name="namePrefix">Início do nome Bluetooth do dispositivo (ex.: "RK100", "Rapoo").</param>
    public BluetoothLeProvider(string name, string namePrefix, DeviceKind kind)
    {
        Name = name;
        _namePrefix = namePrefix;
        Kind = kind;
    }

    public string Name { get; }
    public DeviceKind Kind { get; }

    /// <summary>Pareado no Windows (mesmo desconectado agora).</summary>
    public bool IsPresent() => FindNodes().Any();

    public BatteryReading? ReadBattery() => Read();

    private IEnumerable<(uint Node, string DevName)> FindNodes()
    {
        foreach (var id in ListLeDevices())
        {
            if (CM_Locate_DevNodeW(out uint node, id, 0) != 0) continue;

            var devName = GetString(node, NameFmtid, 14);
            if (devName is not null && devName.StartsWith(_namePrefix, StringComparison.OrdinalIgnoreCase))
                yield return (node, devName);
        }
    }

    private BatteryReading? Read()
    {
        foreach (var (node, devName) in FindNodes())
        {
            // Dispositivos pareados mas desligados guardam o último nível (pode ser de meses atrás).
            if (GetByte(node, ConnFmtid, 15, DevPropTypeBoolean) is not (not 0)) continue;

            if (GetByte(node, BatteryFmtid, 2, DevPropTypeByte) is not byte pct || pct > 100) continue;
            bool invalid = GetByte(node, InvalidFmtid, 3, DevPropTypeBoolean) is not (0 or null);
            return invalid
                ? new BatteryReading(Name, null, ChargeStatus.Unknown, "nível indisponível")
                : new BatteryReading(Name, pct, ChargeStatus.Unknown, devName);
        }
        return null;
    }

    private static List<string> ListLeDevices()
    {
        var result = new List<string>();
        if (CM_Get_Device_ID_List_SizeW(out uint len, "BTHLE", CM_GETIDLIST_FILTER_ENUMERATOR) != 0 || len < 2) return result;

        var buf = new char[len];
        if (CM_Get_Device_ID_ListW("BTHLE", buf, len, CM_GETIDLIST_FILTER_ENUMERATOR) != 0) return result;

        // Lista de strings terminadas em nulo, com um nulo extra no fim.
        foreach (var s in new string(buf).Split('\0', StringSplitOptions.RemoveEmptyEntries))
            if (s.StartsWith(@"BTHLE\DEV_", StringComparison.OrdinalIgnoreCase)) result.Add(s);
        return result;
    }

    private static byte? GetByte(uint node, Guid fmtid, uint pid, uint expectedType)
    {
        var key = new DevPropKey { Fmtid = fmtid, Pid = pid };
        uint size = 1;
        var data = new byte[1];
        if (CM_Get_DevNode_PropertyW(node, ref key, out uint type, data, ref size, 0) != 0) return null;
        return type == expectedType && size == 1 ? data[0] : null;
    }

    private static string? GetString(uint node, Guid fmtid, uint pid)
    {
        var key = new DevPropKey { Fmtid = fmtid, Pid = pid };
        uint size = 0;
        CM_Get_DevNode_PropertyW(node, ref key, out _, null, ref size, 0); // pergunta o tamanho
        if (size < 2) return null;

        var data = new byte[size];
        if (CM_Get_DevNode_PropertyW(node, ref key, out uint type, data, ref size, 0) != 0 || type != DevPropTypeString) return null;
        return System.Text.Encoding.Unicode.GetString(data, 0, (int)size).TrimEnd('\0');
    }

    private const uint CM_GETIDLIST_FILTER_ENUMERATOR = 0x1;
    private const uint DevPropTypeByte = 0x3;
    private const uint DevPropTypeBoolean = 0x11; // DEVPROP_BOOLEAN: 0 = falso, -1 (0xFF) = verdadeiro
    private const uint DevPropTypeString = 0x12;

    [StructLayout(LayoutKind.Sequential)]
    private struct DevPropKey
    {
        public Guid Fmtid;
        public uint Pid;
    }

    [DllImport("cfgmgr32.dll", CharSet = CharSet.Unicode)]
    private static extern uint CM_Get_Device_ID_List_SizeW(out uint length, string filter, uint flags);

    [DllImport("cfgmgr32.dll", CharSet = CharSet.Unicode)]
    private static extern uint CM_Get_Device_ID_ListW(string filter, [Out] char[] buffer, uint length, uint flags);

    [DllImport("cfgmgr32.dll", CharSet = CharSet.Unicode)]
    private static extern uint CM_Locate_DevNodeW(out uint devInst, string deviceId, uint flags);

    [DllImport("cfgmgr32.dll", CharSet = CharSet.Unicode)]
    private static extern uint CM_Get_DevNode_PropertyW(uint devInst, ref DevPropKey key, out uint type,
        [Out] byte[]? buffer, ref uint size, uint flags);
}

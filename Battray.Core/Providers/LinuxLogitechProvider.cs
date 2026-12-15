namespace Battray.Providers;

/// <summary>
/// Lê no Linux a bateria de um dispositivo Logitech sem fio a partir do sysfs,
/// onde o driver hid-logitech-hidpp do kernel publica a leitura. Não precisa de root.
///
/// Testado com o receptor Nano 046D:C534 (teclado K235 e mouse M170).
/// </summary>
/// <param name="name">Nome amigável do dispositivo.</param>
/// <param name="productId">Id do dispositivo atrás do receptor (não é o do receptor).</param>
/// <param name="reportsBattery">
/// false para modelos que não têm nenhum recurso HID++ de bateria, como o M170.
/// </param>
/// <param name="hidRoot">Pasta dos dispositivos HID; só muda em testes.</param>
public sealed class LinuxLogitechProvider(
    string name, ushort productId, bool reportsBattery = true,
    string hidRoot = "/sys/bus/hid/devices") : IBatteryProvider
{
    public string Name => name;

    public BatteryReading? ReadBattery()
    {
        try
        {
            if (!Directory.Exists(hidRoot)) return null;

            // Nome da pasta: barramento:fabricante:produto.instância (0003:046D:4023.0004)
            foreach (var device in Directory.EnumerateDirectories(hidRoot, $"*:046D:{productId:X4}.*"))
            {
                if (!reportsBattery) return new BatteryReading(name, null, ChargeStatus.Unsupported);

                var supplies = Path.Combine(device, "power_supply");
                if (!Directory.Exists(supplies)) continue;
                foreach (var supply in Directory.EnumerateDirectories(supplies))
                    if (Parse(File.ReadLines(Path.Combine(supply, "uevent"))) is { } reading) return reading;
            }
        }
        // O dispositivo pode sumir do sysfs no meio da leitura.
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
        return null;
    }

    private BatteryReading? Parse(IEnumerable<string> uevent)
    {
        var values = new Dictionary<string, string>();
        foreach (var line in uevent)
            if (line.Split('=', 2) is [var key, var value]) values[key] = value.Trim();

        // ONLINE=0: desligado ou dormindo; o kernel guarda a última leitura, que pode estar velha.
        if (values.GetValueOrDefault("POWER_SUPPLY_ONLINE") == "0") return null;

        var status = values.GetValueOrDefault("POWER_SUPPLY_STATUS") switch
        {
            "Discharging" => ChargeStatus.Discharging,
            "Charging" => ChargeStatus.Charging,
            "Full" => ChargeStatus.Full,
            _ => ChargeStatus.Unknown,
        };
        int? percent = int.TryParse(values.GetValueOrDefault("POWER_SUPPLY_CAPACITY"), out int p) && p is >= 0 and <= 100
            ? p : null;
        BatteryLevel? level = values.GetValueOrDefault("POWER_SUPPLY_CAPACITY_LEVEL") switch
        {
            "Critical" => BatteryLevel.Critical,
            "Low" => BatteryLevel.Low,
            "Normal" => BatteryLevel.Normal,
            "High" => BatteryLevel.High,
            "Full" => BatteryLevel.Full,
            _ => null,
        };
        return percent is null && level is null ? null : new BatteryReading(name, percent, status, Level: level);
    }
}

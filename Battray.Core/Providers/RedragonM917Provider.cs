using System.Diagnostics;
using HidSharp;

namespace Battray.Providers;

/// <summary>
/// M917-PRO (Compx): 3554:F5D5 receptor, 3554:F55E cabo.
/// Consulta somente status e bateria, pelo protocolo Kysona de 17 bytes.
/// Compatibilidade da leitura a validar no hardware.
/// </summary>
public sealed class RedragonM917Provider : IBatteryProvider
{
    private const int Vid = 0x3554;
    private static readonly int[] Pids = [0xF55E, 0xF5D5];
    private const byte ReportId = 0x08;
    private const int Size = 17;
    public string Name => "M917 Pro";

    public BatteryReading? ReadBattery()
    {
        foreach (int pid in Pids)
        foreach (var d in DeviceList.Local.GetHidDevices(Vid, pid)
                     .Where(d => HidDiagnostics.HasReports(d, ReportId, Size)))
        {
            try
            {
                using var s = d.Open();
                s.ReadTimeout = 200;
                s.WriteTimeout = 500;

                // 03: status da conexão, 04: bateria. Não envia configuração.
                var online = Query(s, 0x03);
                if (online is not null && online[6] == 0) continue;
                var reply = Query(s, 0x04);
                if (reply is null) continue;
                var reading = Decode(reply);
                if (reading is not null) return reading;
            }
            catch (IOException) { }
            catch (TimeoutException) { }
            catch (UnauthorizedAccessException) { }
        }
        return null;
    }

    private byte[]? Query(HidStream s, byte cmd)
    {
        var tx = MakeRequest(cmd);
        HidDiagnostics.Trace(Name, "TX", tx);
        s.Write(tx);
        var timer = Stopwatch.StartNew();
        var rx = new byte[Size];
        while (timer.ElapsedMilliseconds < 900)
        {
            int n;
            try { n = s.Read(rx, 0, rx.Length); }
            catch (TimeoutException) { continue; }
            HidDiagnostics.Trace(Name, "RX", rx.AsSpan(0, n));
            if (n == Size && ValidReply(rx, cmd) && !rx.AsSpan().SequenceEqual(tx)) return rx;
        }
        return null;
    }

    internal static byte[] MakeRequest(byte cmd)
    {
        var tx = new byte[Size];
        tx[0] = ReportId;
        tx[1] = cmd;
        tx[16] = Checksum(tx.AsSpan(0, 16));
        return tx;
    }

    private static bool ValidReply(ReadOnlySpan<byte> rx, byte cmd) =>
        rx.Length == Size && rx[0] == ReportId && rx[1] == cmd &&
        rx[16] == Checksum(rx[..16]);

    internal static BatteryReading? Decode(ReadOnlySpan<byte> rx)
    {
        if (!ValidReply(rx, 0x04) || rx[2] != 0 || rx[5] != 2 || rx[6] > 100) return null;
        int pct = rx[6];
        bool charging = rx[7] != 0;
        var status = charging ? (pct == 100 ? ChargeStatus.Full : ChargeStatus.Charging)
                              : ChargeStatus.Discharging;
        int mv = (rx[8] << 8) | rx[9];
        return new BatteryReading("M917 Pro", pct, status, $"{mv} mV");
    }

    private static byte Checksum(ReadOnlySpan<byte> bytes)
    {
        int sum = 0;
        foreach (byte b in bytes) sum += b;
        return unchecked((byte)(0x55 - sum));
    }
}

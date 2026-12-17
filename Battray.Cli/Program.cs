using Battray;
using Battray.Providers;

// Os dispositivos vêm de DeviceCatalog (modelos conhecidos + %APPDATA%\Battray\devices.json).
var present = DeviceCatalog.Load().Where(p => p.IsPresent()).ToList();
if (present.Count == 0) Console.WriteLine("Nenhum dispositivo compatível encontrado.");

foreach (var provider in present)
{
    var r = provider.ReadBattery();
    if (r is null)
    {
        Console.WriteLine($"{provider.Name}: não encontrado / sem resposta");
        continue;
    }

    string status = r.Status switch
    {
        ChargeStatus.Discharging => "descarregando",
        ChargeStatus.Charging => "carregando",
        ChargeStatus.Full => "carga completa",
        ChargeStatus.Error => "erro de carga",
        _ => "status desconhecido",
    };
    string value = r.Percent is int p ? $"{p}%" : r.Detail ?? "?";
    Console.WriteLine($"{r.DeviceName}: {value} ({status})");
}

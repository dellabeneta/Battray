using Battray.Providers;

// Lista de módulos. Para suportar um novo dispositivo, basta adicionar aqui.
IBatteryProvider[] providers =
[
    new LogitechProvider(),
    new AulaProvider(),
    .. OperatingSystem.IsLinux()
        ? new IBatteryProvider[]
        {
            new LinuxLogitechProvider("Logitech K235", 0x4023),
            new LinuxLogitechProvider("Logitech M170", 0x4054, reportsBattery: false),
        }
        : [],
];

foreach (var provider in providers)
{
    var r = provider.ReadBattery();
    if (r is null)
    {
        Console.WriteLine($"{provider.Name}: não encontrado / sem resposta");
        continue;
    }

    if (r.Status == ChargeStatus.Unsupported)
    {
        Console.WriteLine($"{r.DeviceName}: conectado, mas este modelo não informa a bateria");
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
    string? level = r.Level switch
    {
        BatteryLevel.Critical => "nível crítico",
        BatteryLevel.Low => "nível baixo",
        BatteryLevel.Normal => "nível normal",
        BatteryLevel.High => "nível alto",
        BatteryLevel.Full => "nível cheio",
        _ => null,
    };
    string value = r.Percent is int p ? $"{p}%" : level ?? r.Detail ?? "?";
    Console.WriteLine($"{r.DeviceName}: {value} ({status})");
}

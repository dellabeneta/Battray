using Avalonia;
using Avalonia.Controls;
using Avalonia.Threading;
using Battray.Providers;

namespace Battray.Linux;

/// <summary>
/// Um ícone por dispositivo que informa a bateria. O GNOME não mostra dicas na bandeja,
/// então a leitura de cada dispositivo aparece no menu, que é igual em todos os ícones.
/// </summary>
internal sealed class TrayController
{
    private static readonly TimeSpan Interval = TimeSpan.FromMinutes(2);

    // Sem resposta (ex.: logo após o login): tenta a cada 5 s, por até 12 vezes.
    private static readonly TimeSpan RetryInterval = TimeSpan.FromSeconds(5);
    private const int MaxRetries = 12;

    private sealed class Device(IBatteryProvider provider, DeviceKind kind)
    {
        public IBatteryProvider Provider { get; } = provider;
        public DeviceKind Kind { get; } = kind;
        public BatteryReading? Reading { get; set; }
        /// <summary>Já respondeu alguma vez: continua visível, em cinza, quando dorme.</summary>
        public bool Seen { get; set; }
        public bool HasIcon => Seen && Reading?.Status != ChargeStatus.Unsupported;
        public TrayIcon Icon { get; } = new() { IsVisible = false };
        public NativeMenuItem Line { get; } = new() { IsEnabled = false, IsVisible = false };
    }

    private readonly Device[] _devices =
    [
        new(new LogitechProvider(), DeviceKind.Mouse),
        new(new LinuxLogitechProvider("Logitech M170", 0x4054, reportsBattery: false), DeviceKind.Mouse),
        new(new AulaProvider(), DeviceKind.Keyboard),
        new(new LinuxLogitechProvider("Logitech K235", 0x4023), DeviceKind.Keyboard),
    ];

    // Aparece só enquanto nenhum dispositivo tem ícone, para o menu continuar acessível.
    private readonly TrayIcon _placeholder = new() { IsVisible = false };
    private readonly NativeMenuItem _lastRead = new("Última leitura: --") { IsEnabled = false };
    private readonly DispatcherTimer _timer = new() { Interval = Interval };
    private readonly DispatcherTimer _retryTimer = new() { Interval = RetryInterval };
    private int _retriesLeft = MaxRetries;
    private bool _busy;

    public TrayController(Application app, Action quit)
    {
        var refresh = new NativeMenuItem("Atualizar agora");
        refresh.Click += (_, _) => RefreshNow();
        var autoStart = new NativeMenuItem("Iniciar com o sistema")
        {
            ToggleType = MenuItemToggleType.CheckBox,
            IsChecked = AutoStart.IsEnabled,
        };
        autoStart.Click += (_, _) =>
        {
            try { AutoStart.Set(!AutoStart.IsEnabled); }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException) { Console.Error.WriteLine(e.Message); }
            autoStart.IsChecked = AutoStart.IsEnabled;
        };
        var exit = new NativeMenuItem("Sair");
        exit.Click += (_, _) => quit();

        var menu = new NativeMenu();
        foreach (var d in _devices) menu.Add(d.Line);
        menu.Add(_lastRead);
        menu.Add(new NativeMenuItemSeparator());
        menu.Add(refresh);
        menu.Add(autoStart);
        menu.Add(new NativeMenuItemSeparator());
        menu.Add(exit);

        var icons = new TrayIcons();
        foreach (var icon in _devices.Select(d => d.Icon).Append(_placeholder))
        {
            icon.Menu = menu;
            icon.Clicked += (_, _) => RefreshNow();
            icons.Add(icon);
        }
        _placeholder.Icon = Glyphs.Render(null, DeviceKind.Keyboard);
        _placeholder.ToolTipText = "Battray: nenhum dispositivo encontrado";
        TrayIcon.SetIcons(app, icons);

        _timer.Tick += (_, _) => Refresh();
        _timer.Start();
        _retryTimer.Tick += (_, _) => Refresh(onlyMissing: true);
        Refresh();
    }

    /// <summary>Pedido do usuário: lê tudo e volta a ter direito às tentativas rápidas.</summary>
    private void RefreshNow()
    {
        _retriesLeft = MaxRetries;
        Refresh();
    }

    private async void Refresh(bool onlyMissing = false)
    {
        if (_busy) return;
        _busy = true;
        _retryTimer.Stop();
        try
        {
            await Task.WhenAll(_devices.Where(d => !onlyMissing || d.Reading is null).Select(RefreshOne));
            _placeholder.IsVisible = !_devices.Any(d => d.HasIcon);
            _lastRead.Header = $"Última leitura: {DateTime.Now:HH:mm}";
        }
        finally { _busy = false; }

        // Um dispositivo nunca visto não conta: a maioria das pessoas não tem todos.
        bool missing = _placeholder.IsVisible || _devices.Any(d => d.Seen && d.Reading is null);
        if (!missing) _retriesLeft = MaxRetries;
        else if (_retriesLeft-- > 0) _retryTimer.Start();
    }

    private static async Task RefreshOne(Device d)
    {
        // A leitura USB pode levar alguns segundos: fora da thread da interface.
        try { d.Reading = await Task.Run(d.Provider.ReadBattery); }
        catch { d.Reading = null; }
        d.Seen |= d.Reading is not null;
        if (!d.Seen) return;

        string text = $"{d.Provider.Name}: {Describe(d.Reading)}";
        d.Line.Header = text;
        d.Line.IsVisible = true;
        if (!d.HasIcon) return;
        d.Icon.Icon = Glyphs.Render(d.Reading, d.Kind);
        d.Icon.ToolTipText = text;
        d.Icon.IsVisible = true;
    }

    private static string Describe(BatteryReading? r)
    {
        if (r is null) return "sem resposta";
        if (r.Status == ChargeStatus.Unsupported) return "não informa a bateria";

        string? level = r.Level switch
        {
            BatteryLevel.Critical => "nível crítico",
            BatteryLevel.Low => "nível baixo",
            BatteryLevel.Normal => "nível normal",
            BatteryLevel.High => "nível alto",
            BatteryLevel.Full => "nível cheio",
            _ => null,
        };
        string value = r.Percent is int p ? $"{p}%" : level ?? r.Detail ?? "sem leitura";
        return r.Status switch
        {
            ChargeStatus.Discharging => $"{value}, descarregando",
            ChargeStatus.Charging => $"{value}, carregando",
            ChargeStatus.Full => $"{value}, carga completa",
            ChargeStatus.Error => $"{value}, erro de carga",
            _ => value,
        };
    }
}

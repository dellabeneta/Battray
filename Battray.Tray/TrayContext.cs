using Battray.Providers;
using Microsoft.Win32;

namespace Battray.Tray;

/// <summary>
/// Um ícone na bandeja por dispositivo. Atualiza a cada <see cref="Interval"/>,
/// ou na hora ao clicar com o botão esquerdo em qualquer ícone.
/// </summary>
internal sealed class TrayContext : ApplicationContext
{
    private static readonly TimeSpan Interval = TimeSpan.FromMinutes(2);

    // Quem não respondeu (ex.: dongle ainda não pronto logo após o login) é
    // consultado de novo a cada 5 s, por até 12 vezes; depois, só no ritmo normal.
    private static readonly TimeSpan RetryInterval = TimeSpan.FromSeconds(5);
    private const int MaxRetries = 12;

    // Quanto esperar por uma rodada de leituras antes de seguir sem os que não responderam.
    private static readonly TimeSpan ReadTimeout = TimeSpan.FromSeconds(20);

    private static readonly GlyphStyle Style = GlyphStyle.Parts; // escolhido: 3 · peças

    // Legenda mostrada na dica. O Windows limita a dica a 127 caracteres: com a
    // primeira linha mais longa ("Superlight 2: 100% carga completa") dá 127 exatos.
    private const string Legend =
        "Branco: acima de 50%\n" +
        "Amarelo: 21 a 50%\n" +
        "Vermelho: até 20%\n" +
        "Verde: carregando\n" +
        "Cinza: sem leitura";

    // Um item por dispositivo conhecido; o ícone só existe enquanto o dispositivo estiver presente.
    private sealed class Entry(IBatteryProvider provider)
    {
        public IBatteryProvider Provider { get; } = provider;
        public NotifyIcon? Icon { get; set; }
        public Task<Probe>? Pending { get; set; }
    }

    private readonly record struct Probe(bool Present, BatteryReading? Reading);

    private readonly List<Entry> _items = [];
    private readonly ContextMenuStrip _menu = new();
    private readonly NotifyIcon _idleIcon; // aparece só quando nenhum dispositivo está presente
    private readonly ToolStripMenuItem _lastRead = new("Última leitura: --") { Enabled = false };
    private readonly System.Windows.Forms.Timer _timer;
    private readonly System.Windows.Forms.Timer _retryTimer;
    private readonly HashSet<NotifyIcon> _missing = []; // sem resposta na última leitura
    private int _retriesLeft = MaxRetries;
    private bool _busy;

    public TrayContext()
    {
        var menu = _menu;
        menu.Items.Add(_lastRead);
        menu.Items.Add("Atualizar agora", null, (_, _) => RefreshNow());
        var autoStart = new ToolStripMenuItem("Iniciar com o Windows") { Checked = AutoStart.IsEnabled, CheckOnClick = true };
        autoStart.CheckedChanged += (_, _) => AutoStart.Set(autoStart.Checked);
        menu.Items.Add(autoStart);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("Sair", null, (_, _) => ExitThread());

        foreach (var p in DeviceCatalog.Load()) _items.Add(new Entry(p));

        _idleIcon = new NotifyIcon
        {
            Icon = DeviceIcons.Render(null, DeviceKind.Mouse, Style),
            Text = $"Battray: nenhum dispositivo encontrado\nConfig: {DeviceCatalog.ConfigPath}",
            ContextMenuStrip = menu,
            Visible = false,
        };
        _idleIcon.Text = _idleIcon.Text.Length > 127 ? _idleIcon.Text[..127] : _idleIcon.Text;

        _timer = new System.Windows.Forms.Timer { Interval = (int)Interval.TotalMilliseconds };
        _timer.Tick += (_, _) => RefreshAll();
        _timer.Start();

        _retryTimer = new System.Windows.Forms.Timer { Interval = (int)RetryInterval.TotalMilliseconds };
        _retryTimer.Tick += (_, _) => RefreshAll(onlyMissing: true);

        // Ao mudar a escala (DPI) o tamanho do ícone muda: redesenha.
        SystemEvents.DisplaySettingsChanged += OnDisplayChanged;

        RefreshAll();
    }

    /// <summary>Pedido do usuário: lê tudo e volta a ter direito às tentativas rápidas.</summary>
    private void RefreshNow()
    {
        _retriesLeft = MaxRetries;
        RefreshAll();
    }

    private async void RefreshAll(bool onlyMissing = false)
    {
        if (_busy) return;
        _busy = true;
        _retryTimer.Stop();
        try
        {
            // Cada dispositivo numa tarefa própria, e só espera até ReadTimeout: um provider
            // travado (driver, Bluetooth trocando de modo) não pode congelar os outros nem
            // deixar o app sem atualizar. Quem ainda está preso fica sem resposta e é pulado
            // até terminar.
            var started = new List<Entry>();
            foreach (var item in _items)
            {
                if (onlyMissing && (item.Icon is null || !_missing.Contains(item.Icon))) continue;
                if (item.Pending is { IsCompleted: false }) continue;
                var provider = item.Provider;
                item.Pending = Task.Run(() => Poll(provider));
                started.Add(item);
            }
            await Task.WhenAny(Task.WhenAll(started.Select(i => i.Pending!)), Task.Delay(ReadTimeout));

            foreach (var item in started)
            {
                if (item.Pending!.IsCompletedSuccessfully) Apply(item, item.Pending.Result);
                else if (item.Icon is not null)
                {
                    _missing.Add(item.Icon);
                    Show(item.Icon, item.Provider, null);
                }
            }
            _idleIcon.Visible = _items.All(i => i.Icon is null);
            _lastRead.Text = $"Última leitura: {DateTime.Now:HH:mm}";
        }
        finally { _busy = false; }

        if (_missing.Count == 0) _retriesLeft = MaxRetries;
        else if (_retriesLeft-- > 0) _retryTimer.Start();
    }

    /// <summary>Roda fora da thread da UI: a leitura HID/Bluetooth pode levar alguns segundos.</summary>
    private static Probe Poll(IBatteryProvider provider)
    {
        bool present;
        try { present = provider.IsPresent(); } catch { present = false; }
        if (!present) return new Probe(false, null);

        try { return new Probe(true, provider.ReadBattery()); }
        catch { return new Probe(true, null); }
    }

    /// <summary>Cria o ícone de quem passou a estar presente, remove o de quem sumiu e mostra a leitura.</summary>
    private void Apply(Entry item, Probe probe)
    {
        if (probe.Present && item.Icon is null)
        {
            var icon = new NotifyIcon
            {
                Icon = DeviceIcons.Render(null, item.Provider.Kind, Style),
                Text = $"{item.Provider.Name}: lendo…\n{Legend}",
                ContextMenuStrip = _menu,
                Visible = true,
            };
            icon.MouseClick += (_, e) => { if (e.Button == MouseButtons.Left) RefreshNow(); };
            item.Icon = icon;
        }
        else if (!probe.Present && item.Icon is not null)
        {
            RemoveIcon(item.Icon);
            _missing.Remove(item.Icon);
            item.Icon = null;
        }

        if (item.Icon is null) return;
        if (probe.Reading is null) _missing.Add(item.Icon);
        else _missing.Remove(item.Icon);
        Show(item.Icon, item.Provider, probe.Reading);
    }

    private static void RemoveIcon(NotifyIcon icon)
    {
        icon.Visible = false; // remove da bandeja na hora, sem "ícone fantasma"
        icon.Icon?.Dispose();
        icon.Dispose();
    }

    private static void Show(NotifyIcon icon, IBatteryProvider provider, BatteryReading? r)
    {
        var old = icon.Icon;
        icon.Icon = DeviceIcons.Render(r, provider.Kind, Style);
        old?.Dispose();

        string line = r switch
        {
            null => "sem resposta",
            { Percent: int p } => $"{p}% {StatusText(r.Status)}",
            { Status: ChargeStatus.Charging } => r.Detail is null ? "carregando" : $"carregando ({r.Detail})",
            _ => r.Detail ?? "sem leitura",
        };
        string tip = $"{provider.Name}: {line} ({DateTime.Now:HH:mm})\n{Legend}";
        icon.Text = tip.Length > 127 ? tip[..127] : tip;
    }

    private static string StatusText(ChargeStatus s) => s switch
    {
        ChargeStatus.Discharging => "descarregando",
        ChargeStatus.Charging => "carregando",
        ChargeStatus.Full => "carga completa",
        ChargeStatus.Error => "erro de carga",
        _ => "",
    };

    private void OnDisplayChanged(object? sender, EventArgs e) => RefreshAll();

    protected override void ExitThreadCore()
    {
        SystemEvents.DisplaySettingsChanged -= OnDisplayChanged;
        _timer.Stop();
        _retryTimer.Stop();
        foreach (var item in _items)
            if (item.Icon is not null) RemoveIcon(item.Icon);
        RemoveIcon(_idleIcon);
        base.ExitThreadCore();
    }
}

/// <summary>Liga/desliga a inicialização com o Windows (HKCU\...\Run).</summary>
internal static class AutoStart
{
    private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string ValueName = "Battray";

    public static bool IsEnabled
    {
        get
        {
            using var k = Registry.CurrentUser.OpenSubKey(RunKey);
            return k?.GetValue(ValueName) is string;
        }
    }

    public static void Set(bool enabled)
    {
        using var k = Registry.CurrentUser.CreateSubKey(RunKey);
        if (enabled) k.SetValue(ValueName, $"\"{Environment.ProcessPath}\"");
        else k.DeleteValue(ValueName, throwOnMissingValue: false);
    }
}

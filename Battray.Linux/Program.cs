using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;

namespace Battray.Linux;

internal static class Program
{
    [STAThread]
    private static int Main(string[] args)
    {
        // Só uma instância por sessão: abrir de novo não duplica os ícones.
        var runtimeDir = Environment.GetEnvironmentVariable("XDG_RUNTIME_DIR") ?? Path.GetTempPath();
        FileStream instanceLock;
        try
        {
            instanceLock = new FileStream(Path.Combine(runtimeDir, "battray.lock"),
                FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
        }
        catch (IOException)
        {
            Console.Error.WriteLine("O Battray já está aberto.");
            return 0;
        }

        using (instanceLock)
            return AppBuilder.Configure<App>()
                .UseX11()
                .UseSkia()
                .UseHarfBuzz()
                .StartWithClassicDesktopLifetime(args, ShutdownMode.OnExplicitShutdown);
    }
}

internal sealed class App : Application
{
    private TrayController? _tray; // mantém os ícones vivos

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
            _tray = new TrayController(this, () => desktop.Shutdown());
        base.OnFrameworkInitializationCompleted();
    }
}

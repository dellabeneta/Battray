namespace Battray.Linux;

/// <summary>Liga/desliga o início automático (~/.config/autostart/battray.desktop).</summary>
internal static class AutoStart
{
    private static string FilePath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), // respeita XDG_CONFIG_HOME
        "autostart", "battray.desktop");

    public static bool IsEnabled => File.Exists(FilePath);

    public static void Set(bool enabled)
    {
        if (!enabled) { File.Delete(FilePath); return; }

        Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
        // TryExec: se o programa for desinstalado, a entrada é ignorada.
        // Exec: aspas protegem espaços; % é especial e precisa ser dobrado.
        File.WriteAllText(FilePath, $"""
            [Desktop Entry]
            Type=Application
            Name=Battray
            Comment=Bateria do mouse e do teclado na bandeja
            TryExec={Environment.ProcessPath}
            Exec="{Environment.ProcessPath?.Replace("%", "%%")}"
            Terminal=false

            """);
    }
}

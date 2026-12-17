using System.Text.Json;
using System.Text.Json.Serialization;
using Battray.Providers;

namespace Battray;

/// <summary>
/// Lista única de dispositivos conhecidos: os modelos com protocolo próprio mais os
/// teclados/mouses Bluetooth LE declarados pelo usuário em <see cref="ConfigPath"/>:
/// <code>
/// [
///   { "name": "RK100", "bluetoothName": "RK100", "kind": "keyboard" },
///   { "name": "Meu mouse", "bluetoothName": "Rapoo", "kind": "mouse" }
/// ]
/// </code>
/// <c>bluetoothName</c> é o início do nome que o Windows mostra em Configurações › Bluetooth.
/// </summary>
public static class DeviceCatalog
{
    public static string ConfigPath { get; } =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Battray", "devices.json");

    private sealed record BluetoothEntry(string Name, string BluetoothName, DeviceKind Kind = DeviceKind.Mouse);

    private static readonly JsonSerializerOptions Json = new()
    {
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) },
    };

    /// <exception cref="InvalidDataException">O arquivo de configuração existe mas é inválido.</exception>
    public static IReadOnlyList<IBatteryProvider> Load()
    {
        List<IBatteryProvider> providers = [new LogitechProvider(), new AulaProvider()];
        if (!File.Exists(ConfigPath)) return providers;

        try
        {
            var entries = JsonSerializer.Deserialize<List<BluetoothEntry>>(File.ReadAllText(ConfigPath), Json) ?? [];
            foreach (var e in entries)
            {
                if (string.IsNullOrWhiteSpace(e.Name) || string.IsNullOrWhiteSpace(e.BluetoothName))
                    throw new JsonException("cada item precisa de \"name\" e \"bluetoothName\"");
                providers.Add(new BluetoothLeProvider(e.Name, e.BluetoothName, e.Kind));
            }
        }
        catch (JsonException ex)
        {
            throw new InvalidDataException($"{ConfigPath}: {ex.Message}", ex);
        }
        return providers;
    }
}

using Avalonia;
using Avalonia.Controls;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Battray.Providers;

namespace Battray.Linux;

internal enum DeviceKind { Mouse, Keyboard }

/// <summary>Os mesmos desenhos 16×16 (estilo "peças") e cores da versão Windows.</summary>
internal static class Glyphs
{
    private const int Scale = 4; // 64×64: a barra reduz para o tamanho dela

    private const uint White = 0xFFFFFFFF, Amber = 0xFFFFC04D, Red = 0xFFFF6B6B, Green = 0xFF4FD792, Gray = 0xFF888780;

    private static uint StateColor(BatteryReading? r) => r switch
    {
        null or { Percent: null, Level: null } => Gray,
        { Status: ChargeStatus.Charging or ChargeStatus.Full } => Green,
        { Percent: <= 20 } => Red,
        { Percent: <= 50 } => Amber,
        { Percent: null, Level: BatteryLevel.Critical or BatteryLevel.Low } => Red,
        _ => White,
    };

    public static WindowIcon Render(BatteryReading? r, DeviceKind kind)
    {
        var rows = kind == DeviceKind.Mouse ? Mouse : Keyboard;
        uint color = StateColor(r);
        const int size = 16 * Scale;
        var pixels = new int[size * size];
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
                if (rows[y / Scale][x / Scale] == '#') pixels[y * size + x] = unchecked((int)color);

        using var bmp = new WriteableBitmap(new PixelSize(size, size), new Vector(96, 96),
            PixelFormat.Bgra8888, AlphaFormat.Premul);
        using (var fb = bmp.Lock())
            for (int y = 0; y < size; y++)
                System.Runtime.InteropServices.Marshal.Copy(pixels, y * size, fb.Address + y * fb.RowBytes, size);
        return new WindowIcon(bmp);
    }

    private const string Empty = "................";

    private static readonly string[] Mouse =
    [
        Empty,
        ".....##..##.....",
        "....###..###....",
        "...####..####...",
        "...####..####...",
        "...####..####...",
        "...####..####...",
        Empty,
        "...##########...",
        "...##########...",
        "...##########...",
        "...##########...",
        "...##########...",
        "....########....",
        ".....######.....",
        Empty,
    ];

    private static readonly string[] Keyboard =
    [
        Empty, Empty, Empty, Empty,
        ".##.##.##.##.##.",
        ".##.##.##.##.##.",
        Empty,
        ".##.##.##.##.##.",
        ".##.##.##.##.##.",
        Empty,
        ".##.########.##.",
        ".##.########.##.",
        Empty, Empty, Empty, Empty,
    ];
}

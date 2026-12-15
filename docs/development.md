# Development guide

[Português](desenvolvimento.md) · **English**

## Layout

| Folder | Content |
|---|---|
| `Battray.Core` | battery reading, one class per manufacturer |
| `Battray.Tray` | system tray app for Windows (WinForms) |
| `Battray.Linux` | system tray app for Linux (Avalonia) |
| `Battray.Cli` | terminal version |
| `packaging/linux` | `.deb` package builder |
| `assets` | program icon and its generator (`IconGen`) |

The executables' version, company and copyright are set in `Directory.Build.props`. Code comments are in Portuguese.

## Adding a device

1. In `Battray.Core/Providers`, create a class that implements `IBatteryProvider`. Its `ReadBattery()` method returns the percentage and status, or `null` if the device does not answer.
2. Add the class to the `devices` list in `Battray.Tray/TrayContext.cs` and to the `providers` list in `Battray.Cli/Program.cs`.
3. If it is neither a mouse nor a keyboard, draw a new icon in `Battray.Tray/DeviceIcons.cs`.

`ReadBattery()` runs off the UI thread and may take a few seconds. Windows limits the icon tooltip to 127 characters, and the legend already uses most of that, so keep names short.

On Linux, also add the class to the `_devices` list in `Battray.Linux/TrayController.cs`. If the kernel already publishes a Logitech device's battery, just use `LinuxLogitechProvider` with its id; to check, look for a folder at `/sys/bus/hid/devices/*046D:<id>*/power_supply`.

## Reading on Linux

The kernel's `hid-logitech-hidpp` driver talks to the device and publishes the battery in sysfs, which can be read without root. Battray uses the percentage, if there is one, or the level (`Critical`, `Low`, `Normal`, `High`, `Full`).

The K235 uses HID++ feature `0x1000` and reports only a few steps: in our test, 30, with 5 as the next one. The kernel publishes this only as a level (`Normal`), and Battray does the same instead of showing a misleading percentage. The M170 has none of the battery features `0x1000`, `0x1001`, `0x1004` or `0x1F20`.

## Reading the Superlight 2

The mouse uses Logitech's HID++ 2.0 protocol, with 20-byte `0x11` reports:

1. Function 0 of the root feature returns the index of feature `0x1004` (Unified Battery).
2. Function 1 of that feature returns the percentage and charging status.

The device index is `1` through the receiver and `0xFF` over the cable. Each request uses a different software ID. Without that, a late answer can be mistaken for the answer to the next request and produce a wrong percentage.

To see the messages exchanged with the mouse:

```powershell
$env:BATTRAY_DEBUG = '1'
dotnet run --project Battray.Cli
```

## Icons

Tray icons are drawn on a 16×16 grid, because that is their size when the display is at 100% scale. To generate an image with every style and state:

```powershell
dotnet build Battray.Tray
.\Battray.Tray\bin\Debug\net10.0-windows\Battray.exe --preview-icons preview
```

To regenerate the program icon, run `dotnet run` inside `assets/IconGen`.

## Before publishing

Close any running Battray, because Windows will not overwrite an executable in use. The build also leaves a copy of the program in `Battray.Tray/bin/Release`; only create shortcuts to the version in `dist`.

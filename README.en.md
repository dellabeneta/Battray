<img src="docs/img/logo.png" width="96" alt="Battray icon">

# Battray

[Português](README.md) · **English**

Shows the battery level of wireless mice and keyboards in the system tray, without G HUB or the AULA driver:

- **Windows:** **Logitech PRO X Superlight 2** mouse and **AULA F75** keyboard.
- **Linux (Ubuntu):** **Logitech K235** keyboard. The **Logitech M170** mouse is detected, but does not report its battery.

![Tray icons in each state](docs/img/tray-icons.png)

Each device has its own icon, and the color shows the level:

| Color | Meaning |
|---|---|
| White | above 50% |
| Yellow | 21 to 50% |
| Red | 20% or less |
| Green | charging |
| Gray | no reading |

The app's interface is in Brazilian Portuguese.

## Usage on Windows

- **Hover over an icon:** shows the percentage, the status and the color legend.
- **Left-click:** reads the battery right away. Otherwise it reads every 2 minutes.
- **Right-click:** opens a menu with the time of the last reading, *Atualizar agora* (refresh now), *Iniciar com o Windows* (start with Windows) and *Sair* (exit).

There is also a terminal version, which reads once and exits:

```
> Battray-cli.exe
Superlight 2: 89% (descarregando)
AULA F75: 88% (descarregando)
```

## Usage on Linux

Click the icon to open the menu, with each device's reading, the time of the last reading, *Atualizar agora* (refresh now), *Iniciar com o sistema* (start at login) and *Sair* (exit). It also reads every 2 minutes.

Devices that only report an approximate level, such as the K235, are shown without a percentage: the icon is red at the critical and low levels, and white otherwise.

To install it, build the `.deb` package as explained in [Build](#linux).

## Supported devices

| Device | Connection | USB (VID:PID) | Validated on | Reading |
|---|---|---|---|---|
| Logitech PRO X Superlight 2 | LIGHTSPEED receiver | `046D:C547` | Windows | percentage |
| Logitech PRO X Superlight 2 | USB cable | `046D:C094` | Windows | percentage |
| AULA F75 | 2.4 GHz dongle | `3554:FA09` | Windows | percentage |
| Logitech K235 | Nano receiver | `046D:C534` (keyboard `4023`) | Ubuntu 26.04 | approximate level |
| Logitech M170 | Nano receiver | `046D:C534` (mouse `4054`) | Ubuntu 26.04 | does not report battery |

The F75 is only read with its switch set to **2.4 GHz**. Bluetooth and wired modes are not supported. Other models from the same brands have not been tested.

The M170 has no battery feature in Logitech's protocol, so no reading is possible. The K235 and M170 are only read on Linux. The Superlight 2 and F75 have not been tested on Linux, where reading them requires permission to access the `/dev/hidraw*` devices.

## Build

### Windows

You need 64-bit Windows and the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0).

```powershell
git clone https://github.com/dellabeneta/Battray.git
cd Battray
dotnet publish Battray.Tray -c Release -r win-x64 --self-contained false -p:PublishSingleFile=true -o dist
dotnet publish Battray.Cli -c Release -r win-x64 --self-contained false -p:PublishSingleFile=true -o dist
```

Use the executables in the `dist` folder. To run on another PC, install the .NET 10 Desktop Runtime there, or build with `--self-contained true` for a larger file with no dependencies.

### Linux

You need the .NET 10 SDK. On Ubuntu 26.04:

```bash
sudo apt install dotnet-sdk-10.0
git clone https://github.com/dellabeneta/Battray.git
cd Battray
packaging/linux/build-deb.sh
sudo apt install ./dist/battray_*_amd64.deb
```

Then open **Battray** from the applications menu. The package bundles .NET and is for 64-bit PCs (amd64). To remove it, use `sudo apt remove battray`.

To read once in the terminal without installing: `dotnet run --project Battray.Cli`.

## Windows warning on first run

The first time you open the executables from the Releases page, Windows may show the message **"Windows protected your PC"**. It appears because the files are not digitally signed.

Battray is a small project made for personal use, and the cost of a signing certificate would not make sense for it.

To open it anyway, click **More info** and then **Run anyway**. If you would rather not trust a prebuilt executable, all the code is here and you can build your own, as explained above.

## Common questions

**An icon stays gray right after login.** The device is probably asleep, or the dongle has not answered yet. Battray tries again every 5 seconds, up to 12 times, and then every 2 minutes.

**The F75 stops at 99% while plugged in.** That is how the keyboard reports its charge. In our test it only moved to 100% after the cable was unplugged and plugged back in.

**I can't see the icons on Windows.** Windows 11 hides new icons behind the `^` arrow. Drag them to the taskbar to keep them visible.

**I can't see the icons on Linux.** GNOME needs the *AppIndicator* extension, which is enabled by default on Ubuntu.

## Documentation

- [AULA F75 battery protocol](docs/aula-f75-protocol.md): how the reading was found, and the message format.
- [Development guide](docs/development.md): code layout and how to add a device.

## License

[MIT](LICENSE). USB access uses the [HidSharp](https://www.nuget.org/packages/HidSharp) library, licensed under Apache 2.0. The Linux app uses [Avalonia](https://avaloniaui.net), licensed under MIT.

Independent project, not affiliated with Logitech or AULA. Trademarks belong to their owners.

<div align="center">

# HA Desktop

**Home Assistant, one click away in your system tray.**

Lights, covers, climate, cameras, media, weather and notifications without opening a browser tab,
in a Fluent design that follows your theme. Written in C# with Avalonia UI, for Windows, macOS
and Linux.

[![Release](https://img.shields.io/github/v/release/RikoDEV/ha-desktop?sort=semver)](https://github.com/RikoDEV/ha-desktop/releases)
[![Downloads](https://img.shields.io/github/downloads/RikoDEV/ha-desktop/total)](https://github.com/RikoDEV/ha-desktop/releases)
[![License: MIT](https://img.shields.io/badge/license-MIT-blue.svg)](LICENSE)

[Quick start](#quick-start) · [Features](#features) · [Documentation](#documentation) · [Contributing](#contributing)

| <img src="docs/img/flyout-dark.png" alt="Tray flyout, dark" height="300" /> | <img src="docs/img/tiles-dark.png" alt="Tile editor, dark" /> | <img src="docs/img/appearance-dark.png" alt="Appearance settings, dark" /> |
|:---:|:---:|:---:|
| <img src="docs/img/flyout-light.png" alt="Tray flyout, light" height="300" /> | <img src="docs/img/tiles-light.png" alt="Tile editor, light" /> | <img src="docs/img/appearance-light.png" alt="Appearance settings, light" /> |

</div>

---

## Features

**Tray flyout**
- Tiles for lights, switches, fans, humidifiers, covers, climate, lawn mowers, cameras, sensors and
  binary sensors
- Detail popups for brightness and colour, target temperature and humidity, and camera snapshots
- Weather widget with a forecast and a media player widget with playback and volume controls
- Resizable, with keyboard navigation

**Make it yours**
- Drag-and-drop tile editor with several tile sizes, and 2×2 groups of up to four entities
- Custom names, icons and colours, sensor gauges, and rounded, square or pill tiles
- Light and dark themes, with transparency effects you can turn off to save memory
- English, French, German, Polish and Russian

**This PC in Home Assistant**
- Optionally share sensors: CPU, memory, disks, GPU, battery, network, audio, camera, displays and more
- Let automations mute this PC or set its volume (Windows)
- Home Assistant notifications in the system's notification centre, with a recent history

**Connection and upkeep**
- Browser sign-in with OAuth, so there are no access tokens to paste
- The session is kept in the operating system's credential store
- See pending Home Assistant updates and install the ones that support it
- Start at sign-in and check for new versions of the app

## Quick start

1. Download the build for your system from the
   [latest release](https://github.com/RikoDEV/ha-desktop/releases/latest):

   | System | File |
   | --- | --- |
   | Windows, installer (per user, no admin rights) | `HaDesktop-Setup-X.Y.Z.exe` |
   | Windows, portable | `HaDesktop-X.Y.Z-win-x64-portable.zip` |
   | macOS, Apple silicon | `HaDesktop-X.Y.Z-osx-arm64.zip` |
   | macOS, Intel | `HaDesktop-X.Y.Z-osx-x64.zip` |
   | Linux | `HaDesktop-X.Y.Z-linux-x64-portable.tar.gz` |

2. Start HA Desktop, click its tray icon and open **Settings**. Enter your Home Assistant address;
   your browser opens Home Assistant's own login page.

3. In Settings:
   1. **Tiles & Widgets**: choose your entities, arrange them and pick the widgets.
   2. **Sensor Sharing**: share this PC's sensors, if you want to. It is off by default.
   3. **System**: start HA Desktop when you sign in.

To run from source, see [Building](docs/building.md).

## Documentation

| Guide | Contents |
| --- | --- |
| [Using HA Desktop](docs/using.md) | The flyout, tile types, the tile editor, widgets and keyboard controls |
| [Sensors and remote commands](docs/sensors.md) | What can be shared from this PC, and controlling its volume from HA |
| [Building](docs/building.md) | Building from source, tests, packaging, releases and the project layout |
| [Third-party notices](THIRD-PARTY-NOTICES.md) | Licences of the icons and libraries used |

## Architecture

| Part | Technology | Location |
| --- | --- | --- |
| Tray app, flyout and settings | Avalonia UI, FluentAvalonia | [`src/HaDesktop.Tray`](src/HaDesktop.Tray) |
| Home Assistant client, sensors, storage, notifications | .NET 10 class library | [`src/HaDesktop.Core`](src/HaDesktop.Core) |
| Tests | xUnit | [`tests/`](tests) |
| Windows installer | Inno Setup | [`installer/windows`](installer/windows) |

The app talks to Home Assistant over its WebSocket and REST APIs and registers itself as a
`mobile_app` device, which is how sensors and notifications work.

## Contributing

Bug reports and pull requests are welcome in
[Issues](https://github.com/RikoDEV/ha-desktop/issues) and
[Pull requests](https://github.com/RikoDEV/ha-desktop/pulls).

## License

HA Desktop is licensed under the [MIT License](LICENSE).

# Building

## Requirements

- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- A Home Assistant instance this machine can reach

## Build, run and test

```bash
dotnet build HaDesktop.sln
dotnet run --project src/HaDesktop.Tray
dotnet test HaDesktop.sln
```

## Releases

Pushing a tag `vX.Y.Z` runs [`release.yml`](../.github/workflows/release.yml), which builds these
and attaches them to a GitHub release:

- **Windows**: `HaDesktop-Setup-X.Y.Z.exe` (Inno Setup, per user, no admin rights) and
  `HaDesktop-X.Y.Z-win-x64-portable.zip`, both native builds
- **macOS**: `HaDesktop-X.Y.Z-osx-x64.zip` and `-osx-arm64.zip`, self-contained `.app` bundles
- **Linux**: `HaDesktop-X.Y.Z-linux-x64-portable.tar.gz`, a self-contained single file

The workflow can also be started by hand to check packaging without making a release.

To build the Windows installer locally, publish a self-contained `win-x64` build to `publish/win-x64`
and run [Inno Setup](https://jrsoftware.org/isinfo.php)'s `ISCC.exe` on
[`installer/windows/setup.iss`](../installer/windows/setup.iss).

## Project layout

```
src/
  HaDesktop.Core/
    Autostart/       # Launch-on-login, per OS
    Diagnostics/     # Logging
    Interop/         # Native platform declarations
    Ha/               # HA WebSocket client, OAuth login, mobile_app API client
    Notifications/    # Native OS notification wrappers
    Sensors/          # System metrics collection (CPU/mem/disk/GPU/etc.), per OS
    Storage/          # Credential store + local JSON preference stores
    Updates/          # Check for newer releases of the app
  HaDesktop.Tray/
    *.axaml(.cs)      # Tray flyout, tiles, and settings windows (Avalonia)
    Settings/          # The pages of the Settings window
    Styles/            # Shared design tokens and control styles
    Localization/      # UI strings, one JSON file per language
    AppSettings.cs     # User preferences for the session
    HaSession.cs       # The HA connection: credentials, client lifecycle, device registration
    SensorPublisher.cs # Pushes the shared local sensors to HA
    Program.cs         # Entry point
tests/
  HaDesktop.Core.Tests/ # Unit tests for the Core library
installer/
  windows/
    setup.iss          # Inno Setup script for the Windows installer
.github/workflows/
  ci.yml                # Build + test check on every push/PR
  release.yml            # Builds installer + portable packages and publishes a GitHub Release on tag push
```

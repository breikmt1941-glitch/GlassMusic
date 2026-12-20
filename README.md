# Glass Music

Native Windows 11 desktop music widget for controlling the **existing Yandex Music media session** through Windows Global System Media Transport Controls (GSMTC).

> Current status: engineering preview / foundation. This is not yet a feature-complete release. The application intentionally reports unavailable capabilities rather than simulating them.

## Architecture

- **WPF + .NET 10**: native Windows desktop shell, custom borderless window, DPI-aware manifest.
- **Windows GSMTC**: discovers a session by its `SourceAppUserModelId`, reads track metadata/artwork/playback/timeline, and sends supported playback commands.
- **DWM acrylic accent**: requests the Windows acrylic backdrop through `SetWindowCompositionAttribute`; a dark translucent WPF surface remains as fallback.
- **MVVM-ready separation**: `Models`, `Services`, `Views`, and `Themes` are separated. The first UI iteration uses a small code-behind coordinator; it will be migrated to view models as the interaction surface expands.
- **Local settings**: `%LOCALAPPDATA%\GlassMusic\settings.json`.

## Current implementation

- Welcome / connection flow with real GSMTC session detection.
- Yandex-oriented session filtering; no arbitrary browser/Spotify session is selected.
- Track title, artist, album duration, artwork and playback state.
- Play/pause, next, previous, seek when GSMTC advertises support.
- Compact capsule, hover-expanded controls and a wide full-player layout.
- Acrylic request with dark fallback, local settings persistence, Escape-to-collapse.
- Windows x64 self-contained publishing workflow and tagged GitHub Release workflow.

## Known limitations in this preview

- **Session identification:** Windows exposes the source AUMID, but Yandex Music's exact AUMID can vary by distribution/version. The current matcher is intentionally conservative and may need a real machine's AUMID added to its allow-list.
- **Per-app volume:** not implemented yet. GSMTC does not expose an app volume control. A separate Core Audio session resolver is required and must be tested against the actual Yandex Music process.
- **Lyrics:** no undocumented Yandex endpoints or credentials are used. Lyrics are not yet integrated; the UI explicitly reports that they are unavailable.
- **Visualizer:** the compact bars are decorative state indicators, not captured audio analysis. No microphone is used.
- **Window choreography:** the initial UI uses discrete size transitions. Shared-element spring morphing, multi-monitor snapping, intelligent z-order, tray integration and full settings UI remain to be implemented.
- **Acrylic:** the legacy DWM accent policy is not a guaranteed public stable contract and may behave differently across Windows builds. Dark fallback remains available.
- **No verified build yet:** the authoring environment for this delivery is Linux without the .NET SDK or Windows Desktop runtime. The included GitHub Actions workflow builds on `windows-latest`.

## Build on Windows 11

Install the .NET 10 SDK, then from this directory run:

```powershell
dotnet restore .\GlassMusic.csproj
dotnet build .\GlassMusic.csproj -c Release
dotnet publish .\GlassMusic.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o .\publish
```

Run `publish\GlassMusic.exe`.

## GitHub Release

Push a tag named `v0.1.0` (or later). The included workflow builds a self-contained x64 executable and ZIP on a Windows runner, then attaches both to the GitHub Release.

## Security and privacy

- No Yandex login/password/token is requested.
- No injection into the Yandex process and no modification of its files.
- No telemetry or advertising.
- Only local Windows media-session APIs are used.

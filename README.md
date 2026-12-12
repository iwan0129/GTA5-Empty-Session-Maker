# GTA5 Empty Session Maker

<p align="center">
  <img src="GTA5%20Empty%20Session%20Maker/Resources/GTA5EmptySessionMaker.png" alt="GTA5 Empty Session Maker icon" width="144">
</p>

<p align="center">
  <strong>Empty a GTA 5 online session from a native Windows app</strong><br>
  Suspend the game process on demand with a native WPF shell and a Blazor interface hosted in WebView2.
</p>

<p align="center">
  <a href="https://github.com/iwan0129/GTA5-Empty-Session-Maker/actions/workflows/ci.yml">
    <img src="https://github.com/iwan0129/GTA5-Empty-Session-Maker/actions/workflows/ci.yml/badge.svg?branch=master" alt="CI">
  </a>
  &nbsp; Windows 10 1809+ &nbsp; .NET 10
</p>

GTA5 Empty Session Maker briefly suspends the main thread of the running GTA 5 process so the online session empties out: other players drop and the session list refreshes when the game resumes. Everything happens locally on your device; the app communicates with nothing external.

---

## Contents

- [Quick start](#quick-start)
- [App preview](#app-preview)
- [Features](#features)
- [Architecture](#architecture)
- [Solution structure](#solution-structure)
- [Requirements and dependencies](#requirements-and-dependencies)
- [Configuration](#configuration)
- [Build and run](#build-and-run)
- [Tests and continuous integration](#tests-and-continuous-integration)
- [Notes](#notes)
- [Current limitations](#current-limitations)
- [Codebase guide](#codebase-guide)

## Quick start

You need Windows 10 version 1809 or later, the .NET 10 SDK, and the Microsoft Edge WebView2 Runtime.

From the repository root, restore and run the app:

```powershell
dotnet restore "GTA5 Empty Session Maker.slnx"
dotnet run --project "GTA5 Empty Session Maker\GTA5 Empty Session Maker.csproj"
```

Then start GTA 5 and join a public online session. When the app shows the game as running, press **Empty session now** and wait for the chosen duration.

## App preview

<p align="center">
  <img src="Images/Screenshot.png" alt="GTA5 Empty Session Maker showing game status and the empty-session action" width="1000">
</p>

## Features

- Detect whether the GTA 5 process is running and report it with a live status badge.
- Suspend the game's process thread for a configurable duration between 1 and 60 seconds (default 10).
- Set the suspend duration with a slider or an exact numeric input.
- Bind a global hotkey (default `Ctrl+Alt+E`) to empty the session; it works while the app is minimized and is saved automatically.
- Persist settings (suspend duration and hotkey) as JSON under `%APPDATA%\GTA5-Empty-Session-Maker\config.json`.
- Recheck the game status on demand.
- Minimize the window to the system tray; double-click the tray icon or choose **Open GTA5 Empty Session Maker** to restore it. Launching the app again brings the existing instance forward instead of opening a duplicate.
- Use a custom dark title bar, a generated app icon, and a responsive Blazor interface.

## Architecture

The WPF application hosts a Blazor WebView2 component. Process detection and thread suspension run in C# using the Windows Toolhelp32 snapshot APIs; the browser UI handles status display and the empty-session action.

```mermaid
flowchart LR
    User --> Window["WPF MainWindow"]
    Window --> WebView["BlazorWebView / WebView2"]
    WebView --> Home["Blazor Home component"]
    Home --> Controller["GameSessionController"]
    Home --> Settings["AppSettingsService"]
    Settings --> Store["%APPDATA% config.json"]
    Window --> Hotkey["RegisterHotKey / WM_HOTKEY"]
    Hotkey --> Bridge["HotkeyBridge"]
    Bridge --> Home
    Controller --> Utilities["ProcessUtilities"]
    Utilities --> Native["NativeMethods / kernel32"]
    Native --> Snapshot["CreateToolhelp32Snapshot"]
```

## Solution structure

| Area | Files | Responsibility |
|---|---|---|
| WPF host | `GTA5 Empty Session Maker/App.xaml`, `MainWindow.xaml`, and their code-behind files | Register WebView services, host the Blazor component, provide the native window and title bar, and manage the system tray icon. |
| Blazor UI | `GTA5 Empty Session Maker/Components/Home.razor` | Show game status, configure the suspend duration, and trigger the empty-session action. |
| Service | `GTA5 Empty Session Maker/Services/GameSessionController.cs` | Find the game process, suspend its thread for the configured duration, and validate durations. |
| Settings | `GTA5 Empty Session Maker/Services/AppSettings.cs`, `AppSettingsService.cs` | Model and persist the suspend duration and global hotkey as JSON under `%APPDATA%`. |
| Hotkey | `GTA5 Empty Session Maker/Services/GlobalHotkey.cs`, `HotkeyBridge.cs` | Parse and format global shortcut strings; bridge hotkey registration between the WPF window and the Blazor UI. |
| Native interop | `GTA5 Empty Session Maker/NativeMethods.cs`, `Utilities/ProcessUtilities.cs` | Declare the kernel32 imports and enumerate processes and threads via Toolhelp32 snapshots. |
| Web assets | `GTA5 Empty Session Maker/wwwroot/` | Provide the WebView host page, styling, and in-app icon. |
| App resources | `GTA5 Empty Session Maker/Resources/` | Supply the Windows executable/window icon and its PNG artwork. |
| Documentation | `Images/Screenshot.png`, `docs/codebase.md` | Show the current app interface and describe its architecture. |
| Tests | `GTA5 Empty Session Maker.Tests/` | Verify duration validation and process lookup behavior. |
| CI | `.github/workflows/ci.yml`, `.github/workflows/codeql-analysis.yml` | Build and test on Windows; analyze C# with CodeQL. |
| Solution | `GTA5 Empty Session Maker.slnx` | Include the desktop app and test project. |

## Requirements and dependencies

- Windows 10 version 1809 or later.
- .NET 10 SDK and Windows Desktop runtime.
- Microsoft Edge WebView2 Runtime.
- `Microsoft.AspNetCore.Components.WebView.WindowsForms` hosts Blazor in the WPF window.
- `MSTest.Sdk` provides the Windows-targeted unit test runner.

## Configuration

Settings are persisted as JSON under `%APPDATA%\GTA5-Empty-Session-Maker\config.json` and survive restarts:

- `SuspendSeconds` — how long the game thread is suspended when emptying a session (1–60, default 10).
- `Hotkey` — the global shortcut that empties the session (default `Ctrl+Alt+E`). Empty or invalid values leave the hotkey unregistered.

The suspend duration is limited to 1–60 seconds in both the UI and the controller, so callers outside the UI cannot suspend the game for an invalid length. WebView2 stores its runtime data under `%LOCALAPPDATA%\GTA5 Empty Session Maker\WebView2`.

## Build and run

From the repository root:

```powershell
dotnet restore "GTA5 Empty Session Maker.slnx"
dotnet build "GTA5 Empty Session Maker.slnx" --configuration Release --no-restore
dotnet run --project "GTA5 Empty Session Maker\GTA5 Empty Session Maker.csproj"
```

Open `GTA5 Empty Session Maker.slnx` in Visual Studio 2022 or newer to work with the solution.

## Tests and continuous integration

Run the unit tests with:

```powershell
dotnet test "GTA5 Empty Session Maker.slnx" --configuration Release
```

The Windows CI workflow restores, builds, and tests the solution on pushes to `master` and pull requests. CodeQL separately analyzes the C# project.

## Notes

- The app looks for the process named `GTA5.exe`. The Enhanced Edition uses the same executable name.
- Suspending the process freezes the entire game; the session empties because other players' connections drop while the process is suspended.
- The app must run with the same privileges as the game; if the game runs elevated, run the app elevated too.

## Current limitations

- There is no scheduled or repeated empty-session mode.

## Codebase guide

For the UI host, suspension flow, project layout, and test guidance, see the [codebase guide](docs/codebase.md).

## License

Distributed under the GPL-3.0 License. See `LICENSE` for more information.
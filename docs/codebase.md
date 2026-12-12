# GTA5 Empty Session Maker codebase guide

This guide describes the app architecture, suspension flow, project layout, and contributor workflow. The feature overview and quick-start commands are in the [README](../README.md).

## Application at a glance

GTA5 Empty Session Maker is a Windows desktop app targeting .NET 10. A WPF window hosts the Blazor UI through WebView2. The UI displays game status and collects the suspend duration; the C# service finds the game process and suspends its thread through the Windows Toolhelp32 snapshot APIs.

The solution contains the `GTA5 Empty Session Maker` desktop app and `GTA5 Empty Session Maker.Tests`. The app uses `Microsoft.AspNetCore.Components.WebView.WindowsForms` to host its Blazor root component inside a WPF `WindowsFormsHost`.

```mermaid
flowchart LR
    App["App startup"] --> MainWindow["WPF MainWindow"]
    MainWindow --> Blazor["BlazorWebView"]
    Blazor --> Home["Components/Home.razor"]
    Home --> Controller["Services/GameSessionController"]
    Controller --> ProcessUtilities["Utilities/ProcessUtilities"]
    ProcessUtilities --> NativeMethods["NativeMethods"]
    NativeMethods --> Kernel32["kernel32 Toolhelp32 APIs"]
    Controller --> Suspend["SuspendThread / ResumeThread"]
```

## Repository layout

### `GTA5 Empty Session Maker`

The WPF desktop host, Blazor UI, service, native interop, and app assets live here.

| Area | Files | Responsibility |
|---|---|---|
| WPF host | `App.xaml`, `App.xaml.cs`, `MainWindow.xaml`, `MainWindow.xaml.cs` | Register WebView services, create the main window, host the Blazor root component, handle native window controls, and manage the tray icon. |
| Blazor UI | `Components/Home.razor`, `Components/_Imports.razor` | Poll game status, configure the suspend duration, and trigger the empty-session action. |
| Service | `Services/GameSessionController.cs` | Validate durations, find the game process and its first thread, suspend the thread for the configured time, and resume it. |
| Settings | `Services/AppSettings.cs`, `Services/AppSettingsService.cs` | Model the persisted configuration and save/load it as JSON under `%APPDATA%\GTA5-Empty-Session-Maker\config.json` with atomic writes. |
| Hotkey | `Services/GlobalHotkey.cs`, `Services/HotkeyBridge.cs` | Parse/format global shortcut strings such as `Ctrl+Alt+E`; relay hotkey registration state and presses between the WPF window and the Blazor UI. |
| Native interop | `NativeMethods.cs`, `Utilities/ProcessUtilities.cs` | Declare the kernel32 imports; enumerate processes and threads through `CreateToolhelp32Snapshot` snapshots. |
| Web assets | `wwwroot/index.html`, `wwwroot/app.css`, `wwwroot/icon.png` | Provide the WebView host page, responsive dark styling, and in-app icon. |
| App resources | `Resources/GTA5EmptySessionMaker.ico`, `Resources/GTA5EmptySessionMaker.png` | Provide the executable/window icon and its artwork. |
| Documentation | `Images/Screenshot.png`, `docs/codebase.md` | Keep a current UI screenshot and document the architecture. |
| Assembly metadata | `Properties/AssemblyInfo.cs` | Expose internal interop and service types to the test assembly and configure WPF theme resources. |

### `GTA5 Empty Session Maker.Tests`

The Windows-targeted MSTest project checks duration validation, process lookup, hotkey parsing, and settings persistence.

### GitHub workflows

- `.github/workflows/ci.yml` restores, builds, and tests the solution on Windows.
- `.github/workflows/codeql-analysis.yml` runs CodeQL analysis for C#.

## Startup and WebView2 hosting

`App.OnStartup` registers the Windows Forms Blazor WebView services, creates the service provider, and opens `MainWindow`. The window creates `BlazorWebView`, points it at `wwwroot/index.html`, assigns the shared services, and attaches `Home` as the root component. WebView2 data is stored under `%LOCALAPPDATA%\GTA5 Empty Session Maker\WebView2`. Closing the window disposes the WebView.

The WPF window owns the custom title bar and opens in a 1040 × 820 normal window. Resizing and maximize/restore behavior are handled by WPF `WindowChrome`. Minimizing hides the window while keeping the tray icon available; double-clicking the icon or choosing **Open GTA5 Empty Session Maker** restores the window. The app uses a named mutex and activation event to keep one instance per session; a later launch signals the existing instance to restore and activate its window. The tray menu's **Exit** item closes the window and disposes the tray resources.

## Suspension flow

1. `Home` polls the game status every two seconds by asking `GameSessionController.IsGameProcessRunning` for the `GTA5.exe` process; the UI marshals the result back to the Blazor renderer thread.
2. The user sets the suspend duration (1–60 seconds, default 10) with the slider or numeric input and presses **Empty session now**.
3. `Home` calls `GameSessionController.SuspendGameThread` on a background task so the UI stays responsive.
4. The controller validates the duration, finds the process via `ProcessUtilities.GetProcess` (`CreateToolhelp32Snapshot` + `Process32Next` matching `szExeFile`), and gets its first thread via `GetThread`.
5. It opens the thread with `OpenThread`, calls `SuspendThread`, waits for the configured duration, then calls `ResumeThread` and closes the handle.
6. Because the whole process is frozen, other players in the session drop their connections; when the thread resumes, the session list repopulates.

`ValidateSuspendDuration` rejects values outside the 1–60 range so callers outside the UI cannot request an invalid freeze. `TryFindGameProcess` compares the executable name with the exact process name including the `.exe` suffix.

## Settings persistence

`AppSettingsService` serializes an `AppSettings` object (`SuspendSeconds`, `Hotkey`) to `%APPDATA%\GTA5-Empty-Session-Maker\config.json` with indented JSON. All access is gated by a semaphore; saves write to a `.tmp` file and atomically move it into place, and a missing or invalid file falls back to defaults. `App.OnStartup` loads the settings before creating the main window, and the UI binds its fields to `Settings.Current`, saving through `UpdateAsync`.

## Global hotkey

The window registers the configured shortcut with `RegisterHotKey` in its `HwndSource` hook and receives presses as `WM_HOTKEY` (0x0312). Presses flow through `HotkeyBridge.EmptySessionRequested` to the UI, which restores the window from the tray and runs the same empty-session action as the button. While the hotkey field in the UI is focused, registration is paused so the keys reach WebView2; the field captures the pressed combination via `GlobalHotkey.TryFormat` and saves it, which re-triggers registration. Invalid or already-in-use shortcuts surface as a status message instead of failing silently.

## Build and tests

Use the solution file for restore, build, and tests:

```powershell
dotnet restore "GTA5 Empty Session Maker.slnx"
dotnet build "GTA5 Empty Session Maker.slnx" --configuration Release --no-restore
dotnet test "GTA5 Empty Session Maker.slnx" --configuration Release --no-restore
```

Tests live beside the app in `GTA5 Empty Session Maker.Tests`. The app grants that test assembly internal access so interop and service implementation details remain non-public.

The CI workflow runs these project checks on `windows-latest`; CodeQL runs as a separate workflow.
using GTA5_Empty_Session_Maker.Services;
using Microsoft.AspNetCore.Components.WebView.WindowsForms;
using Microsoft.Extensions.DependencyInjection;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Resources;
using System.Windows.Forms;
using GTA5_Empty_Session_Maker.Components;

namespace GTA5_Empty_Session_Maker;

public partial class MainWindow : Window
{
    private const int WmHotkey = 0x0312;
    private const int EmptySessionHotkeyId = 0x4553;

    private readonly BlazorWebView blazorWebView;
    private readonly ContextMenuStrip trayContextMenu;
    private readonly Icon trayAppIcon;
    private readonly Stream trayIconStream;
    private readonly NotifyIcon trayIcon;
    private readonly AppSettingsService settings;
    private readonly HotkeyBridge hotkeys;
    private readonly List<(int Id, uint Modifiers, uint VirtualKey)> activeHotkeys = new();
    private bool hotkeyCaptureActive;
    private WindowState lastNonMinimizedState = WindowState.Normal;

    public MainWindow()
    {
        InitializeComponent();

        settings = ((App)System.Windows.Application.Current).Services
            .GetRequiredService<AppSettingsService>();
        hotkeys = ((App)System.Windows.Application.Current).Services
            .GetRequiredService<HotkeyBridge>();

        settings.SettingsChanged += OnSettingsChanged;
        hotkeys.CaptureChanged += OnHotkeyCaptureChanged;
        SyncHotkeyRegistration();

        StreamResourceInfo iconResource = System.Windows.Application.GetResourceStream(
            new Uri("pack://application:,,,/Resources/GTA5EmptySessionMaker.ico"))
            ?? throw new InvalidOperationException("The application tray icon resource could not be loaded.");
        trayIconStream = iconResource.Stream;
        trayAppIcon = new Icon(trayIconStream);
        trayContextMenu = new ContextMenuStrip();
        trayContextMenu.Items.Add("Open GTA5 Empty Session Maker", null, (_, _) => RestoreFromTray());
        trayContextMenu.Items.Add(new ToolStripSeparator());
        trayContextMenu.Items.Add("Exit", null, (_, _) => Close());
        trayIcon = new NotifyIcon
        {
            ContextMenuStrip = trayContextMenu,
            Icon = trayAppIcon,
            Text = "GTA5 Empty Session Maker",
            Visible = true
        };
        trayIcon.DoubleClick += (_, _) => RestoreFromTray();

        blazorWebView = new AppBlazorWebView
        {
            HostPage = "wwwroot\\index.html",
            Services = ((App)System.Windows.Application.Current).Services
        };
        blazorWebView.BlazorWebViewInitializing += (_, args) =>
        {
            args.UserDataFolder = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "GTA5 Empty Session Maker",
                "WebView2");
        };
        blazorWebView.RootComponents.Add(new RootComponent("#app", typeof(Home), null));
        webViewHost.Child = blazorWebView;
    }

    private void OnWindowStateChanged(object? sender, EventArgs e)
    {
        if (WindowState == WindowState.Minimized)
        {
            Hide();
            return;
        }

        lastNonMinimizedState = WindowState;
        bool isMaximized = WindowState == WindowState.Maximized;
        MaximizeGlyph.Visibility = isMaximized ? Visibility.Collapsed : Visibility.Visible;
        RestoreGlyph.Visibility = isMaximized ? Visibility.Visible : Visibility.Collapsed;
    }

    private void MinimizeWindow_Click(object sender, RoutedEventArgs e) =>
        WindowState = WindowState.Minimized;

    private void RestoreFromTray()
    {
        Show();
        WindowState = lastNonMinimizedState;
        Activate();
    }

    internal void RestoreFromExternalActivation() =>
        RestoreFromTray();

    private void ToggleMaximizeWindow_Click(object sender, RoutedEventArgs e) =>
        WindowState = WindowState == WindowState.Maximized
            ? WindowState.Normal
            : WindowState.Maximized;

    private void CloseWindow_Click(object sender, RoutedEventArgs e) =>
        Close();

    protected override void OnClosed(EventArgs e)
    {
        UnregisterHotkeys();
        settings.SettingsChanged -= OnSettingsChanged;
        hotkeys.CaptureChanged -= OnHotkeyCaptureChanged;
        trayIcon.Visible = false;
        trayIcon.Dispose();
        trayContextMenu.Dispose();
        trayAppIcon.Dispose();
        trayIconStream.Dispose();
        webViewHost.Child = null;
        blazorWebView.Dispose();
        base.OnClosed(e);
    }

    private void OnSettingsChanged(object? sender, EventArgs e) => Dispatcher.BeginInvoke(SyncHotkeyRegistration);

    private void OnHotkeyCaptureChanged(object? sender, bool active)
    {
        hotkeyCaptureActive = active;
        SyncHotkeyRegistration();
    }

    /// <summary>Registers the configured shortcut, mirroring registration failures into the UI status.</summary>
    private void SyncHotkeyRegistration()
    {
        if (hotkeyCaptureActive)
        {
            UnregisterHotkeys();
            hotkeys.SetStatus(null);
            return;
        }

        UnregisterHotkeys();

        if (!GlobalHotkey.TryParse(settings.Current.Hotkey, out GlobalHotkey hotkey))
        {
            if (!string.IsNullOrWhiteSpace(settings.Current.Hotkey))
            {
                hotkeys.SetStatus("The configured shortcut is not valid and was not registered.");
            }

            return;
        }

        bool registered = RegisterHotKey(new WindowInteropHelper(this).Handle, EmptySessionHotkeyId, hotkey.Modifiers, hotkey.VirtualKey);
        if (registered)
        {
            activeHotkeys.Add((EmptySessionHotkeyId, hotkey.Modifiers, hotkey.VirtualKey));
            hotkeys.SetStatus(null);
            return;
        }

        int error = Marshal.GetLastWin32Error();
        hotkeys.SetStatus(error switch
        {
            // ERROR_HOTKEY_ALREADY_REGISTERED is 1409 (0x581) on Windows.
            1409 => "This shortcut is already in use by another application. Close other copies of the app or choose a different combination (e.g. Ctrl+Alt+E).",
            _ => $"Could not register the shortcut (Win32 error {error}). Try a different key or modifier combination."
        });
    }

    private void UnregisterHotkeys()
    {
        if (activeHotkeys.Count == 0)
        {
            return;
        }

        IntPtr handle = new WindowInteropHelper(this).Handle;
        foreach ((int id, _, _) in activeHotkeys)
        {
            UnregisterHotKey(handle, id);
        }

        activeHotkeys.Clear();
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        ((HwndSource)PresentationSource.FromVisual(this)!).AddHook(WndProc);
    }

    private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == WmHotkey && wParam.ToInt32() == EmptySessionHotkeyId)
        {
            hotkeys.RequestEmptySession();
            handled = true;
            return IntPtr.Zero;
        }

        return IntPtr.Zero;
    }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool UnregisterHotKey(IntPtr hWnd, int id);

    // In single-file publish mode the entry assembly is extracted to a temp
    // directory, so the default content root resolves next to the extracted
    // DLL instead of the executable. Point the file provider at wwwroot next
    // to the process exe (SensorOverlay pattern).
    private sealed class AppBlazorWebView : BlazorWebView
    {
        public override Microsoft.Extensions.FileProviders.IFileProvider CreateFileProvider(string contentRootDir)
        {
            string? applicationDirectory = Path.GetDirectoryName(Environment.ProcessPath);
            string contentRoot = applicationDirectory is null
                ? contentRootDir
                : Path.Combine(applicationDirectory, "wwwroot");
            return base.CreateFileProvider(contentRoot);
        }
    }
}
using GTA5_Empty_Session_Maker.Services;
using Microsoft.AspNetCore.Components.WebView.WindowsForms;
using Microsoft.Extensions.DependencyInjection;
using System.Threading;
using System.Windows;

namespace GTA5_Empty_Session_Maker;

public partial class App : System.Windows.Application
{
    private const string SingleInstanceMutexName = @"Local\GTA5EmptySessionMaker.SingleInstance";
    private const string ActivationEventName = @"Local\GTA5EmptySessionMaker.Activate";

    private ServiceProvider? serviceProvider;
    private Mutex? singleInstanceMutex;
    private EventWaitHandle? activationEvent;
    private Thread? activationListener;
    private bool ownsSingleInstanceMutex;
    private volatile bool isShuttingDown;

    public IServiceProvider Services => serviceProvider
        ?? throw new InvalidOperationException("Application services have not been initialized.");

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        activationEvent = new EventWaitHandle(false, EventResetMode.AutoReset, ActivationEventName);
        singleInstanceMutex = new Mutex(true, SingleInstanceMutexName, out ownsSingleInstanceMutex);

        if (!ownsSingleInstanceMutex)
        {
            activationEvent.Set();
            Shutdown();
            return;
        }

        ServiceCollection services = new();
        services.AddWindowsFormsBlazorWebView();
        services.AddSingleton<GameSessionController>();
        services.AddSingleton<AppSettingsService>();
        services.AddSingleton<HotkeyBridge>();
        serviceProvider = services.BuildServiceProvider();

        // SensorOverlay pattern: run the blocking load on the thread pool so the
        // UI thread continuation never deadlocks against itself.
        Task.Run(() => serviceProvider.GetRequiredService<AppSettingsService>().LoadAsync())
            .GetAwaiter().GetResult();

        MainWindow = new MainWindow();
        MainWindow.Show();

        activationListener = new Thread(ListenForActivation)
        {
            IsBackground = true,
            Name = "GTA5 Empty Session Maker activation listener"
        };
        activationListener.Start();
    }

    private void ListenForActivation()
    {
        while (true)
        {
            activationEvent!.WaitOne();

            if (isShuttingDown)
            {
                return;
            }

            Dispatcher.BeginInvoke(() =>
            {
                if (MainWindow is MainWindow window)
                {
                    window.RestoreFromExternalActivation();
                }
            });
        }
    }

    protected override void OnExit(ExitEventArgs e)
    {
        if (ownsSingleInstanceMutex)
        {
            isShuttingDown = true;
            activationEvent?.Set();
            activationListener?.Join();
            singleInstanceMutex?.ReleaseMutex();
        }

        activationEvent?.Dispose();
        singleInstanceMutex?.Dispose();
        serviceProvider?.Dispose();
        base.OnExit(e);
    }
}
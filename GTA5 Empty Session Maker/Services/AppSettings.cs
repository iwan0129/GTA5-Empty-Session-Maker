namespace GTA5_Empty_Session_Maker.Services;

/// <summary>The full persisted configuration, saved as JSON beside the app data folder.</summary>
public sealed class AppSettings
{
    /// <summary>How long the game thread is suspended when emptying a session, in seconds.</summary>
    public int SuspendSeconds { get; set; } = GameSessionController.DefaultSuspendSeconds;

    /// <summary>
    /// Global shortcut that empties the session, e.g. "Ctrl+Alt+E".
    /// Empty or invalid values leave the hotkey unregistered.
    /// </summary>
    public string Hotkey { get; set; } = "Ctrl+Alt+E";
}
namespace GTA5_Empty_Session_Maker.Services;

/// <summary>
/// Bridge between the Blazor settings UI and the native WPF hotkey handling.
/// The UI turns on "capture" while a hotkey field is focused (so the window
/// pauses the live registration), and pushes a status message when the
/// registered shortcut is invalid or taken by another application.
/// </summary>
public sealed class HotkeyBridge
{
    /// <summary>Raised when hotkey capture starts or ends.</summary>
    public event EventHandler<bool>? CaptureChanged;

    /// <summary>Raised after <see cref="Status"/> changes.</summary>
    public event EventHandler? StatusChanged;

    /// <summary>Raised when the registered global hotkey is pressed.</summary>
    public event EventHandler? EmptySessionRequested;

    /// <summary>Registration error for the current shortcut, or null when it is registered.</summary>
    public string? Status { get; private set; }

    /// <summary>Notifies the window that the UI is capturing (or finished capturing) a shortcut.</summary>
    public void SetCaptureActive(bool active) => CaptureChanged?.Invoke(this, active);

    /// <summary>Publishes a hotkey registration or parsing error to the status UI.</summary>
    public void SetStatus(string? status)
    {
        Status = status;
        StatusChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Signals that the global hotkey was pressed and a session should be emptied.</summary>
    internal void RequestEmptySession() => EmptySessionRequested?.Invoke(this, EventArgs.Empty);
}
namespace GTA5_Empty_Session_Maker.Services;

using GTA5_Empty_Session_Maker.Utilities;

/// <summary>Identifies a running game process and the thread the app can suspend.</summary>
internal readonly struct GameProcessInfo(uint processId, uint threadId)
{
    public uint ProcessId { get; } = processId;

    public uint ThreadId { get; } = threadId;
}

/// <summary>
/// Finds the GTA5 process and suspends its main thread so other players drop
/// and the game rejoins the session list on resume.
/// </summary>
internal sealed class GameSessionController
{
    public const string DefaultGameProcessName = "GTA5.exe";

    public const int DefaultSuspendSeconds = 10;
    public const int MinSuspendSeconds = 1;
    public const int MaxSuspendSeconds = 60;

    /// <summary>Checks whether the configured suspend duration is within the supported range.</summary>
    public static void ValidateSuspendDuration(int suspendSeconds)
    {
        if (suspendSeconds < MinSuspendSeconds || suspendSeconds > MaxSuspendSeconds)
        {
            throw new ArgumentOutOfRangeException(
                nameof(suspendSeconds),
                $"Suspend duration must be between {MinSuspendSeconds} and {MaxSuspendSeconds} seconds.");
        }
    }

    /// <summary>Finds a process with the given executable name and its first thread.</summary>
    public bool TryFindGameProcess(string processName, out GameProcessInfo game)
    {
        PROCESSENTRY32 processEntry = default;

        if ((processEntry = processName.GetProcess()) == default(PROCESSENTRY32))
        {
            game = default;
            return false;
        }

        THREADENTRY32 threadEntry = processEntry.GetThread();

        if (threadEntry == default(THREADENTRY32))
        {
            game = default;
            return false;
        }

        game = new GameProcessInfo(processEntry.th32ProcessID, threadEntry.th32ThreadID);
        return true;
    }

    /// <summary>Checks whether a process with the given executable name is currently running.</summary>
    public bool IsGameProcessRunning(string processName)
        => processName.GetProcess() != default(PROCESSENTRY32);

    /// <summary>
    /// Suspends the given game thread for the requested number of seconds, then resumes it.
    /// </summary>
    public void SuspendGameThread(GameProcessInfo game, int suspendSeconds)
    {
        ValidateSuspendDuration(suspendSeconds);

        IntPtr threadHandle = NativeMethods.OpenThread(THREAD.ALL_ACCESS, false, game.ThreadId);

        if (threadHandle == IntPtr.Zero)
        {
            throw new InvalidOperationException("Unable to open the game thread. Make sure the game is running.");
        }

        try
        {
            if (NativeMethods.SuspendThread(threadHandle) == -1)
            {
                throw new InvalidOperationException("Unable to suspend the game thread.");
            }

            Thread.Sleep(suspendSeconds * 1000);

            NativeMethods.ResumeThread(threadHandle);
        }
        finally
        {
            NativeMethods.CloseHandle(threadHandle);
        }
    }
}
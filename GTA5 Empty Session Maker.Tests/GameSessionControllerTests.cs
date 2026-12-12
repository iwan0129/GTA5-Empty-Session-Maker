using System.IO;
using GTA5_Empty_Session_Maker.Services;

namespace GTA5_Empty_Session_Maker.Tests;

[TestClass]
public sealed class GameSessionControllerTests
{
    [TestMethod]
    public void ValidateSuspendDuration_AcceptsSupportedRange()
    {
        GameSessionController.ValidateSuspendDuration(GameSessionController.MinSuspendSeconds);
        GameSessionController.ValidateSuspendDuration(GameSessionController.DefaultSuspendSeconds);
        GameSessionController.ValidateSuspendDuration(GameSessionController.MaxSuspendSeconds);
    }

    [TestMethod]
    [DataRow(0)]
    [DataRow(-1)]
    [DataRow(int.MinValue)]
    [DataRow(GameSessionController.MaxSuspendSeconds + 1)]
    [DataRow(int.MaxValue)]
    public void ValidateSuspendDuration_RejectsOutOfRangeValues(int suspendSeconds)
    {
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(
            () => GameSessionController.ValidateSuspendDuration(suspendSeconds));
    }

    [TestMethod]
    public void TryFindGameProcess_FindsRunningProcess()
    {
        string currentProcessName = Environment.ProcessPath is string path
            ? Path.GetFileName(path)
            : throw new AssertFailedException("The test process executable path is unavailable.");

        GameSessionController controller = new();

        Assert.IsTrue(controller.TryFindGameProcess(currentProcessName, out GameProcessInfo game));
        Assert.AreNotEqual(0u, game.ProcessId);
    }

    [TestMethod]
    public void TryFindGameProcess_ReturnsFalseForUnknownProcess()
    {
        GameSessionController controller = new();

        Assert.IsFalse(controller.TryFindGameProcess("process-that-does-not-exist-42.exe", out GameProcessInfo game));
        Assert.AreEqual(0u, game.ProcessId);
    }

    [TestMethod]
    public void IsGameProcessRunning_ReportsCurrentProcessAsRunning()
    {
        string currentProcessName = Environment.ProcessPath is string path
            ? Path.GetFileName(path)
            : throw new AssertFailedException("The test process executable path is unavailable.");

        GameSessionController controller = new();

        Assert.IsTrue(controller.IsGameProcessRunning(currentProcessName));
        Assert.IsFalse(controller.IsGameProcessRunning("process-that-does-not-exist-42.exe"));
    }
}
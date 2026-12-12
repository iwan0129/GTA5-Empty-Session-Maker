using System.IO;
using GTA5_Empty_Session_Maker.Services;

namespace GTA5_Empty_Session_Maker.Tests;

[TestClass]
public sealed class AppSettingsServiceTests : IDisposable
{
    private readonly string _directory;

    public AppSettingsServiceTests()
    {
        _directory = Path.Combine(Path.GetTempPath(), "gta5-esm-tests-" + Guid.NewGuid().ToString("N"));
    }

    public void Dispose()
    {
        if (Directory.Exists(_directory))
        {
            Directory.Delete(_directory, recursive: true);
        }
    }

    [TestMethod]
    public async Task LoadAsync_FallsBackToDefaultsWhenFileIsMissing()
    {
        using AppSettingsService service = new(SettingsPath);

        await service.LoadAsync();

        Assert.AreEqual(GameSessionController.DefaultSuspendSeconds, service.Current.SuspendSeconds);
        Assert.AreEqual("Ctrl+Alt+E", service.Current.Hotkey);
    }

    [TestMethod]
    public async Task SaveAsync_RoundTripsSettingsThroughDisk()
    {
        AppSettings updated = new() { SuspendSeconds = 25, Hotkey = "Win+F12" };

        using (AppSettingsService service = new(SettingsPath))
        {
            int changeCount = 0;
            service.SettingsChanged += (_, _) => changeCount++;

            await service.SaveAsync(updated);
            Assert.AreEqual(1, changeCount);
        }

        using (AppSettingsService reloaded = new(SettingsPath))
        {
            await reloaded.LoadAsync();

            Assert.AreEqual(25, reloaded.Current.SuspendSeconds);
            Assert.AreEqual("Win+F12", reloaded.Current.Hotkey);
        }
    }

    [TestMethod]
    public async Task UpdateAsync_MutatesAndPersistsCurrentSettings()
    {
        using AppSettingsService service = new(SettingsPath);

        await service.UpdateAsync(settings => settings.Hotkey = "Ctrl+Shift+E");

        Assert.AreEqual("Ctrl+Shift+E", service.Current.Hotkey);

        using AppSettingsService reloaded = new(SettingsPath);
        await reloaded.LoadAsync();
        Assert.AreEqual("Ctrl+Shift+E", reloaded.Current.Hotkey);
    }

    private string SettingsPath => Path.Combine(_directory, "config.json");
}
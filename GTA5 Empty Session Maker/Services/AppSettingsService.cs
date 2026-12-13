using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace GTA5_Empty_Session_Maker.Services;

/// <summary>
/// Loads and saves the persisted configuration as JSON under
/// <c>%APPDATA%\GTA5-Empty-Session-Maker\config.json</c>. All access is serialized with a
/// semaphore; saves write to a temp file and atomically move into place.
/// </summary>
public sealed class AppSettingsService : IDisposable
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly string _settingsPath;
    private readonly SemaphoreSlim _ioGate = new(1, 1);

    /// <summary>The current in-memory settings.</summary>
    public AppSettings Current { get; private set; } = new();

    /// <summary>Raised after a successful save.</summary>
    public event EventHandler? SettingsChanged;

    public AppSettingsService(string? settingsPath = null)
    {
        _settingsPath = settingsPath ?? DefaultSettingsPath;
    }

    /// <summary>The default config file location.</summary>
    public static string DefaultSettingsPath
    {
        get
        {
            string appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            return Path.Combine(appData, "GTA5-Empty-Session-Maker", "config.json");
        }
    }

    /// <summary>Loads settings from disk, falling back to defaults when missing or invalid.</summary>
    public async Task LoadAsync()
    {
        await _ioGate.WaitAsync().ConfigureAwait(false);
        try
        {
            string json;
            try
            {
                json = await File.ReadAllTextAsync(_settingsPath).ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is FileNotFoundException or DirectoryNotFoundException)
            {
                Current = new AppSettings();
                return;
            }

            AppSettings? settings = JsonSerializer.Deserialize<AppSettings>(json, JsonOptions);
            Current = settings ?? new AppSettings();
        }
        finally
        {
            _ioGate.Release();
        }
    }

    /// <summary>Persists the current settings to disk and raises <see cref="SettingsChanged"/>.</summary>
    public Task SaveAsync() => SaveAsync(Current);

    /// <summary>Applies an update to the current settings and persists them.</summary>
    public async Task UpdateAsync(Action<AppSettings> update)
    {
        update(Current);
        await SaveAsync().ConfigureAwait(false);
    }

    /// <summary>Persists the given settings to disk and updates <see cref="Current"/>.</summary>
    public async Task SaveAsync(AppSettings settings)
    {
        await _ioGate.WaitAsync().ConfigureAwait(false);
        try
        {
            string? directory = Path.GetDirectoryName(_settingsPath);
            if (!string.IsNullOrEmpty(directory))
            {
                Directory.CreateDirectory(directory);
            }

            string json = JsonSerializer.Serialize(settings, JsonOptions);
            string tempPath = _settingsPath + ".tmp";
            await File.WriteAllTextAsync(tempPath, json).ConfigureAwait(false);
            File.Move(tempPath, _settingsPath, overwrite: true);

            Current = settings;
            SettingsChanged?.Invoke(this, EventArgs.Empty);
        }
        finally
        {
            _ioGate.Release();
        }
    }

    public void Dispose()
    {
        _ioGate.Dispose();
    }
}
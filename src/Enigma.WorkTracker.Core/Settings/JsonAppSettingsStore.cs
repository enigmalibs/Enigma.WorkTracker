using System;
using System.Globalization;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;

namespace Enigma.WorkTracker.Core.Settings;

/// <summary><see cref="IAppSettingsStore"/> over <see cref="IAppPaths.SettingsFilePath"/>.</summary>
public sealed class JsonAppSettingsStore : IAppSettingsStore
{
    internal static readonly JsonSerializerOptions SerializerOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() },
    };

    private readonly IAppPaths _paths;
    private readonly ILogger<JsonAppSettingsStore> _logger;
    private readonly SemaphoreSlim _saveLock = new(1, 1);

    public JsonAppSettingsStore(IAppPaths paths, ILogger<JsonAppSettingsStore> logger)
    {
        _paths = paths;
        _logger = logger;
    }

    public AppSettings Current { get; private set; } = new();

    public event EventHandler? Changed;

    public void Load()
    {
        string file = _paths.SettingsFilePath;
        if (!File.Exists(file))
        {
            Current = new AppSettings();
            return;
        }

        try
        {
            string json = File.ReadAllText(file);
            Current = Normalize(JsonSerializer.Deserialize<AppSettings>(json, SerializerOptions));
        }
        catch (JsonException exception)
        {
            string invalid = file + ".invalid-" + DateTime.Now.ToString("yyyyMMddHHmmss", CultureInfo.InvariantCulture);
            _logger.LogWarning(exception, "The settings file is not valid JSON; it was renamed to {InvalidFile} and the defaults are used.", invalid);
            File.Move(file, invalid, overwrite: true);
            Current = new AppSettings();
        }
    }

    // A section written as null in the file falls back to its defaults.
    private static AppSettings Normalize(AppSettings? settings)
        => settings is null
            ? new AppSettings()
            : settings with
            {
                Storage = settings.Storage ?? new StorageSettings(),
                Reminders = settings.Reminders ?? new ReminderSettings(),
                Assistant = settings.Assistant is null
                    ? new AssistantSettings()
                    : settings.Assistant with { Model = settings.Assistant.Model ?? AssistantSettings.DefaultModel },
            };

    public async Task SaveAsync(AppSettings settings, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(settings);

        await _saveLock.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            string file = _paths.SettingsFilePath;
            string tmp = file + ".tmp";
            Directory.CreateDirectory(Path.GetDirectoryName(file) ?? _paths.RootDirectory);

            await using (FileStream stream = File.Create(tmp))
            {
                await JsonSerializer.SerializeAsync(stream, settings, SerializerOptions, cancellationToken).ConfigureAwait(false);
            }

            File.Move(tmp, file, overwrite: true);
            Current = settings;
        }
        finally
        {
            _saveLock.Release();
        }

        Changed?.Invoke(this, EventArgs.Empty);
    }
}

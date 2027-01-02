using System;
using System.Globalization;
using System.IO;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using System.Threading;
using System.Threading.Tasks;
using Enigma.WorkTracker.Core.Storage;
using Microsoft.Extensions.Logging;

namespace Enigma.WorkTracker.Core.Settings;

/// <summary>
/// <see cref="IAppSettingsStore"/> over <see cref="IAppPaths.SettingsFilePath"/>, a file only the current user may
/// open: outside Windows the connection string and the API key are in it as plain text.
/// </summary>
public sealed class JsonAppSettingsStore : IAppSettingsStore
{
    internal static readonly JsonSerializerOptions SerializerOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() },
    };

    private readonly IAppPaths _paths;
    private readonly TimeProvider _time;
    private readonly ILogger<JsonAppSettingsStore> _logger;
    private readonly SemaphoreSlim _saveLock = new(1, 1);

    public JsonAppSettingsStore(IAppPaths paths, TimeProvider time, ILogger<JsonAppSettingsStore> logger)
    {
        _paths = paths;
        _time = time;
        _logger = logger;
    }

    public AppSettings Current { get; private set; } = new();

    public StorageException? LoadFailure { get; private set; }

    public event EventHandler? Changed;

    public void Load()
    {
        Current = new AppSettings();
        LoadFailure = null;
        string file = _paths.SettingsFilePath;
        if (!File.Exists(file))
        {
            return;
        }

        Restrict(file);
        string json;
        try
        {
            json = File.ReadAllText(file);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            Fail($"The settings file {file} could not be read", exception);
            return;
        }

        try
        {
            AppSettings? loaded = JsonSerializer.Deserialize<AppSettings>(json, SerializerOptions);
            Current = Normalize(loaded, HasAssistantAuthentication(json));
        }
        catch (JsonException exception)
        {
            SetAside(file, exception);
        }
    }

    private void SetAside(string file, JsonException reason)
    {
        string invalid = file + ".invalid-" + _time.GetLocalNow().ToString("yyyyMMddHHmmss", CultureInfo.InvariantCulture);
        try
        {
            File.Move(file, invalid, overwrite: true);
            _logger.LogWarning(reason, "The settings file is not valid JSON; it was renamed to {InvalidFile} and the defaults are used.", invalid);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            Fail($"The settings file {file} is not valid JSON and could not be renamed", exception);
        }
    }

    private void Fail(string what, Exception exception)
    {
        LoadFailure = new StorageException($"{what}: {exception.Message.TrimEnd('.')}.", exception);
        _logger.LogError(LoadFailure, "The settings could not be loaded; the defaults are used and nothing is saved until the next start.");
    }

    // A file written by an earlier version may be open to other users.
    private void Restrict(string file)
    {
        try
        {
            OwnerOnly.RestrictFile(file);
        }
        catch (IOException exception)
        {
            _logger.LogWarning(exception, "The settings file could not be closed to other users.");
        }
        catch (UnauthorizedAccessException exception)
        {
            _logger.LogWarning(exception, "The settings file could not be closed to other users.");
        }
    }

    // A file written before the assistant's sign-in could be chosen has no "authentication" value.
    private static bool HasAssistantAuthentication(string json)
        => JsonNode.Parse(json) is JsonObject root
           && root["assistant"] is JsonObject assistant
           && assistant.ContainsKey("authentication");

    // A section written as null in the file falls back to its defaults. A file without the assistant's
    // sign-in comes from a version that knew only the subscription, so it keeps the subscription: the
    // API key is the choice of a first use, when there is no file at all.
    private static AppSettings Normalize(AppSettings? settings, bool hasAssistantAuthentication)
    {
        AppSettings loaded = settings ?? new AppSettings();
        AssistantSettings assistant = loaded.Assistant ?? new AssistantSettings();
        return loaded with
        {
            Shell = loaded.Shell ?? new ShellSettings(),
            Storage = loaded.Storage ?? new StorageSettings(),
            Reminders = loaded.Reminders ?? new ReminderSettings(),
            Assistant = assistant with
            {
                Model = assistant.Model ?? AssistantSettings.DefaultModel,
                Authentication = hasAssistantAuthentication ? assistant.Authentication : AssistantAuthentication.Subscription,
            },
        };
    }

    public void EnsureWritable()
    {
        if (LoadFailure is { } failure)
        {
            throw new StorageException($"{failure.Message} Restart the application before changing the settings: saving now would replace yours with the defaults.", failure);
        }
    }

    public async Task SaveAsync(AppSettings settings, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(settings);
        EnsureWritable();

        await _saveLock.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            string file = _paths.SettingsFilePath;
            string tmp = file + ".tmp";
            OwnerOnly.CreateDirectory(Path.GetDirectoryName(file) ?? _paths.RootDirectory);

            FileStream stream = OwnerOnly.CreateFile(tmp);
            await using (stream.ConfigureAwait(false))
            {
                await JsonSerializer.SerializeAsync(stream, settings, SerializerOptions, cancellationToken).ConfigureAwait(false);
            }

            File.Move(tmp, file, overwrite: true);
            Current = settings;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            throw new StorageException($"The settings file could not be written: {exception.Message}", exception);
        }
        finally
        {
            _saveLock.Release();
        }

        Changed?.Invoke(this, EventArgs.Empty);
    }
}

using System;
using System.Globalization;
using System.IO;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using System.Threading;
using System.Threading.Tasks;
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

        Restrict(file);
        try
        {
            string json = File.ReadAllText(file);
            AppSettings? loaded = JsonSerializer.Deserialize<AppSettings>(json, SerializerOptions);
            Current = Normalize(loaded, HasAssistantAuthentication(json));
        }
        catch (JsonException exception)
        {
            string invalid = file + ".invalid-" + DateTime.Now.ToString("yyyyMMddHHmmss", CultureInfo.InvariantCulture);
            _logger.LogWarning(exception, "The settings file is not valid JSON; it was renamed to {InvalidFile} and the defaults are used.", invalid);
            File.Move(file, invalid, overwrite: true);
            Current = new AppSettings();
        }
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
            Storage = loaded.Storage ?? new StorageSettings(),
            Reminders = loaded.Reminders ?? new ReminderSettings(),
            Assistant = assistant with
            {
                Model = assistant.Model ?? AssistantSettings.DefaultModel,
                Authentication = hasAssistantAuthentication ? assistant.Authentication : AssistantAuthentication.Subscription,
            },
        };
    }

    public async Task SaveAsync(AppSettings settings, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(settings);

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
        finally
        {
            _saveLock.Release();
        }

        Changed?.Invoke(this, EventArgs.Empty);
    }
}

using System;
using System.Threading;
using System.Threading.Tasks;
using Enigma.WorkTracker.Core.Settings;

namespace Enigma.WorkTracker.Core.Storage;

/// <summary>
/// The settings page's only entry point to the storage choice: describes the storage in use, tests a
/// candidate, and applies one (optionally copying the data) for the next start.
/// </summary>
public sealed class StorageSwitchService
{
    private readonly IAppSettingsStore _settings;
    private readonly IWorkTrackerStoreFactory _factory;
    private readonly IWorkTrackerStore _liveStore;
    private readonly StorageTransferService _transfer;
    private readonly StorageSettings _inUse;

    public StorageSwitchService(IAppSettingsStore settings, IWorkTrackerStoreFactory factory, IWorkTrackerStore liveStore, StorageTransferService transfer)
    {
        _settings = settings;
        _factory = factory;
        _liveStore = liveStore;
        _transfer = transfer;
        _inUse = settings.Current.Storage;
    }

    /// <summary>The saved storage settings (protected connection string).</summary>
    public StorageSettings Current => _settings.Current.Storage;

    public bool SecretsAreEncrypted => _factory.SecretsAreEncrypted;

    /// <summary>The storage this run uses: provider and location, never the connection string.</summary>
    public string DescribeCurrent() => _factory.Describe(_inUse);

    /// <summary>Opens and initialises the candidate, then closes it.</summary>
    public async Task TestAsync(StorageSettings candidate, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(candidate);

        IWorkTrackerStore store = _factory.Create(Clean(candidate));
        await using (store.ConfigureAwait(false))
        {
            await store.InitializeAsync(cancellationToken).ConfigureAwait(false);
        }
    }

    /// <summary>
    /// Initialises the candidate, copies the live data into it when asked, then saves the settings. A
    /// failure leaves the settings file untouched.
    /// </summary>
    public async Task ApplyAsync(StorageSettings candidate, bool copyData, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(candidate);

        // Before the copy: it would be left behind in a storage the settings never name.
        _settings.EnsureWritable();
        StorageSettings clean = Clean(candidate);
        IWorkTrackerStore store = _factory.Create(clean);
        await using (store.ConfigureAwait(false))
        {
            await store.InitializeAsync(cancellationToken).ConfigureAwait(false);
            if (copyData)
            {
                await _transfer.CopyAllAsync(_liveStore, store, cancellationToken).ConfigureAwait(false);
            }
        }

        await _settings.SaveAsync(_settings.Current with { Storage = _factory.ProtectSecrets(clean) }, cancellationToken).ConfigureAwait(false);
    }

    // Each provider keeps only its own setting: a JSON choice drops the connection string, a database
    // choice drops the JSON folder.
    private static StorageSettings Clean(StorageSettings candidate)
    {
        bool isJson = candidate.Provider == StorageProviderKind.Json;
        return candidate with
        {
            JsonDirectory = isJson && !string.IsNullOrWhiteSpace(candidate.JsonDirectory) ? candidate.JsonDirectory.Trim() : null,
            ConnectionString = !isJson && !string.IsNullOrWhiteSpace(candidate.ConnectionString) ? candidate.ConnectionString.Trim() : null,
        };
    }
}

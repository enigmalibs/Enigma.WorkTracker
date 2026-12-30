using Enigma.WorkTracker.Core.Settings;

namespace Enigma.WorkTracker.Core.Storage;

/// <summary>Builds the <see cref="IWorkTrackerStore"/> that a <see cref="StorageSettings"/> describes.</summary>
public interface IWorkTrackerStoreFactory
{
    /// <summary><see langword="true"/> when saved secrets are encrypted on this system.</summary>
    bool SecretsAreEncrypted { get; }

    /// <summary>
    /// A new, uninitialised store. The connection string may be protected (as saved) or in clear (as
    /// typed by the user). No connection is opened.
    /// </summary>
    IWorkTrackerStore Create(StorageSettings settings);

    /// <summary>A copy whose connection string is protected; protected or empty values are left alone.</summary>
    StorageSettings ProtectSecrets(StorageSettings plain);

    /// <summary>The provider and location, never the connection string.</summary>
    string Describe(StorageSettings settings);
}

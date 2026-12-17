namespace Enigma.WorkTracker.Core.Settings;

/// <summary>The storage back-ends the user can choose.</summary>
public enum StorageProviderKind
{
    Json,
    Sqlite,
    PostgreSql,
    SqlServer,
    MySql,
}

/// <summary>Where the data lives. A change applies at the next start.</summary>
public sealed record StorageSettings
{
    public StorageProviderKind Provider { get; init; } = StorageProviderKind.Json;

    /// <summary>The JSON directory; <c>&lt;home&gt;/data</c> when null.</summary>
    public string? JsonDirectory { get; init; }

    /// <summary>
    /// One connection string for whichever database provider is selected, stored protected (see
    /// <c>ISecretProtector</c>). Unused by <see cref="StorageProviderKind.Json"/>.
    /// </summary>
    public string? ConnectionString { get; init; }
}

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

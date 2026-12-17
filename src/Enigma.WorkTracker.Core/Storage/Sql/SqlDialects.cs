using Enigma.WorkTracker.Core.Settings;

namespace Enigma.WorkTracker.Core.Storage.Sql;

/// <summary>The dialect of each database provider. Dialects are stateless, so one instance each is shared.</summary>
public static class SqlDialects
{
    private static readonly SqliteDialect Sqlite = new();
    private static readonly PostgreSqlDialect PostgreSql = new();
    private static readonly SqlServerDialect SqlServer = new();
    private static readonly MySqlDialect MySql = new();

    /// <summary>The dialect of <paramref name="provider"/>; <see cref="StorageException"/> for a provider that is not a database.</summary>
    public static SqlDialect For(StorageProviderKind provider) => provider switch
    {
        StorageProviderKind.Sqlite => Sqlite,
        StorageProviderKind.PostgreSql => PostgreSql,
        StorageProviderKind.SqlServer => SqlServer,
        StorageProviderKind.MySql => MySql,
        _ => throw new StorageException($"The storage provider {provider} is not a database."),
    };
}

using System;
using System.IO;
using Enigma.WorkTracker.Core.Settings;
using Enigma.WorkTracker.Core.Storage.Json;
using Enigma.WorkTracker.Core.Storage.Sql;
using Microsoft.Extensions.Logging;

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

/// <summary>Default <see cref="IWorkTrackerStoreFactory"/>; every database goes through <see cref="SqlDialects.For"/>.</summary>
public sealed class WorkTrackerStoreFactory : IWorkTrackerStoreFactory
{
    /// <summary>The SQLite connection string used when none is configured, relative to the data folder.</summary>
    public const string DefaultSqliteConnectionString = "Data Source=worktracker.db";

    private readonly IAppPaths _paths;
    private readonly ISecretProtector _protector;
    private readonly ILoggerFactory _loggerFactory;

    public WorkTrackerStoreFactory(IAppPaths paths, ISecretProtector protector, ILoggerFactory loggerFactory)
    {
        _paths = paths;
        _protector = protector;
        _loggerFactory = loggerFactory;
    }

    public bool SecretsAreEncrypted => _protector.IsEncrypted;

    public IWorkTrackerStore Create(StorageSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);

        if (settings.Provider == StorageProviderKind.Json)
        {
            return new JsonWorkTrackerStore(JsonDirectory(settings), _loggerFactory.CreateLogger<JsonWorkTrackerStore>());
        }

        SqlDialect dialect = SqlDialects.For(settings.Provider);
        return new SqlWorkTrackerStore(dialect, PreparedConnectionString(dialect, settings), _loggerFactory.CreateLogger<SqlWorkTrackerStore>());
    }

    public StorageSettings ProtectSecrets(StorageSettings plain)
    {
        ArgumentNullException.ThrowIfNull(plain);

        string? value = plain.ConnectionString;
        if (string.IsNullOrWhiteSpace(value) || SecretFormat.IsProtected(value))
        {
            return plain;
        }

        return plain with { ConnectionString = _protector.Protect(value) };
    }

    public string Describe(StorageSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);

        if (settings.Provider == StorageProviderKind.Json)
        {
            return $"JSON files in {JsonDirectory(settings)}";
        }

        SqlDialect dialect;
        try
        {
            dialect = SqlDialects.For(settings.Provider);
        }
        catch (StorageException)
        {
            return settings.Provider.ToString();
        }

        try
        {
            return dialect.Describe(PreparedConnectionString(dialect, settings));
        }
        catch (Exception exception) when (exception is StorageException or ArgumentException)
        {
            return $"{dialect.Name} database (connection settings unreadable)";
        }
    }

    private string JsonDirectory(StorageSettings settings)
        => Path.GetFullPath(string.IsNullOrWhiteSpace(settings.JsonDirectory) ? _paths.DefaultDataDirectory : settings.JsonDirectory);

    private string PreparedConnectionString(SqlDialect dialect, StorageSettings settings)
        => dialect.PrepareConnectionString(PlainConnectionString(settings), _paths.DefaultDataDirectory);

    private string PlainConnectionString(StorageSettings settings)
    {
        string? value = settings.ConnectionString;
        if (string.IsNullOrWhiteSpace(value))
        {
            return settings.Provider == StorageProviderKind.Sqlite
                ? DefaultSqliteConnectionString
                : throw new StorageException($"No connection string is configured for {SqlDialects.For(settings.Provider).Name}.");
        }

        return SecretFormat.IsProtected(value) ? _protector.Unprotect(value) : value;
    }
}

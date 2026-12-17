using System;
using System.Data.Common;
using System.IO;
using Microsoft.Data.Sqlite;

namespace Enigma.WorkTracker.Core.Storage.Sql;

/// <summary>SQLite: every column is <c>TEXT</c> or <c>INTEGER</c>; a relative file is resolved against the data folder.</summary>
public sealed class SqliteDialect : SqlDialect
{
    private const string InMemory = ":memory:";

    public override string Name => "SQLite";

    /// <summary>Creates the folder of an absolute database file before returning the connection.</summary>
    public override DbConnection CreateConnection(string connectionString)
    {
        string dataSource = new SqliteConnectionStringBuilder(connectionString).DataSource;
        if (IsFile(dataSource) && Path.IsPathFullyQualified(dataSource) && Path.GetDirectoryName(dataSource) is { Length: > 0 } directory)
        {
            try
            {
                Directory.CreateDirectory(directory);
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                throw new StorageException($"The folder of the SQLite database {dataSource} could not be created: {exception.Message}", exception);
            }
        }

        return new SqliteConnection(connectionString);
    }

    public override string Describe(string connectionString)
    {
        try
        {
            return $"SQLite database {new SqliteConnectionStringBuilder(connectionString).DataSource}";
        }
        catch (Exception exception) when (IsParseFailure(exception))
        {
            return UnreadableDescription;
        }
    }

    public override void ClearPool(string connectionString)
    {
        using SqliteConnection connection = new(connectionString);
        SqliteConnection.ClearPool(connection);
    }

    /// <summary>
    /// Validates the string and resolves a relative <c>Data Source</c> against <paramref name="dataDirectory"/>;
    /// <c>:memory:</c> and <c>file:</c> URIs are returned unchanged.
    /// </summary>
    public override string PrepareConnectionString(string connectionString, string dataDirectory)
    {
        SqliteConnectionStringBuilder builder;
        try
        {
            builder = new SqliteConnectionStringBuilder(connectionString);
        }
        catch (ArgumentException exception)
        {
            throw new StorageException($"The SQLite connection string is not valid: {exception.Message}", exception);
        }

        string dataSource = builder.DataSource;
        if (string.IsNullOrWhiteSpace(dataSource))
        {
            throw new StorageException("The SQLite connection string has no Data Source.");
        }

        if (!IsFile(dataSource))
        {
            return connectionString;
        }

        builder.DataSource = Path.GetFullPath(dataSource, dataDirectory);
        return builder.ToString();
    }

    protected override string TypeName(ColumnDefinition column)
    {
        ArgumentNullException.ThrowIfNull(column);
        return column.Type == SqlColumnType.Integer ? "INTEGER" : "TEXT";
    }

    private static bool IsFile(string dataSource)
        => dataSource.Length > 0
            && !string.Equals(dataSource, InMemory, StringComparison.OrdinalIgnoreCase)
            && !dataSource.StartsWith("file:", StringComparison.OrdinalIgnoreCase);
}

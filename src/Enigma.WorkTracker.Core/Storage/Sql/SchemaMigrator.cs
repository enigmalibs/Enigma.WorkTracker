using System;
using System.Collections.Generic;
using System.Data.Common;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Dapper;
using Enigma.WorkTracker.Core.Diagnostics;
using Microsoft.Extensions.Logging;

namespace Enigma.WorkTracker.Core.Storage.Sql;

/// <summary>
/// Brings a database to the newest schema: a <c>schema_version</c> table records the applied version;
/// each newer migration runs inside one transaction, then records its version.
/// </summary>
public sealed class SchemaMigrator
{
    private const string SelectVersion = "SELECT MAX(version) FROM schema_version";
    private const string InsertVersion = "INSERT INTO schema_version (version) VALUES (@Version)";

    private readonly SqlDialect _dialect;
    private readonly IReadOnlyList<SchemaMigration> _migrations;
    private readonly ILogger _logger;

    /// <param name="logger">The logger of the store whose database is migrated.</param>
    public SchemaMigrator(SqlDialect dialect, ILogger logger)
        : this(dialect, SqlSchema.Migrations, logger)
    {
    }

    public SchemaMigrator(SqlDialect dialect, IReadOnlyList<SchemaMigration> migrations, ILogger logger)
    {
        ArgumentNullException.ThrowIfNull(dialect);
        ArgumentNullException.ThrowIfNull(migrations);
        ArgumentNullException.ThrowIfNull(logger);

        _dialect = dialect;
        _migrations = [.. migrations.OrderBy(m => m.Version)];
        _logger = logger;
    }

    /// <summary>The newest version this application knows.</summary>
    public int LatestVersion => _migrations.Count == 0 ? 0 : _migrations[^1].Version;

    /// <summary>Applies the missing migrations; returns the database version afterwards.</summary>
    public async Task<int> MigrateAsync(DbConnection connection, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connection);

        string createVersionTable = _dialect.CreateTableStatement(SqlSchema.VersionTable);
        await connection.ExecuteAsync(new CommandDefinition(createVersionTable, cancellationToken: cancellationToken)).ConfigureAwait(false);
        int current = await ReadVersionAsync(connection, cancellationToken).ConfigureAwait(false);
        if (current > LatestVersion)
        {
            throw new StorageException($"The database schema is at version {current}: it was created by a newer version of {ProductInformation.DisplayName}.");
        }

        foreach (SchemaMigration migration in _migrations.Where(m => m.Version > current))
        {
            // Probed before the transaction: on PostgreSQL a failed statement inside it would abort it.
            List<ColumnAddition> missing = [];
            foreach (ColumnAddition addition in migration.AddedColumns)
            {
                if (!await HasColumnAsync(connection, addition, cancellationToken).ConfigureAwait(false))
                {
                    missing.Add(addition);
                }
            }

            DbTransaction transaction = await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
            await using (transaction.ConfigureAwait(false))
            {
                foreach (string statement in migration.Statements(_dialect))
                {
                    await connection.ExecuteAsync(new CommandDefinition(statement, transaction: transaction, cancellationToken: cancellationToken)).ConfigureAwait(false);
                }

                foreach (ColumnAddition addition in missing)
                {
                    string addColumn = _dialect.AddColumnStatement(addition.Table, addition.Column);
                    await connection.ExecuteAsync(new CommandDefinition(addColumn, transaction: transaction, cancellationToken: cancellationToken)).ConfigureAwait(false);
                }

                await connection.ExecuteAsync(new CommandDefinition(InsertVersion, new { migration.Version }, transaction, cancellationToken: cancellationToken)).ConfigureAwait(false);
                await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
            }

            current = migration.Version;
        }

        return current;
    }

    // Valid on every engine and reads no row: it should fail only when the column does not exist. The log tells
    // that failure from another one, a missing permission or a timeout, which the ALTER TABLE then hides.
    private async Task<bool> HasColumnAsync(DbConnection connection, ColumnAddition addition, CancellationToken cancellationToken)
    {
        try
        {
            string probe = $"SELECT {addition.Column.Name} FROM {addition.Table} WHERE 1 = 0";
            await connection.ExecuteAsync(new CommandDefinition(probe, cancellationToken: cancellationToken)).ConfigureAwait(false);
            return true;
        }
        catch (DbException exception) when (!cancellationToken.IsCancellationRequested)
        {
            _logger.LogDebug(exception, "The column {Table}.{Column} could not be read; it is taken as missing and will be added.", addition.Table, addition.Column.Name);
            return false;
        }
    }

    /// <summary>The recorded version, 0 for a database never migrated.</summary>
    public static async Task<int> ReadVersionAsync(DbConnection connection, CancellationToken cancellationToken = default)
    {
        long? version = await connection.ExecuteScalarAsync<long?>(new CommandDefinition(SelectVersion, cancellationToken: cancellationToken)).ConfigureAwait(false);
        return (int)(version ?? 0);
    }
}

using System;
using System.Collections.Generic;
using System.Data.Common;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Dapper;

namespace Enigma.WorkTracker.Core.Storage.Sql;

/// <summary>
/// One entity type in one table. A single operation runs one statement on its own connection; a batch runs one
/// statement per item on one connection, in one transaction.
/// </summary>
internal abstract class SqlRepository<TRow, T> : IRepository<T>
    where TRow : class
    where T : class
{
    /// <summary>The order every list comes back in, the same on every engine.</summary>
    protected const string CreationOrder = "ORDER BY created_at, id";

    private readonly SqlWorkTrackerStore _store;
    private readonly string _table;
    private readonly string _columns;
    private readonly string _insert;
    private readonly string _update;
    private readonly string _selectAll;
    private readonly string _selectOne;
    private readonly string _selectIds;
    private readonly string _delete;

    /// <summary>Every argument but the store is SQL written in this assembly, never a value.</summary>
    protected SqlRepository(SqlWorkTrackerStore store, string table, string columns, string insert, string update)
    {
        _store = store;
        _table = table;
        _columns = columns;
        _insert = insert;
        _update = update;
        _selectAll = $"SELECT {columns} FROM {table} {CreationOrder}";
        _selectOne = $"SELECT {columns} FROM {table} WHERE id = @Id";
        _selectIds = $"SELECT id FROM {table}";
        _delete = $"DELETE FROM {table} WHERE id = @Id";
    }

    public Task<IReadOnlyList<T>> GetAllAsync(CancellationToken cancellationToken = default)
        => QueryAsync<TRow, T>(_selectAll, null, ToDomain, cancellationToken);

    public Task<T?> GetAsync(Guid id, CancellationToken cancellationToken = default)
        => _store.RunAsync(async connection =>
        {
            TRow? row = await connection.QuerySingleOrDefaultAsync<TRow>(new CommandDefinition(_selectOne, IdParameter(id), cancellationToken: cancellationToken)).ConfigureAwait(false);
            return row is null ? null : ToDomain(row);
        }, cancellationToken);

    public Task InsertAsync(T item, CancellationToken cancellationToken = default) => ExecuteAsync(_insert, ToRow(item), cancellationToken);

    public async Task<bool> UpdateAsync(T item, CancellationToken cancellationToken = default)
        => await ExecuteAsync(_update, ToRow(item), cancellationToken).ConfigureAwait(false) > 0;

    public async Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default)
        => await ExecuteAsync(_delete, IdParameter(id), cancellationToken).ConfigureAwait(false) > 0;

    public async Task InsertManyAsync(IReadOnlyCollection<T> items, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(items);
        if (items.Count == 0)
        {
            return;
        }

        await _store.RunInTransactionAsync(async (connection, transaction) =>
        {
            await InsertManyAsync(connection, transaction, items, cancellationToken).ConfigureAwait(false);
            return items.Count;
        }, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>Adds every item within a transaction of the caller.</summary>
    public async Task InsertManyAsync(DbConnection connection, DbTransaction transaction, IReadOnlyCollection<T> items, CancellationToken cancellationToken)
    {
        foreach (T item in items)
        {
            await ExecuteAsync(connection, transaction, _insert, ToRow(item), cancellationToken).ConfigureAwait(false);
        }
    }

    public async Task<IReadOnlySet<Guid>> SaveManyAsync(IReadOnlyCollection<T> items, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(items);
        if (items.Count == 0)
        {
            return new HashSet<Guid>();
        }

        return await _store.RunInTransactionAsync(async (connection, transaction) =>
        {
            HashSet<Guid> inserted = [];
            IEnumerable<string> ids = await connection.QueryAsync<string>(new CommandDefinition(_selectIds, transaction: transaction, cancellationToken: cancellationToken)).ConfigureAwait(false);
            HashSet<Guid> stored = [.. ids.Select(RowMapper.ToGuid)];
            foreach (T item in items)
            {
                Guid id = IdOf(item);
                TRow row = ToRow(item);
                if (stored.Contains(id) && await ExecuteAsync(connection, transaction, _update, row, cancellationToken).ConfigureAwait(false) > 0)
                {
                    continue;
                }

                await ExecuteAsync(connection, transaction, _insert, row, cancellationToken).ConfigureAwait(false);
                inserted.Add(id);
                stored.Add(id);
            }

            return inserted;
        }, cancellationToken).ConfigureAwait(false);
    }

    public async Task<IReadOnlySet<Guid>> DeleteManyAsync(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(ids);
        if (ids.Count == 0)
        {
            return new HashSet<Guid>();
        }

        return await _store.RunInTransactionAsync(async (connection, transaction) =>
        {
            HashSet<Guid> deleted = [];
            foreach (Guid id in ids)
            {
                if (await ExecuteAsync(connection, transaction, _delete, IdParameter(id), cancellationToken).ConfigureAwait(false) > 0)
                {
                    deleted.Add(id);
                }
            }

            return deleted;
        }, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>The rows whose <paramref name="parentColumn"/> is <paramref name="parentId"/>.</summary>
    protected Task<IReadOnlyList<T>> GetByParentAsync(string parentColumn, Guid parentId, CancellationToken cancellationToken)
        => QueryAsync<TRow, T>($"SELECT {_columns} FROM {_table} WHERE {parentColumn} = @Id {CreationOrder}", IdParameter(parentId), ToDomain, cancellationToken);

    /// <summary>Runs a query of any shape and converts each row.</summary>
    protected Task<IReadOnlyList<TResult>> QueryAsync<TQueryRow, TResult>(string sql, object? parameters, Func<TQueryRow, TResult> convert, CancellationToken cancellationToken)
        => _store.RunAsync<IReadOnlyList<TResult>>(async connection =>
        {
            IEnumerable<TQueryRow> rows = await connection.QueryAsync<TQueryRow>(new CommandDefinition(sql, parameters, cancellationToken: cancellationToken)).ConfigureAwait(false);
            return [.. rows.Select(convert)];
        }, cancellationToken);

    /// <summary>Removes the rows whose <paramref name="parentColumn"/> is <paramref name="parentId"/>; returns how many were removed.</summary>
    protected Task<int> DeleteByParentAsync(string parentColumn, Guid parentId, CancellationToken cancellationToken)
        => ExecuteAsync($"DELETE FROM {_table} WHERE {parentColumn} = @Id", IdParameter(parentId), cancellationToken);

    protected abstract Guid IdOf(T item);

    protected abstract TRow ToRow(T item);

    protected abstract T ToDomain(TRow row);

    private static object IdParameter(Guid id) => new { Id = RowMapper.FromGuid(id) };

    private static Task<int> ExecuteAsync(DbConnection connection, DbTransaction transaction, string sql, object parameters, CancellationToken cancellationToken)
        => connection.ExecuteAsync(new CommandDefinition(sql, parameters, transaction, cancellationToken: cancellationToken));

    private Task<int> ExecuteAsync(string sql, object parameters, CancellationToken cancellationToken)
        => _store.RunAsync(connection => connection.ExecuteAsync(new CommandDefinition(sql, parameters, cancellationToken: cancellationToken)), cancellationToken);
}

using System;
using System.Data.Common;
using System.Linq;

namespace Enigma.WorkTracker.Core.Storage.Sql;

/// <summary>
/// What differs between database engines: the connection type, the column types, the
/// <c>CREATE TABLE</c> statement and the <c>ALTER TABLE … ADD</c> statement, a credential-free description
/// of a target and pool clearing. Every other statement is plain SQL with <c>@Name</c> parameters and is
/// shared by all engines.
/// </summary>
public abstract class SqlDialect
{
    /// <summary>The engine's display name, e.g. <c>SQLite</c>.</summary>
    public abstract string Name { get; }

    /// <summary>A new, closed connection; the caller opens and disposes it.</summary>
    public abstract DbConnection CreateConnection(string connectionString);

    /// <summary>The target of <paramref name="connectionString"/> for display, never with its credentials.</summary>
    public abstract string Describe(string connectionString);

    /// <summary>Releases the pooled connections of <paramref name="connectionString"/>.</summary>
    public abstract void ClearPool(string connectionString);

    /// <summary>
    /// Completes a user-supplied connection string before use, e.g. resolves a relative file against
    /// <paramref name="dataDirectory"/>. Returns it unchanged by default.
    /// </summary>
    public virtual string PrepareConnectionString(string connectionString, string dataDirectory) => connectionString;

    /// <summary>An idempotent <c>CREATE TABLE</c> statement for <paramref name="table"/>, on one line.</summary>
    public virtual string CreateTableStatement(TableDefinition table)
    {
        ArgumentNullException.ThrowIfNull(table);
        return $"CREATE TABLE IF NOT EXISTS {table.Name} ({RenderColumns(table)})";
    }

    /// <summary>An <c>ALTER TABLE</c> statement adding a nullable column to an existing table.</summary>
    public string AddColumnStatement(string table, ColumnDefinition column)
    {
        ArgumentException.ThrowIfNullOrEmpty(table);
        ArgumentNullException.ThrowIfNull(column);
        if (!column.IsNullable || column.IsPrimaryKey)
        {
            throw new ArgumentException("Only a nullable column can be added to an existing table.", nameof(column));
        }

        return $"ALTER TABLE {table} {AddColumnKeyword} {column.Name} {TypeName(column)} NULL";
    }

    /// <summary>The words between the table and the new column.</summary>
    protected virtual string AddColumnKeyword => "ADD COLUMN";

    /// <summary>The column list: <c>name TYPE NOT NULL</c> or <c>name TYPE NULL</c>, the key followed by <c>PRIMARY KEY</c>.</summary>
    protected string RenderColumns(TableDefinition table)
    {
        ArgumentNullException.ThrowIfNull(table);
        return string.Join(", ", table.Columns.Select(column =>
            $"{column.Name} {TypeName(column)} {(column.IsNullable ? "NULL" : "NOT NULL")}{(column.IsPrimaryKey ? " PRIMARY KEY" : string.Empty)}"));
    }

    /// <summary>The engine's type for <paramref name="column"/>.</summary>
    protected abstract string TypeName(ColumnDefinition column);

    /// <summary>What <see cref="Describe"/> returns when the connection string cannot be parsed.</summary>
    protected string UnreadableDescription => $"{Name} database (connection settings unreadable)";

    /// <summary>The exceptions a provider's connection-string builder throws for a malformed string or value.</summary>
    protected static bool IsParseFailure(Exception exception)
        => exception is ArgumentException or FormatException or InvalidCastException or OverflowException;
}

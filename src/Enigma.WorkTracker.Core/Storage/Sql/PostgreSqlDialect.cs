using System;
using System.Data.Common;
using Npgsql;

namespace Enigma.WorkTracker.Core.Storage.Sql;

/// <summary>PostgreSQL through Npgsql; the database must exist, the app creates its tables.</summary>
public sealed class PostgreSqlDialect : SqlDialect
{
    public override string Name => "PostgreSQL";

    public override DbConnection CreateConnection(string connectionString) => new NpgsqlConnection(connectionString);

    public override string Describe(string connectionString)
    {
        try
        {
            NpgsqlConnectionStringBuilder builder = new(connectionString);
            return $"PostgreSQL database {builder.Database} on {builder.Host}";
        }
        catch (Exception exception) when (IsParseFailure(exception))
        {
            return UnreadableDescription;
        }
    }

    public override void ClearPool(string connectionString)
    {
        using NpgsqlConnection connection = new(connectionString);
        NpgsqlConnection.ClearPool(connection);
    }

    protected override string TypeName(ColumnDefinition column)
    {
        ArgumentNullException.ThrowIfNull(column);
        return column.Type switch
        {
            SqlColumnType.Key => "VARCHAR(36)",
            SqlColumnType.ShortText => $"VARCHAR({column.MaxLength})",
            SqlColumnType.LongText => "TEXT",
            SqlColumnType.Integer => "INTEGER",
            _ => throw new ArgumentOutOfRangeException(nameof(column), column.Type, "Unknown column type."),
        };
    }
}

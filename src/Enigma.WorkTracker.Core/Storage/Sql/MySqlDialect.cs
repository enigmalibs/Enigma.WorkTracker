using System;
using System.Data.Common;
using MySqlConnector;

namespace Enigma.WorkTracker.Core.Storage.Sql;

/// <summary>
/// MySQL and MariaDB through MySqlConnector. Tables are created in <c>utf8mb4</c> so every Unicode
/// character, emoji included, is stored. MySQL commits each DDL statement on its own, which is why table
/// creation is idempotent on every engine.
/// </summary>
public sealed class MySqlDialect : SqlDialect
{
    public override string Name => "MySQL";

    public override DbConnection CreateConnection(string connectionString) => new MySqlConnection(connectionString);

    public override string Describe(string connectionString)
    {
        try
        {
            MySqlConnectionStringBuilder builder = new(connectionString);
            return $"MySQL database {builder.Database} on {builder.Server}";
        }
        catch (Exception exception) when (IsParseFailure(exception))
        {
            return UnreadableDescription;
        }
    }

    public override void ClearPool(string connectionString)
    {
        using MySqlConnection connection = new(connectionString);
        MySqlConnection.ClearPool(connection);
    }

    public override string CreateTableStatement(TableDefinition table)
        => base.CreateTableStatement(table) + " DEFAULT CHARSET=utf8mb4";

    protected override string TypeName(ColumnDefinition column)
    {
        ArgumentNullException.ThrowIfNull(column);
        return column.Type switch
        {
            SqlColumnType.Key => "VARCHAR(36)",
            SqlColumnType.ShortText => $"VARCHAR({column.MaxLength})",
            SqlColumnType.LongText => "LONGTEXT",
            SqlColumnType.Integer => "INT",
            _ => throw new ArgumentOutOfRangeException(nameof(column), column.Type, "Unknown column type."),
        };
    }
}

using System;
using System.Data.Common;
using Microsoft.Data.SqlClient;

namespace Enigma.WorkTracker.Core.Storage.Sql;

/// <summary>
/// SQL Server through Microsoft.Data.SqlClient: Unicode <c>NVARCHAR</c> columns, and an
/// <c>OBJECT_ID</c> guard because <c>CREATE TABLE IF NOT EXISTS</c> does not exist there.
/// </summary>
public sealed class SqlServerDialect : SqlDialect
{
    public override string Name => "SQL Server";

    public override DbConnection CreateConnection(string connectionString) => new SqlConnection(connectionString);

    public override string Describe(string connectionString)
    {
        try
        {
            SqlConnectionStringBuilder builder = new(connectionString);
            return $"SQL Server database {builder.InitialCatalog} on {builder.DataSource}";
        }
        catch (Exception exception) when (IsParseFailure(exception))
        {
            return UnreadableDescription;
        }
    }

    public override void ClearPool(string connectionString)
    {
        using SqlConnection connection = new(connectionString);
        SqlConnection.ClearPool(connection);
    }

    public override string CreateTableStatement(TableDefinition table)
    {
        ArgumentNullException.ThrowIfNull(table);
        return $"IF OBJECT_ID(N'{table.Name}', N'U') IS NULL CREATE TABLE {table.Name} ({RenderColumns(table)})";
    }

    protected override string AddColumnKeyword => "ADD";

    protected override string TypeName(ColumnDefinition column)
    {
        ArgumentNullException.ThrowIfNull(column);
        return column.Type switch
        {
            SqlColumnType.Key => "NVARCHAR(36)",
            SqlColumnType.ShortText => $"NVARCHAR({column.MaxLength})",
            SqlColumnType.LongText => "NVARCHAR(MAX)",
            SqlColumnType.Integer => "INT",
            _ => throw new ArgumentOutOfRangeException(nameof(column), column.Type, "Unknown column type."),
        };
    }
}

namespace Enigma.WorkTracker.Core.Storage.Sql;

/// <summary>One column of a <see cref="TableDefinition"/>.</summary>
/// <param name="Name">The column name, lower snake case.</param>
/// <param name="Type">The portable type.</param>
/// <param name="MaxLength">The length of a <see cref="SqlColumnType.ShortText"/> column; ignored otherwise.</param>
/// <param name="IsNullable">Whether the column accepts <c>NULL</c>.</param>
/// <param name="IsPrimaryKey">Whether the column is the table's primary key.</param>
public sealed record ColumnDefinition(string Name, SqlColumnType Type, int MaxLength = 0, bool IsNullable = false, bool IsPrimaryKey = false);

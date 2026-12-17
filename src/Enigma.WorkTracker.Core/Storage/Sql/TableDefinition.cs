using System.Collections.Generic;

namespace Enigma.WorkTracker.Core.Storage.Sql;

/// <summary>The portable column types; each <see cref="SqlDialect"/> renders them for its engine.</summary>
public enum SqlColumnType
{
    /// <summary>A 36-character GUID in <c>D</c> format.</summary>
    Key,

    /// <summary>Bounded text of <see cref="ColumnDefinition.MaxLength"/> characters.</summary>
    ShortText,

    /// <summary>Unbounded text (markdown, JSON).</summary>
    LongText,

    Integer,
}

/// <summary>One column of a <see cref="TableDefinition"/>.</summary>
/// <param name="Name">The column name, lower snake case.</param>
/// <param name="Type">The portable type.</param>
/// <param name="MaxLength">The length of a <see cref="SqlColumnType.ShortText"/> column; ignored otherwise.</param>
/// <param name="IsNullable">Whether the column accepts <c>NULL</c>.</param>
/// <param name="IsPrimaryKey">Whether the column is the table's primary key.</param>
public sealed record ColumnDefinition(string Name, SqlColumnType Type, int MaxLength = 0, bool IsNullable = false, bool IsPrimaryKey = false);

/// <summary>A table in engine-neutral terms.</summary>
public sealed record TableDefinition(string Name, IReadOnlyList<ColumnDefinition> Columns);

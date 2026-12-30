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

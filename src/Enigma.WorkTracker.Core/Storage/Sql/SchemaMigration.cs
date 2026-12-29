using System;
using System.Collections.Generic;

namespace Enigma.WorkTracker.Core.Storage.Sql;

/// <summary>
/// One schema step: its statements, rendered for a dialect, then its added columns, all inside one
/// transaction.
/// </summary>
public sealed record SchemaMigration(int Version, Func<SqlDialect, IReadOnlyList<string>> Statements)
{
    /// <summary>Columns added after the statements; one the table already has is skipped.</summary>
    public IReadOnlyList<ColumnAddition> AddedColumns { get; init; } = [];
}

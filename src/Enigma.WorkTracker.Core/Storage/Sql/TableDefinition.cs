using System.Collections.Generic;

namespace Enigma.WorkTracker.Core.Storage.Sql;

/// <summary>A table in engine-neutral terms.</summary>
public sealed record TableDefinition(string Name, IReadOnlyList<ColumnDefinition> Columns);

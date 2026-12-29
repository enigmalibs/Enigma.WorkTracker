namespace Enigma.WorkTracker.Core.Storage.Sql;

/// <summary>A column a migration adds to an existing table.</summary>
public sealed record ColumnAddition(string Table, ColumnDefinition Column);

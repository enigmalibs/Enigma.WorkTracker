using System;
using System.Collections.Generic;
using System.Linq;

namespace Enigma.WorkTracker.Core.Storage.Sql;

/// <summary>A column a migration adds to an existing table.</summary>
public sealed record ColumnAddition(string Table, ColumnDefinition Column);

/// <summary>
/// One schema step: its statements, rendered for a dialect, then its added columns, all inside one
/// transaction.
/// </summary>
public sealed record SchemaMigration(int Version, Func<SqlDialect, IReadOnlyList<string>> Statements)
{
    /// <summary>Columns added after the statements; one the table already has is skipped.</summary>
    public IReadOnlyList<ColumnAddition> AddedColumns { get; init; } = [];
}

/// <summary>
/// The database schema in engine-neutral terms. Every value is text or an integer, so the same
/// migrations run on every engine. No foreign keys and no secondary indexes: integrity is a service rule
/// shared with the JSON store, and every list is loaded whole.
/// </summary>
public static class SqlSchema
{
    private const int TimestampLength = 32;

    /// <summary>The table recording the applied schema version.</summary>
    public static TableDefinition VersionTable { get; } = new("schema_version", [new ColumnDefinition("version", SqlColumnType.Integer)]);

    /// <summary>
    /// The data tables as they are now, in creation order. Migration 1 creates them; later migrations add
    /// what an older database lacks.
    /// </summary>
    public static IReadOnlyList<TableDefinition> Tables { get; } =
    [
        new("projects",
        [
            Key("id", isPrimaryKey: true),
            Short("name", 100),
            Long("description", isNullable: true),
            Integer("sort_order"),
            Integer("is_archived"),
            Short("created_at", TimestampLength),
            Short("updated_at", TimestampLength),
        ]),
        new("topics",
        [
            Key("id", isPrimaryKey: true),
            Key("project_id"),
            Short("name", 100),
            Long("description", isNullable: true),
            Integer("sort_order"),
            Integer("is_archived"),
            Short("created_at", TimestampLength),
            Short("updated_at", TimestampLength),
        ]),
        new("tasks",
        [
            Key("id", isPrimaryKey: true),
            Key("topic_id"),
            Short("title", 200),
            Long("description", isNullable: true),
            Short("status", 20),
            Short("priority", 20),
            Short("requester", 200, isNullable: true),
            Short("due_date", TimestampLength, isNullable: true),
            Long("tags"),
            Short("created_at", TimestampLength),
            Short("updated_at", TimestampLength),
            Short("completed_at", TimestampLength, isNullable: true),
            Short("kind", 32, isNullable: true),
        ]),
        new("follow_ups",
        [
            Key("id", isPrimaryKey: true),
            Key("topic_id"),
            Short("occurred_at", TimestampLength),
            Short("date_precision", 20),
            Short("title", 200),
            Long("description", isNullable: true),
            Short("created_at", TimestampLength),
            Short("updated_at", TimestampLength),
            Short("kind", 32, isNullable: true),
        ]),
    ];

    public static IReadOnlyList<SchemaMigration> Migrations { get; } =
    [
        new SchemaMigration(1, dialect => [.. Tables.Select(dialect.CreateTableStatement)]),
        new SchemaMigration(2, _ => [])
        {
            AddedColumns = [Added("tasks", "kind"), Added("follow_ups", "kind")],
        },
    ];

    private static ColumnAddition Added(string table, string column)
        => new(table, Tables.Single(t => t.Name == table).Columns.Single(c => c.Name == column));

    private static ColumnDefinition Key(string name, bool isPrimaryKey = false) => new(name, SqlColumnType.Key, IsPrimaryKey: isPrimaryKey);

    private static ColumnDefinition Short(string name, int maxLength, bool isNullable = false) => new(name, SqlColumnType.ShortText, maxLength, isNullable);

    private static ColumnDefinition Long(string name, bool isNullable = false) => new(name, SqlColumnType.LongText, IsNullable: isNullable);

    private static ColumnDefinition Integer(string name) => new(name, SqlColumnType.Integer);
}

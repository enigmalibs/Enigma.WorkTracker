namespace Enigma.WorkTracker.Core.Storage.Sql;

// Database rows: only string and int properties, named like the domain properties, so Dapper maps
// them without type handlers or global configuration. RowMapper converts them to and from the domain.

internal sealed class ProjectRow
{
    public string Id { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public string? Description { get; set; }

    public int SortOrder { get; set; }

    public int IsArchived { get; set; }

    public string CreatedAt { get; set; } = string.Empty;

    public string UpdatedAt { get; set; } = string.Empty;
}

internal sealed class TopicRow
{
    public string Id { get; set; } = string.Empty;

    public string ProjectId { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public string? Description { get; set; }

    public int SortOrder { get; set; }

    public int IsArchived { get; set; }

    public string CreatedAt { get; set; } = string.Empty;

    public string UpdatedAt { get; set; } = string.Empty;
}

internal sealed class TaskItemRow
{
    public string Id { get; set; } = string.Empty;

    public string TopicId { get; set; } = string.Empty;

    public string Title { get; set; } = string.Empty;

    public string? Description { get; set; }

    public string Status { get; set; } = string.Empty;

    public string Priority { get; set; } = string.Empty;

    public string? Requester { get; set; }

    public string? DueDate { get; set; }

    public string? Tags { get; set; }

    public string CreatedAt { get; set; } = string.Empty;

    public string UpdatedAt { get; set; } = string.Empty;

    public string? CompletedAt { get; set; }

    public string? Kind { get; set; }
}

internal sealed class FollowUpRow
{
    public string Id { get; set; } = string.Empty;

    public string TopicId { get; set; } = string.Empty;

    public string OccurredAt { get; set; } = string.Empty;

    /// <summary>Not named <c>Precision</c>: the name is a column alias, and that word is reserved in MySQL, MariaDB and SQL Server.</summary>
    public string DatePrecision { get; set; } = string.Empty;

    public string Title { get; set; } = string.Empty;

    public string? Description { get; set; }

    public string CreatedAt { get; set; } = string.Empty;

    public string UpdatedAt { get; set; } = string.Empty;

    public string? Kind { get; set; }
}

/// <summary>A row of the counts per topic; no status for the follow-ups, which have none.</summary>
internal sealed class TopicCountRow
{
    public string TopicId { get; set; } = string.Empty;

    public string? Status { get; set; }

    public int Items { get; set; }
}

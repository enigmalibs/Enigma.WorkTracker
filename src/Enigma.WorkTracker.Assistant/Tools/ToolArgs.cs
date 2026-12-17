namespace Enigma.WorkTracker.Assistant.Tools;

// The arguments of the write tools, as the model sends them: strings, parsed and checked by the tool
// services. In an update, null leaves a value unchanged and "" clears an optional one.

/// <summary><see langword="null"/> = unchanged, at least one change required; <c>""</c> clears Description.</summary>
public sealed record UpdateProjectArgs
{
    public required string ProjectId { get; init; }

    public string? Name { get; init; }

    /// <summary>Markdown.</summary>
    public string? Description { get; init; }

    public bool? Archived { get; init; }

    /// <summary>The 1-based place among all projects, archived ones included; past the end = last.</summary>
    public int? Position { get; init; }
}

/// <summary><see langword="null"/> = unchanged, at least one change required; <c>""</c> clears Description.</summary>
public sealed record UpdateTopicArgs
{
    public required string TopicId { get; init; }

    public string? Name { get; init; }

    /// <summary>Markdown.</summary>
    public string? Description { get; init; }

    public bool? Archived { get; init; }

    /// <summary>Another project's id moves the topic there, placed last before <see cref="Position"/> applies.</summary>
    public string? ProjectId { get; init; }

    /// <summary>The 1-based place among the topics of its project, archived ones included; past the end = last.</summary>
    public int? Position { get; init; }
}

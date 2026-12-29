using System;
using System.Threading;
using System.Threading.Tasks;
using Enigma.WorkTracker.Core.Services;

namespace Enigma.WorkTracker.Desktop.Navigation;

/// <summary>
/// The topic open in the application: which one, where it is, and whether its page is on screen. The topic page
/// keeps it up to date; whoever needs to know what the user is looking at reads it. UI thread only.
/// </summary>
public sealed class CurrentTopic
{
    private readonly IWorkspaceService _workspace;

    public CurrentTopic(IWorkspaceService workspace) => _workspace = workspace;

    /// <summary><see langword="null"/> before a topic is first opened.</summary>
    public Guid? Id { get; private set; }

    /// <summary>The topic and its project; <see langword="null"/> until <see cref="FindAsync"/> found the topic.</summary>
    public TopicLocation? Location { get; private set; }

    /// <summary>Whether the topic page is the visible one.</summary>
    public bool IsShown { get; set; }

    /// <summary>Makes <paramref name="id"/> the current topic; <see langword="false"/> when it already was.</summary>
    public bool Open(Guid id)
    {
        if (id == Id)
        {
            return false;
        }

        Id = id;
        Location = null;
        return true;
    }

    /// <summary>Reads the current topic and its project, archived or not; <see langword="null"/> when it no longer exists.</summary>
    public async Task<TopicInProject?> FindAsync(CancellationToken cancellationToken = default)
    {
        TopicInProject? found = Id is { } id ? await _workspace.FindTopicAsync(id, cancellationToken) : null;
        Location = found is null ? null : new TopicLocation(found.Project.Id, found.Project.Name, found.Topic.Topic.Id, found.Topic.Topic.Name);
        return found;
    }
}

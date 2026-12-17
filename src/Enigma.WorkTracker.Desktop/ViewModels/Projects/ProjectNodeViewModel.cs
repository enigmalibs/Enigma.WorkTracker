using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using Enigma.WorkTracker.Core.Services;

namespace Enigma.WorkTracker.Desktop.ViewModels.Projects;

/// <summary>A project of the tree with its shown topics.</summary>
public sealed class ProjectNodeViewModel : WorkspaceNodeViewModel
{
    /// <param name="overview">The project with all its topics, archived ones included: the delete confirmation counts them.</param>
    /// <param name="shownTopics">The topics the tree shows, in order.</param>
    /// <param name="commands">The page commands of the context menu.</param>
    public ProjectNodeViewModel(ProjectOverview overview, IEnumerable<TopicOverview> shownTopics, WorkspaceNodeCommands commands)
        : base(commands)
    {
        Overview = overview;
        Topics = [.. shownTopics.Select(topic => new TopicNodeViewModel(topic, overview.Project.Id, overview.Project.Name, commands))];
    }

    public ProjectOverview Overview { get; }

    public ObservableCollection<TopicNodeViewModel> Topics { get; }

    public override Guid Id => Overview.Project.Id;

    public override string Name => Overview.Project.Name;

    public override bool IsArchived => Overview.Project.IsArchived;

    /// <summary>The open tasks of the shown topics.</summary>
    public override int OpenTasks => Topics.Sum(topic => topic.OpenTasks);

    public string? Description => Overview.Project.Description;

    public bool HasDescription => !string.IsNullOrWhiteSpace(Description);

    public bool HasTopics => Topics.Count > 0;
}

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.Input;
using Enigma.WorkTracker.Core.Services;
using Enigma.WorkTracker.Desktop.Services;

namespace Enigma.WorkTracker.Desktop.ViewModels.Projects;

/// <summary>A project tile with its shown topics.</summary>
public sealed class ProjectNodeViewModel : WorkspaceNodeViewModel
{
    /// <param name="overview">The project with all its topics, archived ones included: the delete confirmation counts them.</param>
    /// <param name="shownTopics">The topics the tile lists, in order.</param>
    /// <param name="siblings">The projects this one is ordered among.</param>
    /// <param name="commands">The page commands of the rows' menus and buttons.</param>
    public ProjectNodeViewModel(ProjectOverview overview, IReadOnlyList<TopicOverview> shownTopics, WorkspaceSiblings siblings, WorkspaceNodeCommands commands)
        : base(siblings, commands)
    {
        Overview = overview;
        WorkspaceSiblings topics = new([.. overview.Topics.Select(t => t.Topic.Id)], [.. shownTopics.Select(t => t.Topic.Id)]);
        Topics = [.. shownTopics.Select(topic => new TopicNodeViewModel(topic, overview.Project.Id, topics, commands))];
        ToggleExpandedCommand = new RelayCommand(() => IsExpanded = !IsExpanded);
    }

    public ProjectOverview Overview { get; }

    public ObservableCollection<TopicNodeViewModel> Topics { get; }

    public override Guid Id => Overview.Project.Id;

    public override Guid ProjectId => Id;

    public override WorkspaceNodeLevel Level => WorkspaceNodeLevel.Project;

    public override string GhostTemplateKey => "ProjectGhost";

    public override string Name => Overview.Project.Name;

    public override bool IsArchived => Overview.Project.IsArchived;

    /// <summary>The open tasks of the shown topics.</summary>
    public override int OpenTasks => Topics.Sum(topic => topic.OpenTasks);

    public string? Description => Overview.Project.Description;

    public bool HasDescription => !string.IsNullOrWhiteSpace(Description);

    public bool HasTopics => Topics.Count > 0;

    /// <summary>"4 topics · 12 open tasks": the shown topics and their open tasks.</summary>
    public string SummaryText => string.Create(
        CultureInfo.CurrentCulture,
        $"{Topics.Count} {(Topics.Count == 1 ? "topic" : "topics")} · {OpenTasks} open {(OpenTasks == 1 ? "task" : "tasks")}");

    /// <summary>Expands or collapses the tile.</summary>
    public RelayCommand ToggleExpandedCommand { get; }

    public override Task<bool> EditAsync(IWorkspaceEditor editor)
    {
        ArgumentNullException.ThrowIfNull(editor);
        return editor.EditProjectAsync(Id);
    }

    public override Task<bool> ToggleArchivedAsync(IWorkspaceEditor editor)
    {
        ArgumentNullException.ThrowIfNull(editor);
        return editor.SetProjectArchivedAsync(Id, !IsArchived);
    }

    public override Task<bool> MoveAsync(IWorkspaceEditor editor, int offset)
    {
        ArgumentNullException.ThrowIfNull(editor);
        return editor.MoveProjectAsync(Id, offset);
    }

    public override Task<bool> DeleteAsync(IWorkspaceEditor editor)
    {
        ArgumentNullException.ThrowIfNull(editor);
        return editor.DeleteProjectAsync(Overview);
    }
}

using System;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Enigma.WorkTracker.Desktop.ViewModels.Projects;

/// <summary>
/// The page commands of a row's menu and buttons, each taking the node as its parameter. A menu lives in a
/// popup, outside the page's visual tree, so the nodes carry the commands rather than look them up.
/// </summary>
public sealed record WorkspaceNodeCommands(
    IAsyncRelayCommand<WorkspaceNodeViewModel?> NewTopic,
    IAsyncRelayCommand<WorkspaceNodeViewModel?> Edit,
    IAsyncRelayCommand<WorkspaceNodeViewModel?> ToggleArchived,
    IAsyncRelayCommand<WorkspaceNodeViewModel?> MoveUp,
    IAsyncRelayCommand<WorkspaceNodeViewModel?> MoveDown,
    IAsyncRelayCommand<WorkspaceNodeViewModel?> Delete,
    IRelayCommand<WorkspaceNodeViewModel?> Open);

/// <summary>A row of the Projects page: a project tile or a topic row.</summary>
public abstract class WorkspaceNodeViewModel : ObservableObject
{
    protected WorkspaceNodeViewModel(WorkspaceNodeCommands commands)
    {
        Commands = commands;
    }

    public abstract Guid Id { get; }

    public abstract string Name { get; }

    public abstract bool IsArchived { get; }

    public abstract int OpenTasks { get; }

    public bool IsExpanded { get; set => SetProperty(ref field, value); }

    /// <summary>The row is being dragged: it is faded in its place.</summary>
    public bool IsDragged { get; set => SetProperty(ref field, value); }

    /// <summary>A dragged row would land in the gap before this one: a line marks it.</summary>
    public bool ShowsDropBefore { get; set => SetProperty(ref field, value); }

    /// <summary>A dragged row would land in the gap after this one, the last of its list: a line marks it.</summary>
    public bool ShowsDropAfter { get; set => SetProperty(ref field, value); }

    public WorkspaceNodeCommands Commands { get; }

    /// <summary>The name, suffixed "(archived)" for an archived node.</summary>
    public string DisplayName => IsArchived ? $"{Name} (archived)" : Name;

    public bool HasOpenTasks => OpenTasks > 0;

    /// <summary>The label of the command that flips <see cref="IsArchived"/>.</summary>
    public string ArchiveText => IsArchived ? "Unarchive" : "Archive";
}

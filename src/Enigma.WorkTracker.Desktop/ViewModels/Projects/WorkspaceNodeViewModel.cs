using System;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Enigma.WorkTracker.Desktop.ViewModels.Projects;

/// <summary>
/// The page commands a node's context menu runs, each taking the node as its parameter. A context menu lives
/// in a popup, outside the page's visual tree, so the nodes carry the commands rather than look them up.
/// </summary>
public sealed record WorkspaceNodeCommands(
    IAsyncRelayCommand<WorkspaceNodeViewModel?> NewTopic,
    IAsyncRelayCommand<WorkspaceNodeViewModel?> Edit,
    IAsyncRelayCommand<WorkspaceNodeViewModel?> ToggleArchived,
    IAsyncRelayCommand<WorkspaceNodeViewModel?> MoveUp,
    IAsyncRelayCommand<WorkspaceNodeViewModel?> MoveDown,
    IAsyncRelayCommand<WorkspaceNodeViewModel?> Delete,
    IRelayCommand<WorkspaceNodeViewModel?> Select);

/// <summary>A node of the project tree: a project or a topic.</summary>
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

    public WorkspaceNodeCommands Commands { get; }

    /// <summary>The name, suffixed "(archived)" for an archived node.</summary>
    public string DisplayName => IsArchived ? $"{Name} (archived)" : Name;

    public bool HasOpenTasks => OpenTasks > 0;

    /// <summary>The label of the command that flips <see cref="IsArchived"/>.</summary>
    public string ArchiveText => IsArchived ? "Unarchive" : "Archive";
}

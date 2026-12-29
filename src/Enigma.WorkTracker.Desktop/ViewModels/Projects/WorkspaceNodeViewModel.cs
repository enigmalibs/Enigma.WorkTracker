using System;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Enigma.WorkTracker.Core.Services;
using Enigma.WorkTracker.Desktop.Services;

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
    IRelayCommand<TopicNodeViewModel?> Open);

/// <summary>A row of the Projects page: a project tile or a topic row.</summary>
public abstract class WorkspaceNodeViewModel : ObservableObject
{
    private readonly WorkspaceSiblings _siblings;

    protected WorkspaceNodeViewModel(WorkspaceSiblings siblings, WorkspaceNodeCommands commands)
    {
        _siblings = siblings;
        Commands = commands;
    }

    public abstract Guid Id { get; }

    public abstract string Name { get; }

    public abstract bool IsArchived { get; }

    public abstract int OpenTasks { get; }

    /// <summary>The project a topic added from this row goes to.</summary>
    public abstract Guid ProjectId { get; }

    /// <summary>The list the row is reordered in.</summary>
    public abstract WorkspaceNodeLevel Level { get; }

    /// <summary>The key of the template that draws the copy a drag carries.</summary>
    public abstract string GhostTemplateKey { get; }

    public bool IsExpanded { get; set => SetProperty(ref field, value); }

    public WorkspaceNodeCommands Commands { get; }

    /// <summary>The name, suffixed "(archived)" for an archived node.</summary>
    public string DisplayName => IsArchived ? $"{Name} (archived)" : Name;

    public bool HasOpenTasks => OpenTasks > 0;

    /// <summary>The label of the command that flips <see cref="IsArchived"/>.</summary>
    public string ArchiveText => IsArchived ? "Unarchive" : "Archive";

    /// <summary>Opens the edit form; <see langword="true"/> when something was saved, here and below.</summary>
    public abstract Task<bool> EditAsync(IWorkspaceEditor editor);

    /// <summary>Archives the item, or brings it back.</summary>
    public abstract Task<bool> ToggleArchivedAsync(IWorkspaceEditor editor);

    /// <summary>Moves the item <paramref name="offset"/> places down, or up when negative.</summary>
    public abstract Task<bool> MoveAsync(IWorkspaceEditor editor, int offset);

    /// <summary>Deletes the item and what it holds, once confirmed.</summary>
    public abstract Task<bool> DeleteAsync(IWorkspaceEditor editor);

    /// <summary>
    /// Moves the item into the gap <paramref name="slot"/> of the rows shown: 0 is before the first, the row count
    /// after the last. <see langword="false"/> when it is already there.
    /// </summary>
    public Task<bool> MoveToSlotAsync(IWorkspaceEditor editor, int slot)
    {
        int offset = SiblingReorder.Offset(_siblings.All, _siblings.Shown, Id, slot);
        return offset == 0 ? Task.FromResult(false) : MoveAsync(editor, offset);
    }
}

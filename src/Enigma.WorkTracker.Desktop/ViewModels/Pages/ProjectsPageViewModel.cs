using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Enigma.Avalonia.Desktop.Services;
using Enigma.WorkTracker.Core.Services;
using Enigma.WorkTracker.Desktop.Navigation;
using Enigma.WorkTracker.Desktop.Services;
using Enigma.WorkTracker.Desktop.ViewModels.Projects;

namespace Enigma.WorkTracker.Desktop.ViewModels.Pages;

/// <summary>The Projects page: one tile per project, which expands to list its topics.</summary>
public sealed class ProjectsPageViewModel : ObservableObject, INavigationViewModel, IRefreshablePage
{
    private readonly IWorkspaceService _workspace;
    private readonly IWorkspaceEditor _editor;
    private readonly IWorkspaceExchanger _exchanger;
    private readonly IPageNavigator _navigator;
    private readonly WorkspaceNodeCommands _nodeCommands;
    private bool _showArchived;
    private Guid? _pendingReveal;

    public ProjectsPageViewModel(IWorkspaceService workspace, ProjectsPageActions actions, PageReloaderFactory reloaders, IPageNavigator navigator)
    {
        ArgumentNullException.ThrowIfNull(actions);
        ArgumentNullException.ThrowIfNull(reloaders);
        _workspace = workspace;
        _editor = actions.Editor;
        _exchanger = actions.Exchanger;
        _navigator = navigator;
        Reload = reloaders.Create(LoadAsync, "The projects could not be loaded");

        RefreshCommand = new AsyncRelayCommand(Reload.ReloadAsync);
        NewProjectCommand = new AsyncRelayCommand(OnNewProjectAsync);
        ImportCommand = new AsyncRelayCommand(OnImportAsync);
        ExportCommand = new AsyncRelayCommand(_exchanger.ExportAsync, () => !IsEmpty);
        NewTopicCommand = new AsyncRelayCommand<WorkspaceNodeViewModel?>(OnNewTopicAsync);
        EditCommand = new AsyncRelayCommand<WorkspaceNodeViewModel?>(OnEditAsync);
        ToggleArchivedCommand = new AsyncRelayCommand<WorkspaceNodeViewModel?>(OnToggleArchivedAsync);
        MoveUpCommand = new AsyncRelayCommand<WorkspaceNodeViewModel?>(node => OnMoveAsync(node, -1));
        MoveDownCommand = new AsyncRelayCommand<WorkspaceNodeViewModel?>(node => OnMoveAsync(node, 1));
        DeleteCommand = new AsyncRelayCommand<WorkspaceNodeViewModel?>(OnDeleteAsync);
        OpenTopicCommand = new RelayCommand<TopicNodeViewModel?>(OnOpenTopic);
        _nodeCommands = new WorkspaceNodeCommands(NewTopicCommand, EditCommand, ToggleArchivedCommand, MoveUpCommand, MoveDownCommand, DeleteCommand, OpenTopicCommand);
    }

    public ObservableCollection<ProjectNodeViewModel> Projects { get; } = [];

    /// <summary>Archived projects and topics are shown, dimmed, only when checked.</summary>
    public bool ShowArchived
    {
        get => _showArchived;
        set
        {
            if (SetProperty(ref _showArchived, value))
            {
                Reload.Start();
            }
        }
    }

    /// <summary>The loads of the page: whether one runs, and why the last one failed.</summary>
    public PageReloader Reload { get; }

    /// <summary>No project at all, archived ones included.</summary>
    public bool IsEmpty
    {
        get;
        private set
        {
            if (SetProperty(ref field, value))
            {
                ExportCommand.NotifyCanExecuteChanged();
            }
        }
    }

    public AsyncRelayCommand RefreshCommand { get; }

    IAsyncRelayCommand IRefreshablePage.RefreshCommand => RefreshCommand;

    public AsyncRelayCommand NewProjectCommand { get; }

    /// <summary>Imports projects, topics, tasks and follow-ups from a file; always enabled.</summary>
    public AsyncRelayCommand ImportCommand { get; }

    /// <summary>Exports projects, topics, tasks and follow-ups to a file; disabled when there is no project.</summary>
    public AsyncRelayCommand ExportCommand { get; }

    /// <summary>A new topic in the given node's project: the project itself, or the topic's project.</summary>
    public AsyncRelayCommand<WorkspaceNodeViewModel?> NewTopicCommand { get; }

    public AsyncRelayCommand<WorkspaceNodeViewModel?> EditCommand { get; }

    public AsyncRelayCommand<WorkspaceNodeViewModel?> ToggleArchivedCommand { get; }

    public AsyncRelayCommand<WorkspaceNodeViewModel?> MoveUpCommand { get; }

    public AsyncRelayCommand<WorkspaceNodeViewModel?> MoveDownCommand { get; }

    public AsyncRelayCommand<WorkspaceNodeViewModel?> DeleteCommand { get; }

    /// <summary>Goes to the page of the given topic node.</summary>
    public RelayCommand<TopicNodeViewModel?> OpenTopicCommand { get; }

    public Task OnAppearingAsync(object? parameter = null) => Reload.ReloadAsync();

    public Task<bool> OnDisappearingAsync() => Task.FromResult(true);

    /// <summary>
    /// Moves a dragged project among the projects, or a dragged topic among its project's topics, into the gap
    /// <paramref name="slot"/> of the rows shown: 0 is before the first, the row count after the last.
    /// </summary>
    public void MoveToSlot(WorkspaceNodeViewModel node, int slot)
    {
        ArgumentNullException.ThrowIfNull(node);
        Reload.StartAfter(node.MoveToSlotAsync(_editor, slot), "The move could not be completed");
    }

    private async Task<string?> LoadAsync()
    {
        // Archived nodes are always read: a project's delete confirmation counts its archived topics.
        Rebuild(await _workspace.GetOverviewAsync(includeArchived: true));
        return null;
    }

    private void Rebuild(WorkspaceOverview overview)
    {
        // A project seen before keeps its state; a new one is expanded unless it is archived.
        HashSet<Guid> known = [.. Projects.Select(project => project.Id)];
        HashSet<Guid> expanded = [.. Projects.Where(project => project.IsExpanded).Select(project => project.Id)];
        List<ProjectOverview> shown = [.. overview.Projects.Where(p => _showArchived || !p.Project.IsArchived)];
        WorkspaceSiblings siblings = new([.. overview.Projects.Select(p => p.Project.Id)], [.. shown.Select(p => p.Project.Id)]);

        Projects.Clear();
        foreach (ProjectOverview project in shown)
        {
            Guid id = project.Project.Id;
            ProjectNodeViewModel node = new(project, [.. project.Topics.Where(t => _showArchived || !t.Topic.IsArchived)], siblings, _nodeCommands)
            {
                IsExpanded = known.Contains(id) ? expanded.Contains(id) : !project.Project.IsArchived,
            };
            Projects.Add(node);
        }

        IsEmpty = overview.Projects.Count == 0;

        if (_pendingReveal is { } revealed
            && Projects.FirstOrDefault(p => p.Id == revealed || p.Topics.Any(t => t.Id == revealed)) is { } parent)
        {
            parent.IsExpanded = true;
        }

        _pendingReveal = null;
    }

    /// <summary>Reloads, then expands the project with that id, or the project holding the topic with that id.</summary>
    private Task RevealAfterReloadAsync(Guid id)
    {
        _pendingReveal = id;
        return Reload.ReloadAsync();
    }

    private async Task OnNewProjectAsync()
    {
        if (await _editor.CreateProjectAsync() is { } id)
        {
            await RevealAfterReloadAsync(id);
        }
    }

    private Task OnImportAsync() => Reload.ReloadAfterAsync(_exchanger.ImportAsync());

    private async Task OnNewTopicAsync(WorkspaceNodeViewModel? node)
    {
        if (node is not null && await _editor.CreateTopicAsync(node.ProjectId) is { } id)
        {
            await RevealAfterReloadAsync(id);
        }
    }

    private Task OnEditAsync(WorkspaceNodeViewModel? node) => Reload.ReloadAfterAsync(node?.EditAsync(_editor));

    private Task OnToggleArchivedAsync(WorkspaceNodeViewModel? node) => Reload.ReloadAfterAsync(node?.ToggleArchivedAsync(_editor));

    private Task OnMoveAsync(WorkspaceNodeViewModel? node, int offset) => Reload.ReloadAfterAsync(node?.MoveAsync(_editor, offset));

    private Task OnDeleteAsync(WorkspaceNodeViewModel? node) => Reload.ReloadAfterAsync(node?.DeleteAsync(_editor));

    private void OnOpenTopic(TopicNodeViewModel? topic)
    {
        if (topic is not null)
        {
            _navigator.OpenTopic(topic.Id);
        }
    }
}

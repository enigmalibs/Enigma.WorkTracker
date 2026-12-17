using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Enigma.Avalonia.Desktop.Services;
using Enigma.WorkTracker.Core.Services;
using Enigma.WorkTracker.Core.Storage;
using Enigma.WorkTracker.Desktop.Services;
using Enigma.WorkTracker.Desktop.ViewModels.Projects;

namespace Enigma.WorkTracker.Desktop.ViewModels.Pages;

/// <summary>The Projects page: the tree of projects and topics, and the selected one on the right.</summary>
public sealed class ProjectsPageViewModel : ObservableObject, INavigationViewModel, IRefreshablePage
{
    private static readonly TimeSpan ReloadDelay = TimeSpan.FromMilliseconds(150);

    private readonly IWorkspaceService _workspace;
    private readonly IWorkspaceEditor _editor;
    private readonly WorkspaceNodeCommands _nodeCommands;
    private DispatcherTimer? _reloadTimer;
    private bool _showArchived;
    private bool _reloading;
    private bool _reloadQueued;
    private Guid? _pendingSelection;
    private bool _revealPending;

    public ProjectsPageViewModel(IWorkspaceService workspace, IWorkspaceEditor editor, IDataChangeNotifier notifier, TopicPaneViewModel topicPane)
    {
        ArgumentNullException.ThrowIfNull(notifier);
        _workspace = workspace;
        _editor = editor;
        TopicPane = topicPane;

        RefreshCommand = new AsyncRelayCommand(ReloadAsync);
        NewProjectCommand = new AsyncRelayCommand(OnNewProjectAsync);
        NewTopicCommand = new AsyncRelayCommand<WorkspaceNodeViewModel?>(OnNewTopicAsync);
        EditCommand = new AsyncRelayCommand<WorkspaceNodeViewModel?>(OnEditAsync);
        ToggleArchivedCommand = new AsyncRelayCommand<WorkspaceNodeViewModel?>(OnToggleArchivedAsync);
        MoveUpCommand = new AsyncRelayCommand<WorkspaceNodeViewModel?>(node => OnMoveAsync(node, -1));
        MoveDownCommand = new AsyncRelayCommand<WorkspaceNodeViewModel?>(node => OnMoveAsync(node, 1));
        DeleteCommand = new AsyncRelayCommand<WorkspaceNodeViewModel?>(OnDeleteAsync);
        SelectNodeCommand = new RelayCommand<WorkspaceNodeViewModel?>(OnSelectNode);
        _nodeCommands = new WorkspaceNodeCommands(NewTopicCommand, EditCommand, ToggleArchivedCommand, MoveUpCommand, MoveDownCommand, DeleteCommand, SelectNodeCommand);

        // Any thread: the assistant changes data from its own threads.
        notifier.Changed += (_, _) => Dispatcher.UIThread.Post(RestartReloadTimer);
    }

    public ObservableCollection<ProjectNodeViewModel> Projects { get; } = [];

    public WorkspaceNodeViewModel? SelectedNode
    {
        get;
        set
        {
            if (!SetProperty(ref field, value))
            {
                return;
            }

            OnPropertyChanged(nameof(SelectedProject));
            OnPropertyChanged(nameof(IsProjectSelected));
            OnPropertyChanged(nameof(IsTopicSelected));
            OnPropertyChanged(nameof(IsNothingSelected));
            OnPropertyChanged(nameof(ShowsSelectionHint));
            if (value is TopicNodeViewModel topic)
            {
                _ = TopicPane.ShowAsync(topic);
            }
        }
    }

    public ProjectNodeViewModel? SelectedProject => SelectedNode as ProjectNodeViewModel;

    public bool IsProjectSelected => SelectedNode is ProjectNodeViewModel;

    public bool IsTopicSelected => SelectedNode is TopicNodeViewModel;

    public bool IsNothingSelected => SelectedNode is null;

    /// <summary>Nothing selected while projects exist: "Select a project or a topic".</summary>
    public bool ShowsSelectionHint => IsNothingSelected && !IsEmpty;

    /// <summary>Archived projects and topics are shown, dimmed, only when checked.</summary>
    public bool ShowArchived
    {
        get => _showArchived;
        set
        {
            if (SetProperty(ref _showArchived, value))
            {
                _ = ReloadAsync();
            }
        }
    }

    public bool IsLoading { get; private set => SetProperty(ref field, value); }

    /// <summary>No project at all, archived ones included.</summary>
    public bool IsEmpty
    {
        get;
        private set
        {
            if (SetProperty(ref field, value))
            {
                OnPropertyChanged(nameof(ShowsSelectionHint));
            }
        }
    }

    /// <summary>Why the last load failed; <see langword="null"/> after a successful one.</summary>
    public string? LoadError
    {
        get;
        private set
        {
            if (SetProperty(ref field, value))
            {
                OnPropertyChanged(nameof(HasLoadError));
            }
        }
    }

    public bool HasLoadError => LoadError is not null;

    public TopicPaneViewModel TopicPane { get; }

    public AsyncRelayCommand RefreshCommand { get; }

    IAsyncRelayCommand IRefreshablePage.RefreshCommand => RefreshCommand;

    public AsyncRelayCommand NewProjectCommand { get; }

    /// <summary>A new topic in the given node's project, else in the selected node's project.</summary>
    public AsyncRelayCommand<WorkspaceNodeViewModel?> NewTopicCommand { get; }

    public AsyncRelayCommand<WorkspaceNodeViewModel?> EditCommand { get; }

    public AsyncRelayCommand<WorkspaceNodeViewModel?> ToggleArchivedCommand { get; }

    public AsyncRelayCommand<WorkspaceNodeViewModel?> MoveUpCommand { get; }

    public AsyncRelayCommand<WorkspaceNodeViewModel?> MoveDownCommand { get; }

    public AsyncRelayCommand<WorkspaceNodeViewModel?> DeleteCommand { get; }

    /// <summary>Selects a node in the tree, expanding its project.</summary>
    public RelayCommand<WorkspaceNodeViewModel?> SelectNodeCommand { get; }

    /// <summary>Whether this page is the visible one: between its appearing and its disappearing.</summary>
    public bool IsActive { get; private set; }

    public Task OnAppearingAsync(object? parameter = null)
    {
        IsActive = true;
        return ReloadAsync();
    }

    public Task<bool> OnDisappearingAsync()
    {
        // The page never refuses to be left, so it is no longer visible from here on.
        IsActive = false;
        return Task.FromResult(true);
    }

    /// <summary>
    /// Reloads, turns <see cref="ShowArchived"/> on when the topic or its project is archived, expands the
    /// project and selects the topic.
    /// </summary>
    public Task SelectTopicAsync(Guid topicId)
    {
        _pendingSelection = topicId;
        _revealPending = true;
        return ReloadAsync();
    }

    private void RestartReloadTimer()
    {
        // Created here, on the UI thread that owns it. Restarting it makes a burst of changes one reload.
        if (_reloadTimer is null)
        {
            _reloadTimer = new DispatcherTimer { Interval = ReloadDelay };
            _reloadTimer.Tick += OnReloadTimerTick;
        }

        _reloadTimer.Stop();
        _reloadTimer.Start();
    }

    private void OnReloadTimerTick(object? sender, EventArgs e)
    {
        _reloadTimer?.Stop();
        _ = ReloadAsync();
    }

    private async Task ReloadAsync()
    {
        // One load at a time: a request during a load runs one more load after it.
        if (_reloading)
        {
            _reloadQueued = true;
            return;
        }

        _reloading = true;
        IsLoading = true;
        try
        {
            do
            {
                _reloadQueued = false;

                // Archived nodes are always read: a project's delete confirmation counts its archived topics.
                WorkspaceOverview overview = await _workspace.GetOverviewAsync(includeArchived: true);
                LoadError = null;
                Rebuild(overview);
            }
            while (_reloadQueued);
        }
        catch (StorageException exception)
        {
            LoadError = $"The projects could not be loaded: {exception.Message}";
        }
        finally
        {
            _reloading = false;
            IsLoading = false;
        }
    }

    private void Rebuild(WorkspaceOverview overview)
    {
        Guid? wanted = _pendingSelection ?? SelectedNode?.Id;
        Guid? fallbackProject = SelectedNode switch
        {
            TopicNodeViewModel topic => topic.ProjectId,
            ProjectNodeViewModel project => project.Id,
            _ => null,
        };
        HashSet<Guid> expanded = [.. Projects.Where(project => project.IsExpanded).Select(project => project.Id)];
        bool fromPending = _pendingSelection is not null;

        if (_revealPending && _pendingSelection is { } revealed && !_showArchived && IsArchivedInTree(overview, revealed))
        {
            // Set without the property's reload: this rebuild is that reload.
            _showArchived = true;
            OnPropertyChanged(nameof(ShowArchived));
        }

        _pendingSelection = null;
        _revealPending = false;

        Projects.Clear();
        foreach (ProjectOverview project in overview.Projects.Where(p => _showArchived || !p.Project.IsArchived))
        {
            ProjectNodeViewModel node = new(project, project.Topics.Where(t => _showArchived || !t.Topic.IsArchived), _nodeCommands)
            {
                IsExpanded = expanded.Contains(project.Project.Id),
            };
            Projects.Add(node);
        }

        IsEmpty = overview.Projects.Count == 0;

        WorkspaceNodeViewModel? selection = Find(wanted) ?? Find(fallbackProject);
        if (fromPending && selection is not null)
        {
            Expand(selection);
        }

        SelectedNode = selection;
    }

    private static bool IsArchivedInTree(WorkspaceOverview overview, Guid id)
    {
        foreach (ProjectOverview project in overview.Projects)
        {
            if (project.Project.Id == id)
            {
                return project.Project.IsArchived;
            }

            if (project.Topics.FirstOrDefault(t => t.Topic.Id == id) is { } topic)
            {
                return project.Project.IsArchived || topic.Topic.IsArchived;
            }
        }

        return false;
    }

    private WorkspaceNodeViewModel? Find(Guid? id)
    {
        if (id is null)
        {
            return null;
        }

        foreach (ProjectNodeViewModel project in Projects)
        {
            if (project.Id == id)
            {
                return project;
            }

            if (project.Topics.FirstOrDefault(topic => topic.Id == id) is { } found)
            {
                return found;
            }
        }

        return null;
    }

    /// <summary>Expands a project, or the project of a topic, so that the node can be selected and seen.</summary>
    private void Expand(WorkspaceNodeViewModel node)
    {
        Guid projectId = node is TopicNodeViewModel topic ? topic.ProjectId : node.Id;
        if (Projects.FirstOrDefault(project => project.Id == projectId) is { } parent)
        {
            parent.IsExpanded = true;
        }
    }

    private Task SelectAfterReloadAsync(Guid id)
    {
        _pendingSelection = id;
        return ReloadAsync();
    }

    private async Task OnNewProjectAsync()
    {
        if (await _editor.CreateProjectAsync() is { } id)
        {
            await SelectAfterReloadAsync(id);
        }
    }

    private async Task OnNewTopicAsync(WorkspaceNodeViewModel? node)
    {
        Guid? projectId = (node ?? SelectedNode) switch
        {
            ProjectNodeViewModel project => project.Id,
            TopicNodeViewModel topic => topic.ProjectId,
            _ => null,
        };
        if (projectId is { } target && await _editor.CreateTopicAsync(target) is { } id)
        {
            await SelectAfterReloadAsync(id);
        }
    }

    private async Task OnEditAsync(WorkspaceNodeViewModel? node)
    {
        bool saved = node switch
        {
            ProjectNodeViewModel project => await _editor.EditProjectAsync(project.Id),
            TopicNodeViewModel topic => await _editor.EditTopicAsync(topic.Id),
            _ => false,
        };
        if (saved)
        {
            await ReloadAsync();
        }
    }

    private async Task OnToggleArchivedAsync(WorkspaceNodeViewModel? node)
    {
        bool saved = node switch
        {
            ProjectNodeViewModel project => await _editor.SetProjectArchivedAsync(project.Id, !project.IsArchived),
            TopicNodeViewModel topic => await _editor.SetTopicArchivedAsync(topic.Id, !topic.IsArchived),
            _ => false,
        };
        if (saved)
        {
            await ReloadAsync();
        }
    }

    private async Task OnMoveAsync(WorkspaceNodeViewModel? node, int offset)
    {
        bool moved = node switch
        {
            ProjectNodeViewModel project => await _editor.MoveProjectAsync(project.Id, offset),
            TopicNodeViewModel topic => await _editor.MoveTopicAsync(topic.Id, offset),
            _ => false,
        };
        if (moved)
        {
            await ReloadAsync();
        }
    }

    private async Task OnDeleteAsync(WorkspaceNodeViewModel? node)
    {
        bool deleted = node switch
        {
            ProjectNodeViewModel project => await _editor.DeleteProjectAsync(project.Overview),
            TopicNodeViewModel topic => await _editor.DeleteTopicAsync(topic.Overview),
            _ => false,
        };
        if (deleted)
        {
            await ReloadAsync();
        }
    }

    private void OnSelectNode(WorkspaceNodeViewModel? node)
    {
        if (node is not null)
        {
            Expand(node);
            SelectedNode = node;
        }
    }
}

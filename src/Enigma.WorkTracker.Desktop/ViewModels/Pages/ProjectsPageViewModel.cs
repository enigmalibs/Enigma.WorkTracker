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
using Enigma.WorkTracker.Desktop.Navigation;
using Enigma.WorkTracker.Desktop.Services;
using Enigma.WorkTracker.Desktop.ViewModels.Projects;

namespace Enigma.WorkTracker.Desktop.ViewModels.Pages;

/// <summary>The Projects page: one tile per project, which expands to list its topics.</summary>
public sealed class ProjectsPageViewModel : ObservableObject, INavigationViewModel, IRefreshablePage
{
    private static readonly TimeSpan ReloadDelay = TimeSpan.FromMilliseconds(150);

    private readonly IWorkspaceService _workspace;
    private readonly IWorkspaceEditor _editor;
    private readonly IWorkspaceExchanger _exchanger;
    private readonly PageShell _shell;
    private readonly WorkspaceNodeCommands _nodeCommands;
    private DispatcherTimer? _reloadTimer;
    private bool _showArchived;
    private bool _reloading;
    private bool _reloadQueued;
    private Guid? _pendingReveal;
    private List<Guid> _allProjectIds = [];

    public ProjectsPageViewModel(IWorkspaceService workspace, ProjectsPageActions actions, IDataChangeNotifier notifier, PageShell shell)
    {
        ArgumentNullException.ThrowIfNull(actions);
        ArgumentNullException.ThrowIfNull(notifier);
        ArgumentNullException.ThrowIfNull(shell);
        _workspace = workspace;
        _editor = actions.Editor;
        _exchanger = actions.Exchanger;
        _shell = shell;

        RefreshCommand = new AsyncRelayCommand(ReloadAsync);
        NewProjectCommand = new AsyncRelayCommand(OnNewProjectAsync);
        ImportCommand = new AsyncRelayCommand(OnImportAsync);
        ExportCommand = new AsyncRelayCommand(_exchanger.ExportAsync, () => !IsEmpty);
        NewTopicCommand = new AsyncRelayCommand<WorkspaceNodeViewModel?>(OnNewTopicAsync);
        EditCommand = new AsyncRelayCommand<WorkspaceNodeViewModel?>(OnEditAsync);
        ToggleArchivedCommand = new AsyncRelayCommand<WorkspaceNodeViewModel?>(OnToggleArchivedAsync);
        MoveUpCommand = new AsyncRelayCommand<WorkspaceNodeViewModel?>(node => OnMoveAsync(node, -1));
        MoveDownCommand = new AsyncRelayCommand<WorkspaceNodeViewModel?>(node => OnMoveAsync(node, 1));
        DeleteCommand = new AsyncRelayCommand<WorkspaceNodeViewModel?>(OnDeleteAsync);
        OpenTopicCommand = new RelayCommand<WorkspaceNodeViewModel?>(OnOpenTopic);
        _nodeCommands = new WorkspaceNodeCommands(NewTopicCommand, EditCommand, ToggleArchivedCommand, MoveUpCommand, MoveDownCommand, DeleteCommand, OpenTopicCommand);

        // Any thread: the assistant changes data from its own threads.
        notifier.Changed += (_, _) => Dispatcher.UIThread.Post(RestartReloadTimer);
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
                StartReload();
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
                ExportCommand.NotifyCanExecuteChanged();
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
    public RelayCommand<WorkspaceNodeViewModel?> OpenTopicCommand { get; }

    public Task OnAppearingAsync(object? parameter = null) => ReloadAsync();

    public Task<bool> OnDisappearingAsync() => Task.FromResult(true);

    /// <summary>
    /// Moves a dragged project among the projects, or a dragged topic among its project's topics, into the gap
    /// <paramref name="slot"/> of the rows shown: 0 is before the first, the row count after the last.
    /// </summary>
    public void MoveToSlot(WorkspaceNodeViewModel node, int slot) => MoveToSlotAsync(node, slot).Observe(_shell.Feedback, "The move could not be completed");

    private async Task MoveToSlotAsync(WorkspaceNodeViewModel node, int slot)
    {
        bool moved = false;
        switch (node)
        {
            case ProjectNodeViewModel project:
            {
                int offset = SiblingReorder.Offset(_allProjectIds, [.. Projects.Select(p => p.Id)], project.Id, slot);
                if (offset != 0)
                {
                    moved = await _editor.MoveProjectAsync(project.Id, offset);
                }

                break;
            }

            case TopicNodeViewModel topic when Projects.FirstOrDefault(p => p.Id == topic.ProjectId) is { } parent:
            {
                int offset = SiblingReorder.Offset(
                    [.. parent.Overview.Topics.Select(t => t.Topic.Id)],
                    [.. parent.Topics.Select(t => t.Id)],
                    topic.Id,
                    slot);
                if (offset != 0)
                {
                    moved = await _editor.MoveTopicAsync(topic.Id, offset);
                }

                break;
            }
        }

        if (moved)
        {
            await ReloadAsync();
        }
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
        StartReload();
    }

    private void StartReload() => ReloadAsync().Observe(_shell.Feedback, "The projects could not be loaded");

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
        // A project seen before keeps its state; a new one is expanded unless it is archived.
        HashSet<Guid> known = [.. Projects.Select(project => project.Id)];
        HashSet<Guid> expanded = [.. Projects.Where(project => project.IsExpanded).Select(project => project.Id)];
        _allProjectIds = [.. overview.Projects.Select(p => p.Project.Id)];

        Projects.Clear();
        foreach (ProjectOverview project in overview.Projects.Where(p => _showArchived || !p.Project.IsArchived))
        {
            Guid id = project.Project.Id;
            ProjectNodeViewModel node = new(project, project.Topics.Where(t => _showArchived || !t.Topic.IsArchived), _nodeCommands)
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
        return ReloadAsync();
    }

    private async Task OnNewProjectAsync()
    {
        if (await _editor.CreateProjectAsync() is { } id)
        {
            await RevealAfterReloadAsync(id);
        }
    }

    private async Task OnImportAsync()
    {
        if (await _exchanger.ImportAsync())
        {
            await ReloadAsync();
        }
    }

    private async Task OnNewTopicAsync(WorkspaceNodeViewModel? node)
    {
        Guid? projectId = node switch
        {
            ProjectNodeViewModel project => project.Id,
            TopicNodeViewModel topic => topic.ProjectId,
            _ => null,
        };
        if (projectId is { } target && await _editor.CreateTopicAsync(target) is { } id)
        {
            await RevealAfterReloadAsync(id);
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

    private void OnOpenTopic(WorkspaceNodeViewModel? node)
    {
        if (node is TopicNodeViewModel topic)
        {
            _shell.Navigator.OpenTopic(topic.Id);
        }
    }
}

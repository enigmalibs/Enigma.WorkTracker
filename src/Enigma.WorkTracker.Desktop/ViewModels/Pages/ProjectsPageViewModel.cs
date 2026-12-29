using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Enigma.Avalonia.Desktop.Services;
using Enigma.WorkTracker.Core.Services;
using Enigma.WorkTracker.Desktop.ViewModels.Exchange;
using Enigma.WorkTracker.Desktop.ViewModels.Projects;

namespace Enigma.WorkTracker.Desktop.ViewModels.Pages;

/// <summary>The Projects page: one tile per project, which expands to list its topics.</summary>
public sealed class ProjectsPageViewModel : ObservableObject, INavigationViewModel, IRefreshablePage
{
    private readonly IWorkspaceService _workspace;
    private bool _showArchived;
    private Guid? _pendingReveal;

    public ProjectsPageViewModel(IWorkspaceService workspace, WorkspaceNodeCommands commands, WorkspaceExchangeViewModel exchange, PageReloaderFactory reloaders)
    {
        ArgumentNullException.ThrowIfNull(commands);
        ArgumentNullException.ThrowIfNull(exchange);
        ArgumentNullException.ThrowIfNull(reloaders);
        _workspace = workspace;
        Commands = commands;
        Exchange = exchange;
        Reload = reloaders.Create(LoadAsync, "The projects could not be loaded");
        RefreshCommand = new AsyncRelayCommand(Reload.ReloadAsync);

        commands.Changed += OnChanged;
        exchange.Imported += (_, _) => Reload.Start();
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

    /// <summary>What can be done to the projects and topics listed.</summary>
    public WorkspaceNodeCommands Commands { get; }

    public WorkspaceExchangeViewModel Exchange { get; }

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
                Exchange.CanExport = !value;
            }
        }
    }

    public AsyncRelayCommand RefreshCommand { get; }

    IAsyncRelayCommand IRefreshablePage.RefreshCommand => RefreshCommand;

    public Task OnAppearingAsync(object? parameter = null) => Reload.ReloadAsync();

    public Task<bool> OnDisappearingAsync()
    {
        Reload.Cancel();
        return Task.FromResult(true);
    }

    private async Task<string?> LoadAsync(CancellationToken cancellationToken)
    {
        // Archived nodes are always read: a project's delete confirmation counts its archived topics.
        Rebuild(await _workspace.GetOverviewAsync(includeArchived: true, cancellationToken));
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
            ProjectNodeViewModel node = new(project, [.. project.Topics.Where(t => _showArchived || !t.Topic.IsArchived)], siblings, Commands)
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

    /// <summary>Reloads; a project just created, or the one holding a topic just created, is then expanded.</summary>
    private void OnChanged(object? sender, Guid? created)
    {
        _pendingReveal = created ?? _pendingReveal;
        Reload.Start();
    }
}

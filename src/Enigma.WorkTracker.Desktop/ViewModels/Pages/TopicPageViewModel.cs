using System;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Enigma.Avalonia.Desktop.Services;
using Enigma.WorkTracker.Core.Services;
using Enigma.WorkTracker.Desktop.Navigation;
using Enigma.WorkTracker.Desktop.ViewModels.Projects;

namespace Enigma.WorkTracker.Desktop.ViewModels.Pages;

/// <summary>
/// The page of one topic: its tasks and its timeline. It is not listed in the rail: the Projects page and the
/// Dashboard open it with the topic's id as the navigation parameter.
/// </summary>
public sealed class TopicPageViewModel : ObservableObject, INavigationViewModel, IRefreshablePage
{
    private readonly IWorkspaceService _workspace;

    public TopicPageViewModel(IWorkspaceService workspace, PageReloaderFactory reloaders, IPageNavigator navigator, TopicPaneViewModel pane)
    {
        ArgumentNullException.ThrowIfNull(reloaders);
        ArgumentNullException.ThrowIfNull(navigator);
        ArgumentNullException.ThrowIfNull(pane);
        _workspace = workspace;
        Pane = pane;

        // A hidden page loads when it appears again.
        Reload = reloaders.Create(LoadAsync, "The topic could not be loaded", () => IsActive);

        RefreshCommand = new AsyncRelayCommand(Reload.ReloadAsync);
        BackCommand = new RelayCommand(() => navigator.NavigateTo(AppPage.Projects));

        // A share of the height means nothing as a share of the width: another layout starts from its default.
        pane.Layout.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(TopicLayoutViewModel.Orientation))
            {
                SplitRatio = null;
            }
        };
    }

    /// <summary>The topic's title, counts, description, tasks and timeline.</summary>
    public TopicPaneViewModel Pane { get; }

    /// <summary>The topic the page shows; <see langword="null"/> before it is first opened.</summary>
    public Guid? TopicId { get; private set; }

    /// <summary>The topic and its project; <see langword="null"/> until a load found the topic.</summary>
    public TopicLocation? Location { get; private set; }

    /// <summary>Whether this page is the visible one: between its appearing and its disappearing.</summary>
    public bool IsActive { get; private set; }

    /// <summary>
    /// The share of the room the user gave the tasks by dragging the separator, in the current layout; null
    /// until they do.
    /// </summary>
    public double? SplitRatio { get; set; }

    /// <summary>The loads of the page: whether one runs, and why the last one failed or found no topic.</summary>
    public PageReloader Reload { get; }

    /// <summary>The last load found the topic.</summary>
    public bool HasTopic { get; private set => SetProperty(ref field, value); }

    public AsyncRelayCommand RefreshCommand { get; }

    IAsyncRelayCommand IRefreshablePage.RefreshCommand => RefreshCommand;

    /// <summary>Goes to the Projects page.</summary>
    public RelayCommand BackCommand { get; }

    public Task OnAppearingAsync(object? parameter = null)
    {
        if (parameter is Guid id && id != TopicId)
        {
            TopicId = id;
            Location = null;
            HasTopic = false;
            SplitRatio = null;
        }

        IsActive = true;
        return Reload.ReloadAsync();
    }

    public Task<bool> OnDisappearingAsync()
    {
        // The page never refuses to be left, so it is no longer visible from here on.
        IsActive = false;
        return Task.FromResult(true);
    }

    // Never navigates: a missing topic shows its message and the Back button.
    private async Task<string?> LoadAsync()
    {
        if (TopicId is not { } topicId)
        {
            return null;
        }

        WorkspaceOverview overview = await _workspace.GetOverviewAsync(includeArchived: true);
        foreach (ProjectOverview project in overview.Projects)
        {
            if (project.Topics.FirstOrDefault(t => t.Topic.Id == topicId) is { } topic)
            {
                Location = new TopicLocation(project.Project.Id, project.Project.Name, topic.Topic.Id, topic.Topic.Name);
                HasTopic = true;
                await Pane.ShowAsync(project, topic);
                return null;
            }
        }

        Location = null;
        HasTopic = false;
        return "This topic no longer exists.";
    }
}

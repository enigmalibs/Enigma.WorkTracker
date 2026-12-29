using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Enigma.WorkTracker.Core.Domain;
using Enigma.WorkTracker.Core.Services;
using Enigma.WorkTracker.Core.Settings;
using Enigma.WorkTracker.Core.Storage;
using Enigma.WorkTracker.Core.UnitTests.Fakes;
using Enigma.WorkTracker.Desktop.Navigation;
using Enigma.WorkTracker.Desktop.Services;
using Enigma.WorkTracker.Desktop.UnitTests.Fakes;
using Enigma.WorkTracker.Desktop.ViewModels.Pages;
using Enigma.WorkTracker.Desktop.ViewModels.Projects;
using Xunit;

namespace Enigma.WorkTracker.Desktop.UnitTests.ViewModels.Pages;

/// <summary>The page over the real services: the topic Invoices of ERP, with one task and one follow-up.</summary>
public sealed class TopicPageViewModelTests : IAsyncLifetime
{
    private readonly TestWorkspace _data = new();
    private readonly ManualTimeProvider _time = new();
    private readonly QueuedDispatcher _dispatcher = new();
    private readonly RecordingFeedback _feedback = new();
    private readonly RecordingLogger<PageReloader> _log = new();
    private readonly FakePageNavigator _navigator = new();
    private CurrentTopic? _current;
    private Guid _projectId;
    private Guid _topicId;

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync()
    {
        _projectId = (await _data.Projects.CreateAsync(new ProjectDraft { Name = "ERP" }, Ct)).Id;
        _topicId = await AddTopicAsync("Invoices");
        await _data.Tasks.CreateAsync(new TaskDraft { TopicId = _topicId, Title = "Send" }, Ct);
        await _data.FollowUps.CreateAsync(new FollowUpDraft { TopicId = _topicId, Title = "Call", OccurredAt = new DateTime(2026, 12, 1) }, Ct);
    }

    public ValueTask DisposeAsync()
    {
        _data.Dispose();
        return ValueTask.CompletedTask;
    }

    [Fact]
    public async Task Opening_ShowsTheTopic()
    {
        TopicPageViewModel page = Create();

        await page.OnAppearingAsync(_topicId);

        Assert.Equal((true, (bool?)true, false), (page.HasTopic, _current?.IsShown, page.Reload.IsLoading));
        Assert.Equal(new TopicLocation(_projectId, "ERP", _topicId, "Invoices"), _current?.Location);
        Assert.Equal(("ERP › Invoices", "1 open task · 0 closed · 1 follow-up"), (page.Pane.Title, page.Pane.CountsText));
        Assert.Equal("Send", Assert.Single(page.Pane.Tasks.Rows).Title);
        Assert.Equal("Call", Assert.Single(page.Pane.Timeline.Cards).Title);
    }

    [Fact]
    public async Task ATopicThatIsGone_SaysSo_AndLeavesTheUserOnThePage()
    {
        TopicPageViewModel page = Create();
        await page.OnAppearingAsync(_topicId);
        await _data.Topics.DeleteAsync(_topicId, Ct);

        await page.RefreshCommand.ExecuteAsync(null);

        Assert.Equal((false, "This topic no longer exists."), (page.HasTopic, page.Reload.LoadError));
        Assert.Null(_current?.Location);
        Assert.Empty(_navigator.Visited);

        page.BackCommand.Execute(null);
        Assert.Equal(["Projects"], _navigator.Visited);
    }

    [Fact]
    public async Task AStorageFailure_IsShownOnThePage_AndLogged()
    {
        StorageException failure = new("disk full");
        TopicPageViewModel page = Create(new FailingWorkspace(failure));

        await page.OnAppearingAsync(_topicId);

        Assert.Equal("The topic could not be loaded: disk full", page.Reload.LoadError);
        Assert.Same(failure, Assert.Single(_log.Entries).Exception);
        Assert.Empty(_feedback.Shown);
    }

    [Fact]
    public async Task LeavingThePage_StopsItsLoad_WithoutAWord()
    {
        TopicPageViewModel page = Create(new WaitingWorkspace());
        Task opening = page.OnAppearingAsync(_topicId);
        Assert.True(page.Reload.IsLoading);

        Assert.True(await page.OnDisappearingAsync());
        await opening;

        Assert.Equal((false, false), (page.Reload.IsLoading, page.Reload.HasLoadError));
        Assert.Empty(_feedback.Shown);
        Assert.Empty(_log.Entries);
    }

    [Fact]
    public async Task ADataChange_ReloadsThePage_OnlyWhileItIsShown()
    {
        TopicPageViewModel page = Create();
        await page.OnAppearingAsync(_topicId);

        await _data.Tasks.CreateAsync(new TaskDraft { TopicId = _topicId, Title = "Pay" }, Ct);
        Settle();
        Assert.Equal(2, page.Pane.Tasks.Rows.Count);

        Assert.True(await page.OnDisappearingAsync());
        await _data.Tasks.CreateAsync(new TaskDraft { TopicId = _topicId, Title = "File" }, Ct);
        Settle();
        Assert.Equal(2, page.Pane.Tasks.Rows.Count);

        await page.OnAppearingAsync();
        Assert.Equal(3, page.Pane.Tasks.Rows.Count);
    }

    [Fact]
    public async Task TheSplit_IsKept_UntilAnotherTopicOrLayout()
    {
        TopicPageViewModel page = Create();
        await page.OnAppearingAsync(_topicId);

        page.SplitRatio = 0.7;
        await page.OnAppearingAsync(_topicId);
        Assert.Equal(0.7, page.SplitRatio);

        page.Pane.Layout.Orientation = TopicSplitOrientation.Stacked;
        Assert.Null(page.SplitRatio);

        page.SplitRatio = 0.7;
        await page.OnAppearingAsync(await AddTopicAsync("Orders"));
        Assert.Null(page.SplitRatio);
        Assert.Equal("ERP › Orders", page.Pane.Title);
    }

    private TopicPageViewModel Create(IWorkspaceService? workspace = null)
    {
        TopicPaneViewModel pane = new(
            new TopicTasksViewModel(_data.Tasks, _navigator, _feedback, _data.Time),
            new TopicTimelineViewModel(_data.FollowUps, _navigator, _feedback),
            new TopicLayoutViewModel(new FakeAppSettingsStore(new AppSettings { TopicSplit = TopicSplitOrientation.SideBySide }), _feedback));
        PageReloaderFactory reloaders = new(_data.Notifier, new UiTimerFactory(_time, _dispatcher), _feedback, _log);
        return new TopicPageViewModel(_current = new CurrentTopic(workspace ?? _data.Workspace), reloaders, _navigator, pane);
    }

    private async Task<Guid> AddTopicAsync(string name) => (await _data.Topics.CreateAsync(new TopicDraft { ProjectId = _projectId, Name = name }, Ct)).Id;

    /// <summary>Lets the debounce of the data changes pass.</summary>
    private void Settle()
    {
        _time.Advance(PageReloaderFactory.Delay);
        _dispatcher.Run();
    }
}

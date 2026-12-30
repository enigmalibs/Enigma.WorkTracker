using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Enigma.WorkTracker.Core.Domain;
using Enigma.WorkTracker.Core.Services;
using Enigma.WorkTracker.Core.Storage;
using Enigma.WorkTracker.Core.UnitTests.Fakes;
using Enigma.WorkTracker.Desktop.Services;
using Enigma.WorkTracker.Desktop.UnitTests.Fakes;
using Enigma.WorkTracker.Desktop.ViewModels.Exchange;
using Enigma.WorkTracker.Desktop.ViewModels.Pages;
using Enigma.WorkTracker.Desktop.ViewModels.Projects;
using Xunit;

namespace Enigma.WorkTracker.Desktop.UnitTests.ViewModels.Pages;

public sealed class ProjectsPageViewModelTests : IDisposable
{
    private readonly TestWorkspace _data = new();
    private readonly FakeWorkspaceEditor _editor = new();
    private readonly RecordingFeedback _feedback = new();
    private readonly RecordingLogger<PageReloader> _log = new();
    private readonly FakePageNavigator _navigator = new();
    private readonly ManualTimeProvider _time = new();
    private readonly QueuedDispatcher _dispatcher = new();

    public void Dispose() => _data.Dispose();

    private ProjectsPageViewModel Create(IWorkspaceService? workspace = null)
        => new(
            workspace ?? _data.Workspace,
            new WorkspaceNodeCommands(_editor, _navigator, _feedback),
            new WorkspaceExchangeViewModel(_editor),
            new PageReloaderFactory(_data.Notifier, new UiTimerFactory(_time, _dispatcher), _feedback, _log));

    [Fact]
    public async Task LeavingThePage_StopsItsLoad_WithoutAWord()
    {
        ProjectsPageViewModel page = Create(new WaitingWorkspace());
        Task opening = page.OnAppearingAsync();
        Assert.True(page.Reload.IsLoading);

        Assert.True(await page.OnDisappearingAsync());
        await opening;

        Assert.Equal((false, false), (page.Reload.IsLoading, page.Reload.HasLoadError));
        Assert.Empty(_feedback.Shown);
        Assert.Empty(_log.Entries);
    }

    [Fact]
    public async Task ShowArchived_LoadsThePageAgain_OnlyWhenItChanges()
    {
        CountingWorkspace workspace = new(_data.Workspace);
        ProjectsPageViewModel page = Create(workspace);
        await page.OnAppearingAsync();
        Assert.Equal(1, workspace.Loads);

        page.ShowArchived = false;
        Assert.Equal(1, workspace.Loads);

        page.ShowArchived = true;
        Assert.Equal((2, true), (workspace.Loads, page.ShowArchived));

        page.ShowArchived = true;
        Assert.Equal(2, workspace.Loads);
    }

    [Fact]
    public void AReloadNobodyAwaits_ShowsAnUnexpectedFailure()
    {
        InvalidOperationException failure = new("bad state");
        ProjectsPageViewModel page = Create(new FailingWorkspace(failure));

        page.ShowArchived = true;

        Assert.Equal([("Error", "The projects could not be loaded. The application's log has the details.")], _feedback.Shown);
        Assert.Equal([failure], _feedback.Exceptions);
        Assert.False(page.Reload.IsLoading);
    }

    [Fact]
    public async Task ADrop_MovesTheProject_AndShowsAnUnexpectedFailure()
    {
        await _data.Projects.CreateAsync(new ProjectDraft { Name = "First" }, TestContext.Current.CancellationToken);
        await _data.Projects.CreateAsync(new ProjectDraft { Name = "Second" }, TestContext.Current.CancellationToken);
        ProjectsPageViewModel page = Create();
        await page.OnAppearingAsync();

        page.Commands.MoveToSlot(page.Projects.First(), 2);
        Assert.Equal(["MoveProjectAsync 1"], _editor.Calls);
        Assert.Empty(_feedback.Shown);

        _editor.Failure = new InvalidOperationException("bad state");
        page.Commands.MoveToSlot(page.Projects.First(), 2);
        Assert.Equal([("Error", "The move could not be completed. The application's log has the details.")], _feedback.Shown);
    }

    [Fact]
    public async Task AStorageFailure_IsShownOnThePage_AndLogged()
    {
        StorageException failure = new("disk full", new IOException("no space"));
        ProjectsPageViewModel page = Create(new FailingWorkspace(failure));

        await page.OnAppearingAsync();

        Assert.Equal("The projects could not be loaded: disk full", page.Reload.LoadError);
        Assert.Same(failure, Assert.Single(_log.Entries).Exception);
        Assert.Empty(_feedback.Shown);
    }

    [Theory]
    [InlineData(false, "Project")]
    [InlineData(true, "Topic")]
    public async Task ARowsCommands_ActOnItsOwnKind(bool onTopic, string kind)
    {
        ProjectsPageViewModel page = await CreateWithTopicsAsync();
        ProjectNodeViewModel project = page.Projects.First();
        WorkspaceNodeViewModel node = onTopic ? project.Topics.First() : project;

        await page.Commands.Edit.ExecuteAsync(node);
        await page.Commands.ToggleArchived.ExecuteAsync(node);
        await page.Commands.MoveUp.ExecuteAsync(node);
        await page.Commands.MoveDown.ExecuteAsync(node);
        await page.Commands.Delete.ExecuteAsync(node);

        Assert.Equal([$"Edit{kind}Async", $"Set{kind}ArchivedAsync", $"Move{kind}Async -1", $"Move{kind}Async 1", $"Delete{kind}Async"], _editor.Calls);
        Assert.Equal(project.Id, node.ProjectId);
    }

    /// <summary>The order holds the archived topic the page hides: the drop has to step over it.</summary>
    [Fact]
    public async Task ADroppedTopic_StepsOverTheHiddenOnes()
    {
        ProjectsPageViewModel page = await CreateWithTopicsAsync();
        ProjectNodeViewModel project = page.Projects.First();
        Assert.Equal(["One", "Three"], project.Topics.Select(topic => topic.Name));

        page.Commands.MoveToSlot(project.Topics.First(), 2);
        page.Commands.MoveToSlot(project.Topics.First(), 1);

        Assert.Equal(["MoveTopicAsync 2"], _editor.Calls);
    }

    [Fact]
    public async Task ACommandWithoutARow_DoesNothing()
    {
        ProjectsPageViewModel page = await CreateWithTopicsAsync();

        await page.Commands.Edit.ExecuteAsync(null);
        await page.Commands.NewTopic.ExecuteAsync(null);
        page.Commands.Open.Execute(null);

        Assert.Empty(_editor.Calls);
    }

    [Fact]
    public async Task ThePage_SaysWhenThereIsNoProject_AndFollowsTheData()
    {
        ProjectsPageViewModel page = Create();
        await page.OnAppearingAsync();
        Assert.True(page.IsEmpty);
        Assert.False(page.Exchange.ExportCommand.CanExecute(null));

        await _data.Projects.CreateAsync(new ProjectDraft { Name = "ERP" }, TestContext.Current.CancellationToken);
        _time.Advance(PageReloaderFactory.Delay);
        _dispatcher.Run();

        Assert.Equal(["ERP"], page.Projects.Select(project => project.Name));
        Assert.False(page.IsEmpty);
        Assert.True(page.Exchange.ExportCommand.CanExecute(null));
    }

    [Fact]
    public async Task ArchivedTopics_AreListedOnDemand_AndACollapsedProjectStaysSo()
    {
        ProjectsPageViewModel page = await CreateWithTopicsAsync();
        page.Projects.First().IsExpanded = false;

        page.ShowArchived = true;

        ProjectNodeViewModel project = Assert.Single(page.Projects);
        Assert.Equal(["One", "Two", "Three"], project.Topics.Select(topic => topic.Name));
        Assert.False(project.IsExpanded);
    }

    [Fact]
    public async Task AReload_TouchesOnlyTheRowsThatChanged()
    {
        ProjectsPageViewModel page = await CreateWithTopicsAsync();
        ProjectNodeViewModel project = page.Projects.First();
        TopicNodeViewModel one = project.Topics.First();
        List<string> events = [];
        page.Projects.CollectionChanged += (_, e) => events.Add($"projects {e.Action}");
        project.Topics.CollectionChanged += (_, e) => events.Add($"topics {e.Action}");
        project.PropertyChanged += (_, _) => events.Add("project");
        one.PropertyChanged += (_, _) => events.Add("topic One");

        await page.RefreshCommand.ExecuteAsync(null);
        Assert.Empty(events);

        await _data.Tasks.CreateAsync(new TaskDraft { TopicId = one.Id, Title = "Send" }, TestContext.Current.CancellationToken);
        await page.RefreshCommand.ExecuteAsync(null);
        Assert.Equal(["topic One", "project"], events);
        Assert.Equal((1, 1), (one.OpenTasks, project.OpenTasks));

        events.Clear();
        await _data.Topics.MoveAsync(one.Id, 2, TestContext.Current.CancellationToken);
        await page.RefreshCommand.ExecuteAsync(null);
        Assert.Equal(["topics Move", "topic One", "project"], events);
        Assert.Same(one, project.Topics.Last());
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(true, true)]
    public async Task ANewTopic_IsShown_InItsProjectExpanded(bool isSaved, bool isExpanded)
    {
        ProjectsPageViewModel page = await CreateWithTopicsAsync();
        ProjectNodeViewModel project = page.Projects.First();
        project.IsExpanded = false;
        TopicDraft draft = new() { ProjectId = project.Id, Name = "Four" };
        _editor.Created = isSaved ? (await _data.Topics.CreateAsync(draft, TestContext.Current.CancellationToken)).Id : null;

        await page.Commands.NewTopic.ExecuteAsync(project);

        Assert.Equal(isExpanded, page.Projects.First().IsExpanded);
        Assert.Equal(isSaved ? 3 : 2, page.Projects.First().Topics.Count);
    }

    [Theory]
    [InlineData(false, 0)]
    [InlineData(true, 1)]
    public async Task AnImport_ReloadsThePage_WhenItMayHaveChangedTheStore(bool imports, int projects)
    {
        ProjectsPageViewModel page = Create();
        await page.OnAppearingAsync();
        await _data.Projects.CreateAsync(new ProjectDraft { Name = "Imported" }, TestContext.Current.CancellationToken);
        _editor.Imports = imports;

        await page.Exchange.ImportCommand.ExecuteAsync(null);

        Assert.Equal(projects, page.Projects.Count);
    }

    [Fact]
    public async Task OpeningATopic_GoesToItsPage()
    {
        ProjectsPageViewModel page = await CreateWithTopicsAsync();

        page.Commands.Open.Execute(page.Projects.First().Topics.First());

        Assert.Equal(["Topic"], _navigator.Visited);
    }

    /// <summary>One project with the topics One, Two (archived) and Three.</summary>
    private async Task<ProjectsPageViewModel> CreateWithTopicsAsync()
    {
        CancellationToken ct = TestContext.Current.CancellationToken;
        Project project = await _data.Projects.CreateAsync(new ProjectDraft { Name = "ERP" }, ct);
        foreach (string name in (string[])["One", "Two", "Three"])
        {
            await _data.Topics.CreateAsync(new TopicDraft { ProjectId = project.Id, Name = name, IsArchived = name == "Two" }, ct);
        }

        ProjectsPageViewModel page = Create();
        await page.OnAppearingAsync();
        return page;
    }

    private sealed class CountingWorkspace(IWorkspaceService inner) : IWorkspaceService
    {
        public int Loads { get; private set; }

        public Task<WorkspaceOverview> GetOverviewAsync(bool includeArchived = false, CancellationToken cancellationToken = default)
        {
            Loads++;
            return inner.GetOverviewAsync(includeArchived, cancellationToken);
        }

        public Task<TopicInProject?> FindTopicAsync(Guid topicId, CancellationToken cancellationToken = default)
            => inner.FindTopicAsync(topicId, cancellationToken);
    }
}

using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Enigma.WorkTracker.Core.Domain;
using Enigma.WorkTracker.Core.Services;
using Enigma.WorkTracker.Core.Storage;
using Enigma.WorkTracker.Desktop.Services;
using Enigma.WorkTracker.Desktop.UnitTests.Fakes;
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
        => new(workspace ?? _data.Workspace, new ProjectsPageActions(_editor, _editor), new PageReloaderFactory(_data.Notifier, new UiTimerFactory(_time, _dispatcher), _feedback, _log), _navigator);

    [Fact]
    public void AReloadNobodyAwaits_ShowsAnUnexpectedFailure()
    {
        InvalidOperationException failure = new("bad state");
        ProjectsPageViewModel page = Create(new FailingWorkspace(failure));

        page.ShowArchived = true;

        Assert.Equal([("Error", "The projects could not be loaded: bad state")], _feedback.Shown);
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

        page.MoveToSlot(page.Projects.First(), 2);
        Assert.Equal(["MoveProjectAsync 1"], _editor.Calls);
        Assert.Empty(_feedback.Shown);

        _editor.Failure = new InvalidOperationException("bad state");
        page.MoveToSlot(page.Projects.First(), 2);
        Assert.Equal([("Error", "The move could not be completed: bad state")], _feedback.Shown);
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

        await page.EditCommand.ExecuteAsync(node);
        await page.ToggleArchivedCommand.ExecuteAsync(node);
        await page.MoveUpCommand.ExecuteAsync(node);
        await page.MoveDownCommand.ExecuteAsync(node);
        await page.DeleteCommand.ExecuteAsync(node);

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

        page.MoveToSlot(project.Topics.First(), 2);
        page.MoveToSlot(project.Topics.First(), 1);

        Assert.Equal(["MoveTopicAsync 2"], _editor.Calls);
    }

    [Fact]
    public async Task ACommandWithoutARow_DoesNothing()
    {
        ProjectsPageViewModel page = await CreateWithTopicsAsync();

        await page.EditCommand.ExecuteAsync(null);
        await page.NewTopicCommand.ExecuteAsync(null);
        page.OpenTopicCommand.Execute(null);

        Assert.Empty(_editor.Calls);
    }

    [Fact]
    public async Task ThePage_SaysWhenThereIsNoProject_AndFollowsTheData()
    {
        ProjectsPageViewModel page = Create();
        await page.OnAppearingAsync();
        Assert.True(page.IsEmpty);
        Assert.False(page.ExportCommand.CanExecute(null));

        await _data.Projects.CreateAsync(new ProjectDraft { Name = "ERP" }, TestContext.Current.CancellationToken);
        _time.Advance(PageReloaderFactory.Delay);
        _dispatcher.Run();

        Assert.Equal(["ERP"], page.Projects.Select(project => project.Name));
        Assert.False(page.IsEmpty);
        Assert.True(page.ExportCommand.CanExecute(null));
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
    public async Task OpeningATopic_GoesToItsPage()
    {
        ProjectsPageViewModel page = await CreateWithTopicsAsync();

        page.OpenTopicCommand.Execute(page.Projects.First().Topics.First());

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
}

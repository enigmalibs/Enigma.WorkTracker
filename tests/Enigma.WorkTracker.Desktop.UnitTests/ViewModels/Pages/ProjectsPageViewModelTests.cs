using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Enigma.WorkTracker.Core.Domain;
using Enigma.WorkTracker.Core.Services;
using Enigma.WorkTracker.Desktop.Services;
using Enigma.WorkTracker.Desktop.UnitTests.Fakes;
using Enigma.WorkTracker.Desktop.ViewModels.Pages;
using Xunit;

namespace Enigma.WorkTracker.Desktop.UnitTests.ViewModels.Pages;

public sealed class ProjectsPageViewModelTests : IDisposable
{
    private readonly TestWorkspace _data = new();
    private readonly FakeWorkspaceEditor _editor = new();
    private readonly RecordingFeedback _feedback = new();

    public void Dispose() => _data.Dispose();

    private ProjectsPageViewModel Create(IWorkspaceService? workspace = null)
        => new(workspace ?? _data.Workspace, new ProjectsPageActions(_editor, _editor), _data.Notifier, new PageShell(new FakePageNavigator(), _feedback));

    [Fact]
    public void AReloadNobodyAwaits_ShowsAnUnexpectedFailure()
    {
        InvalidOperationException failure = new("bad state");
        ProjectsPageViewModel page = Create(new FailingWorkspace(failure));

        page.ShowArchived = true;

        Assert.Equal([("Error", "The projects could not be loaded: bad state")], _feedback.Shown);
        Assert.Equal([failure], _feedback.Exceptions);
        Assert.False(page.IsLoading);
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

    private sealed class FailingWorkspace(Exception failure) : IWorkspaceService
    {
        public Task<WorkspaceOverview> GetOverviewAsync(bool includeArchived = false, CancellationToken cancellationToken = default)
            => Task.FromException<WorkspaceOverview>(failure);
    }
}

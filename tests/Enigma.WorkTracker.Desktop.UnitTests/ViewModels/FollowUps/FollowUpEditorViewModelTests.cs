using System;
using System.Threading;
using System.Threading.Tasks;
using Enigma.WorkTracker.Core.Domain;
using Enigma.WorkTracker.Core.Services;
using Enigma.WorkTracker.Core.UnitTests.Fakes;
using Enigma.WorkTracker.Desktop.UnitTests.Fakes;
using Enigma.WorkTracker.Desktop.ViewModels.FollowUps;
using Xunit;

namespace Enigma.WorkTracker.Desktop.UnitTests.ViewModels.FollowUps;

public sealed class FollowUpEditorViewModelTests : IAsyncLifetime
{
    private readonly TestWorkspace _workspace = new();
    private readonly Project _project = Entities.Project("ERP");
    private readonly Topic _topic;

    public FollowUpEditorViewModelTests() => _topic = Entities.Topic(_project.Id, "Invoices");

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync()
    {
        await _workspace.Store.Projects.InsertAsync(_project, Ct);
        await _workspace.Store.Topics.InsertAsync(_topic, Ct);
    }

    public ValueTask DisposeAsync()
    {
        _workspace.Dispose();
        return ValueTask.CompletedTask;
    }

    private async Task<FollowUpEditorViewModel> OpenAsync(FollowUp? existing)
    {
        FollowUpEditorViewModel form = new(_workspace.Workspace, _workspace.Time);
        await form.InitializeAsync(existing, _topic.Id, Ct);
        return form;
    }

    [Fact]
    public async Task ANewFollowUp_IsDatedNow_ToTheMinute()
    {
        FollowUpEditorViewModel form = await OpenAsync(null);
        form.Title = "Call";

        FollowUpDraft draft = form.ToDraft();

        Assert.True(form.IsValid);
        Assert.Equal(_topic.Id, draft.TopicId);
        Assert.Equal(new DateTime(2026, 12, 29, 9, 30, 0), draft.OccurredAt);
        Assert.Equal(FollowUpDatePrecision.Exact, draft.Precision);
    }

    [Fact]
    public async Task WithoutATime_OnlyTheDayIsKnown()
    {
        FollowUpEditorViewModel form = await OpenAsync(null);

        form.NoTimeCommand.Execute(null);

        Assert.Equal((new DateTime(2026, 12, 29), FollowUpDatePrecision.Day), (form.ToDraft().OccurredAt, form.ToDraft().Precision));
    }

    [Fact]
    public async Task AnApproximateDate_IgnoresTheTime()
    {
        FollowUpEditorViewModel form = await OpenAsync(null);

        form.IsApproximate = true;

        Assert.False(form.IsTimeEnabled);
        Assert.Equal((new DateTime(2026, 12, 29), FollowUpDatePrecision.Approximate), (form.ToDraft().OccurredAt, form.ToDraft().Precision));
    }

    [Theory]
    [InlineData(FollowUpDatePrecision.Exact, 14)]
    [InlineData(FollowUpDatePrecision.Day, 0)]
    [InlineData(FollowUpDatePrecision.Approximate, 0)]
    public async Task AnExistingFollowUp_ComesBackUnchanged(FollowUpDatePrecision precision, int hour)
    {
        FollowUp existing = Entities.FollowUp(_topic.Id, "Visit", new DateTime(2026, 11, 30, hour, 0, 0)) with
        {
            Precision = precision,
            Kind = ActivityKind.ClientVisit,
            Description = "Notes",
        };

        FollowUpDraft draft = (await OpenAsync(existing)).ToDraft();

        Assert.Equal(
            (existing.TopicId, existing.Title, existing.OccurredAt, existing.Precision, existing.Kind, existing.Description),
            (draft.TopicId, draft.Title, draft.OccurredAt, draft.Precision, draft.Kind, draft.Description));
    }

    [Fact]
    public async Task ADateATitleAndATopic_AreRequired()
    {
        FollowUpEditorViewModel form = await OpenAsync(null);
        Assert.False(form.IsValid);

        form.Title = "Call";
        form.Date = null;
        Assert.False(form.IsValid);

        form.Date = new DateTime(2026, 12, 1);
        Assert.True(form.IsValid);

        form.SelectedTopic = null;
        Assert.False(form.IsValid);
    }
}

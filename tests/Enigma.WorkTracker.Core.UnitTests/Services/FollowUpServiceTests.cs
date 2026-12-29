using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Enigma.WorkTracker.Core.Domain;
using Enigma.WorkTracker.Core.Services;
using Enigma.WorkTracker.Core.UnitTests.Domain;
using Enigma.WorkTracker.Core.UnitTests.Fakes;
using Xunit;

namespace Enigma.WorkTracker.Core.UnitTests.Services;

public sealed class FollowUpServiceTests : IAsyncLifetime
{
    private static readonly DateTimeOffset Start = new(2026, 12, 13, 9, 0, 0, TimeSpan.Zero);
    private static readonly DateTime When = new(2026, 12, 12, 14, 37, 21);

    private readonly InMemoryWorkTrackerStore _store = new();
    private readonly RecordingNotifier _notifier = new();
    private readonly FixedTimeProvider _time = new(Start);
    private readonly DataWriteLock _writeLock = new();
    private readonly FollowUpService _service;
    private readonly Project _project;
    private readonly Topic _topic;

    public FollowUpServiceTests()
    {
        _service = new FollowUpService(_store, _notifier, _time, _writeLock);
        _project = Entities.Project("ERP");
        _topic = Entities.Topic(_project.Id, "Migration");
    }

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync()
    {
        await _store.Projects.InsertAsync(_project, Ct);
        await _store.Topics.InsertAsync(_topic, Ct);
    }

    public ValueTask DisposeAsync()
    {
        _writeLock.Dispose();
        return ValueTask.CompletedTask;
    }

    [Fact]
    public async Task Create_TrimsTheTitle_KeepsTheDescription_AndSetsTimestamps()
    {
        FollowUp followUp = await _service.CreateAsync(Draft("  Kick-off call  ") with { Description = "  - point one\n" }, Ct);

        Assert.Equal("Kick-off call", followUp.Title);
        Assert.Equal("  - point one\n", followUp.Description);
        Assert.Equal(_topic.Id, followUp.TopicId);
        Assert.Equal(Start, followUp.CreatedAt);
        Assert.Equal(Start, followUp.UpdatedAt);
        Assert.Equal(followUp, await _service.GetAsync(followUp.Id, Ct));
        Assert.Equal([(DataEntityKind.FollowUp, DataChangeKind.Created, followUp.Id)], _notifier.Events);
    }

    [Fact]
    public async Task Create_GivesATimeOrderedId()
    {
        FollowUp followUp = await _service.CreateAsync(Draft("Kick-off call"), Ct);

        Assert.Equal(7, followUp.Id.Version);
        Assert.Equal(Start.ToUnixTimeMilliseconds(), EntityIdTests.TimestampOf(followUp.Id));
    }

    [Fact]
    public async Task Create_ABlankDescription_IsNull()
    {
        FollowUp followUp = await _service.CreateAsync(Draft("T") with { Description = " \n " }, Ct);

        Assert.Null(followUp.Description);
    }

    [Fact]
    public async Task Create_StoresEachPrecisionAsSpecified()
    {
        FollowUp exact = await _service.CreateAsync(Draft("Exact"), Ct);
        FollowUp day = await _service.CreateAsync(Draft("Day") with { Precision = FollowUpDatePrecision.Day }, Ct);
        FollowUp approximate = await _service.CreateAsync(Draft("Approx") with { Precision = FollowUpDatePrecision.Approximate }, Ct);

        Assert.Equal(new DateTime(2026, 12, 12, 14, 37, 0), exact.OccurredAt);
        Assert.Equal(FollowUpDatePrecision.Exact, exact.Precision);
        Assert.Equal(new DateTime(2026, 12, 12, 0, 0, 0), day.OccurredAt);
        Assert.Equal(FollowUpDatePrecision.Day, day.Precision);
        Assert.Equal(new DateTime(2026, 12, 12, 0, 0, 0), approximate.OccurredAt);
        Assert.Equal(FollowUpDatePrecision.Approximate, approximate.Precision);
        Assert.All([exact, day, approximate], f => Assert.Equal(DateTimeKind.Unspecified, f.OccurredAt.Kind));
    }

    [Fact]
    public async Task Create_RejectsAnEmptyOrTooLongTitle()
    {
        await Assert.ThrowsAsync<DomainValidationException>(() => _service.CreateAsync(Draft("  "), Ct));
        await Assert.ThrowsAsync<DomainValidationException>(() => _service.CreateAsync(Draft(new string('t', 201)), Ct));
    }

    [Fact]
    public async Task Create_AcceptsADescriptionOf500000Characters_AndRejectsMore()
    {
        await _service.CreateAsync(Draft("T") with { Description = new string('c', 500_000) }, Ct);

        await Assert.ThrowsAsync<DomainValidationException>(() => _service.CreateAsync(Draft("T") with { Description = new string('c', 500_001) }, Ct));
    }

    [Theory]
    [InlineData(1899)]
    [InlineData(2201)]
    public async Task Create_RejectsAYearOutsideTheRange(int year)
    {
        await Assert.ThrowsAsync<DomainValidationException>(
            () => _service.CreateAsync(Draft("T") with { OccurredAt = new DateTime(year, 6, 1) }, Ct));
    }

    [Fact]
    public async Task Create_RejectsAnUnknownTopic()
    {
        DomainValidationException error = await Assert.ThrowsAsync<DomainValidationException>(
            () => _service.CreateAsync(new FollowUpDraft { TopicId = Guid.NewGuid(), OccurredAt = When, Title = "T" }, Ct));

        Assert.Equal(["The topic does not exist."], error.Errors);
    }

    [Fact]
    public async Task Update_ReplacesFields_MovesTopic_AndRaisesUpdated()
    {
        Topic other = Entities.Topic(_project.Id, "Training", sortOrder: 1);
        await _store.Topics.InsertAsync(other, Ct);
        FollowUp followUp = await _service.CreateAsync(Draft("T"), Ct);
        _time.Advance(TimeSpan.FromHours(2));
        _notifier.Clear();

        FollowUp updated = await _service.UpdateAsync(
            followUp.Id,
            new FollowUpDraft { TopicId = other.Id, OccurredAt = new DateTime(2026, 11, 3, 9, 15, 0), Precision = FollowUpDatePrecision.Approximate, Title = "New", Description = "Body" },
            Ct);

        Assert.Equal(other.Id, updated.TopicId);
        Assert.Equal(new DateTime(2026, 11, 3), updated.OccurredAt);
        Assert.Equal(FollowUpDatePrecision.Approximate, updated.Precision);
        Assert.Equal("New", updated.Title);
        Assert.Equal("Body", updated.Description);
        Assert.Equal(Start, updated.CreatedAt);
        Assert.Equal(Start.AddHours(2), updated.UpdatedAt);
        Assert.Equal([(DataEntityKind.FollowUp, DataChangeKind.Updated, followUp.Id)], _notifier.Events);
    }

    [Fact]
    public async Task Create_And_Update_StoreTheKind()
    {
        FollowUp followUp = await _service.CreateAsync(Draft("Visit") with { Kind = ActivityKind.ClientVisit }, Ct);
        Assert.Equal(ActivityKind.ClientVisit, followUp.Kind);
        Assert.Equal(ActivityKind.General, (await _service.CreateAsync(Draft("T"), Ct)).Kind);

        FollowUp updated = await _service.UpdateAsync(followUp.Id, Draft("Decided") with { Kind = ActivityKind.Decision }, Ct);

        Assert.Equal(ActivityKind.Decision, updated.Kind);
        Assert.Equal(ActivityKind.Decision, (await _service.GetAsync(followUp.Id, Ct))!.Kind);
    }

    [Fact]
    public async Task Create_And_Update_RejectAnUnknownKind()
    {
        DomainValidationException created = await Assert.ThrowsAsync<DomainValidationException>(
            () => _service.CreateAsync(Draft("T") with { Kind = (ActivityKind)999 }, Ct));
        FollowUp followUp = await _service.CreateAsync(Draft("T"), Ct);
        DomainValidationException updated = await Assert.ThrowsAsync<DomainValidationException>(
            () => _service.UpdateAsync(followUp.Id, Draft("T") with { Kind = (ActivityKind)999 }, Ct));

        Assert.Contains("The kind is not valid.", created.Message, StringComparison.Ordinal);
        Assert.Contains("The kind is not valid.", updated.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task AppendDescription_KeepsTheKind()
    {
        FollowUp followUp = await _service.CreateAsync(Draft("Call") with { Kind = ActivityKind.PhoneCall }, Ct);

        FollowUp updated = await _service.AppendDescriptionAsync(followUp.Id, "More", Ct);

        Assert.Equal(ActivityKind.PhoneCall, updated.Kind);
    }

    [Fact]
    public async Task AppendDescription_AddsABlankLineThenTheText()
    {
        FollowUp followUp = await _service.CreateAsync(Draft("T") with { Description = "First\n\n" }, Ct);
        _notifier.Clear();

        FollowUp updated = await _service.AppendDescriptionAsync(followUp.Id, "Second", Ct);

        Assert.Equal("First\n\nSecond", updated.Description);
        Assert.Equal([(DataEntityKind.FollowUp, DataChangeKind.Updated, followUp.Id)], _notifier.Events);
    }

    [Fact]
    public async Task AppendDescription_ToNoDescription_IsJustTheText()
    {
        FollowUp followUp = await _service.CreateAsync(Draft("T"), Ct);

        FollowUp updated = await _service.AppendDescriptionAsync(followUp.Id, "Only", Ct);

        Assert.Equal("Only", updated.Description);
    }

    [Fact]
    public async Task AppendDescription_RejectsBlankText_AndOverflow()
    {
        FollowUp followUp = await _service.CreateAsync(Draft("T") with { Description = new string('c', 499_990) }, Ct);

        await Assert.ThrowsAsync<DomainValidationException>(() => _service.AppendDescriptionAsync(followUp.Id, "   ", Ct));
        await Assert.ThrowsAsync<DomainValidationException>(() => _service.AppendDescriptionAsync(followUp.Id, new string('x', 20), Ct));
    }

    [Fact]
    public async Task UnknownId_Throws_KeyNotFound()
    {
        Guid unknown = Guid.NewGuid();

        Assert.Null(await _service.GetAsync(unknown, Ct));
        await Assert.ThrowsAsync<KeyNotFoundException>(() => _service.UpdateAsync(unknown, Draft("T"), Ct));
        await Assert.ThrowsAsync<KeyNotFoundException>(() => _service.AppendDescriptionAsync(unknown, "x", Ct));
        await Assert.ThrowsAsync<KeyNotFoundException>(() => _service.DeleteAsync(unknown, Ct));
    }

    [Fact]
    public async Task Delete_RemovesTheFollowUp_AndRaisesDeleted()
    {
        FollowUp followUp = await _service.CreateAsync(Draft("T"), Ct);
        _notifier.Clear();

        await _service.DeleteAsync(followUp.Id, Ct);

        Assert.Null(await _service.GetAsync(followUp.Id, Ct));
        Assert.Equal([(DataEntityKind.FollowUp, DataChangeKind.Deleted, followUp.Id)], _notifier.Events);
    }

    [Fact]
    public async Task DeleteMany_WritesOnce()
    {
        FollowUp a = await _service.CreateAsync(Draft("A"), Ct);
        FollowUp b = await _service.CreateAsync(Draft("B"), Ct);
        CountingStore counting = new(_store);

        await new FollowUpService(counting, _notifier, _time, _writeLock).DeleteManyAsync([a.Id, b.Id], Ct);

        Assert.Equal(1, counting.Writes.Sum());
    }

    [Fact]
    public async Task DeleteMany_DeletesTheKnownIds_IgnoresUnknownAndDuplicates_AndCountsThem()
    {
        FollowUp a = await _service.CreateAsync(Draft("A"), Ct);
        FollowUp b = await _service.CreateAsync(Draft("B"), Ct);
        FollowUp kept = await _service.CreateAsync(Draft("Kept"), Ct);
        _notifier.Clear();

        int deleted = await _service.DeleteManyAsync([a.Id, Guid.NewGuid(), b.Id, b.Id], Ct);

        Assert.Equal(2, deleted);
        Assert.Equal([kept.Id], (await _service.GetAllAsync(cancellationToken: Ct)).Select(f => f.Id));
        Assert.Equal(
            [(DataEntityKind.FollowUp, DataChangeKind.Deleted, a.Id), (DataEntityKind.FollowUp, DataChangeKind.Deleted, b.Id)],
            _notifier.Events);
        Assert.Equal(0, await _service.DeleteManyAsync([], Ct));
        await Assert.ThrowsAsync<ArgumentNullException>(() => _service.DeleteManyAsync(null!, Ct));
    }

    [Fact]
    public async Task GetAll_OrdersNewestFirst_ThenByCreation()
    {
        await _service.CreateAsync(Draft("old") with { OccurredAt = new DateTime(2026, 1, 1, 8, 0, 0) }, Ct);
        await _service.CreateAsync(Draft("same day, first written") with { OccurredAt = new DateTime(2026, 6, 1), Precision = FollowUpDatePrecision.Day }, Ct);
        _time.Advance(TimeSpan.FromMinutes(1));
        await _service.CreateAsync(Draft("same day, written later") with { OccurredAt = new DateTime(2026, 6, 1), Precision = FollowUpDatePrecision.Approximate }, Ct);
        await _service.CreateAsync(Draft("newest") with { OccurredAt = new DateTime(2026, 6, 1, 0, 1, 0) }, Ct);

        Assert.Equal(
            ["newest", "same day, written later", "same day, first written", "old"],
            await TitlesAsync(null));
    }

    [Fact]
    public async Task GetAll_FiltersByInclusiveDateRange()
    {
        await _service.CreateAsync(Draft("before") with { OccurredAt = new DateTime(2026, 11, 30, 23, 59, 0) }, Ct);
        await _service.CreateAsync(Draft("first day") with { OccurredAt = new DateTime(2026, 12, 1, 0, 0, 0) }, Ct);
        await _service.CreateAsync(Draft("last day") with { OccurredAt = new DateTime(2026, 12, 10, 23, 59, 0) }, Ct);
        await _service.CreateAsync(Draft("after") with { OccurredAt = new DateTime(2026, 12, 11, 0, 0, 0) }, Ct);

        Assert.Equal(["last day", "first day"], await TitlesAsync(new FollowUpQuery { From = new DateOnly(2026, 12, 1), To = new DateOnly(2026, 12, 10) }));
        Assert.Equal(["after", "last day"], await TitlesAsync(new FollowUpQuery { From = new DateOnly(2026, 12, 10) }));
        Assert.Equal(["before"], await TitlesAsync(new FollowUpQuery { To = new DateOnly(2026, 11, 30) }));
    }

    [Fact]
    public async Task GetAll_SearchesTitleAndDescription_IgnoringCase()
    {
        await _service.CreateAsync(Draft("Budget review"), Ct);
        await _service.CreateAsync(Draft("Call") with { Description = "We discussed the BUDGET." }, Ct);
        await _service.CreateAsync(Draft("Unrelated"), Ct);

        Assert.Equal(2, (await TitlesAsync(new FollowUpQuery { Search = "budget" })).Count);
        Assert.Empty(await TitlesAsync(new FollowUpQuery { Search = "nothing" }));
    }

    [Fact]
    public async Task GetAll_FiltersByProjectAndTopic_AndHidesArchivedParents()
    {
        Topic archived = Entities.Topic(_project.Id, "Archived", sortOrder: 1, isArchived: true);
        Project other = Entities.Project("Web", sortOrder: 1);
        Topic otherTopic = Entities.Topic(other.Id, "Design");
        await _store.Topics.InsertAsync(archived, Ct);
        await _store.Projects.InsertAsync(other, Ct);
        await _store.Topics.InsertAsync(otherTopic, Ct);
        await _service.CreateAsync(Draft("here"), Ct);
        await _service.CreateAsync(new FollowUpDraft { TopicId = archived.Id, OccurredAt = When, Title = "hidden" }, Ct);
        await _service.CreateAsync(new FollowUpDraft { TopicId = otherTopic.Id, OccurredAt = When, Title = "elsewhere" }, Ct);

        Assert.Equal(["here"], await TitlesAsync(new FollowUpQuery { ProjectId = _project.Id }));
        Assert.Equal(2, (await TitlesAsync(new FollowUpQuery { ProjectId = _project.Id, IncludeArchived = true })).Count);
        Assert.Equal(["hidden"], await TitlesAsync(new FollowUpQuery { TopicId = archived.Id }));
        Assert.Equal(["elsewhere"], await TitlesAsync(new FollowUpQuery { TopicId = otherTopic.Id }));
        Assert.Equal(2, (await TitlesAsync(null)).Count);
    }

    private FollowUpDraft Draft(string title) => new() { TopicId = _topic.Id, OccurredAt = When, Title = title };

    private async Task<IReadOnlyList<string>> TitlesAsync(FollowUpQuery? query)
        => [.. (await _service.GetAllAsync(query, Ct)).Select(f => f.Title)];
}

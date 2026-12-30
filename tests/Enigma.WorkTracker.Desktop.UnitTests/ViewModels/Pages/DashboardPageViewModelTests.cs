using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Enigma.WorkTracker.Core.Domain;
using Enigma.WorkTracker.Core.Reminders;
using Enigma.WorkTracker.Core.Services;
using Enigma.WorkTracker.Core.Storage;
using Enigma.WorkTracker.Core.UnitTests.Fakes;
using Enigma.WorkTracker.Desktop.Navigation;
using Enigma.WorkTracker.Desktop.Services;
using Enigma.WorkTracker.Desktop.UnitTests.Fakes;
using Enigma.WorkTracker.Desktop.ViewModels.Dashboard;
using Enigma.WorkTracker.Desktop.ViewModels.Pages;
using Xunit;

namespace Enigma.WorkTracker.Desktop.UnitTests.ViewModels.Pages;

/// <summary>The page over the real reminder engine: two projects, ERP (Late, Blocked) and Web (Today).</summary>
public sealed class DashboardPageViewModelTests : IAsyncLifetime
{
    private readonly TestWorkspace _data = new();
    private readonly FakeAppSettingsStore _settings = new();
    private readonly QueuedDispatcher _dispatcher = new();
    private readonly RecordingFeedback _feedback = new();
    private readonly FakePageNavigator _navigator = new();
    private readonly AssistantLauncher _assistant = new();
    private ReminderInvalidation? _invalidation;

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync()
    {
        DateOnly today = new(2026, 12, 29);
        Guid invoices = await AddTopicAsync("ERP", "Invoices");
        await AddTaskAsync(invoices, "Late", task => task with { DueDate = today.AddDays(-3), Tags = ["money"] });
        await AddTaskAsync(invoices, "Blocked", task => task with { Status = TaskItemStatus.Blocked });
        await AddTaskAsync(await AddTopicAsync("Web", "Site"), "Today", task => task with { DueDate = today });
    }

    public ValueTask DisposeAsync()
    {
        _invalidation?.Dispose();
        _data.Dispose();
        return ValueTask.CompletedTask;
    }

    [Fact]
    public async Task ALoad_CountsAndGroupsTheReminders()
    {
        DashboardPageViewModel page = Create();
        Assert.False(page.IsEmpty);

        await page.OnAppearingAsync();

        Assert.Equal((1, 1, 0, 1), (page.OverdueCount, page.DueTodayCount, page.DueSoonCount, page.BlockedCount));
        Assert.Equal((true, true, false, false), (page.HasReminders, page.HasOverdue, page.IsEmpty, page.HasFilter));
        Assert.Equal(["Blocked", "Late", "Today"], Titles(page));
        Assert.NotEmpty(page.TodayText);
        Assert.Equal(["All projects", "ERP", "Web"], page.ProjectOptions.Select(option => option.Label));
        Assert.Equal(["All tags", "money"], page.TagOptions.Select(option => option.Label));
    }

    [Fact]
    public async Task AFilter_NarrowsTheList_AndCanBeCleared()
    {
        DashboardPageViewModel page = Create();
        await page.OnAppearingAsync();
        Assert.False(page.IsTopicFilterEnabled);

        page.SelectedProject = page.ProjectOptions.Single(option => option.Label == "ERP");
        Assert.Equal(["Blocked", "Late"], Titles(page));
        Assert.Equal(["All topics", "Invoices"], page.TopicOptions.Select(option => option.Label));
        Assert.True(page.IsTopicFilterEnabled);

        page.SelectedTag = page.TagOptions.Single(option => option.Label == "money");
        Assert.Equal(["Late"], Titles(page));

        page.SelectedProject = page.ProjectOptions.Single(option => option.Label == "Web");
        Assert.Equal((true, false, 0), (page.ShowsNoMatch, page.IsEmpty, page.Groups.Count));

        page.ClearFiltersCommand.Execute(null);
        Assert.Equal(["Blocked", "Late", "Today"], Titles(page));
        Assert.False(page.HasFilter);
    }

    [Fact]
    public async Task ADataChange_ReloadsTheVisiblePage_AndKeepsTheFilter()
    {
        DashboardPageViewModel page = Create();
        await page.OnAppearingAsync();
        page.SelectedProject = page.ProjectOptions.Single(option => option.Label == "ERP");

        await _data.Tasks.SetStatusAsync(await IdOfAsync("Late"), TaskItemStatus.Done, Ct);
        _dispatcher.Run();
        Assert.Equal(["Blocked"], Titles(page));

        await page.OnDisappearingAsync();
        await _data.Tasks.SetStatusAsync(await IdOfAsync("Blocked"), TaskItemStatus.Done, Ct);
        _dispatcher.Run();
        Assert.Equal(["Blocked"], Titles(page));

        await page.OnAppearingAsync();
        Assert.Equal(["Today"], Titles(page));
        Assert.Equal("All projects", page.SelectedProject?.Label);
    }

    [Fact]
    public async Task AReload_TouchesOnlyTheRowsThatChanged()
    {
        DashboardPageViewModel page = Create();
        await page.OnAppearingAsync();
        ReminderItemViewModel late = Items(page).Single(item => item.Title == "Late");
        List<string> events = [];
        foreach ((string name, INotifyCollectionChanged list) in (IEnumerable<(string, INotifyCollectionChanged)>)
            [("groups", page.Groups), ("projects", page.ProjectOptions), ("topics", page.TopicOptions), ("tags", page.TagOptions), .. page.Groups.Select(group => (group.Header, (INotifyCollectionChanged)group.Items))])
        {
            list.CollectionChanged += (_, e) => events.Add($"{name} {e.Action}");
        }

        late.PropertyChanged += (_, _) => events.Add("Late");

        await page.RefreshCommand.ExecuteAsync(null);
        Assert.Empty(events);

        TaskItem task = (await _data.Tasks.GetAsync(late.Reminder.TaskId, Ct))!;
        await _data.Tasks.UpdateAsync(task.Id, new TaskDraft { TopicId = task.TopicId, Title = "Later", DueDate = task.DueDate, Tags = task.Tags }, Ct);
        await page.RefreshCommand.ExecuteAsync(null);
        Assert.Equal(["Late"], events);
        Assert.Equal("Later", late.Title);
        Assert.Same(late, Items(page).Single(item => item.Title == "Later"));

        events.Clear();
        await _data.Tasks.SetStatusAsync(task.Id, TaskItemStatus.Done, Ct);
        await page.RefreshCommand.ExecuteAsync(null);
        Assert.DoesNotContain(events, change => !change.EndsWith("Remove", StringComparison.Ordinal));
        Assert.Equal(["Blocked", "Today"], Titles(page));
    }

    [Fact]
    public async Task LeavingThePage_StopsItsLoad_WithoutAWord_AndTheListStays()
    {
        FailingReminders reminders = new(new ReminderService(_data.Store, _settings, _data.Time));
        DashboardPageViewModel page = Create(reminders);
        await page.OnAppearingAsync();

        reminders.Waits = true;
        Task reloading = page.RefreshCommand.ExecuteAsync(null);
        Assert.False(reloading.IsCompleted);
        await page.OnDisappearingAsync();
        await reloading;
        await page.OnDisappearingAsync();

        Assert.Empty(_feedback.Shown);
        Assert.Equal(["Blocked", "Late", "Today"], Titles(page));
    }

    [Fact]
    public async Task ALoadThatFails_IsShown_AndTheListStays()
    {
        FailingReminders reminders = new(new ReminderService(_data.Store, _settings, _data.Time));
        DashboardPageViewModel page = Create(reminders);
        await page.OnAppearingAsync();

        reminders.Failure = new StorageException("disk full");
        await page.RefreshCommand.ExecuteAsync(null);

        Assert.Equal([("Error", "The reminders could not be loaded: disk full")], _feedback.Shown);
        Assert.Equal(["Blocked", "Late", "Today"], Titles(page));
    }

    [Fact]
    public async Task ARemindersCommands_OpenItsTaskOrTopic_OrCompleteIt()
    {
        DashboardPageViewModel page = Create();
        await page.OnAppearingAsync();
        ReminderItemViewModel late = Items(page).Single(item => item.Title == "Late");

        await late.OpenCommand.ExecuteAsync(null);
        late.OpenTopicCommand.Execute(null);
        Assert.Equal(["TaskEditor", "Topic"], _navigator.Visited);

        await late.CompleteCommand.ExecuteAsync(null);
        _dispatcher.Run();
        Assert.Equal([("Success", "Task marked as done.")], _feedback.Shown);
        Assert.Equal(["Blocked", "Today"], Titles(page));
    }

    [Fact]
    public void AskingTheAssistant_SuggestsAPrompt()
    {
        string? prompt = null;
        _assistant.Requested += (_, suggested) => prompt = suggested;

        Create().AskAssistantCommand.Execute(null);

        Assert.Equal("What should I focus on today?", prompt);
    }

    [Fact]
    public async Task ATaskThatCannotBeCompleted_IsShown()
    {
        DashboardPageViewModel page = Create();
        await page.OnAppearingAsync();
        ReminderItemViewModel late = Items(page).Single(item => item.Title == "Late");
        await _data.Tasks.DeleteAsync(late.Reminder.TaskId, Ct);

        await late.CompleteCommand.ExecuteAsync(null);

        Assert.StartsWith("The task could not be completed: ", Assert.Single(_feedback.Shown).Message, StringComparison.Ordinal);
    }

    private static IEnumerable<ReminderItemViewModel> Items(DashboardPageViewModel page) => page.Groups.SelectMany(group => group.Items);

    private static IEnumerable<string> Titles(DashboardPageViewModel page) => Items(page).Select(item => item.Title).Order(StringComparer.Ordinal);

    private DashboardPageViewModel Create(IReminderService? reminders = null)
    {
        _invalidation = new ReminderInvalidation(_data.Notifier, _settings, _dispatcher, new UiTimerFactory(new ManualTimeProvider(), _dispatcher));
        ReminderFeed feed = new(reminders ?? new ReminderService(_data.Store, _settings, _data.Time), _data.Tasks, _invalidation, _data.Time);
        return new DashboardPageViewModel(feed, _navigator, _assistant, _feedback);
    }

    private async Task<Guid> AddTopicAsync(string project, string topic)
    {
        Guid projectId = (await _data.Projects.CreateAsync(new ProjectDraft { Name = project }, Ct)).Id;
        return (await _data.Topics.CreateAsync(new TopicDraft { ProjectId = projectId, Name = topic }, Ct)).Id;
    }

    private Task AddTaskAsync(Guid topicId, string title, Func<TaskDraft, TaskDraft> with)
        => _data.Tasks.CreateAsync(with(new TaskDraft { TopicId = topicId, Title = title }), Ct);

    private async Task<Guid> IdOfAsync(string title) => (await _data.Tasks.GetAllAsync(cancellationToken: Ct)).Single(task => task.Title == title).Id;

    private sealed class FailingReminders(IReminderService inner) : IReminderService
    {
        public Exception? Failure { get; set; }

        /// <summary>Whether a load waits until it is cancelled.</summary>
        public bool Waits { get; set; }

        public async Task<IReadOnlyList<Reminder>> GetRemindersAsync(ReminderFilter? filter = null, CancellationToken cancellationToken = default)
        {
            if (Waits)
            {
                await Task.Delay(Timeout.Infinite, cancellationToken);
            }

            return Failure is { } failure ? throw failure : await inner.GetRemindersAsync(filter, cancellationToken);
        }
    }
}

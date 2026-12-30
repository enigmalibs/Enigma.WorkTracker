using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Enigma.WorkTracker.Core.Domain;
using Enigma.WorkTracker.Core.Services;
using Enigma.WorkTracker.Core.UnitTests.Fakes;
using Enigma.WorkTracker.Desktop.UnitTests.Fakes;
using Enigma.WorkTracker.Desktop.ViewModels.Tasks;
using Xunit;

namespace Enigma.WorkTracker.Desktop.UnitTests.ViewModels.Tasks;

public sealed class TaskEditorViewModelTests : IAsyncLifetime
{
    private readonly TestWorkspace _workspace = new();
    private readonly Project _project = Entities.Project("ERP");
    private readonly Topic _topic;
    private readonly TaskItem _task;

    public TaskEditorViewModelTests()
    {
        _topic = Entities.Topic(_project.Id, "Invoices");
        _task = Entities.Task(_topic.Id, "Fix rounding", TaskItemStatus.InProgress) with
        {
            Description = "Notes",
            Priority = TaskPriority.High,
            Kind = ActivityKind.Bug,
            Requester = "Accounting",
            DueDate = new DateOnly(2027, 1, 5),
            Tags = ["money", "urgent"],
        };
    }

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync()
    {
        await _workspace.Store.Projects.InsertAsync(_project, Ct);
        await _workspace.Store.Topics.InsertAsync(_topic, Ct);
        await _workspace.Store.Tasks.InsertAsync(_task, Ct);
    }

    public ValueTask DisposeAsync()
    {
        _workspace.Dispose();
        return ValueTask.CompletedTask;
    }

    private async Task<TaskEditorViewModel> OpenAsync(TaskItem? existing)
    {
        TaskEditorViewModel form = new(_workspace.Workspace, _workspace.Tasks);
        await form.InitializeAsync(existing, _topic.Id, Ct);
        return form;
    }

    [Fact]
    public async Task ANewTask_StartsInItsTopic_WithTheDefaults()
    {
        TaskEditorViewModel form = await OpenAsync(null);

        Assert.False(form.IsExisting);
        Assert.False(form.HasErrors);
        Assert.False(form.IsValid);
        form.Title = "New";
        Assert.True(form.IsValid);
        TaskDraft draft = form.ToDraft();
        Assert.Equal((_topic.Id, TaskItemStatus.Todo, TaskPriority.Normal, ActivityKind.General), (draft.TopicId, draft.Status, draft.Priority, draft.Kind));
        Assert.Null(draft.Description);
        Assert.Null(draft.Requester);
        Assert.Null(draft.DueDate);
    }

    [Fact]
    public async Task AnExistingTask_ComesBackUnchanged()
    {
        TaskEditorViewModel form = await OpenAsync(_task);

        Assert.True(form.IsExisting);
        await _workspace.Tasks.UpdateAsync(_task.Id, form.ToDraft(), Ct);
        TaskItem? saved = await _workspace.Store.Tasks.GetAsync(_task.Id, Ct);
        Assert.NotNull(saved);
        Assert.Equal(
            (_task.Title, _task.Description, _task.Status, _task.Priority, _task.Kind, _task.Requester, _task.DueDate),
            (saved.Title, saved.Description, saved.Status, saved.Priority, saved.Kind, saved.Requester, saved.DueDate));
        Assert.Equal(_task.Tags, saved.Tags);
    }

    [Fact]
    public async Task TheTitle_HasALimit()
    {
        TaskEditorViewModel form = await OpenAsync(null);

        form.Title = new string('t', 200);
        Assert.True(form.IsValid);
        form.Title += "t";
        Assert.False(form.IsValid);
    }

    [Fact]
    public async Task ATagSuggestion_TogglesTheText_WhateverItsCase()
    {
        TaskEditorViewModel form = await OpenAsync(null);
        TagSuggestionViewModel money = form.TagSuggestions.Single(suggestion => suggestion.Tag == "money");

        money.ToggleCommand.Execute(null);
        Assert.Equal("money", form.TagsText);
        Assert.True(money.IsChosen);

        form.TagsText = "Other, MONEY";
        Assert.True(money.IsChosen);
        money.ToggleCommand.Execute(null);
        Assert.Equal("Other", form.TagsText);
        Assert.False(money.IsChosen);
    }

    [Fact]
    public async Task ClearedChoices_KeepAKind_AndClearTheDate()
    {
        TaskEditorViewModel form = await OpenAsync(_task);

        form.SelectedKind = null;
        form.ClearDueDateCommand.Execute(null);

        Assert.Equal(ActivityKind.Bug, form.SelectedKind?.Kind);
        Assert.Null(form.ToDraft().DueDate);
    }
}

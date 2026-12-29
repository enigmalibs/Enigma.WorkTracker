using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Enigma.WorkTracker.Core.Domain;
using Enigma.WorkTracker.Core.Services;
using Enigma.WorkTracker.Desktop.Navigation;
using Enigma.WorkTracker.Desktop.ViewModels.Tasks;
using Enigma.WorkTracker.Desktop.ViewModels.Pages;
using Xunit;

namespace Enigma.WorkTracker.Desktop.UnitTests.ViewModels.Pages;

public sealed class TaskEditorPageViewModelTests : EditorPageTests<TaskEditorPageViewModel, TaskEditorViewModel, TaskItem>
{
    public TaskEditorPageViewModelTests()
        : base("task")
    {
    }

    [Fact]
    public async Task ATaskOpenedFromTheDashboard_ReturnsThere()
    {
        TaskEditorPageViewModel page = CreatePage();
        await page.LoadAsync(new TaskEditorRequest(TopicId, null, EditorOrigin.Dashboard), TestContext.Current.CancellationToken);

        page.CancelCommand.Execute(null);

        Assert.Equal(["Return:Dashboard"], Navigator.Visited);
    }

    protected override TaskEditorPageViewModel CreatePage() => new(new TaskEditorViewModel(Data.Workspace, Data.Tasks), Data.Tasks, Navigator, Feedback);

    protected override Task<bool> LoadAsync(TaskEditorPageViewModel page, Guid? id)
        => page.LoadAsync(new TaskEditorRequest(TopicId, id, EditorOrigin.Topic), TestContext.Current.CancellationToken);

    protected override void SetTitle(TaskEditorViewModel form, string title) => form.Title = title;

    protected override async Task<Guid> AddAsync(string title)
        => (await Data.Tasks.CreateAsync(new TaskDraft { TopicId = TopicId, Title = title }, TestContext.Current.CancellationToken)).Id;

    protected override Task RemoveAsync(Guid id) => Data.Tasks.DeleteAsync(id, TestContext.Current.CancellationToken);

    protected override async Task<IReadOnlyList<string>> TitlesAsync()
        => [.. (await Data.Tasks.GetAllAsync(cancellationToken: TestContext.Current.CancellationToken)).Select(item => item.Title)];
}

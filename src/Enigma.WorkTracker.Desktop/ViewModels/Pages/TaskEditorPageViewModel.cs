using System;
using System.Threading;
using System.Threading.Tasks;
using Enigma.WorkTracker.Core.Domain;
using Enigma.WorkTracker.Core.Services;
using Enigma.WorkTracker.Desktop.Navigation;
using Enigma.WorkTracker.Desktop.Services;
using Enigma.WorkTracker.Desktop.ViewModels.Tasks;

namespace Enigma.WorkTracker.Desktop.ViewModels.Pages;

/// <summary>The task editor page; it returns to the topic page or to the Dashboard.</summary>
public sealed class TaskEditorPageViewModel : EditorPageViewModel<TaskEditorViewModel, TaskItem>
{
    private readonly ITaskService _tasks;

    public TaskEditorPageViewModel(TaskEditorViewModel form, ITaskService tasks, IPageNavigator navigator, IUserFeedback feedback)
        : base(form, "task", navigator, feedback)
        => _tasks = tasks;

    /// <summary>
    /// Loads the task, or starts a new one, before the page is shown. Reports why and returns
    /// <see langword="false"/> when the task cannot be opened. Never navigates.
    /// </summary>
    public Task<bool> LoadAsync(TaskEditorRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        return LoadAsync(request.TopicId, request.TaskId, request.Origin, cancellationToken);
    }

    protected override Task<TaskItem?> GetAsync(Guid id, CancellationToken cancellationToken) => _tasks.GetAsync(id, cancellationToken);

    protected override Task InitializeFormAsync(TaskItem? existing, Guid topicId, CancellationToken cancellationToken)
        => Form.InitializeAsync(existing, topicId, cancellationToken);

    protected override string TitleOf(TaskItem item) => item.Title;

    protected override Task CreateAsync() => _tasks.CreateAsync(Form.ToDraft());

    protected override Task UpdateAsync(Guid id) => _tasks.UpdateAsync(id, Form.ToDraft());

    protected override Task DeleteAsync(Guid id) => _tasks.DeleteAsync(id);
}

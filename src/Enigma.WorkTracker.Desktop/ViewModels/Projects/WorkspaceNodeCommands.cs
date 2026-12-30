using System;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.Input;
using Enigma.WorkTracker.Desktop.Navigation;
using Enigma.WorkTracker.Desktop.Services;

namespace Enigma.WorkTracker.Desktop.ViewModels.Projects;

/// <summary>
/// What can be done to the projects and topics listed on the Projects page. All but <see cref="NewProject"/> take
/// the row as their parameter: a row's menu lives in a popup, outside the page's visual tree, so the rows carry
/// the commands rather than look them up.
/// </summary>
public sealed class WorkspaceNodeCommands
{
    private readonly IWorkspaceEditor _editor;
    private readonly IPageNavigator _navigator;
    private readonly IUserFeedback _feedback;

    public WorkspaceNodeCommands(IWorkspaceEditor editor, IPageNavigator navigator, IUserFeedback feedback)
    {
        _editor = editor;
        _navigator = navigator;
        _feedback = feedback;

        NewProject = new AsyncRelayCommand(async () => OnCreated(await _editor.CreateProjectAsync()));
        NewTopic = new AsyncRelayCommand<WorkspaceNodeViewModel?>(OnNewTopicAsync);
        Edit = Command(node => node.EditAsync(_editor));
        ToggleArchived = Command(node => node.ToggleArchivedAsync(_editor));
        MoveUp = Command(node => node.MoveAsync(_editor, -1));
        MoveDown = Command(node => node.MoveAsync(_editor, 1));
        Delete = Command(node => node.DeleteAsync(_editor));
        Open = new RelayCommand<WorkspaceNodeViewModel?>(OnOpen);
    }

    /// <summary>Raised when a command changed something, with the id of the project or topic it created, if any.</summary>
    public event EventHandler<Guid?>? Changed;

    public AsyncRelayCommand NewProject { get; }

    /// <summary>A new topic in the given row's project: the project itself, or the topic's project.</summary>
    public AsyncRelayCommand<WorkspaceNodeViewModel?> NewTopic { get; }

    public AsyncRelayCommand<WorkspaceNodeViewModel?> Edit { get; }

    public AsyncRelayCommand<WorkspaceNodeViewModel?> ToggleArchived { get; }

    public AsyncRelayCommand<WorkspaceNodeViewModel?> MoveUp { get; }

    public AsyncRelayCommand<WorkspaceNodeViewModel?> MoveDown { get; }

    public AsyncRelayCommand<WorkspaceNodeViewModel?> Delete { get; }

    /// <summary>Goes to the page of the given topic; a project has none.</summary>
    public RelayCommand<WorkspaceNodeViewModel?> Open { get; }

    /// <summary>
    /// Moves a dragged project among the projects, or a dragged topic among its project's topics, into the gap
    /// <paramref name="slot"/> of the rows shown: 0 is before the first, the row count after the last.
    /// </summary>
    public void MoveToSlot(WorkspaceNodeViewModel node, int slot)
    {
        ArgumentNullException.ThrowIfNull(node);
        RunAsync(node.MoveToSlotAsync(_editor, slot)).Observe(_feedback, "The move could not be completed");
    }

    private AsyncRelayCommand<WorkspaceNodeViewModel?> Command(Func<WorkspaceNodeViewModel, Task<bool>> change)
        => new(node => node is null ? Task.CompletedTask : RunAsync(change(node)));

    private async Task RunAsync(Task<bool> change)
    {
        if (await change)
        {
            Changed?.Invoke(this, null);
        }
    }

    private async Task OnNewTopicAsync(WorkspaceNodeViewModel? node)
    {
        if (node is not null)
        {
            OnCreated(await _editor.CreateTopicAsync(node.ProjectId));
        }
    }

    private void OnCreated(Guid? id)
    {
        if (id is not null)
        {
            Changed?.Invoke(this, id);
        }
    }

    private void OnOpen(WorkspaceNodeViewModel? node)
    {
        if (node is TopicNodeViewModel topic)
        {
            _navigator.OpenTopic(topic.Id);
        }
    }
}

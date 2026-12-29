using System;
using System.Threading.Tasks;
using Enigma.WorkTracker.Core.Services;
using Enigma.WorkTracker.Desktop.Presentation;
using Enigma.WorkTracker.Desktop.Services;

namespace Enigma.WorkTracker.Desktop.ViewModels.Projects;

/// <summary>A topic row of a project tile.</summary>
public sealed class TopicNodeViewModel : WorkspaceNodeViewModel
{
    public TopicNodeViewModel(TopicOverview overview, Guid projectId, WorkspaceSiblings siblings, WorkspaceNodeCommands commands)
        : base(siblings, commands)
    {
        Overview = overview;
        ProjectId = projectId;
    }

    public TopicOverview Overview { get; private set; }

    public override Guid ProjectId { get; }

    public override WorkspaceNodeLevel Level => WorkspaceNodeLevel.Topic;

    public override string GhostTemplateKey => "TopicRow";

    public override Guid Id => Overview.Topic.Id;

    public override string Name => Overview.Topic.Name;

    public override bool IsArchived => Overview.Topic.IsArchived;

    public override int OpenTasks => Overview.OpenTasks;

    public int FollowUps => Overview.FollowUps;

    /// <summary>"3 open tasks".</summary>
    public string OpenTasksText => Quantity.Of(OpenTasks, "open task");

    /// <summary>"5 follow-ups".</summary>
    public string FollowUpsText => Quantity.Of(FollowUps, "follow-up");

    /// <summary>"3 open tasks · 5 follow-ups", the topic card's description.</summary>
    public string SummaryText => $"{OpenTasksText} · {FollowUpsText}";

    /// <summary>"Topic Design, 3 open tasks, 5 follow-ups", for screen readers.</summary>
    public string AutomationName => $"Topic {DisplayName}, {OpenTasksText}, {FollowUpsText}";

    /// <summary>Takes what a reload read.</summary>
    public void Update(TopicOverview overview, WorkspaceSiblings siblings)
    {
        Siblings = siblings;
        if (overview != Overview)
        {
            Overview = overview;

            // Every text of the row comes from it.
            OnPropertyChanged(string.Empty);
        }
    }

    public override Task<bool> EditAsync(IWorkspaceEditor editor)
    {
        ArgumentNullException.ThrowIfNull(editor);
        return editor.EditTopicAsync(Id);
    }

    public override Task<bool> ToggleArchivedAsync(IWorkspaceEditor editor)
    {
        ArgumentNullException.ThrowIfNull(editor);
        return editor.SetTopicArchivedAsync(Id, !IsArchived);
    }

    public override Task<bool> MoveAsync(IWorkspaceEditor editor, int offset)
    {
        ArgumentNullException.ThrowIfNull(editor);
        return editor.MoveTopicAsync(Id, offset);
    }

    public override Task<bool> DeleteAsync(IWorkspaceEditor editor)
    {
        ArgumentNullException.ThrowIfNull(editor);
        return editor.DeleteTopicAsync(Overview);
    }
}

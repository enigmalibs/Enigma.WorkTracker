using System;
using System.Globalization;
using Enigma.WorkTracker.Core.Services;

namespace Enigma.WorkTracker.Desktop.ViewModels.Projects;

/// <summary>A topic row of a project tile.</summary>
public sealed class TopicNodeViewModel : WorkspaceNodeViewModel
{
    public TopicNodeViewModel(TopicOverview overview, Guid projectId, string projectName, WorkspaceNodeCommands commands)
        : base(commands)
    {
        Overview = overview;
        ProjectId = projectId;
        ProjectName = projectName;
    }

    public TopicOverview Overview { get; }

    public Guid ProjectId { get; }

    public string ProjectName { get; }

    public override Guid Id => Overview.Topic.Id;

    public override string Name => Overview.Topic.Name;

    public override bool IsArchived => Overview.Topic.IsArchived;

    public override int OpenTasks => Overview.OpenTasks;

    public int FollowUps => Overview.FollowUps;

    /// <summary>"3 open tasks".</summary>
    public string OpenTasksText => string.Create(CultureInfo.CurrentCulture, $"{OpenTasks} open {(OpenTasks == 1 ? "task" : "tasks")}");

    /// <summary>"5 follow-ups".</summary>
    public string FollowUpsText => string.Create(CultureInfo.CurrentCulture, $"{FollowUps} {(FollowUps == 1 ? "follow-up" : "follow-ups")}");

    /// <summary>"3 open tasks · 5 follow-ups", the topic card's description.</summary>
    public string SummaryText => $"{OpenTasksText} · {FollowUpsText}";

    /// <summary>"Topic Design, 3 open tasks, 5 follow-ups", for screen readers.</summary>
    public string AutomationName => $"Topic {DisplayName}, {OpenTasksText}, {FollowUpsText}";
}

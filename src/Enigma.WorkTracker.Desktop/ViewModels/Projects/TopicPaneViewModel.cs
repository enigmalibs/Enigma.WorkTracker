using System;
using System.Globalization;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using Enigma.WorkTracker.Core.Services;

namespace Enigma.WorkTracker.Desktop.ViewModels.Projects;

/// <summary>The content of the topic page.</summary>
public sealed class TopicPaneViewModel : ObservableObject
{
    public TopicPaneViewModel(TopicTasksViewModel tasks, TopicTimelineViewModel timeline, TopicLayoutViewModel layout)
    {
        Tasks = tasks;
        Timeline = timeline;
        Layout = layout;
    }

    /// <summary>"Project › Topic".</summary>
    public string Title { get; private set => SetProperty(ref field, value); } = string.Empty;

    public string? Description
    {
        get;
        private set
        {
            if (SetProperty(ref field, value))
            {
                OnPropertyChanged(nameof(HasDescription));
            }
        }
    }

    public bool HasDescription => !string.IsNullOrWhiteSpace(Description);

    /// <summary>"4 open tasks · 2 closed · 7 follow-ups".</summary>
    public string CountsText { get; private set => SetProperty(ref field, value); } = string.Empty;

    /// <summary>The tasks section.</summary>
    public TopicTasksViewModel Tasks { get; }

    /// <summary>The timeline section.</summary>
    public TopicTimelineViewModel Timeline { get; }

    /// <summary>Side by side or stacked.</summary>
    public TopicLayoutViewModel Layout { get; }

    /// <summary>Shows <paramref name="topic"/> of <paramref name="project"/> and loads its tasks and timeline.</summary>
    public Task ShowAsync(ProjectOverview project, TopicOverview topic)
    {
        ArgumentNullException.ThrowIfNull(project);
        ArgumentNullException.ThrowIfNull(topic);
        Title = $"{project.Project.Name} › {topic.Topic.Name}";
        Description = topic.Topic.Description;
        CountsText = string.Create(
            CultureInfo.CurrentCulture,
            $"{topic.OpenTasks} open {Plural(topic.OpenTasks, "task")} · {topic.ClosedTasks} closed · {topic.FollowUps} {Plural(topic.FollowUps, "follow-up")}");
        return Task.WhenAll(Tasks.LoadAsync(topic.Topic.Id), Timeline.LoadAsync(topic.Topic.Id));
    }

    private static string Plural(int count, string noun) => count == 1 ? noun : noun + "s";
}

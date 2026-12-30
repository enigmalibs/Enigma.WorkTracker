using System;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using Enigma.WorkTracker.Core.Services;
using Enigma.WorkTracker.Desktop.Presentation;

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

    /// <summary>Shows the topic of <paramref name="found"/> and loads its tasks and timeline.</summary>
    public Task ShowAsync(TopicInProject found, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(found);
        TopicOverview topic = found.Topic;
        Title = $"{found.Project.Name} › {topic.Topic.Name}";
        Description = topic.Topic.Description;
        CountsText = string.Create(
            CultureInfo.CurrentCulture,
            $"{Quantity.Of(topic.OpenTasks, "open task")} · {topic.ClosedTasks} closed · {Quantity.Of(topic.FollowUps, "follow-up")}");
        return Task.WhenAll(Tasks.LoadAsync(topic.Topic.Id, cancellationToken), Timeline.LoadAsync(topic.Topic.Id, cancellationToken));
    }
}

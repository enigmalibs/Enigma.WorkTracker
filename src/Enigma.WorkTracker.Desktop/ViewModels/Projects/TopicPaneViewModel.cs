using System;
using System.Globalization;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;

namespace Enigma.WorkTracker.Desktop.ViewModels.Projects;

/// <summary>The right pane of the Projects page when a topic is selected.</summary>
public sealed class TopicPaneViewModel : ObservableObject
{
    public TopicPaneViewModel(TopicTasksViewModel tasks)
    {
        Tasks = tasks;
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

    /// <summary>The Tasks tab.</summary>
    public TopicTasksViewModel Tasks { get; }

    /// <summary>Shows <paramref name="topic"/> and loads its tabs.</summary>
    public Task ShowAsync(TopicNodeViewModel topic)
    {
        ArgumentNullException.ThrowIfNull(topic);
        Title = $"{topic.ProjectName} › {topic.Name}";
        Description = topic.Overview.Topic.Description;
        CountsText = string.Create(
            CultureInfo.CurrentCulture,
            $"{topic.OpenTasks} open {Plural(topic.OpenTasks, "task")} · {topic.Overview.ClosedTasks} closed · {topic.FollowUps} {Plural(topic.FollowUps, "follow-up")}");
        return Tasks.LoadAsync(topic.Id);
    }

    private static string Plural(int count, string noun) => count == 1 ? noun : noun + "s";
}

using System;
using System.ComponentModel;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Threading;
using Enigma.WorkTracker.Desktop.ViewModels.Pages;
using Enigma.WorkTracker.Desktop.ViewModels.Tasks;

namespace Enigma.WorkTracker.Desktop.Views.Pages;

/// <summary>How the tasks and the timeline share the height when a topic opens.</summary>
internal static class TopicSplit
{
    /// <summary>The least a section is given.</summary>
    public const double MinSection = 120;

    /// <summary>The room an empty list's message needs.</summary>
    public const double EmptyList = 96;

    /// <summary>
    /// A section that needs less than half gets what it needs and the other takes the rest; two
    /// sections that both need more share the height equally.
    /// </summary>
    public static (GridLength Tasks, GridLength Timeline) Default(double tasks, double timeline, double available)
    {
        GridLength star = new(1, GridUnitType.Star);
        double half = available / 2;
        if (tasks < half && tasks <= timeline)
        {
            return (new GridLength(Math.Max(tasks, MinSection)), star);
        }

        return timeline < half ? (star, new GridLength(Math.Max(timeline, MinSection))) : (star, star);
    }

    /// <summary>The split the user dragged, as shares of the height.</summary>
    public static (GridLength Tasks, GridLength Timeline) FromRatio(double ratio)
        => (new GridLength(ratio, GridUnitType.Star), new GridLength(1 - ratio, GridUnitType.Star));
}

public partial class TopicPageView : UserControl
{
    private bool _splitApplied;
    private TopicPageViewModel? _page;

    public TopicPageView()
    {
        InitializeComponent();
        SplitGrid.SizeChanged += (_, _) => PostSplit();
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        _page = DataContext as TopicPageViewModel;
        if (_page is not null)
        {
            _page.PropertyChanged += OnPagePropertyChanged;
        }

        PostSplit();
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        // The view model is a singleton that outlives this view.
        if (_page is not null)
        {
            _page.PropertyChanged -= OnPagePropertyChanged;
            _page = null;
        }

        base.OnDetachedFromVisualTree(e);
    }

    private void OnPagePropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(TopicPageViewModel.IsLoading) or nameof(TopicPageViewModel.HasTopic))
        {
            PostSplit();
        }
    }

    // After layout: the lists' extents are known once their items are measured.
    private void PostSplit() => Dispatcher.UIThread.Post(TryApplySplit, DispatcherPriority.Loaded);

    // Once per view, so once per opening of the page: later reloads keep the split as it is.
    private void TryApplySplit()
    {
        if (_splitApplied || DataContext is not TopicPageViewModel { HasTopic: true, IsLoading: false } page)
        {
            return;
        }

        double available = SplitGrid.Bounds.Height - SectionSplitter.Bounds.Height;
        if (available <= 0)
        {
            return;
        }

        _splitApplied = true;
        (GridLength tasks, GridLength timeline) = page.SplitRatio is { } ratio
            ? TopicSplit.FromRatio(ratio)
            : TopicSplit.Default(NaturalHeight(TasksSection, TasksScroll), NaturalHeight(TimelineSection, TimelineScroll), available);
        SplitGrid.RowDefinitions[0].Height = tasks;
        SplitGrid.RowDefinitions[2].Height = timeline;
    }

    // What the section needs to show its whole list: its toolbar plus the list's full extent.
    private static double NaturalHeight(Control section, ScrollViewer scroll)
        => section.Bounds.Height - scroll.Bounds.Height + Math.Max(scroll.Extent.Height, TopicSplit.EmptyList) + 2;

    private void OnSplitterDragCompleted(object? sender, VectorEventArgs e)
    {
        double tasks = TasksSection.Bounds.Height;
        double timeline = TimelineSection.Bounds.Height;
        if (tasks + timeline > 0 && DataContext is TopicPageViewModel page)
        {
            page.SplitRatio = tasks / (tasks + timeline);
        }
    }

    // Compiled bindings have no event-to-command: a double click on a task row opens its editor from here.
    private void OnTaskRowDoubleTapped(object? sender, TappedEventArgs e)
    {
        if (sender is Control { DataContext: TaskRowViewModel row } && row.EditCommand.CanExecute(null))
        {
            row.EditCommand.Execute(null);
        }
    }
}

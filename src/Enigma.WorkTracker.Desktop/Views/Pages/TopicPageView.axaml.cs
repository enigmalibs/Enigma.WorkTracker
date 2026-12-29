using System;
using System.ComponentModel;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Enigma.Avalonia.Desktop.Controls;
using Enigma.WorkTracker.Core.Settings;
using Enigma.WorkTracker.Desktop.ViewModels.Pages;
using Enigma.WorkTracker.Desktop.ViewModels.Projects;

namespace Enigma.WorkTracker.Desktop.Views.Pages;

/// <summary>How the tasks and the timeline share the room when a topic opens.</summary>
internal static class TopicSplit
{
    /// <summary>The least height a stacked section is given.</summary>
    public const double MinSection = 120;

    /// <summary>The least width a section is given side by side: room for its toolbar's search box.</summary>
    public const double MinColumn = 280;

    /// <summary>The room an empty list's message needs.</summary>
    public const double EmptyList = 96;

    /// <summary>The share side-by-side sections start with: the two lists are as tall as the page in both columns.</summary>
    public const double SideBySideRatio = 0.5;

    /// <summary>
    /// Stacked: a section that needs less than half gets what it needs and the other takes the rest; two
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

    /// <summary>A split given as the tasks' share of the room.</summary>
    public static (GridLength Tasks, GridLength Timeline) FromRatio(double ratio)
        => (new GridLength(ratio, GridUnitType.Star), new GridLength(1 - ratio, GridUnitType.Star));
}

public partial class TopicPageView : UserControl
{
    private bool _splitApplied;
    private TopicPageViewModel? _page;
    private TopicLayoutViewModel? _layout;
    private TopicSplitOrientation _orientation;

    public TopicPageView()
    {
        InitializeComponent();
        ApplyOrientation(TopicSplitOrientation.SideBySide);
        SplitGrid.SizeChanged += (_, _) => PostSplit();
        TimelineScroll.AddHandler(PointerPressedEvent, OnTimelinePointerPressed, RoutingStrategies.Tunnel);
    }

    private bool IsSideBySide => _orientation == TopicSplitOrientation.SideBySide;

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        _page = DataContext as TopicPageViewModel;
        if (_page is not null)
        {
            _page.PropertyChanged += OnPagePropertyChanged;
            _page.Reload.PropertyChanged += OnPagePropertyChanged;
            _layout = _page.Pane.Layout;
            _layout.PropertyChanged += OnLayoutPropertyChanged;
            ApplyOrientation(_layout.Orientation);
        }

        PostSplit();
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        // The view models are singletons that outlive this view.
        if (_page is not null)
        {
            _page.PropertyChanged -= OnPagePropertyChanged;
            _page.Reload.PropertyChanged -= OnPagePropertyChanged;
            _page = null;
        }

        if (_layout is not null)
        {
            _layout.PropertyChanged -= OnLayoutPropertyChanged;
            _layout = null;
        }

        base.OnDetachedFromVisualTree(e);
    }

    private void OnPagePropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(PageReloader.IsLoading) or nameof(TopicPageViewModel.HasTopic))
        {
            PostSplit();
        }
    }

    private void OnLayoutPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(TopicLayoutViewModel.Orientation) && sender is TopicLayoutViewModel layout)
        {
            ApplyOrientation(layout.Orientation);
            PostSplit();
        }
    }

    // Lays the two sections and the bar out in columns or in rows, and has the split computed again.
    private void ApplyOrientation(TopicSplitOrientation orientation)
    {
        _orientation = orientation;
        _splitApplied = false;

        SplitGrid.RowDefinitions.Clear();
        SplitGrid.ColumnDefinitions.Clear();
        if (IsSideBySide)
        {
            SplitGrid.ColumnDefinitions.Add(new ColumnDefinition(1, GridUnitType.Star) { MinWidth = TopicSplit.MinColumn });
            SplitGrid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));
            SplitGrid.ColumnDefinitions.Add(new ColumnDefinition(1, GridUnitType.Star) { MinWidth = TopicSplit.MinColumn });
        }
        else
        {
            SplitGrid.RowDefinitions.Add(new RowDefinition(1, GridUnitType.Star) { MinHeight = TopicSplit.MinSection });
            SplitGrid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
            SplitGrid.RowDefinitions.Add(new RowDefinition(1, GridUnitType.Star) { MinHeight = TopicSplit.MinSection });
        }

        Place(TasksSection, 0);
        Place(SectionSplitter, 1);
        Place(TimelineSection, 2);

        // The bar's size, alignment and grip follow from its direction (AppStyles.axaml).
        SectionSplitter.ResizeDirection = IsSideBySide ? GridResizeDirection.Columns : GridResizeDirection.Rows;
    }

    private void Place(Control control, int index)
    {
        Grid.SetColumn(control, IsSideBySide ? index : 0);
        Grid.SetRow(control, IsSideBySide ? 0 : index);
    }

    // After layout: the lists' extents are known once their items are measured.
    private void PostSplit() => Dispatcher.UIThread.Post(TryApplySplit, DispatcherPriority.Loaded);

    // Once per view and layout, so once per opening of the page: later reloads keep the split as it is.
    private void TryApplySplit()
    {
        if (_splitApplied || DataContext is not TopicPageViewModel { HasTopic: true, Reload.IsLoading: false } page)
        {
            return;
        }

        if (IsSideBySide)
        {
            if (SplitGrid.Bounds.Width - SectionSplitter.Bounds.Width <= 0 || SplitGrid.ColumnDefinitions.Count != 3)
            {
                return;
            }

            _splitApplied = true;
            (GridLength left, GridLength right) = TopicSplit.FromRatio(page.SplitRatio ?? TopicSplit.SideBySideRatio);
            SplitGrid.ColumnDefinitions[0].Width = left;
            SplitGrid.ColumnDefinitions[2].Width = right;
            return;
        }

        double available = SplitGrid.Bounds.Height - SectionSplitter.Bounds.Height;
        if (available <= 0 || SplitGrid.RowDefinitions.Count != 3)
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

    // A timeline card toggles on any press of its header, the right button's too: that press is kept from
    // it, so a right click only opens the card's menu (raised on the release). Presses inside an expanded
    // card's content are left alone.
    private void OnTimelinePointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (e.GetCurrentPoint(this).Properties.IsLeftButtonPressed || e.Source is not Visual source)
        {
            return;
        }

        SettingsCardExpander? card = source as SettingsCardExpander ?? source.FindAncestorOfType<SettingsCardExpander>();
        if (card is null || (card.Content is Visual content && (ReferenceEquals(content, source) || content.IsVisualAncestorOf(source))))
        {
            return;
        }

        e.Handled = true;
    }

    private void OnSplitterDragCompleted(object? sender, VectorEventArgs e)
    {
        double tasks = IsSideBySide ? TasksSection.Bounds.Width : TasksSection.Bounds.Height;
        double timeline = IsSideBySide ? TimelineSection.Bounds.Width : TimelineSection.Bounds.Height;
        if (tasks + timeline > 0 && DataContext is TopicPageViewModel page)
        {
            page.SplitRatio = tasks / (tasks + timeline);
        }
    }
}

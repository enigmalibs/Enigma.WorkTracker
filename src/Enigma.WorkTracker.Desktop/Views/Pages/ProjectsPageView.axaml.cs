using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Templates;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using Enigma.WorkTracker.Desktop.Controls;
using Enigma.WorkTracker.Desktop.ViewModels.Pages;
using Enigma.WorkTracker.Desktop.ViewModels.Projects;

namespace Enigma.WorkTracker.Desktop.Views.Pages;

/// <summary>The Projects page: project tiles, each listing its topics.</summary>
/// <remarks>
/// <para>
/// A topic is a card that opens on a click; a project's header expands or collapses its tile on a click.
/// Both carry their other actions in a context menu.
/// </para>
/// <para>
/// Most of this code is one gesture: dragging a project tile, or a topic card inside its tile, to another place
/// of its list. The view model owns the order; this decides only where the pointer is. While it lasts, a copy of
/// the row follows the pointer, the row itself is faded in its place, and a dashed tile opens the gap it would
/// land in. A project carries its header only: an expanded tile can be taller than the list.
/// </para>
/// <para>
/// It is a gesture run from pointer events, not a platform drag-and-drop session, as in Enigma.GitClient: the
/// row never leaves the window.
/// </para>
/// </remarks>
public partial class ProjectsPageView : UserControl
{
    // The pointer worn while a row is carried, made once: a cursor is a platform handle.
    private static readonly Cursor Carrying = new(StandardCursorType.DragMove);

    private readonly EdgeAutoScroll _edgeScroll;

    private PendingDrag? _pending;
    private PendingDrag? _dragging;
    private IPointer? _captured;
    private Cursor? _listCursor;
    private ContentPresenter? _marked;
    private ContentPresenter? _lifted;
    private double _grab;
    private double _ghostHeight;
    private Point _lastPointer;
    private TopLevel? _window;
    private ProjectsPageViewModel? _page;

    public ProjectsPageView()
    {
        InitializeComponent();

        // Tunnelling, because the buttons on a row handle the pointer themselves: the press has to be seen on
        // the way down to be told apart from a press on a button.
        AddHandler(PointerPressedEvent, OnPointerPressed, RoutingStrategies.Tunnel);
        AddHandler(PointerMovedEvent, OnPointerMoved, RoutingStrategies.Tunnel);
        AddHandler(PointerReleasedEvent, OnPointerReleased, RoutingStrategies.Tunnel);
        AddHandler(PointerCaptureLostEvent, OnPointerCaptureLost, RoutingStrategies.Tunnel);

        // After each step, the dashed tile follows the pointer as the rows go by.
        _edgeScroll = new EdgeAutoScroll(() => ProjectScroll, OpenTheGap);
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);

        // On the window rather than on this view: nothing on a row takes the focus when it is pressed, so the
        // Escape that calls a drag off may be sent to the window itself.
        _window = TopLevel.GetTopLevel(this);
        _window?.AddHandler(KeyDownEvent, OnKeyDown, RoutingStrategies.Tunnel);

        // A reload rebuilds the rows: a drag over the old ones ends.
        _page = DataContext as ProjectsPageViewModel;
        if (_page is not null)
        {
            _page.Projects.CollectionChanged += OnProjectsChanged;
        }
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        _window?.RemoveHandler(KeyDownEvent, OnKeyDown);
        _window = null;

        // The view model is a singleton that outlives this view.
        if (_page is not null)
        {
            _page.Projects.CollectionChanged -= OnProjectsChanged;
            _page = null;
        }

        _pending = null;
        if (_dragging is not null)
        {
            StopDragging();
        }

        base.OnDetachedFromVisualTree(e);
    }

    // A click anywhere on a tile's header, outside its buttons, expands or collapses the tile.
    private void OnProjectHeaderTapped(object? sender, TappedEventArgs e)
    {
        if (!IsInButton(e.Source, sender) && sender is Control { DataContext: ProjectNodeViewModel project })
        {
            project.IsExpanded = !project.IsExpanded;
        }
    }

    private void OnProjectsChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        _pending = null;
        if (_dragging is not null)
        {
            StopDragging();
        }
    }

    // Remembers a press on a tile's header or a topic row, which a later move may turn into a drag.
    private void OnPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        _pending = null;

        if (e.ClickCount != 1 || !e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
        {
            return;
        }

        if (RowAt(e.Source) is { } row)
        {
            _pending = row with { Origin = e.GetPosition(this) };
        }
    }

    // Starts the drag once the pointer has actually moved, and steers it afterwards.
    private void OnPointerMoved(object? sender, PointerEventArgs e)
    {
        if (_dragging is not null)
        {
            Steer(e.GetPosition(ProjectScroll));
            e.Handled = true;
            return;
        }

        if (_pending is not { } pending)
        {
            return;
        }

        if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
        {
            _pending = null;
            return;
        }

        if (!ReorderGesture.IsDrag(pending.Origin, e.GetPosition(this)))
        {
            return;
        }

        _pending = null;
        _dragging = pending;
        _listCursor = ProjectList.Cursor;
        ProjectList.Cursor = Carrying;

        // From here the gesture is the page's: every move and the release are reported to the list, wherever
        // the pointer goes.
        _captured = e.Pointer;
        _captured.Capture(ProjectList);

        Lift(pending);
        Steer(e.GetPosition(ProjectScroll));
        e.Handled = true;
    }

    // Drops the row into the gap under the pointer.
    private void OnPointerReleased(object? sender, PointerReleasedEventArgs e)
    {
        _pending = null;

        if (_dragging is not { } dragging)
        {
            return;
        }

        _lastPointer = e.GetPosition(ProjectScroll);
        List<ContentPresenter> rows = Rows(dragging.List);
        int from = IndexOf(rows, dragging.Node);
        int slot = SlotAt(dragging.List, rows);

        StopDragging();
        e.Handled = true;

        if (from >= 0 && ReorderGesture.Moves(from, slot) && DataContext is ProjectsPageViewModel page)
        {
            _ = page.MoveToSlotAsync(dragging.Node, slot);
        }
    }

    // A drag whose pointer was taken away ends where it stands, and moves nothing.
    private void OnPointerCaptureLost(object? sender, PointerCaptureLostEventArgs e)
    {
        _pending = null;

        if (_dragging is null)
        {
            return;
        }

        // Whoever took the capture owns that pointer now: releasing it here would take it from them.
        _captured = null;
        StopDragging();
    }

    // Escape calls a drag off: nothing moves.
    private void OnKeyDown(object? sender, KeyEventArgs e)
    {
        if (_dragging is null || e.Key != Key.Escape)
        {
            return;
        }

        StopDragging();
        e.Handled = true;
    }

    // Takes the gesture down: the faded row and its copy, the dashed tile, the scrolling, the cursor and the
    // capture. Every way a drag ends goes through here.
    private void StopDragging()
    {
        _dragging = null;

        Mark(null, before: true, Level.Project);
        _edgeScroll.Stop();

        DragGhost.IsVisible = false;
        DragGhost.ItemsSource = null;
        DragGhost.ItemTemplate = null;
        _lifted?.Classes.Set("dragged", false);
        _lifted = null;

        ProjectList.Cursor = _listCursor;
        _listCursor = null;

        IPointer? pointer = _captured;
        _captured = null;
        pointer?.Capture(null);
    }

    // Fades the carried row in its place, and puts a copy of it under the pointer: as wide as the row, at the
    // row's left, held where it was grabbed.
    private void Lift(PendingDrag dragging)
    {
        if (Rows(dragging.List).FirstOrDefault(row => ReferenceEquals(row.DataContext, dragging.Node)) is not { } row)
        {
            return;
        }

        _lifted = row;
        row.Classes.Set("dragged", true);

        Point rowOrigin = Tile(row) is { } tile ? tile.TranslatePoint(default, DragLayer) ?? default : row.TranslatePoint(default, DragLayer) ?? default;
        Point press = this.TranslatePoint(dragging.Origin, DragLayer) ?? rowOrigin;

        string key = dragging.Node is TopicNodeViewModel ? "TopicRow" : "ProjectGhost";
        DragGhost.ItemTemplate = this.FindResource(key) as IDataTemplate;
        DragGhost.ItemsSource = new[] { dragging.Node };
        DragGhost.Width = row.Bounds.Width;
        Canvas.SetLeft(DragGhost, rowOrigin.X);
        DragGhost.IsVisible = true;

        // The copy's height, known once it is measured: a project's copy is its header only.
        DragGhost.Measure(new Size(row.Bounds.Width, double.PositiveInfinity));
        _ghostHeight = DragGhost.DesiredSize.Height;
        _grab = Math.Clamp(press.Y - rowOrigin.Y, 0, _ghostHeight);
    }

    // Moves the copy of the carried row to the pointer, up and down the list.
    // pointer: in the scroll viewer's coordinates.
    private void MoveTheGhost(Point pointer)
    {
        if (!DragGhost.IsVisible)
        {
            return;
        }

        Point inLayer = ProjectScroll.TranslatePoint(pointer, DragLayer) ?? pointer;
        Canvas.SetTop(DragGhost, ReorderGesture.GhostTop(inLayer.Y, _grab, _ghostHeight, DragLayer.Bounds.Height));
    }

    // Opens the gap the row would land in, moves the copy with the pointer, and scrolls when the pointer is held
    // near an edge.
    // pointer: in the scroll viewer's coordinates.
    private void Steer(Point pointer)
    {
        _lastPointer = pointer;
        OpenTheGap();
        MoveTheGhost(pointer);
        _edgeScroll.Follow(pointer.Y, ProjectScroll.Bounds.Height);
    }

    // Opens the dashed tile in the gap the pointer is over, or nowhere when a drop there would move nothing.
    private void OpenTheGap()
    {
        if (_dragging is not { } dragging)
        {
            return;
        }

        Level level = dragging.Node is TopicNodeViewModel ? Level.Topic : Level.Project;
        List<ContentPresenter> rows = Rows(dragging.List);
        int from = IndexOf(rows, dragging.Node);
        int slot = SlotAt(dragging.List, rows);

        if (rows.Count == 0 || from < 0 || !ReorderGesture.Moves(from, slot))
        {
            Mark(null, before: true, level);
        }
        else if (slot < rows.Count)
        {
            Mark(rows[slot], before: true, level);
        }
        else
        {
            Mark(rows[^1], before: false, level);
        }
    }

    // The gap under the last pointer position, found among the rows as they stand with no dashed tile open
    // (ReorderGesture.Stack): an open gap pushes the rows below it down, and reading their new places would move
    // the slot. The first row's top is where the rows start whatever is open: a dashed tile is laid out inside a
    // row, never above the first one. Translated each time: the list scrolls under the pointer.
    private int SlotAt(ItemsControl list, List<ContentPresenter> rows)
    {
        if (rows.Count == 0)
        {
            return 0;
        }

        Point inList = ProjectScroll.TranslatePoint(_lastPointer, list) ?? _lastPointer;
        double top = rows[0].TranslatePoint(default, list)?.Y ?? rows[0].Bounds.Top;
        return ReorderGesture.SlotFor(inList.Y, ReorderGesture.Stack(top, [.. rows.Select(UnopenedHeight)]));
    }

    // A row's height with no dashed tile open in it: its tile and the space below the tile.
    private static double UnopenedHeight(ContentPresenter row)
        => Tile(row) is { } tile ? tile.Bounds.Height + tile.Margin.Top + tile.Margin.Bottom : row.Bounds.Height;

    // A row's tile, between its two dashed tiles: a project's Border, a topic's card.
    private static Control? Tile(ContentPresenter row)
        => row.Child is StackPanel { Children.Count: 3 } panel ? panel.Children[1] : null;

    // A list's realized containers, in list order.
    private static List<ContentPresenter> Rows(ItemsControl list)
        => [.. list.GetRealizedContainers().OfType<ContentPresenter>().OrderBy(list.IndexFromContainer)];

    // The position of the row showing a node, or -1.
    private static int IndexOf(List<ContentPresenter> rows, WorkspaceNodeViewModel node)
        => rows.FindIndex(row => ReferenceEquals(row.DataContext, node));

    // Opens the dashed tile in a row's gap, and closes it in whichever row had it.
    private void Mark(ContentPresenter? row, bool before, Level level)
    {
        if (_marked is not null)
        {
            foreach (string name in (string[])["project-insertbefore", "project-insertafter", "topic-insertbefore", "topic-insertafter"])
            {
                _marked.Classes.Set(name, false);
            }
        }

        _marked = row;
        string prefix = level == Level.Topic ? "topic" : "project";
        _marked?.Classes.Set(before ? $"{prefix}-insertbefore" : $"{prefix}-insertafter", true);
    }

    // The row a press landed on and its list, unless it landed on one of the row's buttons.
    private PendingDrag? RowAt(object? source)
    {
        if (source is not Visual visual)
        {
            return null;
        }

        foreach (Visual ancestor in visual.GetSelfAndVisualAncestors())
        {
            if (ancestor is Button || ReferenceEquals(ancestor, ProjectList))
            {
                return null;
            }

            if (ancestor is WorkCard { DataContext: TopicNodeViewModel topic } row
                && row.Classes.Contains("topic-card")
                && row.GetVisualAncestors().OfType<ItemsControl>().FirstOrDefault(list => list.Classes.Contains("topic-list")) is { } topics)
            {
                return new PendingDrag(topic, topics, default);
            }

            if (ancestor is Grid { DataContext: ProjectNodeViewModel project } header && header.Classes.Contains("tile-header"))
            {
                return new PendingDrag(project, ProjectList, default);
            }
        }

        return null;
    }

    // Whether the event came from a button of the row: the walk stops at the row itself.
    private static bool IsInButton(object? source, object? row)
    {
        if (source is not Visual visual)
        {
            return false;
        }

        foreach (Visual ancestor in visual.GetSelfAndVisualAncestors())
        {
            if (ReferenceEquals(ancestor, row))
            {
                return false;
            }

            if (ancestor is Button)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>A press on a row, and, once it has moved far enough, the row being carried.</summary>
    /// <param name="Node">The project or topic on the row.</param>
    /// <param name="List">The list the row belongs to: the projects, or the topics of its project.</param>
    /// <param name="Origin">Where the press landed, in this view's coordinates: the threshold is measured from it.</param>
    private sealed record PendingDrag(WorkspaceNodeViewModel Node, ItemsControl List, Point Origin);

    // Which list is being reordered: the projects, or the topics of one project.
    private enum Level
    {
        Project,
        Topic,
    }
}

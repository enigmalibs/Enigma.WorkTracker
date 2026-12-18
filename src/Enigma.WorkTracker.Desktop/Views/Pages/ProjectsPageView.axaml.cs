using System.Collections.Generic;
using System.Collections.Specialized;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using Enigma.WorkTracker.Desktop.ViewModels.Pages;
using Enigma.WorkTracker.Desktop.ViewModels.Projects;

namespace Enigma.WorkTracker.Desktop.Views.Pages;

/// <summary>The Projects page: project tiles, each listing its topics.</summary>
/// <remarks>
/// <para>
/// Most of this code is one gesture: dragging a project tile, or a topic row inside its tile, to another place
/// of its list. The view model owns the order; this decides only where the pointer is. While it lasts, the row
/// is faded in its place and a line marks the gap it would land in; rows do not move.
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
    private WorkspaceNodeViewModel? _marked;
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

        // After each step, the mark follows the pointer as the rows go by.
        _edgeScroll = new EdgeAutoScroll(() => ProjectScroll, MarkTheGap);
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

    // Compiled bindings have no event-to-command: a double click on a topic row, outside its buttons, opens it.
    private void OnTopicRowDoubleTapped(object? sender, TappedEventArgs e)
    {
        if (!IsInButton(e.Source, sender)
            && sender is Control { DataContext: TopicNodeViewModel topic }
            && topic.Commands.Open.CanExecute(topic))
        {
            topic.Commands.Open.Execute(topic);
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

        pending.Node.IsDragged = true;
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
        List<Control> rows = Rows(dragging.List);
        int from = IndexOf(dragging.List, rows, dragging.Node);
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

    // Takes the gesture down: the faded row, the mark, the scrolling, the cursor and the capture. Every way a
    // drag ends goes through here.
    private void StopDragging()
    {
        PendingDrag? dragging = _dragging;
        _dragging = null;

        Mark(null, before: true);
        _edgeScroll.Stop();

        if (dragging is not null)
        {
            dragging.Node.IsDragged = false;
        }

        ProjectList.Cursor = _listCursor;
        _listCursor = null;

        IPointer? pointer = _captured;
        _captured = null;
        pointer?.Capture(null);
    }

    // Marks where the row would land and scrolls when the pointer is held near an edge.
    // pointer: in the scroll viewer's coordinates.
    private void Steer(Point pointer)
    {
        _lastPointer = pointer;
        MarkTheGap();
        _edgeScroll.Follow(pointer.Y, ProjectScroll.Bounds.Height);
    }

    // Marks the gap the pointer is over, or nothing when a drop there would move nothing.
    private void MarkTheGap()
    {
        if (_dragging is not { } dragging)
        {
            return;
        }

        List<Control> rows = Rows(dragging.List);
        int from = IndexOf(dragging.List, rows, dragging.Node);
        int slot = SlotAt(dragging.List, rows);

        if (rows.Count == 0 || from < 0 || !ReorderGesture.Moves(from, slot))
        {
            Mark(null, before: true);
        }
        else if (slot < rows.Count)
        {
            Mark(rows[slot].DataContext as WorkspaceNodeViewModel, before: true);
        }
        else
        {
            Mark(rows[^1].DataContext as WorkspaceNodeViewModel, before: false);
        }
    }

    // The gap under the last pointer position, among a list's rows as they stand: rows do not move while
    // dragging, so the slot is read from them directly. Translated each time: the list scrolls under it.
    private int SlotAt(ItemsControl list, List<Control> rows)
    {
        Point inList = ProjectScroll.TranslatePoint(_lastPointer, list) ?? _lastPointer;
        List<(double Top, double Height)> geometry = [.. rows.Select(row => (row.TranslatePoint(default, list)?.Y ?? row.Bounds.Top, row.Bounds.Height))];
        return ReorderGesture.SlotFor(inList.Y, geometry);
    }

    // A list's realized containers, in list order.
    private static List<Control> Rows(ItemsControl list)
        => [.. list.GetRealizedContainers().OrderBy(list.IndexFromContainer)];

    // The index of the row showing a node, or -1.
    private static int IndexOf(ItemsControl list, List<Control> rows, WorkspaceNodeViewModel node)
        => rows.FirstOrDefault(row => ReferenceEquals(row.DataContext, node)) is { } row ? list.IndexFromContainer(row) : -1;

    // Sets the drop flag on the node of the row next to the gap, and clears the flag set before.
    private void Mark(WorkspaceNodeViewModel? node, bool before)
    {
        if (_marked is not null)
        {
            _marked.ShowsDropBefore = false;
            _marked.ShowsDropAfter = false;
        }

        _marked = node;
        if (node is null)
        {
            return;
        }

        if (before)
        {
            node.ShowsDropBefore = true;
        }
        else
        {
            node.ShowsDropAfter = true;
        }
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

            if (ancestor is Border { DataContext: TopicNodeViewModel topic } row
                && row.Classes.Contains("topic-row")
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
}

using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using Avalonia;
using Avalonia.Controls;
using Avalonia.VisualTree;

namespace Enigma.WorkTracker.Desktop.Controls;

/// <summary>
/// A virtualising stack that keeps what is in view where it is when an item changes height. The base then estimates
/// anew where every item is, from the average height of those it has built: a card would jump away when it opens.
/// </summary>
public sealed class SteadyStackPanel : VirtualizingStackPanel
{
    private const double Tolerance = 0.5;
    private const int MaxAttempts = 4;

    private ScrollViewer? _scroll;
    private int _anchor = -1;
    private double _anchorTop;
    private double _offset;
    private bool _isRestoring;

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        _scroll = this.FindAncestorOfType<ScrollViewer>();
        LayoutUpdated += OnLayoutUpdated;
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        LayoutUpdated -= OnLayoutUpdated;
        _scroll = null;
        _anchor = -1;
        base.OnDetachedFromVisualTree(e);
    }

    protected override void OnItemsChanged(IReadOnlyList<object?> items, NotifyCollectionChangedEventArgs e)
    {
        // Another item may have the index now.
        _anchor = -1;
        base.OnItemsChanged(items, e);
    }

    // After each layout and before it is drawn, so the wrong place is never seen.
    private void OnLayoutUpdated(object? sender, EventArgs e)
    {
        if (_isRestoring || _scroll is not { } scroll)
        {
            return;
        }

        if (_anchor >= 0 && !HasScrolled(scroll))
        {
            _isRestoring = true;
            try
            {
                PutAnchorBack(scroll);
            }
            finally
            {
                _isRestoring = false;
            }
        }

        RememberAnchor(scroll);
    }

    // An offset the list has become too short for is moved to its end: nobody scrolled then.
    private bool HasScrolled(ScrollViewer scroll)
    {
        double end = Math.Max(0, scroll.Extent.Height - scroll.Viewport.Height);
        bool isCutShort = scroll.Offset.Y < _offset && scroll.Offset.Y >= end - Tolerance;
        return Math.Abs(scroll.Offset.Y - _offset) > Tolerance && !isCutShort;
    }

    private void PutAnchorBack(ScrollViewer scroll)
    {
        for (int attempt = 0; attempt < MaxAttempts; attempt++)
        {
            Control? container = IsBuilt(_anchor) ? ContainerFromIndex(_anchor) : ScrollIntoView(_anchor);
            if (container is null)
            {
                return;
            }

            double shift = TopOf(container, scroll) - _anchorTop;
            double offset = scroll.Offset.Y;
            if (Math.Abs(shift) <= Tolerance)
            {
                return;
            }

            scroll.Offset = scroll.Offset.WithY(offset + shift);
            UpdateLayout();
            if (Math.Abs(scroll.Offset.Y - offset) <= Tolerance)
            {
                // At one end of the list.
                return;
            }
        }
    }

    private void RememberAnchor(ScrollViewer scroll)
    {
        _anchor = -1;
        _offset = scroll.Offset.Y;
        for (int index = Math.Max(0, FirstRealizedIndex); index <= LastRealizedIndex; index++)
        {
            if (ContainerFromIndex(index) is { } container && TopOf(container, scroll) is var top && top + container.Bounds.Height > 0)
            {
                _anchor = index;
                _anchorTop = top;
                return;
            }
        }
    }

    private bool IsBuilt(int index) => index >= FirstRealizedIndex && index <= LastRealizedIndex;

    private static double TopOf(Control container, ScrollViewer scroll) => container.TranslatePoint(default, scroll)?.Y ?? 0;
}

using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Threading;

namespace Enigma.WorkTracker.Desktop.Views;

/// <summary>
/// The scrolling a drag held near the top or bottom edge of a list asks for: it starts when the pointer enters
/// the band along an edge, follows how deep into the band it is, and stops when the pointer leaves the band, the
/// drag ends, or there is nothing left to scroll that way.
/// </summary>
/// <remarks>
/// A timer, because the pointer stops reporting while it is held still, and a row held at the bottom of a long
/// list has to keep scrolling. How fast is <see cref="ReorderGesture.ScrollFor"/>'s to decide. Ported from
/// Enigma.GitClient.
/// </remarks>
internal sealed class EdgeAutoScroll
{
    /// <summary>How often the list moves while the pointer is held in a band.</summary>
    internal static readonly TimeSpan Interval = TimeSpan.FromMilliseconds(30);

    private readonly Func<ScrollViewer?> _scroller;
    private readonly Action? _afterStep;
    private readonly DispatcherTimer _timer;

    /// <param name="scroller">Finds the list's scroll viewer, or <see langword="null"/> while it has none.</param>
    /// <param name="afterStep">
    /// Called after each step that moved the list, once its layout is up to date: for a view that marks what is
    /// under the pointer as the rows go by.
    /// </param>
    public EdgeAutoScroll(Func<ScrollViewer?> scroller, Action? afterStep = null)
    {
        ArgumentNullException.ThrowIfNull(scroller);

        _scroller = scroller;
        _afterStep = afterStep;
        _timer = new DispatcherTimer { Interval = Interval };
        _timer.Tick += (_, _) => ScrollOnce();
    }

    /// <summary>How many pixels each step moves the list: negative towards the top, zero when not scrolling.</summary>
    public double Step { get; private set; }

    /// <summary>Whether the list is being scrolled.</summary>
    public bool IsScrolling => _timer.IsEnabled;

    /// <summary>Starts, steers or stops the scrolling for where the pointer now is.</summary>
    /// <param name="y">Where the pointer is, from the top of the area the bands are measured in.</param>
    /// <param name="height">How tall that area is.</param>
    public void Follow(double y, double height)
    {
        Step = ReorderGesture.ScrollFor(y, height);

        if (Step == 0)
        {
            Stop();
            return;
        }

        if (!_timer.IsEnabled)
        {
            _timer.Start();
        }
    }

    /// <summary>Stops the scrolling: the pointer left the band, or the drag is over.</summary>
    public void Stop()
    {
        Step = 0;
        _timer.Stop();
    }

    /// <summary>Moves the list by one step, no further than its ends. What the timer does on each tick.</summary>
    internal void ScrollOnce()
    {
        if (_scroller() is not { } scroll)
        {
            Stop();
            return;
        }

        double furthest = Math.Max(0, scroll.Extent.Height - scroll.Viewport.Height);
        double moved = Math.Clamp(scroll.Offset.Y + Step, 0, furthest);

        if (moved == scroll.Offset.Y)
        {
            return;
        }

        scroll.Offset = new Vector(scroll.Offset.X, moved);

        if (_afterStep is { } afterStep)
        {
            scroll.UpdateLayout();
            afterStep();
        }
    }
}

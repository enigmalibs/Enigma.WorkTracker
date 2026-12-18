using System;
using System.Collections.Generic;
using Avalonia;

namespace Enigma.WorkTracker.Desktop.Views;

/// <summary>The arithmetic of dragging a row to another place of its list.</summary>
/// <remarks>
/// A row is dropped into a <em>slot</em>: the gap before the row of the same number, or the gap after the last
/// row. Ported from Enigma.GitClient's repository and branch gestures.
/// </remarks>
internal static class ReorderGesture
{
    /// <summary>How far, in pixels, the pointer must travel from the press before the gesture is a drag.</summary>
    public const double Threshold = 4;

    /// <summary>How near an edge, in pixels, the pointer has to be for the list to scroll towards it.</summary>
    public const double ScrollBand = 32;

    /// <summary>The furthest one tick scrolls, in pixels, at the very edge of the list.</summary>
    public const double ScrollStep = 24;

    /// <summary>Whether the pointer moved far enough from where it was pressed to be dragging.</summary>
    public static bool IsDrag(Point origin, Point current)
    {
        double x = current.X - origin.X;
        double y = current.Y - origin.Y;

        return (x * x) + (y * y) >= Threshold * Threshold;
    }

    /// <summary>The gap a pointer is over: before the first row whose middle is below it, else after the last row.</summary>
    /// <param name="y">Where the pointer is, in the list's own coordinates.</param>
    /// <param name="rows">Each row's top and height, in the list's coordinates and in list order.</param>
    public static int SlotFor(double y, IReadOnlyList<(double Top, double Height)> rows)
    {
        ArgumentNullException.ThrowIfNull(rows);

        for (int index = 0; index < rows.Count; index++)
        {
            if (y < rows[index].Top + (rows[index].Height / 2))
            {
                return index;
            }
        }

        return rows.Count;
    }

    /// <summary>False for the two gaps around the row itself.</summary>
    public static bool Moves(int from, int slot) => slot != from && slot != from + 1;

    /// <summary>How far to scroll per tick when the pointer is within a band of an edge; 0 elsewhere.</summary>
    /// <param name="y">Where the pointer is, from the top of the scroll viewer.</param>
    /// <param name="viewportHeight">How tall the scroll viewer is.</param>
    /// <returns>Negative towards the top, positive towards the bottom.</returns>
    /// <remarks>
    /// The speed grows with how far into the band the pointer is, and never drops to nothing inside it. The band
    /// is capped at a third of the viewport so that a short list does not become one long edge.
    /// </remarks>
    public static double ScrollFor(double y, double viewportHeight)
    {
        if (viewportHeight <= 0)
        {
            return 0;
        }

        double band = Math.Min(ScrollBand, viewportHeight / 3);

        if (y < band)
        {
            return -ScrollStep * Depth((band - y) / band);
        }

        if (y > viewportHeight - band)
        {
            return ScrollStep * Depth((y - (viewportHeight - band)) / band);
        }

        return 0;
    }

    // From a quarter of the step to all of it.
    private static double Depth(double fraction) => Math.Clamp(fraction, 0.25, 1);
}

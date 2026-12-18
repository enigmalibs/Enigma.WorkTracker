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

    /// <summary>Lays rows out one after the other from a top, as they stand with no gap opened among them.</summary>
    /// <param name="top">Where the first row starts.</param>
    /// <param name="heights">Each row's height without an open gap: its tile and the space below it.</param>
    /// <returns>Each row's top and height, in list order.</returns>
    /// <remarks>
    /// The slot is found in this geometry rather than in the rows as drawn: the dashed tile that marks the slot
    /// pushes the rows below it down, and reading their new places would move the slot, which would move the
    /// dashed tile, and so on.
    /// </remarks>
    public static IReadOnlyList<(double Top, double Height)> Stack(double top, IReadOnlyList<double> heights)
    {
        ArgumentNullException.ThrowIfNull(heights);

        List<(double Top, double Height)> rows = new(heights.Count);
        foreach (double height in heights)
        {
            rows.Add((top, height));
            top += height;
        }

        return rows;
    }

    /// <summary>Places the copy of a carried row: where the pointer holds it, kept inside the layer it is drawn on.</summary>
    /// <param name="pointer">Where the pointer is, in the layer's coordinates.</param>
    /// <param name="grab">How far below the row's top it was grabbed.</param>
    /// <param name="height">The copy's height.</param>
    /// <param name="layer">The layer's height.</param>
    /// <returns>The copy's top, in the layer's coordinates.</returns>
    public static double GhostTop(double pointer, double grab, double height, double layer)
        => Math.Clamp(pointer - grab, 0, Math.Max(0, layer - height));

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

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace Enigma.WorkTracker.Core.Services;

/// <summary>The manual ordering shared by projects and topics.</summary>
internal static class SortOrdering
{
    /// <summary>
    /// Moves the item at <paramref name="from"/> by <paramref name="offset"/> places in <paramref name="ordered"/>
    /// (negative = up), clamped to the ends, then renumbers the list from 0 and saves only the items whose order
    /// changed. Returns <see langword="null"/> when <paramref name="from"/> is negative (the item is unknown);
    /// otherwise the moved item as saved and whether anything was saved.
    /// </summary>
    /// <param name="renumber">Returns the item with the given position, or <see langword="null"/> when it already has it.</param>
    public static async Task<(T Moved, bool Changed)?> MoveAsync<T>(
        List<T> ordered,
        int from,
        int offset,
        Func<T, int, T?> renumber,
        Func<T, CancellationToken, Task> save,
        CancellationToken cancellationToken)
        where T : class
    {
        if (from < 0)
        {
            return null;
        }

        // In long: an extreme offset must clamp, not overflow.
        int to = (int)Math.Clamp((long)from + offset, 0L, ordered.Count - 1L);
        T moved = ordered[from];
        if (to == from)
        {
            return (moved, false);
        }

        ordered.RemoveAt(from);
        ordered.Insert(to, moved);
        bool changed = false;
        for (int i = 0; i < ordered.Count; i++)
        {
            T current = ordered[i];
            if (renumber(current, i) is not { } renumbered)
            {
                continue;
            }

            await save(renumbered, cancellationToken).ConfigureAwait(false);
            changed = true;
            if (ReferenceEquals(current, moved))
            {
                moved = renumbered;
            }
        }

        return (moved, changed);
    }
}

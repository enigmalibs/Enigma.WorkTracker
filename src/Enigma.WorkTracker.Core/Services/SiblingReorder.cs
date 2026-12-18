using System;
using System.Collections.Generic;

namespace Enigma.WorkTracker.Core.Services;

/// <summary>Turns a drop among the siblings shown into the offset the services' MoveAsync takes.</summary>
/// <remarks>
/// The services order every sibling, archived ones included, while a list may hide the archived ones. A drop
/// lands just before the shown sibling after the gap, or just after the last shown sibling, in the full order.
/// </remarks>
public static class SiblingReorder
{
    /// <param name="all">Every sibling in stored order, the hidden (archived) ones included.</param>
    /// <param name="shown">The siblings displayed, in the same order: a subset of <paramref name="all"/>.</param>
    /// <param name="moved">The dragged item.</param>
    /// <param name="slot">The gap it is dropped into among <paramref name="shown"/>: 0 is before the first, <c>shown.Count</c> is after the last.</param>
    /// <returns>The offset in <paramref name="all"/>; 0 when the drop moves nothing or an id is unknown.</returns>
    public static int Offset(IReadOnlyList<Guid> all, IReadOnlyList<Guid> shown, Guid moved, int slot)
    {
        ArgumentNullException.ThrowIfNull(all);
        ArgumentNullException.ThrowIfNull(shown);

        int from = IndexOf(shown, moved);
        int fullFrom = IndexOf(all, moved);
        if (from < 0 || fullFrom < 0)
        {
            return 0;
        }

        slot = Math.Clamp(slot, 0, shown.Count);
        if (slot == from || slot == from + 1)
        {
            return 0;
        }

        int target;
        if (slot < shown.Count)
        {
            int anchor = IndexOf(all, shown[slot]);
            if (anchor < 0)
            {
                return 0;
            }

            // Just before the anchor, counted once the moved item is out of the list.
            target = anchor > fullFrom ? anchor - 1 : anchor;
        }
        else
        {
            int anchor = IndexOf(all, shown[^1]);
            if (anchor < 0)
            {
                return 0;
            }

            // Just after the last one shown, counted once the moved item is out of the list.
            target = anchor > fullFrom ? anchor : anchor + 1;
        }

        return target - fullFrom;
    }

    private static int IndexOf(IReadOnlyList<Guid> ids, Guid id)
    {
        for (int index = 0; index < ids.Count; index++)
        {
            if (ids[index] == id)
            {
                return index;
            }
        }

        return -1;
    }
}

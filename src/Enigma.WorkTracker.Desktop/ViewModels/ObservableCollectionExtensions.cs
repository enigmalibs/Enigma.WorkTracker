using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;

namespace Enigma.WorkTracker.Desktop.ViewModels;

/// <summary>Changes a bound collection in place, so that the rows which stay keep their focus and their place.</summary>
public static class ObservableCollectionExtensions
{
    extension<TItem>(ObservableCollection<TItem> items)
    {
        /// <summary>Brings the collection to <paramref name="wanted"/>; the items equal to a wanted one stay.</summary>
        public void BringTo(IReadOnlyList<TItem> wanted)
            => items.BringTo(wanted, item => item, item => item, item => item, (_, _) => { });

        /// <summary>
        /// Brings the collection to <paramref name="wanted"/>, in its order. An item whose key is wanted stays and is
        /// updated, the others are removed, and the missing ones are created; what is in its place raises no event.
        /// </summary>
        public void BringTo<TWanted, TKey>(
            IReadOnlyList<TWanted> wanted,
            Func<TItem, TKey> keyOfItem,
            Func<TWanted, TKey> keyOfWanted,
            Func<TWanted, TItem> create,
            Action<TItem, TWanted> update)
        {
            List<TKey> keys = [.. wanted.Select(keyOfWanted)];
            HashSet<TKey> kept = [.. keys];
            for (int index = items.Count - 1; index >= 0; index--)
            {
                if (!kept.Contains(keyOfItem(items[index])))
                {
                    items.RemoveAt(index);
                }
            }

            for (int index = 0; index < wanted.Count; index++)
            {
                int current = items.IndexOfKey(keys[index], index, keyOfItem);
                if (current < 0)
                {
                    items.Insert(index, create(wanted[index]));
                    continue;
                }

                if (current == index + 1)
                {
                    // The item before it went down the list: one move, where bringing up all it passed takes many.
                    int target = keys.IndexOf(keyOfItem(items[index]), index);
                    items.Move(index, target < 0 ? items.Count - 1 : Math.Min(target, items.Count - 1));
                }
                else if (current > index)
                {
                    items.Move(current, index);
                }

                update(items[index], wanted[index]);
            }

            // Only when a key was there more than once.
            while (items.Count > wanted.Count)
            {
                items.RemoveAt(items.Count - 1);
            }
        }

        private int IndexOfKey<TKey>(TKey key, int from, Func<TItem, TKey> keyOfItem)
        {
            for (int index = from; index < items.Count; index++)
            {
                if (EqualityComparer<TKey>.Default.Equals(keyOfItem(items[index]), key))
                {
                    return index;
                }
            }

            return -1;
        }
    }
}

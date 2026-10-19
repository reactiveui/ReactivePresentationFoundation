// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.ObjectModel;

namespace System.Windows.Data;

/// <summary>Provides the concrete observable group used by collection-view grouping.</summary>
/// <param name="name">The group name.</param>
#nullable disable annotations
internal sealed class CollectionViewGroupNode(object name) : CollectionViewGroup(name)
{
    /// <summary>Stores whether this group contains leaves directly.</summary>
    private bool _isBottomLevel = true;

    /// <inheritdoc/>
    public override bool IsBottomLevel => _isBottomLevel;

    /// <summary>Reconciles an observable collection with a reference-ordered snapshot.</summary>
    /// <param name="target">The stable observable collection.</param>
    /// <param name="items">The desired item references.</param>
    internal static void Synchronize(ObservableCollection<object> target, IReadOnlyList<object> items)
    {
        for (var index = 0; index < items.Count; index++)
        {
            if (index < target.Count && ReferenceEquals(target[index], items[index]))
            {
                continue;
            }

            var existing = -1;
            for (var candidate = index + 1; candidate < target.Count; candidate++)
            {
                if (ReferenceEquals(target[candidate], items[index]))
                {
                    existing = candidate;
                    break;
                }
            }

            if (existing >= 0)
            {
                target.Move(existing, index);
            }
            else
            {
                target.Insert(index, items[index]);
            }
        }

        while (target.Count > items.Count)
        {
            target.RemoveAt(target.Count - 1);
        }
    }

    /// <summary>Applies the prepared group contents while retaining collection identity.</summary>
    /// <param name="isBottomLevel">Whether the items are leaves.</param>
    /// <param name="itemCount">The descendant leaf count.</param>
    /// <param name="items">The prepared items or groups.</param>
    internal void Update(bool isBottomLevel, int itemCount, IReadOnlyList<object> items)
    {
        if (_isBottomLevel != isBottomLevel)
        {
            _isBottomLevel = isBottomLevel;
            OnPropertyChanged(new(nameof(IsBottomLevel)));
        }

        if (ItemCount != itemCount)
        {
            ProtectedItemCount = itemCount;
        }

        Synchronize(ProtectedItems, items);
    }
}
#nullable restore annotations

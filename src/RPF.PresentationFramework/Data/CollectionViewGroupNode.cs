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

    /// <summary>Registers framework-owned group metadata before ordinary descriptor lookup can cache it.</summary>
    static CollectionViewGroupNode() => RPF.RuntimeTypeRegistration<CollectionViewGroupNode>.RegisterConverter();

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

    /// <summary>Sets the descendant leaf count independently of item mutations.</summary>
    /// <param name="itemCount">The descendant leaf count to publish.</param>
    /// <remarks>Every call raises the count notification, even when the value is unchanged.</remarks>
    internal void SetItemCount(int itemCount) => ProtectedItemCount = itemCount;

    /// <summary>Inserts a leaf occurrence or child group at the specified position.</summary>
    /// <param name="index">The insertion position.</param>
    /// <param name="item">The leaf or child group to insert.</param>
    /// <remarks>The caller is responsible for updating the descendant leaf count.</remarks>
    internal void InsertItem(int index, object item) => ProtectedItems.Insert(index, item);

    /// <summary>Removes a leaf occurrence or child group at the specified position.</summary>
    /// <param name="index">The position of the occurrence to remove.</param>
    /// <remarks>The caller is responsible for updating the descendant leaf count.</remarks>
    internal void RemoveItemAt(int index) => ProtectedItems.RemoveAt(index);

    /// <summary>Moves a leaf occurrence or child group between positions.</summary>
    /// <param name="oldIndex">The position of the occurrence to move.</param>
    /// <param name="newIndex">The destination position.</param>
    internal void MoveItem(int oldIndex, int newIndex) => ProtectedItems.Move(oldIndex, newIndex);

    /// <summary>Clears all items and raises a reset notification.</summary>
    /// <remarks>The caller is responsible for updating the descendant leaf count.</remarks>
    internal void ClearItems() => ProtectedItems.Clear();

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

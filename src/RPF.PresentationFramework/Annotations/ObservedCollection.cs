// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.ObjectModel;

namespace System.Windows.Annotations;

/// <summary>Reports each change to an annotation collection, so that the owner can raise its change event.</summary>
/// <typeparam name="T">The type of the items.</typeparam>
/// <param name="changed">The callback that receives the action and the item that changed.</param>
internal sealed class ObservedCollection<T>(Action<AnnotationAction, T> changed) : Collection<T>
{
    /// <summary>Inserts an item and reports it as added.</summary>
    /// <param name="index">The position to insert at.</param>
    /// <param name="item">The item.</param>
    protected override void InsertItem(int index, T item)
    {
        base.InsertItem(index, item);
        changed(AnnotationAction.Added, item);
    }

    /// <summary>Removes the item at an index and reports it as removed.</summary>
    /// <param name="index">The position to remove.</param>
    protected override void RemoveItem(int index)
    {
        var removed = this[index];
        base.RemoveItem(index);
        changed(AnnotationAction.Removed, removed);
    }

    /// <summary>Replaces the item at an index and reports the old item as removed and the new item as added.</summary>
    /// <param name="index">The position to replace.</param>
    /// <param name="item">The new item.</param>
    protected override void SetItem(int index, T item)
    {
        var replaced = this[index];
        base.SetItem(index, item);
        changed(AnnotationAction.Removed, replaced);
        changed(AnnotationAction.Added, item);
    }

    /// <summary>Removes every item and reports each one as removed.</summary>
    protected override void ClearItems()
    {
        List<T> removed = [.. this];
        base.ClearItems();
        foreach (var item in removed)
        {
            changed(AnnotationAction.Removed, item);
        }
    }
}

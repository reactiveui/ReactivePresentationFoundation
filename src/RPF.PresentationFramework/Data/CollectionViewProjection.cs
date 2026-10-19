// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Collections.Specialized;

namespace System.Windows.Data;

/// <summary>Tracks source occurrences independently of item equality and reference duplication.</summary>
internal sealed class CollectionViewProjection
{
    /// <summary>Stores the source occurrences in source order.</summary>
    private readonly List<Entry> _source = [];

    /// <summary>Stores the next stable occurrence identity.</summary>
    private long _nextIdentity;

    /// <summary>Gets the tracked source occurrences.</summary>
    internal IReadOnlyList<Entry> SourceEntries => _source;

    /// <summary>Replaces the tracked occurrences with a source snapshot.</summary>
    /// <param name="source">The current source sequence.</param>
    internal void Reset(IEnumerable source)
    {
        _source.Clear();
        foreach (var item in source)
        {
            _nextIdentity++;
            _source.Add(new(_nextIdentity, item));
        }
    }

    /// <summary>Applies a source notification, rebuilding when its positions are not usable.</summary>
    /// <param name="args">The source change.</param>
    /// <param name="source">The current source sequence.</param>
    internal void Apply(NotifyCollectionChangedEventArgs args, IEnumerable source)
    {
        if (TryApplyAdd(args) || TryApplyRemove(args) || TryApplyReplace(args) || TryApplyMove(args))
        {
            return;
        }

        Reset(source);
    }

    /// <summary>Applies a positioned insertion.</summary>
    /// <param name="args">The source change.</param>
    /// <returns>Whether the change was applied.</returns>
    private bool TryApplyAdd(NotifyCollectionChangedEventArgs args)
    {
        if (args.Action != NotifyCollectionChangedAction.Add || args.NewStartingIndex < 0 || args.NewItems is null)
        {
            return false;
        }

        Insert(args.NewStartingIndex, args.NewItems);
        return true;
    }

    /// <summary>Applies a positioned removal.</summary>
    /// <param name="args">The source change.</param>
    /// <returns>Whether the change was applied.</returns>
    private bool TryApplyRemove(NotifyCollectionChangedEventArgs args)
    {
        if (args.Action != NotifyCollectionChangedAction.Remove || args.OldStartingIndex < 0 || args.OldItems is null)
        {
            return false;
        }

        _source.RemoveRange(args.OldStartingIndex, args.OldItems.Count);
        return true;
    }

    /// <summary>Applies a positioned replacement.</summary>
    /// <param name="args">The source change.</param>
    /// <returns>Whether the change was applied.</returns>
    private bool TryApplyReplace(NotifyCollectionChangedEventArgs args)
    {
        if (args.Action != NotifyCollectionChangedAction.Replace || args.OldStartingIndex < 0 || args.NewItems is null || args.OldItems is null)
        {
            return false;
        }

        _source.RemoveRange(args.OldStartingIndex, args.OldItems.Count);
        Insert(args.OldStartingIndex, args.NewItems);
        return true;
    }

    /// <summary>Applies a positioned move.</summary>
    /// <param name="args">The source change.</param>
    /// <returns>Whether the change was applied.</returns>
    private bool TryApplyMove(NotifyCollectionChangedEventArgs args)
    {
        if (args.Action != NotifyCollectionChangedAction.Move || args.OldStartingIndex < 0 || args.NewStartingIndex < 0 || args.OldItems is null)
        {
            return false;
        }

        Move(args.OldStartingIndex, args.NewStartingIndex, args.OldItems.Count);
        return true;
    }

    /// <summary>Inserts new source occurrences at the supplied position.</summary>
    /// <param name="index">The first insertion position.</param>
    /// <param name="items">The inserted items.</param>
    private void Insert(int index, IList items)
    {
        for (var offset = 0; offset < items.Count; offset++)
        {
            _nextIdentity++;
            _source.Insert(index + offset, new(_nextIdentity, items[offset]));
        }
    }

    /// <summary>Moves a contiguous range of source occurrences.</summary>
    /// <param name="oldIndex">The current first position.</param>
    /// <param name="newIndex">The destination first position.</param>
    /// <param name="count">The occurrence count.</param>
    private void Move(int oldIndex, int newIndex, int count)
    {
        var moved = _source.GetRange(oldIndex, count);
        _source.RemoveRange(oldIndex, count);
        _source.InsertRange(newIndex, moved);
    }

    /// <summary>Associates an item occurrence with a stable identity.</summary>
    /// <param name="Identity">The occurrence identity.</param>
    /// <param name="Item">The item, which may be null.</param>
    internal sealed record Entry(long Identity, object? Item);
}

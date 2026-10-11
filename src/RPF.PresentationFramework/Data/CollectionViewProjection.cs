// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Collections.Specialized;
using System.Runtime.InteropServices;

namespace System.Windows.Data;

/// <summary>Tracks source occurrences independently of item equality and reference duplication.</summary>
internal sealed class CollectionViewProjection
{
    /// <summary>Stores the source occurrences in source order.</summary>
    private readonly List<Entry> _source = [];

    /// <summary>Stores the next stable occurrence identity.</summary>
    private long _nextIdentity;

    /// <summary>Identifies changes to the source occurrence snapshot across reentrant callbacks.</summary>
    private long _version;

    /// <summary>Gets the tracked source occurrences.</summary>
    internal IReadOnlyList<Entry> SourceEntries => _source;

    /// <summary>Gets the current source occurrence version.</summary>
    internal long Version => _version;

    /// <summary>Validates positioned ranges before either a shadow copy or occurrence list is changed.</summary>
    /// <param name="args">The source change.</param>
    /// <param name="count">The current source snapshot count.</param>
    /// <returns>Whether all positions describe valid snapshot ranges.</returns>
    internal static bool CanApply(NotifyCollectionChangedEventArgs args, int count) => args.Action switch
    {
        NotifyCollectionChangedAction.Add => args.NewItems is not null && args.NewStartingIndex >= 0 && args.NewStartingIndex <= count,
        NotifyCollectionChangedAction.Remove => IsValidOldRange(args, count),
        NotifyCollectionChangedAction.Replace => IsValidOldRange(args, count) && args.NewItems is not null && args.NewStartingIndex == args.OldStartingIndex,
        NotifyCollectionChangedAction.Move => IsValidOldRange(args, count) && args.NewStartingIndex >= 0 && args.NewStartingIndex <= count - args.OldItems!.Count,
        _ => false,
    };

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

        _version++;
    }

    /// <summary>Aligns source positions during reset while retaining occurrences used by the old local view.</summary>
    /// <param name="source">The source order immediately before a nested notification.</param>
    /// <param name="pendingIndex">The slot selected for the active add transaction.</param>
    /// <param name="pendingIdentity">The identity of the pending decoration.</param>
    /// <param name="pendingItem">The item represented by the pending decoration.</param>
    /// <returns>The identity of the selected source slot, independently of the decoration.</returns>
    internal long AlignResetSource(IList source, int pendingIndex, long pendingIdentity, object? pendingItem)
    {
        var nullOccurrences = new Queue<Entry>();
        var occurrences = IndexResetOccurrences(pendingIdentity, nullOccurrences);
        _source.Clear();
        for (var index = 0; index < source.Count; index++)
        {
            var item = source[index];
            if (index == pendingIndex && ReferenceEquals(item, pendingItem))
            {
                _source.Add(new(pendingIdentity, item));
                continue;
            }

            var matches = item is null ? nullOccurrences : occurrences.GetValueOrDefault(item);
            if (matches is not null && matches.TryDequeue(out var match))
            {
                _source.Add(match);
                continue;
            }

            _nextIdentity++;
            _source.Add(new(_nextIdentity, item));
        }

        _version++;
        return (uint)pendingIndex < (uint)_source.Count ? _source[pendingIndex].Identity : 0;
    }

    /// <summary>Applies a positioned source notification without reading the live source.</summary>
    /// <param name="args">The source change.</param>
    /// <returns>Whether the notification was applied without requiring a source snapshot.</returns>
    internal bool TryApply(NotifyCollectionChangedEventArgs args)
    {
        var applied = CanApply(args, _source.Count) &&
            (TryApplyAdd(args) || TryApplyRemove(args) || TryApplyReplace(args) || TryApplyMove(args));
        if (applied)
        {
            _version++;
        }

        return applied;
    }

    /// <summary>Checks that a positioned old-item range lies entirely inside the snapshot.</summary>
    /// <param name="args">The source change.</param>
    /// <param name="count">The snapshot count.</param>
    /// <returns>Whether the old range is valid.</returns>
    private static bool IsValidOldRange(NotifyCollectionChangedEventArgs args, int count) =>
        args.OldItems is not null && args.OldStartingIndex >= 0 && args.OldStartingIndex <= count - args.OldItems.Count;

    /// <summary>Indexes the old source identities by reference in occurrence order.</summary>
    /// <param name="pendingIdentity">The reserved decoration identity.</param>
    /// <param name="nullOccurrences">The old occurrences of null.</param>
    /// <returns>The old non-null occurrences grouped by reference.</returns>
    private Dictionary<object, Queue<Entry>> IndexResetOccurrences(long pendingIdentity, Queue<Entry> nullOccurrences)
    {
        Dictionary<object, Queue<Entry>> occurrences = [with(comparer: ReferenceEqualityComparer.Instance)];
        foreach (var entry in _source)
        {
            if (entry.Identity == pendingIdentity)
            {
                continue;
            }

            if (entry.Item is null)
            {
                nullOccurrences.Enqueue(entry);
                continue;
            }

            ref var entries = ref CollectionsMarshal.GetValueRefOrAddDefault(occurrences, entry.Item, out _);
            entries ??= new();
            entries.Enqueue(entry);
        }

        return occurrences;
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

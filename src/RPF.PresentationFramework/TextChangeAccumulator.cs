// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls;

/// <summary>Combines edits using positions in the evolving text container.</summary>
internal sealed class TextChangeAccumulator
{
    /// <summary>Stores changes in current container order.</summary>
    private readonly List<TextChange> _changes = [];

    /// <summary>Initializes a new instance of the <see cref="TextChangeAccumulator"/> class.</summary>
    /// <param name="changes">The previously accumulated spans.</param>
    internal TextChangeAccumulator(IEnumerable<TextChange>? changes = null)
    {
        if (changes is null)
        {
            return;
        }

        foreach (var change in changes)
        {
            _changes.Add(new() { Offset = change.Offset, AddedLength = change.AddedLength, RemovedLength = change.RemovedLength });
        }
    }

    /// <summary>Reverses spans into the restored container's coordinate system.</summary>
    /// <param name="changes">The forward changes.</param>
    /// <returns>The inverse changes.</returns>
    internal static TextChange[] Invert(TextChange[]? changes)
    {
        if (changes is null)
        {
            return [];
        }

        var offsetDelta = 0;
        var result = new TextChange[changes.Length];
        for (var index = 0; index < changes.Length; index++)
        {
            var change = changes[index];
            result[index] = new() { Offset = change.Offset + offsetDelta, AddedLength = change.RemovedLength, RemovedLength = change.AddedLength };
            offsetDelta += change.RemovedLength - change.AddedLength;
        }

        return result;
    }

    /// <summary>Gets an independent snapshot of the accumulated changes.</summary>
    /// <returns>The changed spans.</returns>
    internal TextChange[] Snapshot()
    {
        var result = new TextChange[_changes.Count];
        for (var index = 0; index < _changes.Count; index++)
        {
            var change = _changes[index];
            result[index] = new() { Offset = change.Offset, AddedLength = change.AddedLength, RemovedLength = change.RemovedLength };
        }

        return result;
    }

    /// <summary>Adds a replacement to the evolving container.</summary>
    /// <param name="offset">The current position.</param>
    /// <param name="removed">The deleted length.</param>
    /// <param name="added">The inserted length.</param>
    internal void Add(int offset, int removed, int added)
    {
        if (removed != 0)
        {
            Remove(offset, removed);
        }

        if (added == 0)
        {
            return;
        }

        TextChange? previous = null;
        foreach (var change in _changes)
        {
            if (change.Offset <= offset && change.Offset + change.AddedLength >= offset)
            {
                previous = change;
            }
        }

        foreach (var change in _changes)
        {
            if (change != previous && change.Offset >= offset)
            {
                change.Offset += added;
            }
        }

        if (previous is not null)
        {
            previous.AddedLength += added;
            return;
        }

        _changes.Add(new() { Offset = offset, AddedLength = added });
        _changes.Sort(static (left, right) => left.Offset.CompareTo(right.Offset));
    }

    /// <summary>Combines a deletion with spans it touches.</summary>
    /// <param name="offset">The deletion position.</param>
    /// <param name="length">The deleted length.</param>
    private void Remove(int offset, int length)
    {
        var end = offset + length;
        var removed = length;
        var added = 0;
        var start = offset;
        foreach (var change in _changes.ToArray())
        {
            if (change.Offset > end)
            {
                change.Offset -= length;
                continue;
            }

            if (change.Offset + change.AddedLength < offset)
            {
                continue;
            }

            var overlap = Math.Max(0, Math.Min(end, change.Offset + change.AddedLength) - Math.Max(offset, change.Offset));
            start = Math.Min(start, change.Offset);
            removed += change.RemovedLength - overlap;
            added += change.AddedLength - overlap;
            _ = _changes.Remove(change);
        }

        if (removed == 0 && added == 0)
        {
            return;
        }

        _changes.Add(new() { Offset = start, AddedLength = added, RemovedLength = removed });
        _changes.Sort(static (left, right) => left.Offset.CompareTo(right.Offset));
    }
}

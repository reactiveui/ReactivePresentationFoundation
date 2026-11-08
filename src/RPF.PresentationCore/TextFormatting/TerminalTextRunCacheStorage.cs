// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace System.Windows.Media.TextFormatting;

/// <summary>Caches terminal runs in reference-coalesced intervals without allocating per character.</summary>
internal sealed class TerminalTextRunCacheStorage : ITextRunCacheStorage
{
    /// <summary>The ordered, disjoint retained intervals.</summary>
    private readonly List<(int Start, int End, TextEndOfLine Run)> _spans = [];

    /// <inheritdoc/>
    public void Change(int textSourceCharacterIndex, int addition, int removal)
    {
        if (textSourceCharacterIndex < 0)
        {
            return;
        }

        var position = Find(textSourceCharacterIndex);
        if (position == _spans.Count)
        {
            return;
        }

        _spans.RemoveRange(position, _spans.Count - position);
    }

    /// <summary>Gets the retained run and remaining interval length at a source position.</summary>
    /// <param name="index">The requested source position.</param>
    /// <returns>The run and remaining length, or an empty result.</returns>
    internal (TextEndOfLine? Run, int Length) Get(int index)
    {
        var position = Find(index);
        return position < _spans.Count && _spans[position].Start <= index
            ? (_spans[position].Run, _spans[position].End - index)
            : default;
    }

    /// <summary>Retains a validated run, clearing the tail of the last overlapped interval.</summary>
    /// <param name="index">The source position.</param>
    /// <param name="run">The validated terminator.</param>
    internal void Set(int index, TextEndOfLine run)
    {
        var end = index + run.Length;
        var first = Find(index);
        var last = Find(end - 1);
        var removeEnd = last < _spans.Count && _spans[last].Start < end ? last + 1 : last;
        if (first < _spans.Count && _spans[first].Start < index)
        {
            var prefix = _spans[first];
            _spans[first] = (prefix.Start, index, prefix.Run);
            first++;
        }

        if (removeEnd > first)
        {
            _spans.RemoveRange(first, removeEnd - first);
        }

        InsertCoalesced(first, index, end, run);
    }

    /// <summary>Joins reference-identical neighbors when inserting a retained interval.</summary>
    /// <param name="first">The insertion position.</param>
    /// <param name="index">The interval start.</param>
    /// <param name="end">The interval end.</param>
    /// <param name="run">The retained terminal.</param>
    private void InsertCoalesced(int first, int index, int end, TextEndOfLine run)
    {
        if (first > 0 && _spans[first - 1].End == index && ReferenceEquals(_spans[first - 1].Run, run))
        {
            index = _spans[first - 1].Start;
            first--;
            _spans.RemoveAt(first);
        }

        if (first < _spans.Count && _spans[first].Start == end && ReferenceEquals(_spans[first].Run, run))
        {
            end = _spans[first].End;
            _spans.RemoveAt(first);
        }

        _spans.Insert(first, (index, end, run));
    }

    /// <summary>Finds the first interval ending after the requested position.</summary>
    /// <param name="index">The requested position.</param>
    /// <returns>The interval position or the interval count.</returns>
    private int Find(int index)
    {
        const int Half = 2;
        var lower = 0;
        var upper = _spans.Count;
        while (lower < upper)
        {
            var middle = lower + ((upper - lower) / Half);
            if (_spans[middle].End <= index)
            {
                lower = middle + 1;
            }
            else
            {
                upper = middle;
            }
        }

        return lower;
    }
}

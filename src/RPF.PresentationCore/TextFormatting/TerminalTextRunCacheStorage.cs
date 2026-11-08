// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace System.Windows.Media.TextFormatting;

/// <summary>Caches only the single-character paragraph terminators supported by portable measurement.</summary>
internal sealed class TerminalTextRunCacheStorage : ITextRunCacheStorage
{
    /// <summary>The accepted runs indexed by their source position, independent of the source or formatter.</summary>
    private readonly SortedDictionary<int, TextEndOfParagraph> _runs = [];

    /// <inheritdoc/>
    public void Change(int textSourceCharacterIndex, int addition, int removal)
    {
        if (textSourceCharacterIndex < 0)
        {
            return;
        }

        // WPF clears from the beginning of the containing span through the active range.
        // Adjacent positions referencing the same run form a single span, even for terminators.
        var start = textSourceCharacterIndex;
        if (_runs.TryGetValue(start, out var run))
        {
            while (start > 0 && _runs.TryGetValue(start - 1, out var previous) && ReferenceEquals(previous, run))
            {
                start--;
            }
        }

        List<int> removed = [];
        foreach (var index in _runs.Keys)
        {
            if (index >= start)
            {
                removed.Add(index);
            }
        }

        foreach (var index in removed)
        {
            _ = _runs.Remove(index);
        }
    }

    /// <summary>Gets an accepted run at the requested position.</summary>
    /// <param name="index">The source position.</param>
    /// <returns>The cached terminator, or null.</returns>
    internal TextEndOfParagraph? Get(int index) => _runs.GetValueOrDefault(index);

    /// <summary>Retains an accepted run after a successful source callback.</summary>
    /// <param name="index">The source position.</param>
    /// <param name="run">The validated single-character terminator.</param>
    internal void Set(int index, TextEndOfParagraph run)
    {
        // A reentrant source callback can populate this position before the outer fetch returns.
        // As in WPF, discard the overlapped span's remaining positions before replacing the run.
        if (_runs.TryGetValue(index, out var overlapped))
        {
            for (var end = index; _runs.TryGetValue(end, out var current) && ReferenceEquals(current, overlapped); end++)
            {
                _ = _runs.Remove(end);
                if (end == int.MaxValue)
                {
                    break;
                }
            }
        }

        _runs[index] = run;
    }
}

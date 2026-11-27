// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media;

#nullable disable annotations

namespace System.Windows.Input;

/// <content>Keeps the recent pointer positions that <c>Mouse.GetIntermediatePoints</c> returns.</content>
public abstract partial class MouseDevice
{
    /// <summary>The number of positions that are kept, as many as the history of the system holds in WPF.</summary>
    private const int HistoryCapacity = 64;

    /// <summary>Stores the recent pointer positions in the coordinates of the top of the visual tree, as a ring.</summary>
    private Point[] _history;

    /// <summary>Stores the number of positions in the ring.</summary>
    private int _historyCount;

    /// <summary>Stores where the next position goes in the ring.</summary>
    private int _historyNext;

    /// <summary>Stores the top of the visual tree that the positions in the ring are relative to.</summary>
    private Visual _historyRoot;

    /// <summary>Copies the recorded positions, newest first, into an array, relative to an element.</summary>
    /// <param name="relativeTo">The element the positions are relative to.</param>
    /// <param name="points">The array that receives the positions.</param>
    /// <returns>The number of positions written.</returns>
    internal int CopyHistory(IInputElement relativeTo, Point[] points)
    {
        var count = Math.Min(_historyCount, points.Length);
        for (var index = 0; index < count; index++)
        {
            var slot = (_historyNext + HistoryCapacity - 1 - index) % HistoryCapacity;
            points[index] = MouseGeometry.FromRoot(_history[slot], relativeTo);
        }

        return count;
    }

    /// <summary>Gets the top of the visual tree that the recorded positions are relative to.</summary>
    /// <returns>The top of the visual tree, or null when no position was recorded.</returns>
    internal Visual HistoryRoot() => _historyCount > 0 ? _historyRoot : null;

    /// <summary>Records a pointer position, unless it repeats the last one.</summary>
    /// <param name="root">The top of the visual tree.</param>
    /// <param name="rootPosition">The position in the coordinates of the top of the visual tree.</param>
    private void RecordHistory(Visual root, Point rootPosition)
    {
        _history ??= new Point[HistoryCapacity];
        if (!ReferenceEquals(_historyRoot, root))
        {
            _historyRoot = root;
            _historyCount = 0;
            _historyNext = 0;
        }
        else if (_historyCount > 0 && _history[(_historyNext + HistoryCapacity - 1) % HistoryCapacity] == rootPosition)
        {
            return;
        }

        _history[_historyNext] = rootPosition;
        _historyNext = (_historyNext + 1) % HistoryCapacity;
        _historyCount = Math.Min(_historyCount + 1, HistoryCapacity);
    }
}

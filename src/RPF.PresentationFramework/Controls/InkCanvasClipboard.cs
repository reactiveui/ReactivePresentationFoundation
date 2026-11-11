// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Ink;

namespace System.Windows.Controls;

/// <summary>Stores copied strokes in a process-wide buffer.</summary>
/// <remarks>
/// Ink Serialized Format is not available on every platform, so strokes are not placed on the operating system
/// clipboard; copy and paste work between the ink canvases of the current process only.
/// </remarks>
internal static class InkCanvasClipboard
{
    /// <summary>The synchronization object of the buffer.</summary>
    private static readonly Lock Gate = new();

    /// <summary>The copied strokes.</summary>
    private static StrokeCollection? _buffer;

    /// <summary>Copies strokes.</summary>
    /// <param name="strokes">The strokes to copy.</param>
    internal static void Copy(StrokeCollection strokes)
    {
        var copy = strokes.Clone();
        lock (Gate)
        {
            _buffer = copy;
        }
    }

    /// <summary>Determines whether strokes can be pasted.</summary>
    /// <returns><see langword="true"/> when strokes are available.</returns>
    internal static bool CanPaste()
    {
        lock (Gate)
        {
            return _buffer is { Count: > 0 };
        }
    }

    /// <summary>Reads the copied strokes.</summary>
    /// <returns>New strokes, or <see langword="null"/> when none are available.</returns>
    internal static StrokeCollection? Read()
    {
        lock (Gate)
        {
            return _buffer?.Clone();
        }
    }
}

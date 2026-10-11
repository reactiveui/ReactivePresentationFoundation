// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Ink;

namespace System.Windows.Controls;

#nullable disable annotations

/// <summary>Provides the old and new stroke collections when an ink canvas's strokes are replaced.</summary>
public class InkCanvasStrokesReplacedEventArgs : EventArgs
{
    /// <summary>Initializes a new instance of the <see cref="InkCanvasStrokesReplacedEventArgs"/> class.</summary>
    /// <param name="newStrokes">The replacement stroke collection.</param>
    /// <param name="previousStrokes">The previous stroke collection.</param>
    internal InkCanvasStrokesReplacedEventArgs(StrokeCollection newStrokes, StrokeCollection previousStrokes)
    {
        ArgumentNullException.ThrowIfNull(newStrokes);
        ArgumentNullException.ThrowIfNull(previousStrokes);

        NewStrokes = newStrokes;
        PreviousStrokes = previousStrokes;
    }

    /// <summary>Gets the replacement stroke collection.</summary>
    public StrokeCollection NewStrokes { get; }

    /// <summary>Gets the previous stroke collection.</summary>
    public StrokeCollection PreviousStrokes { get; }
}

#nullable restore annotations

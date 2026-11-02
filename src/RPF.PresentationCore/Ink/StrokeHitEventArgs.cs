// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.Generic;

namespace System.Windows.Ink;

#nullable disable annotations

/// <summary>Provides data for a stroke that an eraser passed over.</summary>
public class StrokeHitEventArgs : EventArgs
{
    /// <summary>Stores the path the eraser followed.</summary>
    private readonly Point[] _eraserPath;

    /// <summary>Stores the shape of the eraser.</summary>
    private readonly StylusShape _eraserShape;

    /// <summary>Initializes a new instance of the <see cref="StrokeHitEventArgs"/> class.</summary>
    /// <param name="hitStroke">The stroke that the eraser passed over.</param>
    /// <param name="eraserPath">The path the eraser followed.</param>
    /// <param name="eraserShape">The shape of the eraser.</param>
    internal StrokeHitEventArgs(Stroke hitStroke, IEnumerable<Point> eraserPath, StylusShape eraserShape)
    {
        HitStroke = hitStroke;
        _eraserPath = [.. eraserPath];
        _eraserShape = eraserShape;
    }

    /// <summary>Gets the stroke that the eraser passed over.</summary>
    public Stroke HitStroke { get; }

    /// <summary>Gets the parts of the stroke that remain after the eraser passes over it.</summary>
    /// <returns>The remaining strokes.</returns>
    public StrokeCollection GetPointEraseResults() => HitStroke.GetEraseResult(_eraserPath, _eraserShape);
}

/// <summary>Represents the method that handles a stroke that an eraser passed over.</summary>
/// <param name="sender">The object that raised the event.</param>
/// <param name="e">The event data.</param>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "CA1711", Justification = "Preserve the canonical public WPF StrokeHitEventHandler delegate name.")]
public delegate void StrokeHitEventHandler(object sender, StrokeHitEventArgs e);

#nullable restore annotations

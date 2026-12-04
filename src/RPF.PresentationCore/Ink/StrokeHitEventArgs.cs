// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace System.Windows.Ink;

#nullable disable annotations

/// <summary>Provides data for a stroke that an eraser passed over.</summary>
public class StrokeHitEventArgs : EventArgs
{
    /// <summary>Stores the parts of the stroke that the eraser passed over.</summary>
    private readonly StrokeIntersection[] _hitFragments;

    /// <summary>Initializes a new instance of the <see cref="StrokeHitEventArgs"/> class.</summary>
    /// <param name="hitStroke">The stroke that the eraser passed over.</param>
    /// <param name="hitFragments">The parts of the stroke that the eraser passed over.</param>
    internal StrokeHitEventArgs(Stroke hitStroke, StrokeIntersection[] hitFragments)
    {
        HitStroke = hitStroke;
        _hitFragments = hitFragments;
    }

    /// <summary>Gets the stroke that the eraser passed over.</summary>
    public Stroke HitStroke { get; }

    /// <summary>Gets the parts of the stroke that remain after the eraser passes over it.</summary>
    /// <returns>The remaining strokes.</returns>
    public StrokeCollection GetPointEraseResults() => HitStroke.Erase(_hitFragments);
}

/// <summary>Represents the method that handles a stroke that an eraser passed over.</summary>
/// <param name="sender">The object that raised the event.</param>
/// <param name="e">The event data.</param>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "CA1711", Justification = "Preserve the canonical public WPF StrokeHitEventHandler delegate name.")]
public delegate void StrokeHitEventHandler(object sender, StrokeHitEventArgs e);

#nullable restore annotations

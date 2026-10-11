// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Portions adapted from .NET WPF, licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses those portions under the MIT license.
namespace System.Windows.Media.TextFormatting;

#nullable disable annotations

/// <summary>Defines text content that is measured, hit tested, and drawn as a whole.</summary>
public abstract class TextEmbeddedObject : TextRun
{
    /// <summary>Gets the line breaking condition before this text object.</summary>
    public abstract LineBreakCondition BreakBefore { get; }

    /// <summary>Gets the line breaking condition after this text object.</summary>
    public abstract LineBreakCondition BreakAfter { get; }

    /// <summary>Gets a value indicating whether the text object has a fixed size regardless of its position in a line.</summary>
    public abstract bool HasFixedSize { get; }

    /// <summary>Gets text object measurement metrics that fit within the specified remaining paragraph width.</summary>
    /// <param name="remainingParagraphWidth">The remaining width of the paragraph.</param>
    /// <returns>The text object metrics.</returns>
    public abstract TextEmbeddedObjectMetrics Format(double remainingParagraphWidth);

    /// <summary>Gets the computed bounding box of the text object.</summary>
    /// <param name="rightToLeft">A value indicating whether the run is drawn from right to left.</param>
    /// <param name="sideways">A value indicating whether the run is drawn with its side parallel to the baseline.</param>
    /// <returns>The computed bounding box of the text object.</returns>
    public abstract Rect ComputeBoundingBox(bool rightToLeft, bool sideways);

    /// <summary>Draws the text object.</summary>
    /// <param name="drawingContext">The drawing context used to render the text object.</param>
    /// <param name="origin">The origin where the text object is drawn.</param>
    /// <param name="rightToLeft">A value indicating whether the run is drawn from right to left.</param>
    /// <param name="sideways">A value indicating whether the run is drawn with its side parallel to the baseline.</param>
    public abstract void Draw(DrawingContext drawingContext, Point origin, bool rightToLeft, bool sideways);
}

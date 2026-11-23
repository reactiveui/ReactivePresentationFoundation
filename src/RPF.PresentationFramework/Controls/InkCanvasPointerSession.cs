// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls;

/// <summary>The state of one pointer interaction on an <see cref="InkCanvas"/>.</summary>
internal sealed class InkCanvasPointerSession
{
    /// <summary>Initializes a new instance of the <see cref="InkCanvasPointerSession"/> class.</summary>
    /// <param name="kind">The kind of interaction.</param>
    /// <param name="start">The point where the interaction began.</param>
    internal InkCanvasPointerSession(InkCanvasPointerKind kind, Point start)
    {
        Kind = kind;
        Points = [start];
    }

    /// <summary>Gets the kind of interaction.</summary>
    internal InkCanvasPointerKind Kind { get; }

    /// <summary>Gets the points visited so far.</summary>
    internal List<Point> Points { get; }

    /// <summary>Gets the point where the interaction began.</summary>
    internal Point Start => Points[0];

    /// <summary>Gets the most recent point.</summary>
    internal Point Current => Points[^1];

    /// <summary>Gets a value indicating whether the interaction is driven by a stylus; otherwise the mouse drives it.</summary>
    internal bool FromStylus { get; init; }

    /// <summary>Gets the points of the stroke being collected, with their pressure.</summary>
    internal StylusPointCollection? StylusPoints { get; init; }

    /// <summary>Gets the drawing attributes of the stroke being collected, which are a copy of the default drawing attributes made when the stroke began.</summary>
    internal System.Windows.Ink.DrawingAttributes? StrokeAttributes { get; init; }

    /// <summary>Gets the selection bounds when the interaction began.</summary>
    internal Rect OriginalBounds { get; init; }

    /// <summary>Gets the selection handle being dragged.</summary>
    internal InkCanvasSelectionHitResult Handle { get; init; }

    /// <summary>Gets or sets the lasso of a selection interaction once the pointer moved far enough for it to start.</summary>
    internal InkCanvasLassoHelper? Lasso { get; set; }

    /// <summary>Gets or sets the incremental hit tester that selects the strokes the lasso encloses while it is drawn.</summary>
    internal System.Windows.Ink.IncrementalLassoHitTester? LassoTester { get; set; }

    /// <summary>Gets or sets a value indicating whether the lasso cannot start because the selection could not be cleared.</summary>
    internal bool LassoDisabled { get; set; }

    /// <summary>Gets or sets the number of points that the lasso has taken in.</summary>
    internal int LassoProcessed { get; set; }

    /// <summary>Gets or sets the incremental hit tester of the eraser while an erasing interaction is going on.</summary>
    internal System.Windows.Ink.IncrementalStrokeHitTester? Eraser { get; set; }
}

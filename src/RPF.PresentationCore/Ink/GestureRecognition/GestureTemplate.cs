// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Ink;

namespace MS.Internal.Ink.GestureRecognition;

/// <summary>The shape of one gesture as paths in the unit square: one path for each way to draw it (each starting point and direction of a closed shape).</summary>
internal sealed class GestureTemplate
{
    /// <summary>Initializes a new instance of the <see cref="GestureTemplate"/> class.</summary>
    /// <param name="gesture">The gesture.</param>
    /// <param name="variants">The paths, each of <see cref="GestureTemplateBuilder.SampleCount"/> positions in the unit square.</param>
    /// <param name="closed">Whether a stroke of the gesture ends where it starts.</param>
    /// <param name="minAspect">The lowest ratio of width to height of the bounds of a stroke of the gesture.</param>
    /// <param name="maxAspect">The highest ratio of width to height of the bounds of a stroke of the gesture.</param>
    /// <param name="allowsTwoStrokes">Whether the gesture can be drawn in two strokes.</param>
    internal GestureTemplate(ApplicationGesture gesture, GesturePoint[][] variants, bool closed, double minAspect, double maxAspect, bool allowsTwoStrokes)
    {
        Gesture = gesture;
        Variants = variants;
        Closed = closed;
        MinAspect = minAspect;
        MaxAspect = maxAspect;
        AllowsTwoStrokes = allowsTwoStrokes;
    }

    /// <summary>Gets the gesture.</summary>
    internal ApplicationGesture Gesture { get; }

    /// <summary>Gets the paths.</summary>
    internal GesturePoint[][] Variants { get; }

    /// <summary>Gets a value indicating whether a stroke of the gesture ends where it starts.</summary>
    internal bool Closed { get; }

    /// <summary>Gets the lowest ratio of width to height of the bounds of a stroke of the gesture.</summary>
    internal double MinAspect { get; }

    /// <summary>Gets the highest ratio of width to height of the bounds of a stroke of the gesture.</summary>
    internal double MaxAspect { get; }

    /// <summary>Gets a value indicating whether the gesture can be drawn in two strokes.</summary>
    internal bool AllowsTwoStrokes { get; }
}

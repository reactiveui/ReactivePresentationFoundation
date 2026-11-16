// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Wpf.Skia;

/// <summary>Applies retained visual transforms and geometry clips to their complete subtrees.</summary>
public sealed partial class SkiaVisualRenderer
{
    /// <summary>Applies the retained transform after the visual offset and before guidelines.</summary>
    /// <param name="visual">The retained visual.</param>
    /// <param name="canvas">The target canvas.</param>
    private static void ApplyRetainedVisualTransform(Visual visual, SKCanvas canvas)
    {
        if (VisualTreeHelper.GetTransform(visual) is not { } transform)
        {
            return;
        }

        PushDrawingTransform(canvas, new(transform));
    }

    /// <summary>Applies the retained geometry clip before the visual's layers.</summary>
    /// <param name="visual">The retained visual.</param>
    /// <param name="canvas">The target canvas.</param>
    private static void ApplyRetainedVisualClip(Visual visual, SKCanvas canvas)
    {
        if (VisualTreeHelper.GetClip(visual) is not { } clip)
        {
            return;
        }

        PushClip(canvas, new(clip.Bounds, clip));
    }
}

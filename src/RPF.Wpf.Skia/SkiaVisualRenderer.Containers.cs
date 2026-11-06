// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Wpf.Skia;

/// <summary>Applies retained container transforms and geometry clips to their complete subtrees.</summary>
public sealed partial class SkiaVisualRenderer
{
    /// <summary>Applies state after the visual offset and before drawing its local content.</summary>
    /// <param name="visual">The retained visual.</param>
    /// <param name="canvas">The target canvas.</param>
    private static void ApplyContainerVisualState(Visual visual, SKCanvas canvas)
    {
        if (VisualTreeHelper.GetTransform(visual) is { } transform)
        {
            PushDrawingTransform(canvas, new(transform));
        }

        if (visual is not ContainerVisual { Clip: { } clip })
        {
            return;
        }

        PushClip(canvas, new(clip.Bounds, clip));
    }
}

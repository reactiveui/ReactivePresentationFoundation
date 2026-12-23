// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Wpf.Skia;

/// <summary>Shares visual traversal with offscreen brush playback.</summary>
public sealed partial class SkiaVisualRenderer
{
    /// <summary>The maximum bounded visual traversal depth.</summary>
    private const int MaximumVisualDepth = 128;

    /// <summary>The active rendering path across nested brush playback.</summary>
    [ThreadStatic]
    private static HashSet<Visual>? _activeVisuals;

    /// <summary>The number of currently active visual tile traversals.</summary>
    [ThreadStatic]
    private static int _visualBrushDepth;

    /// <summary>The renderer whose root owns nested brush playback.</summary>
    [ThreadStatic]
    private static SkiaVisualRenderer? _activeRenderer;

    /// <summary>Paints a visual within the outer root without focus adorners or new lifetime scopes.</summary>
    /// <param name="canvas">The mapped tile canvas.</param>
    /// <param name="visual">The source visual.</param>
    internal static void PaintBrushVisual(SKCanvas canvas, Visual visual)
    {
        NoteLiveContent();
        _visualBrushDepth++;
        try
        {
            (_activeRenderer ?? new SkiaVisualRenderer()).RenderVisual(visual, canvas);
        }
        finally
        {
            _visualBrushDepth--;
        }
    }

    /// <summary>Plays cached root content without the root's offset, clip or opacity.</summary>
    /// <param name="canvas">The normalized cache canvas.</param>
    /// <param name="visual">The cache target.</param>
    internal static void PaintBitmapCacheVisual(SKCanvas canvas, Visual visual)
    {
        NoteLiveContent();
        visual.VerifyAccess();
        var active = EnterBrushVisualPath(visual);
        _visualBrushDepth++;
        try
        {
            (_activeRenderer ?? new SkiaVisualRenderer()).RenderBitmapCacheRoot(visual, canvas);
        }
        finally
        {
            _visualBrushDepth--;
            _ = active.Remove(visual);
        }
    }

    /// <summary>Computes positioned source bounds with a bounded recursion path.</summary>
    /// <param name="visual">The source visual.</param>
    /// <returns>The bounds in the root's containing coordinate space.</returns>
    internal static Rect GetBrushVisualBounds(Visual visual)
    {
        visual.VerifyAccess();
        return PositionBounds(visual, VisualTreeHelper.GetDescendantBounds(visual));
    }

    /// <summary>Transforms local bounds to the containing coordinate space.</summary>
    /// <param name="visual">The positioned visual.</param>
    /// <param name="bounds">The local bounds.</param>
    /// <returns>The clipped bounds in parent coordinates.</returns>
    private static Rect PositionBounds(Visual visual, Rect bounds)
    {
        if (VisualTreeHelper.GetClip(visual) is { } clip)
        {
            bounds.Intersect(clip.Bounds);
        }

        if (RPF.Presentation.IVisualLayoutClipProvider.GetSupplementalLayoutClip(visual) is { } layoutClip)
        {
            bounds.Intersect(layoutClip);
        }

        if (!bounds.IsEmpty && VisualTreeHelper.GetTransform(visual) is { } transform)
        {
            bounds = transform.TransformBounds(bounds);
        }

        if (bounds.IsEmpty || bounds.Width <= 0 || bounds.Height <= 0)
        {
            return Rect.Empty;
        }

        bounds.Offset(visual.Bounds.X, visual.Bounds.Y);
        return bounds;
    }

    /// <summary>Identifies visuals excluded by the production traversal.</summary>
    /// <param name="visual">The source visual.</param>
    /// <returns>Whether the subtree contributes no rendered content.</returns>
    private static bool IsUnpaintedVisual(Visual visual) => visual is UIElement { Visibility: not Visibility.Visible } or UIElement { Opacity: <= 0 };

    /// <summary>Enters one bounded rendering path while preserving cleanup on rejection.</summary>
    /// <param name="visual">The next source visual.</param>
    /// <returns>The active path to retire after playback.</returns>
    private static HashSet<Visual> EnterBrushVisualPath(Visual visual)
    {
        var active = _activeVisuals ??= [with(comparer: ReferenceEqualityComparer.Instance)];
        if (!active.Add(visual))
        {
            throw new InvalidOperationException("A visual contains a recursive rendering graph.");
        }

        if (active.Count <= MaximumVisualDepth)
        {
            return active;
        }

        _ = active.Remove(visual);
        throw new NotSupportedException("Visual rendering graphs cannot exceed 128 nested visuals.");
    }
}

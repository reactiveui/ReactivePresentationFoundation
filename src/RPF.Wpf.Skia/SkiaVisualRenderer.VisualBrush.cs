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

    /// <summary>Paints a visual without focus adorners or viewport lifetime scopes.</summary>
    /// <param name="canvas">The mapped tile canvas.</param>
    /// <param name="visual">The source visual.</param>
    internal static void PaintBrushVisual(SKCanvas canvas, Visual visual)
    {
        _visualBrushDepth++;
        try
        {
            new SkiaVisualRenderer().RenderVisual(visual, canvas);
        }
        finally
        {
            _visualBrushDepth--;
        }
    }

    /// <summary>Computes positioned source bounds with a bounded recursion path.</summary>
    /// <param name="visual">The source visual.</param>
    /// <returns>The bounds in the root's containing coordinate space.</returns>
    internal static Rect GetBrushVisualBounds(Visual visual) => GetBrushVisualBounds(visual, [with(comparer: ReferenceEqualityComparer.Instance)]);

    /// <summary>Unions positioned content and child bounds while rejecting recursive trees.</summary>
    /// <param name="visual">The current visual.</param>
    /// <param name="active">The active bounds path.</param>
    /// <returns>The positioned subtree bounds.</returns>
    private static Rect GetBrushVisualBounds(Visual visual, HashSet<Visual> active)
    {
        visual.VerifyAccess();
        if (IsUnpaintedVisual(visual))
        {
            return Rect.Empty;
        }

        if (!active.Add(visual))
        {
            throw new InvalidOperationException("A visual contains a recursive bounds graph.");
        }

        try
        {
            if (active.Count > MaximumVisualDepth)
            {
                throw new NotSupportedException("Visual bounds graphs cannot exceed 128 nested visuals.");
            }

            var bounds = VisualTreeHelper.GetContentBounds(visual);

            // Generic containers with no area contribute no ink at the local origin.
            // UIElement content continues to use its arranged bounds model.
            if (bounds.Width <= 0 || bounds.Height <= 0)
            {
                bounds = Rect.Empty;
            }

            foreach (var child in visual.DrawingChildren)
            {
                bounds.Union(GetBrushVisualBounds(child, active));
            }

            if (visual is UIElement { ClipToBounds: true } clipped)
            {
                bounds.Intersect(new(0, 0, clipped.RenderSize.Width, clipped.RenderSize.Height));
            }

            if (visual is RPF.Presentation.IVisualLayoutClipProvider { LayoutClip: { } layoutClip })
            {
                bounds.Intersect(layoutClip);
            }

            if (!bounds.IsEmpty)
            {
                bounds.Offset(visual.Bounds.X, visual.Bounds.Y);
            }

            return bounds;
        }
        finally
        {
            _ = active.Remove(visual);
        }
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

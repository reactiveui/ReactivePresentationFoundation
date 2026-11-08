// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media;

/// <summary>Measures visual command ink without creating retained resource observers.</summary>
internal static class VisualInkBounds
{
    /// <summary>The active path includes embedded drawing commands and declared children.</summary>
    [ThreadStatic]
    private static HashSet<Visual>? _active;

    /// <summary>Measures content in local coordinates.</summary>
    /// <param name="visual">The source visual.</param>
    /// <returns>The local command ink.</returns>
    internal static Rect GetContentBounds(Visual visual) => Measure(visual, false, false);

    /// <summary>Measures the geometric subtree before the root clip and offset.</summary>
    /// <param name="visual">The source visual.</param>
    /// <returns>The inner-space bounds.</returns>
    internal static Rect GetInnerBounds(Visual visual) => NormalizeBounds(Measure(visual, true, false));

    /// <summary>Measures geometric subtree bounds including the root clip and offset.</summary>
    /// <param name="visual">The source visual.</param>
    /// <returns>The outer-space bounds.</returns>
    internal static Rect GetOuterBounds(Visual visual) => Measure(visual, true, true);

    /// <summary>Walks one bounded path and releases it even if rendering fails.</summary>
    /// <param name="visual">The current source.</param>
    /// <param name="children">Whether to include descendants.</param>
    /// <param name="outer">Whether to apply the current node's clip and position.</param>
    /// <returns>The geometric ink bounds.</returns>
    private static Rect Measure(Visual visual, bool children, bool outer)
    {
        ArgumentNullException.ThrowIfNull(visual);
        visual.VerifyAccess();
        var active = _active ??= [with(comparer: ReferenceEqualityComparer.Instance)];
        if (!active.Add(visual))
        {
            throw new InvalidOperationException("A visual contains a recursive bounds graph.");
        }

        try
        {
            if (active.Count > 128)
            {
                throw new NotSupportedException("Visual bounds graphs cannot exceed 128 nested visuals.");
            }

            // A plain DrawingRecorder owns only commands; unlike a temporary DrawingVisual,
            // closing it never attaches geometry, brush, video, or visual observers.
            using RPF.Presentation.DrawingRecorder context = new() { IncludeHiddenContent = true };
            visual.RenderDrawing(context);
            context.Close();
            var bounds = visual switch
            {
                DrawingVisual drawing => drawing.RetainedContentBounds,
                Media3D.Viewport3DVisual viewport => viewport.ContentBounds,
                _ => DrawingVisual.MeasureCommandBounds(context.Commands),
            };
            if (children)
            {
                foreach (var child in visual.DrawingChildren)
                {
                    if (!IsEmbedded(context.Commands, child))
                    {
                        bounds.Union(GetOuterBounds(child));
                    }
                }
            }

            return outer ? ApplyOuterBounds(visual, bounds) : bounds;
        }
        finally
        {
            _ = active.Remove(visual);
        }
    }

    /// <summary>Applies the available clip and offset properties.</summary>
    /// <param name="visual">The current node.</param>
    /// <param name="bounds">The inner-space rectangle.</param>
    /// <returns>The outer-space rectangle.</returns>
    private static Rect ApplyOuterBounds(Visual visual, Rect bounds)
    {
        if (visual is ContainerVisual { Clip: { } geometry })
        {
            bounds.Intersect(geometry.Bounds);
        }

        if (visual is UIElement { ClipToBounds: true } element)
        {
            bounds.Intersect(new(0, 0, element.RenderSize.Width, element.RenderSize.Height));
        }

        if (visual is RPF.Presentation.IVisualLayoutClipProvider { LayoutClip: { } clip })
        {
            bounds.Intersect(clip);
        }

        if (visual.LocalTransform is { } transform && !bounds.IsEmpty)
        {
            bounds = transform.TransformBounds(bounds);
        }

        if (!bounds.IsEmpty)
        {
            bounds.Offset(visual.Bounds.X, visual.Bounds.Y);
        }

        return NormalizeBounds(bounds);
    }

    /// <summary>Reports unbounded ink when a subtree calculation produces an indeterminate bound.</summary>
    /// <param name="bounds">The calculated rectangle.</param>
    /// <returns>The normalized subtree bounds.</returns>
    private static Rect NormalizeBounds(Rect bounds) =>
        double.IsNaN(bounds.X) || double.IsNaN(bounds.Y) || double.IsNaN(bounds.Width) || double.IsNaN(bounds.Height)
            ? new(double.NegativeInfinity, double.NegativeInfinity, double.PositiveInfinity, double.PositiveInfinity)
            : bounds;

    /// <summary>Detects children whose command already applies drawing clips.</summary>
    /// <param name="commands">The local command stream.</param>
    /// <param name="child">The child visual.</param>
    /// <returns>Whether the child is already embedded.</returns>
    private static bool IsEmbedded(IReadOnlyList<DrawCommand> commands, Visual child)
    {
        foreach (var command in commands)
        {
            if (command is VisualDrawCommand embedded && ReferenceEquals(embedded.Visual, child))
            {
                return true;
            }
        }

        return false;
    }
}

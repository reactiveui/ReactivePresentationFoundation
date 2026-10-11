// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Wpf.Skia;

/// <summary>Plays supported live drawing resource graphs into image destinations.</summary>
public sealed partial class SkiaVisualRenderer
{
    /// <summary>The bounded recursion depth for retained drawing traversal.</summary>
    private const int MaximumDrawingDepth = 128;

    /// <summary>Validates drawing-brush content before reading recursive bounds.</summary>
    /// <param name="drawing">The retained content.</param>
    internal static void ValidateBrushDrawing(Drawing drawing) => ValidateDrawingGraph(drawing, [with(comparer: ReferenceEqualityComparer.Instance)]);

    /// <summary>Paints validated drawing-brush content in drawing coordinates.</summary>
    /// <param name="canvas">The mapped tile canvas.</param>
    /// <param name="drawing">The validated content.</param>
    internal static void PaintBrushDrawing(SKCanvas canvas, Drawing drawing) => PaintDrawing(canvas, drawing);

    /// <summary>Validates the graph before bounds traversal and draws the mapped image.</summary>
    /// <param name="canvas">The target canvas.</param>
    /// <param name="image">The vector image resource.</param>
    /// <param name="destination">The destination rectangle.</param>
    private static void DrawDrawingImage(SKCanvas canvas, DrawingImage image, Rect destination)
    {
        if (image.Drawing is not { } drawing)
        {
            return;
        }

        ValidateDrawingGraph(drawing, [with(comparer: ReferenceEqualityComparer.Instance)]);
        PaintDrawingImage(canvas, image, destination);
    }

    /// <summary>Checks recursive image/group references and unsupported composition settings.</summary>
    /// <param name="drawing">The current resource.</param>
    /// <param name="active">The active recursion path, allowing shared acyclic resources.</param>
    private static void ValidateDrawingGraph(Drawing drawing, HashSet<Drawing> active)
    {
        if (active.Count >= MaximumDrawingDepth)
        {
            throw new NotSupportedException("Drawing resource graphs cannot exceed 128 nested drawings.");
        }

        if (!active.Add(drawing))
        {
            throw new InvalidOperationException("A drawing image contains a recursive resource graph.");
        }

        try
        {
            ValidateDrawingNode(drawing, active);
        }
        finally
        {
            _ = active.Remove(drawing);
        }
    }

    /// <summary>Validates a drawing's resources with its identity already on the active path.</summary>
    /// <param name="drawing">The retained drawing.</param>
    /// <param name="active">The active recursion path.</param>
    private static void ValidateDrawingNode(Drawing drawing, HashSet<Drawing> active)
    {
        if (drawing is DrawingGroup group)
        {
            ValidateDrawingGroupResources(group, active);
        }
        else if (drawing is ImageDrawing { ImageSource: DrawingImage { Drawing: { } nested } })
        {
            ValidateDrawingGraph(nested, active);
        }
        else if (drawing is GlyphRunDrawing glyph)
        {
            ValidateGlyphDrawing(glyph, active);
        }
        else if (drawing is GeometryDrawing geometry)
        {
            ValidateMaskBrush(geometry.Brush, active);
            ValidateMaskBrush(geometry.Pen?.Brush, active);
        }
        else if (!IsSupportedDrawingLeaf(drawing))
        {
            throw new NotSupportedException($"Drawing type '{drawing.GetType().FullName}' is not supported by this backend.");
        }
    }

    /// <summary>Validates group composition, vector mask references and child drawings.</summary>
    /// <param name="group">The retained group.</param>
    /// <param name="active">The active recursion path.</param>
    private static void ValidateDrawingGroupResources(DrawingGroup group, HashSet<Drawing> active)
    {
        ValidateMaskBrush(group.OpacityMask, active);
        if (group.Children is not { } children)
        {
            return;
        }

        foreach (var child in children)
        {
            ValidateDrawingGraph(child, active);
        }
    }

    /// <summary>Validates foreground references and resolves the supported glyph outline subset.</summary>
    /// <param name="glyph">The retained glyph drawing.</param>
    /// <param name="active">The active recursion path.</param>
    private static void ValidateGlyphDrawing(GlyphRunDrawing glyph, HashSet<Drawing> active)
    {
        ValidateMaskBrush(glyph.ForegroundBrush, active);
        if (glyph is not { GlyphRun: { } run, ForegroundBrush: not null })
        {
            return;
        }

        // Resolve outlines before painting any siblings. Unsupported font outlines
        // fail explicitly rather than produce a partially painted drawing graph; the
        // fill path is kept, so drawing the run does not read its outlines again.
        _ = GetGlyphRunFill(run);
    }

    /// <summary>Checks retained vector, visual and bitmap cache brush references before recursive drawing bounds traversal.</summary>
    /// <param name="brush">The mask brush.</param>
    /// <param name="active">The active drawing path.</param>
    private static void ValidateMaskBrush(Brush? brush, HashSet<Drawing> active)
    {
        if (brush is VisualBrush { Visual: { } visual })
        {
            ValidateBrushVisualGraph(visual, active);
            return;
        }

        if (brush is BitmapCacheBrush { Target: { } target })
        {
            ValidateBrushVisualGraph(target, active);
            return;
        }

        var drawing = brush switch
        {
            DrawingBrush vector => vector.Drawing,
            ImageBrush { ImageSource: DrawingImage image } => image.Drawing,
            _ => null,
        };
        if (drawing is null)
        {
            return;
        }

        ValidateDrawingGraph(drawing, active);
    }

    /// <summary>Identifies leaf resource types supported by this drawing walker.</summary>
    /// <param name="drawing">The retained resource.</param>
    /// <returns>Whether the resource is a supported leaf type.</returns>
    private static bool IsSupportedDrawingLeaf(Drawing drawing) => drawing is GeometryDrawing or ImageDrawing or VideoDrawing;

    /// <summary>Checks whether a guideline set has any coordinate.</summary>
    /// <param name="guidelines">The guideline set.</param>
    /// <returns>Whether snapping applies.</returns>
    private static bool HasGuidelines(GuidelineSet guidelines) => guidelines.GuidelinesX.Count != 0 || guidelines.GuidelinesY.Count != 0;

    /// <summary>Reads the retained internal WPF marker without reflective access.</summary>
    /// <param name="guidelines">The guideline resource.</param>
    /// <returns>Whether the resource retains dynamic guideline pairs.</returns>
    private static bool HasDynamicGuidelines(GuidelineSet guidelines)
    {
        if (Volatile.Read(ref _isDynamicGuidelinesProperty) is { } known)
        {
            return guidelines.ReadLocalValue(known) is true;
        }

        var values = guidelines.GetLocalValueEnumerator();
        while (values.MoveNext())
        {
            var entry = values.Current;
            if (entry.Property.OwnerType == typeof(GuidelineSet) && entry.Property.Name == "IsDynamic")
            {
                Volatile.Write(ref _isDynamicGuidelinesProperty, entry.Property);
                return guidelines.GetValue(entry.Property) is true;
            }
        }

        return false;
    }

    /// <summary>Maps a prevalidated drawing's content bounds to its image destination.</summary>
    /// <param name="canvas">The target canvas.</param>
    /// <param name="image">The vector image.</param>
    /// <param name="destination">The destination rectangle.</param>
    private static void PaintDrawingImage(SKCanvas canvas, DrawingImage image, Rect destination)
    {
        if (image.Drawing is not { } drawing || !HasPositiveSize(destination))
        {
            return;
        }

        var bounds = drawing.Bounds;
        if (!HasPositiveSize(bounds))
        {
            return;
        }

        var scaleX = (float)(destination.Width / bounds.Width);
        var scaleY = (float)(destination.Height / bounds.Height);
        if (!float.IsFinite(scaleX) || !float.IsFinite(scaleY)
            || !HasFiniteCoordinates(bounds) || !HasFiniteCoordinates(destination))
        {
            throw new NotSupportedException("The drawing image cannot be mapped to finite canvas coordinates.");
        }

        var saved = canvas.Save();
        try
        {
            canvas.ClipRect(new((float)destination.X, (float)destination.Y, (float)destination.Right, (float)destination.Bottom));
            canvas.Translate((float)destination.X, (float)destination.Y);
            canvas.Scale(scaleX, scaleY);
            canvas.Translate((float)-bounds.X, (float)-bounds.Y);
            PaintDrawing(canvas, drawing);
        }
        finally
        {
            canvas.RestoreToCount(saved);
        }
    }

    /// <summary>Paints a prevalidated retained resource using current property values.</summary>
    /// <param name="canvas">The mapped canvas.</param>
    /// <param name="drawing">The retained resource.</param>
    private static void PaintDrawing(SKCanvas canvas, Drawing drawing)
    {
        if (drawing is GeometryDrawing { Geometry: { } shape } geometry)
        {
            DrawGeometry(canvas, new(geometry.Brush, geometry.Pen, shape));
        }
        else if (drawing is GlyphRunDrawing { GlyphRun: { } run, ForegroundBrush: { } foreground })
        {
            // This path paints the font outlines, not WPF's hinted text rasterization.
            // The outlines are placed at the baseline origin of the run.
            DrawGlyphRun(canvas, foreground, run);
        }
        else if (drawing is ImageDrawing { ImageSource: DrawingImage image } vector)
        {
            PaintDrawingImage(canvas, image, vector.Rect);
        }
        else if (drawing is ImageDrawing { ImageSource: { } source } bitmap)
        {
            DrawImage(canvas, new(source, bitmap.Rect));
        }
        else if (drawing is VideoDrawing { Player: { } player } video)
        {
            DrawVideo(canvas, new(player, video.Rect));
        }
        else if (drawing is DrawingGroup group)
        {
            PaintDrawingGroup(canvas, group);
        }
    }

    /// <summary>Checks whether a destination has drawable area.</summary>
    /// <param name="rectangle">The source or destination bounds.</param>
    /// <returns>Whether both extents are positive.</returns>
    private static bool HasPositiveSize(Rect rectangle) => !rectangle.IsEmpty && rectangle.Width > 0 && rectangle.Height > 0;

    /// <summary>Checks that rectangle coordinates can be represented by the canvas.</summary>
    /// <param name="rectangle">The source or destination bounds.</param>
    /// <returns>Whether all coordinates are finite in the canvas precision.</returns>
    private static bool HasFiniteCoordinates(Rect rectangle) => float.IsFinite((float)rectangle.X) && float.IsFinite((float)rectangle.Y)
        && float.IsFinite((float)rectangle.Width) && float.IsFinite((float)rectangle.Height)
        && float.IsFinite((float)rectangle.Right) && float.IsFinite((float)rectangle.Bottom);

    /// <summary>Composes transformed, clipped children into an optional opacity layer.</summary>
    /// <param name="canvas">The mapped canvas.</param>
    /// <param name="group">The retained group.</param>
    private static void PaintDrawingGroup(SKCanvas canvas, DrawingGroup group)
    {
        if (!(group.Opacity > 0) || group.Children is not { } children)
        {
            return;
        }

        var saved = canvas.Save();
        try
        {
            if (group.Transform is { } transform)
            {
                var value = transform.Value;
                SKMatrix matrix = new((float)value.M11, (float)value.M21, (float)value.OffsetX, (float)value.M12, (float)value.M22, (float)value.OffsetY, 0, 0, 1);
                canvas.Concat(in matrix);
            }

            PaintGuidedGroup(canvas, group, children);
        }
        finally
        {
            canvas.RestoreToCount(saved);
        }
    }

    /// <summary>Paints a group once per guideline cell, or once when it has no guidelines.</summary>
    /// <param name="canvas">The mapped canvas.</param>
    /// <param name="group">The retained group.</param>
    /// <param name="children">The group children.</param>
    private static void PaintGuidedGroup(SKCanvas canvas, DrawingGroup group, DrawingCollection children)
    {
        var guidelines = group.GuidelineSet;
        var plan = guidelines is not null && HasGuidelines(guidelines)
            ? SkiaGuidelinePlan.Create(
                canvas.TotalMatrix,
                SkiaGuidelinePlan.Read(guidelines.GuidelinesX, HasDynamicGuidelines(guidelines)),
                SkiaGuidelinePlan.Read(guidelines.GuidelinesY, HasDynamicGuidelines(guidelines)))
            : null;
        if (plan is null)
        {
            PaintGroupBody(canvas, group, children);
            return;
        }

        for (var cell = 0; cell < plan.Count; cell++)
        {
            var saved = canvas.Save();
            try
            {
                plan.Enter(canvas, cell);
                PaintGroupBody(canvas, group, children);
            }
            finally
            {
                canvas.RestoreToCount(saved);
            }
        }
    }

    /// <summary>Paints a group's clip, opacity layer and children.</summary>
    /// <param name="canvas">The mapped canvas.</param>
    /// <param name="group">The retained group.</param>
    /// <param name="children">The group children.</param>
    private static void PaintGroupBody(SKCanvas canvas, DrawingGroup group, DrawingCollection children)
    {
        var saved = canvas.Save();
        try
        {
            if (group.ClipGeometry is { } clip)
            {
                PushClip(canvas, new(clip.Bounds, clip));
            }

            using var opacity = group.Opacity < 1
                ? new SKPaint { Color = SKColors.White.WithAlpha((byte)Math.Round(Math.Clamp(group.Opacity, 0, 1) * byte.MaxValue)) }
                : null;
            if (opacity is not null || group.OpacityMask is not null)
            {
                _ = canvas.SaveLayer(opacity);
            }

            foreach (var child in children)
            {
                PaintDrawing(canvas, child);
            }

            if (group.OpacityMask is { } mask)
            {
                ApplyOpacityMask(canvas, mask, GetMaskContentBounds(children));
            }
        }
        finally
        {
            canvas.RestoreToCount(saved);
        }
    }
}

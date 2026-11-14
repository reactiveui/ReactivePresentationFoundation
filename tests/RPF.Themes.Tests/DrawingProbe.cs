// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Themes.Tests;

/// <summary>Records what a theme element draws and reads the shapes, the fills and the outlines back.</summary>
internal static class DrawingProbe
{
    /// <summary>Arranges an element to a size and lists the shapes it draws, in the order it draws them.</summary>
    /// <param name="element">The element.</param>
    /// <param name="width">The arranged width.</param>
    /// <param name="height">The arranged height.</param>
    /// <returns>The shapes; empty when nothing is drawn.</returns>
    internal static List<GeometryDrawing> Draw(UIElement element, double width, double height)
    {
        element.Measure(new(width, height));
        element.Arrange(new(0, 0, width, height));
        using var recorder = new DrawingRecorder();
        element.RenderDrawing(recorder);
        List<GeometryDrawing> found = [];
        Collect(VisualTreeHelper.GetDrawing(element), found);
        return found;
    }

    /// <summary>Lists the transforms an element drew its shapes through the last time it was drawn, from the outermost to the innermost.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The matrices of the transforms; empty when the element drew without a transform.</returns>
    internal static List<Matrix> TransformsOf(UIElement element)
    {
        List<Matrix> found = [];
        CollectTransforms(VisualTreeHelper.GetDrawing(element), found);
        return found;
    }

    /// <summary>Gets the bounds of the shape of a drawing, without its outline and before any transform.</summary>
    /// <param name="drawing">The drawing.</param>
    /// <returns>The bounds; empty when the drawing has no shape.</returns>
    internal static Rect BoundsOf(GeometryDrawing drawing) => drawing.Geometry?.Bounds ?? default;

    /// <summary>Determines whether the shape of a drawing has the given bounds, allowing for rounding in the arithmetic that placed it.</summary>
    /// <param name="drawing">The drawing.</param>
    /// <param name="expected">The expected bounds.</param>
    /// <returns>Whether every edge is within a billionth of a unit of the expected one.</returns>
    internal static bool HasBounds(GeometryDrawing drawing, Rect expected)
    {
        const double Tolerance = 1e-9;
        return HasBounds(drawing, expected, Tolerance);
    }

    /// <summary>Determines whether the shape of a drawing has the given bounds within a tolerance, for shapes that keep their points in single precision.</summary>
    /// <param name="drawing">The drawing.</param>
    /// <param name="expected">The expected bounds.</param>
    /// <param name="tolerance">The largest difference allowed for an edge.</param>
    /// <returns>Whether every edge is within the tolerance of the expected one.</returns>
    internal static bool HasBounds(GeometryDrawing drawing, Rect expected, double tolerance)
    {
        var actual = BoundsOf(drawing);
        return Math.Abs(actual.X - expected.X) < tolerance
            && Math.Abs(actual.Y - expected.Y) < tolerance
            && Math.Abs(actual.Width - expected.Width) < tolerance
            && Math.Abs(actual.Height - expected.Height) < tolerance;
    }

    /// <summary>Gets the color a drawing is filled with.</summary>
    /// <param name="drawing">The drawing.</param>
    /// <returns>The color of a solid fill, or the first color of a gradient; transparent otherwise.</returns>
    internal static Color FillOf(GeometryDrawing drawing) => ColorOf(drawing.Brush, 0);

    /// <summary>Gets the last color of the fill of a drawing.</summary>
    /// <param name="drawing">The drawing.</param>
    /// <returns>The color of a solid fill, or the last color of a gradient; transparent otherwise.</returns>
    internal static Color FillEndOf(GeometryDrawing drawing) => ColorOf(drawing.Brush, -1);

    /// <summary>Gets the color a drawing is outlined with.</summary>
    /// <param name="drawing">The drawing.</param>
    /// <returns>The color of a solid outline, or the first color of a gradient; transparent otherwise.</returns>
    internal static Color StrokeOf(GeometryDrawing drawing) => ColorOf(drawing.Pen?.Brush, 0);

    /// <summary>Gets a color of a brush.</summary>
    /// <param name="brush">The brush; may be null.</param>
    /// <param name="stop">The index of the gradient stop to read; a negative index reads the last one.</param>
    /// <returns>The color of a solid brush, or of the stop of a gradient; transparent otherwise.</returns>
    private static Color ColorOf(Brush? brush, int stop)
    {
        if (brush is SolidColorBrush solid)
        {
            return solid.Color;
        }

        if (brush is not GradientBrush { GradientStops: { Count: > 0 } stops })
        {
            return Colors.Transparent;
        }

        return stops[stop < 0 ? stops.Count - 1 : stop].Color;
    }

    /// <summary>Adds the transforms of the groups of a drawing to a list.</summary>
    /// <param name="drawing">The drawing; may be null.</param>
    /// <param name="found">The list.</param>
    private static void CollectTransforms(Drawing? drawing, List<Matrix> found)
    {
        if (drawing is not DrawingGroup group)
        {
            return;
        }

        if (group.Transform is { } transform)
        {
            found.Add(transform.Value);
        }

        foreach (var child in group.Children)
        {
            CollectTransforms(child, found);
        }
    }

    /// <summary>Adds the geometry drawings of a drawing to a list.</summary>
    /// <param name="drawing">The drawing; may be null.</param>
    /// <param name="found">The list.</param>
    private static void Collect(Drawing? drawing, List<GeometryDrawing> found)
    {
        if (drawing is GeometryDrawing geometry)
        {
            found.Add(geometry);
            return;
        }

        if (drawing is not DrawingGroup group)
        {
            return;
        }

        foreach (var child in group.Children)
        {
            Collect(child, found);
        }
    }
}

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/MS/internal/Ink/StrokeRenderer.cs.
using System.Windows;
using System.Windows.Ink;
using System.Windows.Media;

namespace MS.Internal.Ink;

#nullable disable annotations

/// <summary>Builds the geometry of strokes from their nodes, and holds the rules of highlighter strokes.</summary>
internal static class StrokeRenderer
{
    /// <summary>The opacity that a highlighter stroke is drawn with.</summary>
    internal const double HighlighterOpacity = 0.5;

    /// <summary>The alpha that a highlighter stroke is drawn with, because its opacity is applied to the whole stroke instead.</summary>
    internal const byte SolidStrokeAlpha = 0xFF;

    /// <summary>The marker that stands in a list of outline points for an arc, which the size of the ellipse and the point to arc to follow.</summary>
    internal static readonly Point ArcToMarker = new(double.MinValue, double.MinValue);

    /// <summary>Builds the geometry of a stroke and, optionally, the bounds of its nodes.</summary>
    /// <param name="iterator">The nodes of the stroke.</param>
    /// <param name="drawingAttributes">The drawing attributes that give the tip its shape.</param>
    /// <param name="calculateBounds">Whether the bounds of the nodes are calculated.</param>
    /// <param name="geometry">The frozen geometry of the stroke.</param>
    /// <param name="bounds">The union of the bounds of the nodes, or an empty rectangle when they were not calculated.</param>
    internal static void CalcGeometryAndBounds(
        StrokeNodeIterator iterator,
        DrawingAttributes drawingAttributes,
        bool calculateBounds,
        out Geometry geometry,
        out Rect bounds)
    {
        var tip = drawingAttributes.StylusTipTransform;
        if (HasGeneralTransform(tip))
        {
            CalcGeometryAndBoundsWithTransform(iterator, drawingAttributes, calculateBounds, out geometry, out bounds);
            return;
        }

        var streamGeometry = new StreamGeometry { FillRule = FillRule.Nonzero };
        var context = streamGeometry.Open();
        geometry = streamGeometry;
        bounds = Rect.Empty;
        try
        {
            var builder = new PlainTipOutlineBuilder(context, iterator, drawingAttributes, calculateBounds);
            builder.Build();
            bounds = builder.Bounds;
        }
        finally
        {
            context.Close();
            geometry.Freeze();
        }
    }

    /// <summary>Builds the geometry of a stroke from the contours of the nodes where it turns or changes size, and from the quads that connect all nodes.</summary>
    /// <param name="iterator">The nodes of the stroke.</param>
    /// <param name="drawingAttributes">The drawing attributes that give the tip its shape.</param>
    /// <param name="calculateBounds">Whether the bounds of the nodes are calculated.</param>
    /// <param name="geometry">The frozen geometry of the stroke.</param>
    /// <param name="bounds">The union of the bounds of the nodes, or an empty rectangle when they were not calculated.</param>
    internal static void CalcGeometryAndBoundsWithTransform(
        StrokeNodeIterator iterator,
        DrawingAttributes drawingAttributes,
        bool calculateBounds,
        out Geometry geometry,
        out Rect bounds)
    {
        var streamGeometry = new StreamGeometry { FillRule = FillRule.Nonzero };
        var context = streamGeometry.Open();
        geometry = streamGeometry;
        bounds = Rect.Empty;
        try
        {
            var tip = drawingAttributes.StylusTipTransform;
            var builder = new StrokeGeometryBuilder(context, iterator.Count, HasGeneralTransform(tip));
            for (var index = 0; index < iterator.Count; index++)
            {
                var nodeBounds = builder.AddNode(iterator[index], index, iterator.Count);
                if (calculateBounds)
                {
                    bounds.Union(nodeBounds);
                }
            }
        }
        finally
        {
            context.Close();
            geometry.Freeze();
        }
    }

    /// <summary>Gets the attributes that a highlighter stroke is drawn with, which have a solid color.</summary>
    /// <param name="stroke">The stroke.</param>
    /// <param name="da">The attributes of the highlighter.</param>
    /// <returns>The attributes to draw with.</returns>
    internal static DrawingAttributes GetHighlighterAttributes(Stroke stroke, DrawingAttributes da)
    {
        if (da.Color.A == SolidStrokeAlpha)
        {
            return da;
        }

        var copy = stroke.DrawingAttributes.Clone();
        copy.Color = GetHighlighterColor(copy.Color);
        return copy;
    }

    /// <summary>Gets the solid color that a highlighter of a color is drawn with.</summary>
    /// <param name="color">The color of the highlighter.</param>
    /// <returns>The color with its alpha set to solid.</returns>
    internal static Color GetHighlighterColor(Color color)
    {
        color.A = SolidStrokeAlpha;
        return color;
    }

    /// <summary>Determines whether the tip is turned or sheared by a transform, instead of only scaled.</summary>
    /// <param name="tip">The transform of the tip.</param>
    /// <returns>Whether the transform is more than a scale.</returns>
    private static bool HasGeneralTransform(Matrix tip) => !tip.IsIdentity && (tip.M12 != 0 || tip.M21 != 0);
}

#nullable restore annotations

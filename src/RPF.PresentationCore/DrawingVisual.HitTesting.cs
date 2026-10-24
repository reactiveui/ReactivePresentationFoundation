// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media;

/// <summary>Dispatches canonical protected hit tests against retained local drawing ink.</summary>
public partial class DrawingVisual
{
    /// <summary>Tests retained drawing ink at a local point.</summary>
    /// <param name="hitTestParameters">The local point parameters.</param>
    /// <returns>The local drawing hit, or null when retained ink misses.</returns>
#nullable disable annotations
    protected override HitTestResult HitTestCore(PointHitTestParameters hitTestParameters)
#nullable restore annotations
    {
        ArgumentNullException.ThrowIfNull(hitTestParameters);
        return HitTestDrawing(hitTestParameters.HitPoint) ? new PointHitTestResult(this, hitTestParameters.HitPoint) : null;
    }

    /// <summary>Classifies a geometry against the union of retained drawing fill and stroke.</summary>
    /// <param name="hitTestParameters">The local geometry parameters.</param>
    /// <returns>The drawing intersection, or null when retained ink misses.</returns>
#nullable disable annotations
    protected override GeometryHitTestResult HitTestCore(GeometryHitTestParameters hitTestParameters)
#nullable restore annotations
    {
        ArgumentNullException.ThrowIfNull(hitTestParameters);
        VerifyAccess();
        if (!_contentBounds.IntersectsWith(hitTestParameters.HitGeometry.Bounds))
        {
            return null;
        }

        Geometry ink = Geometry.Empty;
        foreach (var region in _inkRegions)
        {
            ink = Geometry.Combine(ink, CreateInkGeometry(region), GeometryCombineMode.Union, null);
        }

        var detail = ink.FillContainsWithDetail(hitTestParameters.HitGeometry);
        return detail == IntersectionDetail.Empty ? null : new GeometryHitTestResult(this, detail);
    }

    /// <summary>Builds the actual fill and widened stroke of one transformed, clipped ink region.</summary>
    /// <param name="region">The retained region.</param>
    /// <returns>The region's visible geometry.</returns>
    private static Geometry CreateInkGeometry(DrawingInkRegion region)
    {
        var shape = region.Geometry ?? CreatePrimitiveGeometry(region.Shape, region.RadiusX, region.RadiusY, region.IsEllipse);
        Geometry ink = region.HasFill ? shape : Geometry.Empty;
        if (region.PenThickness > 0)
        {
            var pen = region.Pen ?? new Pen(Brushes.Black, region.PenThickness);
            ink = Geometry.Combine(ink, shape.GetWidenedPathGeometry(pen), GeometryCombineMode.Union, null);
        }

        ink = TransformInkGeometry(ink, region.Matrix);
        foreach (var clip in region.Clips)
        {
            var clipShape = clip.Geometry ?? CreatePrimitiveGeometry(clip.Shape, clip.RadiusX, clip.RadiusY, clip.IsEllipse);
            ink = Geometry.Combine(ink, TransformInkGeometry(clipShape, clip.Matrix), GeometryCombineMode.Intersect, null);
        }

        return ink;
    }

    /// <summary>Creates the primitive shape retained by a drawing command or clip.</summary>
    /// <param name="shape">The primitive bounds.</param>
    /// <param name="radiusX">The horizontal corner radius.</param>
    /// <param name="radiusY">The vertical corner radius.</param>
    /// <param name="ellipse">Whether the primitive is an ellipse.</param>
    /// <returns>The corresponding fill geometry.</returns>
    private static Geometry CreatePrimitiveGeometry(Rect shape, double radiusX, double radiusY, bool ellipse) =>
        ellipse ? new EllipseGeometry(shape) : new RectangleGeometry(shape, radiusX, radiusY);

    /// <summary>Applies an outer drawing matrix while preserving a geometry's own transform.</summary>
    /// <param name="geometry">The retained local geometry.</param>
    /// <param name="matrix">The local-to-visual matrix.</param>
    /// <returns>The geometry expressed in visual coordinates.</returns>
    private static Geometry TransformInkGeometry(Geometry geometry, Matrix matrix) =>
        matrix.IsIdentity ? geometry : new GeometryGroup { Transform = new MatrixTransform(matrix), Children = new() { geometry } };
}

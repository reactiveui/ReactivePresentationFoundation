// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media;

/// <summary>Dispatches canonical protected hit tests against retained local drawing ink.</summary>
public partial class DrawingVisual
{
    /// <summary>The last immutable point report, owned only by this visual.</summary>
    private PointHitTestResult? _pointReport;

    /// <summary>The last immutable geometry report, independent of the query geometry.</summary>
    private GeometryHitTestResult? _geometryReport;

    /// <summary>Tests the current drawing and reuses the report only for identical coordinates.</summary>
    /// <param name="point">The local point.</param>
    /// <returns>The immutable report or null on a miss.</returns>
    internal PointHitTestResult? HitTestPoint(Point point)
    {
        if (!HitTestDrawing(point))
        {
            return null;
        }

        if (_pointReport is not { PointHit: var last } ||
            BitConverter.DoubleToInt64Bits(last.X) != BitConverter.DoubleToInt64Bits(point.X) ||
            BitConverter.DoubleToInt64Bits(last.Y) != BitConverter.DoubleToInt64Bits(point.Y))
        {
            _pointReport = new(this, point);
        }

        return _pointReport;
    }

    /// <summary>Reuses the report after classifying the current fill. Never mutates a delivered result.</summary>
    /// <param name="detail">The current relation.</param>
    /// <returns>The immutable report or null on a miss.</returns>
    internal GeometryHitTestResult? GetGeometryReport(IntersectionDetail detail)
    {
        if (detail == IntersectionDetail.Empty)
        {
            return null;
        }

        if (_geometryReport?.IntersectionDetail != detail)
        {
            _geometryReport = new(this, detail);
        }

        return _geometryReport;
    }

    /// <summary>Preserves the edges of a single fill without constructing a polygon union.</summary>
    /// <param name="geometry">The local query.</param>
    /// <param name="detail">The relation of the query to the fill.</param>
    /// <returns>Whether both fills were simple rectangles.</returns>
    internal bool TryHitRectangle(Geometry geometry, out IntersectionDetail detail)
    {
        detail = IntersectionDetail.Empty;
        if (_drawing is not [RectangleDrawCommand { Brush: not null, Pen: null, RadiusX: 0, RadiusY: 0, Rect: var rect }] ||
            !GeometryAlgorithms.IsFiniteRectangle(rect) ||
            !GeometryAlgorithms.TryGetRectangle(geometry, out var query))
        {
            return false;
        }

        detail = GeometryAlgorithms.RectangleDetail(rect, query);
        return true;
    }

    /// <summary>Tests retained drawing ink at a local point.</summary>
    /// <param name="hitTestParameters">The local point parameters.</param>
    /// <returns>The local drawing hit, or null when retained ink misses.</returns>
#nullable disable annotations
    protected override HitTestResult HitTestCore(PointHitTestParameters hitTestParameters)
#nullable restore annotations
    {
        ArgumentNullException.ThrowIfNull(hitTestParameters);
        return HitTestPoint(hitTestParameters.HitPoint);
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
        if (TryHitRectangle(hitTestParameters.HitGeometry, out var rectangleDetail))
        {
            return GetGeometryReport(rectangleDetail);
        }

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
        return GetGeometryReport(detail);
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

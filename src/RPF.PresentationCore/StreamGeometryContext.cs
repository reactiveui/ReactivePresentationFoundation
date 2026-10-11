// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Threading;

#nullable disable annotations

namespace System.Windows.Media;

/// <summary>Writes path figures to a <see cref="StreamGeometry"/>.</summary>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2300", Justification = "WPF StreamGeometryContext exposes Close and explicit IDisposable only.")]
public abstract class StreamGeometryContext : DispatcherObject, IDisposable
{
    /// <summary>Initializes a new instance of the <see cref="StreamGeometryContext"/> class.</summary>
    internal StreamGeometryContext()
    {
    }

    /// <summary>Begins a figure.</summary>
    /// <param name="startPoint">The figure starting point.</param>
    /// <param name="isFilled">Whether the figure contributes to filling.</param>
    /// <param name="isClosed">Whether the figure is closed.</param>
    public abstract void BeginFigure(Point startPoint, bool isFilled, bool isClosed);

    /// <summary>Adds a line segment.</summary>
    /// <param name="point">The segment end point.</param>
    /// <param name="isStroked">Whether the segment is stroked.</param>
    /// <param name="isSmoothJoin">Whether adjoining segments form a smooth join.</param>
    public abstract void LineTo(Point point, bool isStroked, bool isSmoothJoin);

    /// <summary>Adds a cubic Bézier segment.</summary>
    /// <param name="point1">The first control point.</param>
    /// <param name="point2">The second control point or end point.</param>
    /// <param name="point3">The segment end point.</param>
    /// <param name="isStroked">Whether the segment is stroked.</param>
    /// <param name="isSmoothJoin">Whether adjoining segments form a smooth join.</param>
    public abstract void BezierTo(Point point1, Point point2, Point point3, bool isStroked, bool isSmoothJoin);

    /// <summary>Adds a quadratic Bézier segment.</summary>
    /// <param name="point1">The first control point.</param>
    /// <param name="point2">The second control point or end point.</param>
    /// <param name="isStroked">Whether the segment is stroked.</param>
    /// <param name="isSmoothJoin">Whether adjoining segments form a smooth join.</param>
    public abstract void QuadraticBezierTo(Point point1, Point point2, bool isStroked, bool isSmoothJoin);

    /// <summary>Adds a sequence of line segments.</summary>
    /// <param name="points">The points describing the segments.</param>
    /// <param name="isStroked">Whether the segment is stroked.</param>
    /// <param name="isSmoothJoin">Whether adjoining segments form a smooth join.</param>
    public abstract void PolyLineTo(IList<Point> points, bool isStroked, bool isSmoothJoin);

    /// <summary>Adds a sequence of cubic Bézier segments.</summary>
    /// <param name="points">The points describing the segments.</param>
    /// <param name="isStroked">Whether the segment is stroked.</param>
    /// <param name="isSmoothJoin">Whether adjoining segments form a smooth join.</param>
    public abstract void PolyBezierTo(IList<Point> points, bool isStroked, bool isSmoothJoin);

    /// <summary>Adds a sequence of quadratic Bézier segments.</summary>
    /// <param name="points">The points describing the segments.</param>
    /// <param name="isStroked">Whether the segment is stroked.</param>
    /// <param name="isSmoothJoin">Whether adjoining segments form a smooth join.</param>
    public abstract void PolyQuadraticBezierTo(IList<Point> points, bool isStroked, bool isSmoothJoin);

    /// <summary>Adds an elliptical arc segment.</summary>
    /// <param name="point">The segment end point.</param>
    /// <param name="size">The arc radii.</param>
    /// <param name="rotationAngle">The ellipse rotation in degrees.</param>
    /// <param name="isLargeArc">Whether to use the larger arc.</param>
    /// <param name="sweepDirection">The arc sweep direction.</param>
    /// <param name="isStroked">Whether the segment is stroked.</param>
    /// <param name="isSmoothJoin">Whether adjoining segments form a smooth join.</param>
    public abstract void ArcTo(Point point, Size size, double rotationAngle, bool isLargeArc, SweepDirection sweepDirection, bool isStroked, bool isSmoothJoin);

    /// <summary>Closes the context and commits the geometry.</summary>
    public virtual void Close()
    {
        DisposeCore();
    }

    /// <inheritdoc/>
    void IDisposable.Dispose()
    {
        VerifyAccess();
        DisposeCore();
        GC.SuppressFinalize(this);
    }

    /// <summary>Commits and closes the context.</summary>
    internal virtual void DisposeCore()
    {
    }
}
#nullable restore

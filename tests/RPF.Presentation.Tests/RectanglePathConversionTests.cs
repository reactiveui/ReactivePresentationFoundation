// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Checks square and rounded rectangle path structure and data independence.</summary>
public sealed class RectanglePathConversionTests
{
    /// <summary>The WPF cubic control factor.</summary>
    private const double BezierCoefficient = 0.5522847498307933984;

    /// <summary>The horizontal corner radius.</summary>
    private const double RadiusX = 20;

    /// <summary>The vertical corner radius.</summary>
    private const double RadiusY = 10;

    /// <summary>The rounded figure's explicit segment count.</summary>
    private const int RoundedSegments = 7;

    /// <summary>The square figure's polyline point count.</summary>
    private const int SquarePoints = 3;

    /// <summary>The second cubic segment index.</summary>
    private const int SecondCurve = 2;

    /// <summary>The per-axis radius clamp factor.</summary>
    private const double Half = 0.5;

    /// <summary>The retained source rectangle.</summary>
    private static readonly Rect SourceRect = new(10, 20, 100, 60);

    /// <summary>The source affine transform.</summary>
    private static readonly Matrix SourceMatrix = new(1, 0, 0, 1, 3, 4);

    /// <summary>Square conversion preserves local coordinates and independently clones the transform.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SquareUsesClosedPolylineAndIndependentTransform()
    {
        MatrixTransform transform = new(SourceMatrix);
        RectangleGeometry source = new(SourceRect, 0, 0, transform);
        PathGeometry path = PathGeometry.CreateFromGeometry(source);
        PathFigure figure = path.Figures[0];
        PolyLineSegment polyline = (PolyLineSegment)figure.Segments[0];
        await Assert.That(path.Figures.Count).IsEqualTo(1);
        await Assert.That(figure.StartPoint).IsEqualTo(SourceRect.TopLeft);
        await Assert.That(figure.IsFilled).IsTrue();
        await Assert.That(figure.IsClosed).IsTrue();
        await Assert.That(figure.Segments.Count).IsEqualTo(1);
        await Assert.That(polyline.Points.Count).IsEqualTo(SquarePoints);
        await Assert.That(polyline.Points[0]).IsEqualTo(SourceRect.TopRight);
        await Assert.That(polyline.Points[1]).IsEqualTo(SourceRect.BottomRight);
        await Assert.That(polyline.Points[SecondCurve]).IsEqualTo(SourceRect.BottomLeft);
        await Assert.That(polyline.IsStroked).IsTrue();
        await Assert.That(polyline.IsSmoothJoin).IsFalse();
        await Assert.That(path.Transform!.Value).IsEqualTo(SourceMatrix);
        transform.Matrix = Matrix.Identity;
        source.Rect = Rect.Empty;
        await Assert.That(path.Transform.Value).IsEqualTo(SourceMatrix);
        await Assert.That(figure.StartPoint).IsEqualTo(SourceRect.TopLeft);
    }

    /// <summary>Negative asymmetric radii produce the canonical seven segments and cubic controls.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RoundedPreservesSegmentOrderAndAsymmetricControls()
    {
        PathGeometry path = PathGeometry.CreateFromGeometry(new RectangleGeometry(SourceRect, -RadiusX, RadiusY));
        PathFigure figure = path.Figures[0];
        const double controlX = (1 - BezierCoefficient) * RadiusX;
        const double controlY = (1 - BezierCoefficient) * RadiusY;
        BezierSegment first = (BezierSegment)figure.Segments[0];
        BezierSegment second = (BezierSegment)figure.Segments[SecondCurve];
        await Assert.That(figure.StartPoint).IsEqualTo(new(SourceRect.X, SourceRect.Y + RadiusY));
        await Assert.That(figure.IsFilled).IsTrue();
        await Assert.That(figure.IsClosed).IsTrue();
        await Assert.That(figure.Segments.Count).IsEqualTo(RoundedSegments);
        await Assert.That(first.Point1).IsEqualTo(new(SourceRect.X, SourceRect.Y + controlY));
        await Assert.That(first.Point2).IsEqualTo(new(SourceRect.X + controlX, SourceRect.Y));
        await Assert.That(first.Point3).IsEqualTo(new(SourceRect.X + RadiusX, SourceRect.Y));
        await Assert.That(((LineSegment)figure.Segments[1]).Point).IsEqualTo(new(SourceRect.Right - RadiusX, SourceRect.Y));
        await Assert.That(second.Point1).IsEqualTo(new(SourceRect.Right - controlX, SourceRect.Y));
        await Assert.That(second.Point2).IsEqualTo(new(SourceRect.Right, SourceRect.Y + controlY));
        await Assert.That(second.Point3).IsEqualTo(new(SourceRect.Right, SourceRect.Y + RadiusY));
        foreach (PathSegment segment in figure.Segments)
        {
            await Assert.That(segment.IsStroked).IsTrue();
            await Assert.That(segment.IsSmoothJoin).IsFalse();
        }
    }

    /// <summary>Overlarge radii clamp independently to half the rectangle dimensions.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ClampsEachOverlargeRadiusIndependently()
    {
        RectangleGeometry source = new(SourceRect, SourceRect.Width, SourceRect.Height);
        PathFigure figure = PathGeometry.CreateFromGeometry(source).Figures[0];
        BezierSegment first = (BezierSegment)figure.Segments[0];
        double halfWidth = SourceRect.Width * Half;
        double halfHeight = SourceRect.Height * Half;
        await Assert.That(figure.StartPoint).IsEqualTo(new(SourceRect.X, SourceRect.Y + halfHeight));
        await Assert.That(first.Point1).IsEqualTo(new(SourceRect.X, SourceRect.Y + ((1 - BezierCoefficient) * halfHeight)));
        await Assert.That(first.Point2).IsEqualTo(new(SourceRect.X + ((1 - BezierCoefficient) * halfWidth), SourceRect.Y));
        await Assert.That(first.Point3).IsEqualTo(new(SourceRect.X + halfWidth, SourceRect.Y));
    }

    /// <summary>A zero radius on either axis selects the square path.</summary>
    /// <param name="radiusX">The horizontal corner radius.</param>
    /// <param name="radiusY">The vertical corner radius.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(0, RadiusY)]
    [Arguments(RadiusX, 0)]
    public async Task ZeroAxisSelectsSquare(double radiusX, double radiusY)
    {
        PathGeometry path = PathGeometry.CreateFromGeometry(new RectangleGeometry(SourceRect, radiusX, radiusY));
        await Assert.That(path.Figures[0].Segments[0]).IsTypeOf<PolyLineSegment>();
    }

    /// <summary>Empty rectangles produce no figures while retaining a separate transform.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EmptyRectangleHasNoFigures()
    {
        RectangleGeometry source = new(Rect.Empty, RadiusX, RadiusY, new MatrixTransform(SourceMatrix));
        PathGeometry path = PathGeometry.CreateFromGeometry(source);
        await Assert.That(path.Figures.Count).IsEqualTo(0);
        await Assert.That(path.Transform!.Value).IsEqualTo(SourceMatrix);
    }
}

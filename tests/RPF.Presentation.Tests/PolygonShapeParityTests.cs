// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Shapes;

namespace RPF.Presentation.Tests;

/// <summary>Verifies polygon and polyline vertices, defaults and generated geometry.</summary>
public sealed class PolygonShapeParityTests
{
    /// <summary>The expected number of trailing vertices.</summary>
    private const int TrailingVertexCount = 2;

    /// <summary>The horizontal coordinate of the second vertex.</summary>
    private const double VertexWidth = 24;

    /// <summary>The vertical coordinate of the final vertex.</summary>
    private const double VertexHeight = 16;

    /// <summary>Each shape owns an initially empty mutable collection.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DefaultsAreIndependentAndMutable()
    {
        var polygon = new Polygon();
        var otherPolygon = new Polygon();
        var polyline = new Polyline();
        var otherPolyline = new Polyline();
        await Assert.That(polygon.FillRule).IsEqualTo(FillRule.EvenOdd);
        await Assert.That(polyline.FillRule).IsEqualTo(FillRule.EvenOdd);
        await Assert.That(polygon.Points.IsFrozen).IsFalse();
        await Assert.That(polyline.Points.IsFrozen).IsFalse();
        polygon.Points.Add(new(VertexWidth, VertexHeight));
        polyline.Points.Add(new(VertexWidth, VertexHeight));
        await Assert.That(otherPolygon.Points.Count).IsEqualTo(0);
        await Assert.That(otherPolyline.Points.Count).IsEqualTo(0);
    }

    /// <summary>Polygon geometry closes its figure and preserves the requested fill rule.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task PolygonClosesFigureAndCopiesVertices()
    {
        var shape = new Polygon
        {
            FillRule = FillRule.Nonzero,
            Points = new() { new(0, 0), new(VertexWidth, 0), new(VertexWidth, VertexHeight) },
        };
        var geometry = (PathGeometry)shape.RenderedGeometry;
        await Assert.That(geometry.FillRule).IsEqualTo(FillRule.Nonzero);
        await Assert.That(geometry.Figures.Count).IsEqualTo(1);
        await Assert.That(geometry.Figures[0].IsClosed).IsTrue();
        await Assert.That(geometry.Figures[0].StartPoint).IsEqualTo(new(0, 0));
        var segment = (PolyLineSegment)geometry.Figures[0].Segments[0];
        await Assert.That(segment.Points.Count).IsEqualTo(TrailingVertexCount);
        await Assert.That(segment.Points[1]).IsEqualTo(new(VertexWidth, VertexHeight));
    }

    /// <summary>Polyline geometry stays open and reflects collection mutations.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task PolylineStaysOpenAndReflectsVertexChanges()
    {
        var shape = new Polyline { Points = new() { new(0, 0), new(VertexWidth, 0) } };
        var initial = (PathGeometry)shape.RenderedGeometry;
        await Assert.That(initial.Figures[0].IsClosed).IsFalse();
        shape.Points.Add(new(VertexWidth, VertexHeight));
        var updated = (PathGeometry)shape.RenderedGeometry;
        var segment = (PolyLineSegment)updated.Figures[0].Segments[0];
        await Assert.That(segment.Points.Count).IsEqualTo(TrailingVertexCount);
        await Assert.That(updated.Bounds.Height).IsEqualTo(VertexHeight);
    }

    /// <summary>Null and empty vertex collections produce empty geometry.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task MissingVerticesProduceEmptyGeometry()
    {
        var polygon = new Polygon();
        var polyline = new Polyline();
        await Assert.That(polygon.RenderedGeometry.IsEmpty()).IsTrue();
        await Assert.That(polyline.RenderedGeometry.IsEmpty()).IsTrue();
        polygon.Points = null!;
        polyline.Points = null!;
        await Assert.That(polygon.RenderedGeometry.IsEmpty()).IsTrue();
        await Assert.That(polyline.RenderedGeometry.IsEmpty()).IsTrue();
    }

    /// <summary>A single vertex remains a figure with no line segments.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SingleVertexPreservesFigureStart()
    {
        var polygon = new Polygon { Points = new() { new(VertexWidth, VertexHeight) } };
        var geometry = (PathGeometry)polygon.RenderedGeometry;
        await Assert.That(geometry.Figures[0].StartPoint).IsEqualTo(new(VertexWidth, VertexHeight));
        await Assert.That(geometry.Figures[0].Segments.Count).IsEqualTo(0);
    }
}

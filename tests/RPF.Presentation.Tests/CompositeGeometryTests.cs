// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media;

namespace RPF.Presentation.Tests;

/// <summary>Checks managed path construction and composite geometry behavior.</summary>
public sealed class CompositeGeometryTests
{
    /// <summary>The 2 sample value used by geometry assertions.</summary>
    private const int SampleInt2 = 2;

    /// <summary>The 11 sample value used by geometry assertions.</summary>
    private const int SampleInt11 = 11;

    /// <summary>The 12 sample value used by geometry assertions.</summary>
    private const int SampleInt12 = 12;

    /// <summary>The 10 sample value used by geometry assertions.</summary>
    private const int SampleInt10 = 10;

    /// <summary>The 5 sample value used by geometry assertions.</summary>
    private const int SampleInt5 = 5;

    /// <summary>The 15 sample value used by geometry assertions.</summary>
    private const int SampleInt15 = 15;

    /// <summary>The 150d sample value used by geometry assertions.</summary>
    private const double SampleDouble150d = 150D;

    /// <summary>The 50d sample value used by geometry assertions.</summary>
    private const double SampleDouble50d = 50D;

    /// <summary>The 3 sample value used by geometry assertions.</summary>
    private const int SampleInt3 = 3;

    /// <summary>The 4 sample value used by geometry assertions.</summary>
    private const int SampleInt4 = 4;

    /// <summary>The 0.75 sample value used by geometry assertions.</summary>
    private const double SampleDouble0_75 = 0.75;

    /// <summary>A stream context commits its figures when disposed.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task StreamGeometryContextBuildsAndClosesFigures()
    {
        var geometry = new StreamGeometry();
        using (var context = geometry.Open())
        {
            context.BeginFigure(new(1, SampleInt2), isFilled: true, isClosed: true);
            context.LineTo(new(SampleInt11, SampleInt2), isStroked: true, isSmoothJoin: false);
            context.LineTo(new(SampleInt11, SampleInt12), isStroked: true, isSmoothJoin: false);
            context.LineTo(new(1, SampleInt12), isStroked: true, isSmoothJoin: false);
        }

        await Assert.That(geometry.Bounds).IsEqualTo(new(1, SampleInt2, SampleInt10, SampleInt10));
        await Assert.That(geometry.IsEmpty()).IsFalse();
        await Assert.That(geometry.Clone().Bounds).IsEqualTo(geometry.Bounds);
    }

    /// <summary>Combined geometry applies real region operations to its operands.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CombinedGeometryComputesUnionAndIntersection()
    {
        var first = new RectangleGeometry(new(0, 0, SampleInt10, SampleInt10));
        var second = new RectangleGeometry(new(SampleInt5, 0, SampleInt10, SampleInt10));
        var union = new CombinedGeometry(GeometryCombineMode.Union, first, second);
        var intersection = new CombinedGeometry(GeometryCombineMode.Intersect, first, second);

        await Assert.That(union.Bounds).IsEqualTo(new(0, 0, SampleInt15, SampleInt10));
        await Assert.That(union.GetArea()).IsEqualTo(SampleDouble150d);
        await Assert.That(intersection.Bounds).IsEqualTo(new(SampleInt5, 0, SampleInt5, SampleInt10));
        await Assert.That(intersection.GetArea()).IsEqualTo(SampleDouble50d);
    }

    /// <summary>PathGeometry can append flattened content and sample points by path length.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task PathGeometryAppendsGeometryAndSamplesAlongItsLength()
    {
        var path = new PathGeometry();
        path.AddGeometry(new RectangleGeometry(new(SampleInt2, SampleInt3, SampleInt4, SampleInt5)));
        await Assert.That(path.Bounds).IsEqualTo(new(SampleInt2, SampleInt3, SampleInt4, SampleInt5));
        await Assert.That(path.IsEmpty()).IsFalse();

        var lines = new PathGeometry
        {
            Figures = new PathFigureCollection
            {
                new PathFigure(new(0, 0), [new LineSegment(new(SampleInt10, 0), true), new LineSegment(new(SampleInt10, SampleInt10), true)], false),
            },
        };
        lines.GetPointAtFractionLength(SampleDouble0_75, out var point, out _);
        await Assert.That(point).IsEqualTo(new(SampleInt10, SampleInt5));
    }

    /// <summary>Geometry collections clone and freeze their child geometries.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task GeometryCollectionOwnsFreezableChildren()
    {
        var child = new RectangleGeometry(new(0, 0, SampleInt3, SampleInt4));
        var collection = new GeometryCollection { child };
        var clone = collection.Clone();
        collection.Freeze();

        await Assert.That(clone[0]).IsNotSameReferenceAs(child);
        await Assert.That(child.IsFrozen).IsTrue();
        await Assert.That(collection.IsFrozen).IsTrue();
    }
}

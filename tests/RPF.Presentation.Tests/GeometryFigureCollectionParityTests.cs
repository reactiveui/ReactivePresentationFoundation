// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Checks WPF figure collection through group creation and path appending.</summary>
public sealed class GeometryFigureCollectionParityTests
{
    /// <summary>The 2 sample value.</summary>
    private const int SampleInt2 = 2;

    /// <summary>The 3 sample value.</summary>
    private const int SampleInt3 = 3;

    /// <summary>The 4 sample value.</summary>
    private const int SampleInt4 = 4;

    /// <summary>The 5 sample value.</summary>
    private const int SampleInt5 = 5;

    /// <summary>The 7 sample value.</summary>
    private const int SampleInt7 = 7;

    /// <summary>The 11 sample value.</summary>
    private const int SampleInt11 = 11;

    /// <summary>The 13 sample value.</summary>
    private const int SampleInt13 = 13;

    /// <summary>The 23 sample value.</summary>
    private const int SampleInt23 = 23;

    /// <summary>The 40 sample value.</summary>
    private const int SampleInt40 = 40;

    /// <summary>The 27 sample value.</summary>
    private const int SampleInt27 = 27;

    /// <summary>The 46 sample value.</summary>
    private const int SampleInt46 = 46;

    /// <summary>The 9 sample value.</summary>
    private const int SampleInt9 = 9;

    /// <summary>The 6 sample value.</summary>
    private const int SampleInt6 = 6;

    /// <summary>The 8 sample value.</summary>
    private const int SampleInt8 = 8;

    /// <summary>The 10 sample value.</summary>
    private const int SampleInt10 = 10;

    /// <summary>The 20 sample value.</summary>
    private const int SampleInt20 = 20;

    /// <summary>The 21 sample value.</summary>
    private const int SampleInt21 = 21;

    /// <summary>The 99 sample value.</summary>
    private const int SampleInt99 = 99;

    /// <summary>The 12 sample value.</summary>
    private const int SampleInt12 = 12;

    /// <summary>The 25 sample value.</summary>
    private const int SampleInt25 = 25;

    /// <summary>Nested transforms apply from leaf to root and the outer fill rule wins.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task GroupAppliesNestedTransformsInOrder()
    {
        LineGeometry line = new(new(1, SampleInt2), new(SampleInt3, SampleInt4), new TranslateTransform(SampleInt5, SampleInt7));
        GeometryGroup inner = new() { Transform = new ScaleTransform(SampleInt2, SampleInt3) };
        inner.Children.Add(line);
        GeometryGroup outer = new()
        {
            FillRule = FillRule.Nonzero,
            Transform = new TranslateTransform(SampleInt11, SampleInt13),
        };
        outer.Children.Add(inner);

        PathGeometry result = PathGeometry.CreateFromGeometry(outer);
        await Assert.That(result.FillRule).IsEqualTo(FillRule.Nonzero);
        await Assert.That(result.Transform!.Value.IsIdentity).IsTrue();
        await Assert.That(result.Figures[0].StartPoint).IsEqualTo(new(SampleInt23, SampleInt40));
        await Assert.That(((LineSegment)result.Figures[0].Segments[0]).Point).IsEqualTo(new(SampleInt27, SampleInt46));
    }

    /// <summary>Appending applies source transforms but retains destination properties.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AddGeometryKeepsDestinationProperties()
    {
        PathGeometry destination = new()
        {
            FillRule = FillRule.Nonzero,
            Transform = new ScaleTransform(SampleInt7, SampleInt9),
        };
        LineGeometry line = new(new(1, SampleInt2), new(SampleInt3, SampleInt4), new TranslateTransform(SampleInt5, SampleInt6));
        destination.AddGeometry(line);

        await Assert.That(destination.FillRule).IsEqualTo(FillRule.Nonzero);
        await Assert.That(destination.Transform!.Value).IsEqualTo(new ScaleTransform(SampleInt7, SampleInt9).Value);
        await Assert.That(destination.Figures[0].StartPoint).IsEqualTo(new(SampleInt6, SampleInt8));
        await Assert.That(((LineSegment)destination.Figures[0].Segments[0]).Point).IsEqualTo(new(SampleInt8, SampleInt10));
    }

    /// <summary>Identity paths share figures, while transformed paths own independent copies.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PathIdentitySharesAndTransformedCopyIsIndependent()
    {
        PathFigure figure = new(new(1, 1), [new BezierSegment(new(SampleInt2, SampleInt3), new(SampleInt4, SampleInt5), new(SampleInt6, SampleInt7), true)], false);
        PathGeometry source = new([figure]);
        PathGeometry identity = new();
        identity.AddGeometry(source);
        await Assert.That(ReferenceEquals(identity.Figures[0], figure)).IsTrue();

        source.Transform = new TranslateTransform(SampleInt10, SampleInt20);
        PathGeometry transformed = new();
        transformed.AddGeometry(source);
        await Assert.That(ReferenceEquals(transformed.Figures[0], figure)).IsFalse();
        await Assert.That(transformed.Figures[0].StartPoint).IsEqualTo(new(SampleInt11, SampleInt21));
        transformed.Figures[0].StartPoint = new(SampleInt99, SampleInt99);
        await Assert.That(figure.StartPoint).IsEqualTo(new(1, 1));
    }

    /// <summary>Ellipse and rectangle leaves use WPF group segment packaging.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PrimitiveFiguresRetainWpfSegmentPackaging()
    {
        GeometryGroup group = new();
        group.Children.Add(new EllipseGeometry(new Point(SampleInt4, SampleInt5), SampleInt2, SampleInt3));
        group.Children.Add(new RectangleGeometry(new Rect(0, 0, SampleInt8, SampleInt6)));
        group.Children.Add(new RectangleGeometry(new Rect(0, 0, SampleInt8, SampleInt6), 1, SampleInt2));
        PathGeometry result = PathGeometry.CreateFromGeometry(group);

        await Assert.That(result.Figures[0].Segments.Count).IsEqualTo(SampleInt4);
        foreach (PathSegment segment in result.Figures[0].Segments)
        {
            await Assert.That(segment is BezierSegment && segment.IsSmoothJoin).IsTrue();
        }

        await Assert.That(result.Figures[1].Segments[0] is PolyLineSegment).IsTrue();
        await Assert.That(result.Figures[SampleInt2].Segments.Count).IsEqualTo(SampleInt7);
        foreach (PathSegment segment in result.Figures[SampleInt2].Segments)
        {
            await Assert.That(segment.IsSmoothJoin).IsTrue();
        }
    }

    /// <summary>Mixed curves and short polysegments retain WPF's transformed segment rules.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TransformedPathRetainsCurvesAndSkipsShortPolysegments()
    {
        PathFigure figure = new(
            new(0, 0),
            [
                new PolyBezierSegment([new Point(1, 1), new Point(SampleInt2, SampleInt2)], false),
                new PolyQuadraticBezierSegment([new Point(1, SampleInt2), new Point(SampleInt3, SampleInt4), new Point(SampleInt5, SampleInt6)], false),
                new QuadraticBezierSegment(new(SampleInt7, SampleInt8), new(SampleInt9, SampleInt10), false),
            ],
            true)
        {
            IsFilled = false,
        };
        PathGeometry source = new([figure]) { Transform = new TranslateTransform(SampleInt2, SampleInt3) };
        PathGeometry destination = new();
        destination.AddGeometry(source);

        PathFigure copy = destination.Figures[0];
        await Assert.That(copy.IsClosed).IsTrue();
        await Assert.That(copy.IsFilled).IsFalse();
        await Assert.That(copy.Segments.Count).IsEqualTo(SampleInt2);
        await Assert.That(copy.Segments[0] is PolyQuadraticBezierSegment).IsTrue();
        await Assert.That(((PolyQuadraticBezierSegment)copy.Segments[0]).Points.Count).IsEqualTo(SampleInt3);
        await Assert.That(((QuadraticBezierSegment)copy.Segments[1]).Point2).IsEqualTo(new(SampleInt11, SampleInt13));
    }

    /// <summary>A stream leaf keeps its curve and applies its own transform inside a group.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task StreamLeafRetainsCubicCurve()
    {
        StreamGeometry stream = new() { Transform = new TranslateTransform(SampleInt4, SampleInt5) };
        using (StreamGeometryContext context = stream.Open())
        {
            context.BeginFigure(new(1, SampleInt2), true, false);
            context.BezierTo(new(SampleInt2, SampleInt3), new(SampleInt4, SampleInt5), new(SampleInt6, SampleInt7), false, true);
        }

        GeometryGroup group = new();
        group.Children.Add(stream);
        PathGeometry result = PathGeometry.CreateFromGeometry(group);

        await Assert.That(result.Figures[0].StartPoint).IsEqualTo(new(SampleInt5, SampleInt7));
        BezierSegment curve = (BezierSegment)result.Figures[0].Segments[0];
        await Assert.That(curve.Point3).IsEqualTo(new(SampleInt10, SampleInt12));
        await Assert.That(curve.IsStroked).IsFalse();
        await Assert.That(curve.IsSmoothJoin).IsTrue();
    }

    /// <summary>An identity path keeps its original arc object and parameters.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task IdentityArcRemainsSharedArc()
    {
        ArcSegment arc = new(
            new(SampleInt8, SampleInt9),
            new Size(SampleInt3, SampleInt4),
            SampleInt25,
            true,
            SweepDirection.Clockwise,
            false)
        {
            IsSmoothJoin = true,
        };
        PathFigure figure = new(new(1, SampleInt2), [arc], false);
        PathGeometry source = new([figure]);
        PathGeometry destination = new();
        destination.AddGeometry(source);

        await Assert.That(ReferenceEquals(destination.Figures[0], figure)).IsTrue();
        await Assert.That(ReferenceEquals(destination.Figures[0].Segments[0], arc)).IsTrue();
        await Assert.That(arc.RotationAngle).IsEqualTo(SampleInt25);
        await Assert.That(arc.IsSmoothJoin).IsTrue();
    }
}

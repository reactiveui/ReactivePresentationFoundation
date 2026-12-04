// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Ink;
using System.Windows.Input;
using System.Windows.Media;

namespace RPF.Presentation.Tests;

/// <summary>Verifies how strokes are hit tested, erased, clipped and transformed, which follow the WPF ink engine.</summary>
public sealed class InkEngineHitTestTests
{
    /// <summary>The factor that turns a size into the distance from the centre to an edge.</summary>
    private const double Half = 0.5;

    /// <summary>The padding of the bounds that cover the stroke along its axis.</summary>
    private const double BoundsPadding = 2;

    /// <summary>The number of strokes that erasing the middle of a stroke leaves.</summary>
    private const int ErasedPieces = 2;

    /// <summary>The width of the elliptical and rectangular tips the checks use.</summary>
    private const double TipWidth = 4;

    /// <summary>The height of the elliptical and rectangular tips the checks use.</summary>
    private const double TipHeight = 2;

    /// <summary>The distance between the two points of the short stroke.</summary>
    private const double ShortLength = 10;

    /// <summary>The distance from the first to the second point of the long stroke.</summary>
    private const double LongLength = 100;

    /// <summary>The distance from the second to the third point of the stroke with an unequal segment.</summary>
    private const double TailLength = 10;

    /// <summary>The diameter of the tap that tests a point.</summary>
    private const double TapDiameter = 0.5;

    /// <summary>The distance from the centre line of the stroke that lies beyond the reach of the tip.</summary>
    private const double BeyondTip = 2.1;

    /// <summary>The distance from the centre line of the stroke that lies within the reach of the tap.</summary>
    private const double WithinTap = 1.2;

    /// <summary>The tolerance of the comparisons of coordinates.</summary>
    private const double Tolerance = 0.001;

    /// <summary>The percentage of the length of the stroke that lies inside the lasso that covers its first two points.</summary>
    private const int CoveredPercentage = 94;

    /// <summary>A percentage above the length the lasso covers.</summary>
    private const int UncoveredPercentage = 95;

    /// <summary>The width and height of the eraser that cuts the stroke in two.</summary>
    private const double CuttingEraser = 10;

    /// <summary>The left side of the eraser that covers 45 to 55.</summary>
    private const double EraserLeft = 45;

    /// <summary>The right side of the eraser that covers 45 to 55.</summary>
    private const double EraserRight = 55;

    /// <summary>The width of the flat eraser the checks pass beside the stroke.</summary>
    private const double FlatEraserWidth = 6;

    /// <summary>The height of the flat eraser the checks pass beside the stroke.</summary>
    private const double FlatEraserHeight = 2;

    /// <summary>The distance from the centre line of the stroke to the centre of the flat eraser.</summary>
    private const double FlatEraserOffset = 3;

    /// <summary>The value of the tilt that the transform check stores in the stylus points.</summary>
    private const int TiltValue = 123;

    /// <summary>The factor the transform check scales the stroke by.</summary>
    private const double ScaleFactor = 3;

    /// <summary>An elliptical tip is hit as an ellipse, so a tap beyond its short side misses although its long side would reach it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EllipseTipIsHitAsAnEllipse()
    {
        var stroke = CreateShortStroke(StylusTip.Ellipse);
        await Assert.That(stroke.HitTest(new(ShortLength * Half, WithinTap), TapDiameter)).IsTrue();
        await Assert.That(stroke.HitTest(new(ShortLength * Half, BeyondTip), TapDiameter)).IsFalse();
    }

    /// <summary>A rectangular tip is hit as a rectangle, so a tap above its top edge misses although a circle of its larger side would reach it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RectangleTipIsHitAsARectangle()
    {
        var stroke = CreateShortStroke(StylusTip.Rectangle);
        await Assert.That(stroke.HitTest(new(ShortLength * Half, WithinTap), TapDiameter)).IsTrue();
        await Assert.That(stroke.HitTest(new(ShortLength * Half, BeyondTip), TapDiameter)).IsFalse();
        await Assert.That(stroke.HitTest(new(-TipWidth, 0), TapDiameter)).IsFalse();
    }

    /// <summary>A lasso that covers the first two points of a stroke hits the stroke by the share of its length that lies inside, not by the share of its points.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LassoPercentageIsMeasuredByLength()
    {
        var stroke = CreateUnequalStroke();
        Point[] lasso = [new(-1, -1), new(LongLength + 1, -1), new(LongLength + 1, 1), new(-1, 1)];
        await Assert.That(stroke.HitTest(lasso, CoveredPercentage)).IsTrue();
        await Assert.That(stroke.HitTest(lasso, UncoveredPercentage)).IsFalse();
        await Assert.That(new StrokeCollection { stroke }.HitTest(lasso, CoveredPercentage).Count).IsEqualTo(1);
        await Assert.That(new StrokeCollection { stroke }.HitTest(lasso, UncoveredPercentage).Count).IsEqualTo(0);
    }

    /// <summary>Bounds that cover the first two points of a stroke hit the stroke by the share of its length that lies inside.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BoundsPercentageIsMeasuredByLength()
    {
        var stroke = CreateUnequalStroke();
        var bounds = new Rect(-1, -1, LongLength + BoundsPadding, BoundsPadding);
        await Assert.That(stroke.HitTest(bounds, CoveredPercentage)).IsTrue();
        await Assert.That(stroke.HitTest(bounds, UncoveredPercentage)).IsFalse();
    }

    /// <summary>An eraser path hits a stroke only where the shape of the eraser reaches the tip, so a flat eraser beside the stroke misses it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EraserPathUsesTheShapeOfTheEraser()
    {
        var stroke = CreateLongStroke();
        var flat = new RectangleStylusShape(FlatEraserWidth, FlatEraserHeight);
        Point[] beside = [new(LongLength * Half, FlatEraserOffset)];
        Point[] over = [new(LongLength * Half, 0)];
        await Assert.That(stroke.HitTest(beside, flat)).IsFalse();
        await Assert.That(stroke.HitTest(over, flat)).IsTrue();
        await Assert.That(new StrokeCollection { stroke }.HitTest(beside, flat).Count).IsEqualTo(0);
    }

    /// <summary>
    /// Erasing with a path cuts the stroke where the tip touches the eraser, with the shape of the eraser, and keeps a copy of a stroke that the eraser does not touch.
    /// The eraser covers 45 to 55 and the tip of the default attributes is 53 HIMETRIC units wide, which is 2.0031496 and reaches 1.0015748 on each side,
    /// so the first piece ends at 45 - 1.0015748 = 43.9984252 and the second begins at 55 + 1.0015748 = 56.0015748.
    /// This changed from the point based result, which ended the first piece at the point 0 and began the second at the point 100.
    /// </summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ErasingRemovesThePointsTheEraserTouches()
    {
        var stroke = CreateThreePointStroke();
        var eraser = new RectangleStylusShape(CuttingEraser, CuttingEraser);
        var halfTip = new DrawingAttributes().Width * Half;
        var result = stroke.GetEraseResult([new Point(LongLength * Half, 0)], eraser);
        await Assert.That(result.Count).IsEqualTo(ErasedPieces);
        await Assert.That(result[0].StylusPoints[^1].X).IsEqualTo(EraserLeft - halfTip).Within(Tolerance);
        await Assert.That(result[1].StylusPoints[0].X).IsEqualTo(EraserRight + halfTip).Within(Tolerance);

        var collection = new StrokeCollection { stroke };
        collection.Erase([new Point(LongLength * Half, 0)], eraser);
        await Assert.That(collection.Count).IsEqualTo(ErasedPieces);

        var untouched = stroke.GetEraseResult([new Point(LongLength * Half, LongLength)], eraser);
        await Assert.That(untouched.Count).IsEqualTo(1);
        await Assert.That(untouched[0]).IsNotSameReferenceAs(stroke);
    }

    /// <summary>Transforming a stroke keeps the pressure and the additional properties of its points, and a transform of the tip raises one invalidation.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TransformKeepsEveryStylusPointProperty()
    {
        var description = new StylusPointDescription(
        [
            new StylusPointPropertyInfo(StylusPointProperties.X),
            new StylusPointPropertyInfo(StylusPointProperties.Y),
            new StylusPointPropertyInfo(StylusPointProperties.NormalPressure),
            new StylusPointPropertyInfo(StylusPointProperties.XTiltOrientation),
        ]);
        var points = new StylusPointCollection(description)
        {
            new StylusPoint(0, 0, 1F, description, [TiltValue]),
            new StylusPoint(ShortLength, 0, 1F, description, [TiltValue]),
        };
        var stroke = new Stroke(points);
        var invalidated = 0;
        stroke.Invalidated += (_, _) => invalidated++;

        stroke.Transform(Matrix.Identity, applyToStylusTip: true);
        await Assert.That(invalidated).IsEqualTo(0);

        var scale = Matrix.Identity;
        scale.Scale(ScaleFactor, ScaleFactor);
        stroke.Transform(scale, applyToStylusTip: true);
        await Assert.That(invalidated).IsEqualTo(1);
        await Assert.That(stroke.StylusPoints[1].X).IsEqualTo(ShortLength * ScaleFactor).Within(Tolerance);
        await Assert.That(stroke.StylusPoints[1].GetPropertyValue(StylusPointProperties.XTiltOrientation)).IsEqualTo(TiltValue);
        await Assert.That(stroke.StylusPoints[1].PressureFactor).IsEqualTo(1F).Within((float)Tolerance);
        await Assert.That(stroke.DrawingAttributes.StylusTipTransform.M11).IsEqualTo(ScaleFactor).Within(Tolerance);

        var singular = new Matrix(0, 0, 0, 0, 0, 0);
        await Assert.That(() => stroke.Transform(singular, applyToStylusTip: false)).Throws<ArgumentException>();
    }

    /// <summary>Creates a stroke with two points a short distance apart, with a tip of the given shape.</summary>
    /// <param name="tip">The shape of the tip.</param>
    /// <returns>The stroke.</returns>
    private static Stroke CreateShortStroke(StylusTip tip)
    {
        var attributes = new DrawingAttributes { StylusTip = tip, Width = TipWidth, Height = TipHeight, IgnorePressure = true };
        return new(new StylusPointCollection([new Point(0, 0), new Point(ShortLength, 0)]), attributes);
    }

    /// <summary>Creates a stroke with two points a long distance apart, with the default tip.</summary>
    /// <returns>The stroke.</returns>
    private static Stroke CreateLongStroke() => new(new StylusPointCollection([new Point(0, 0), new Point(LongLength, 0)]));

    /// <summary>Creates a stroke with three points an equal distance apart, with the default tip.</summary>
    /// <returns>The stroke.</returns>
    private static Stroke CreateThreePointStroke() => new(new StylusPointCollection([new Point(0, 0), new Point(LongLength * Half, 0), new Point(LongLength, 0)]));

    /// <summary>Creates a stroke with three points, of which the second segment is much shorter than the first.</summary>
    /// <returns>The stroke.</returns>
    private static Stroke CreateUnequalStroke() => new(new StylusPointCollection([new Point(0, 0), new Point(LongLength, 0), new Point(LongLength + TailLength, 0)]));
}

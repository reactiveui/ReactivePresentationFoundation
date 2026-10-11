// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Ink;
using System.Windows.Input;

namespace RPF.Presentation.Tests;

/// <summary>
/// Verifies that erasing cuts strokes at fractional indices, so that the ends of the pieces lie where the eraser touches the stroke and not at the nearest stylus point.
/// This follows the WPF ink engine.
/// Every stroke has a square tip of 2 by 2 without pressure, so a tip at a spine point x reaches from x - 1 to x + 1, and the erasers are squares, which keeps the expected values exact.
/// </summary>
public sealed class InkFractionalEraseTests
{
    /// <summary>The length of the long strokes.</summary>
    private const double StrokeLength = 100;

    /// <summary>The middle of the long strokes.</summary>
    private const double MiddleX = 50;

    /// <summary>The width and height of the tip of the strokes.</summary>
    private const double TipSize = 2;

    /// <summary>The width and height of the eraser.</summary>
    private const double EraserSize = 10;

    /// <summary>The width and height of an eraser that is larger than any stroke.</summary>
    private const double HugeEraserSize = 400;

    /// <summary>The first spine point whose tip is touched by the eraser at the middle: the eraser starts at 45 and the tip reaches 1 to the right.</summary>
    private const double TouchedFrom = 44;

    /// <summary>The last spine point whose tip is touched by the eraser at the middle: the eraser ends at 55 and the tip reaches 1 to the left.</summary>
    private const double TouchedTo = 56;

    /// <summary>The first spine point whose tip is touched by an eraser that was swept from 30 to 70, which covers 25 to 75.</summary>
    private const double SweptFrom = 24;

    /// <summary>The last spine point whose tip is touched by an eraser that was swept from 30 to 70, which covers 25 to 75.</summary>
    private const double SweptTo = 76;

    /// <summary>The start of the sweep of the eraser.</summary>
    private const double SweepStart = 30;

    /// <summary>The end of the sweep of the eraser.</summary>
    private const double SweepEnd = 70;

    /// <summary>The last spine point whose tip is touched by an eraser that is centred at the start of the stroke, which covers -5 to 5.</summary>
    private const double StartTouchedTo = 6;

    /// <summary>The distance between the points of the short stroke that the lasso checks cut.</summary>
    private const double ShortStep = 6;

    /// <summary>The left side of the rectangle that erases the middle of the short stroke.</summary>
    private const double RectLeft = 4;

    /// <summary>The right side of the rectangle that erases the middle of the short stroke.</summary>
    private const double RectRight = 8;

    /// <summary>The top of the rectangle that erases the middle of the short stroke, which lies above the tip.</summary>
    private const double RectTop = -2;

    /// <summary>The height of the rectangle that erases the middle of the short stroke, which is taller than the tip.</summary>
    private const double RectHeight = 4;

    /// <summary>The distance that the square tip of 2 reaches from its spine point.</summary>
    private const double HalfTip = 1;

    /// <summary>The last point of the short stroke, which is two steps from its start.</summary>
    private const double ShortEnd = 12;

    /// <summary>The index of the second stroke that the collection holds after the first was cut in two.</summary>
    private const int ThirdStrokeIndex = 2;

    /// <summary>The distance of the second stroke from the first.</summary>
    private const double SecondStrokeY = 100;

    /// <summary>The tolerance of the comparisons of coordinates.</summary>
    private const double Tolerance = 0.001;

    /// <summary>The number of pieces that erasing the middle of a stroke leaves.</summary>
    private const int TwoPieces = 2;

    /// <summary>The number of stylus points of a piece that was cut between two points of the stroke.</summary>
    private const int TwoPoints = 2;

    /// <summary>
    /// An eraser at the middle of a stroke of two points cuts it where the tip touches the eraser.
    /// The eraser covers 45 to 55 and the tip reaches 1 on each side, so the spine points 44 to 56 are touched.
    /// The stroke runs from 0 to 100, so the fractional indices are 0.44 and 0.56, and the cut interpolates X by 100 * 0.44 and 100 * 0.56.
    /// The old behaviour kept only the stylus points that the eraser did not touch, so both pieces would have been empty.
    /// </summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EraserCutsAtTheFractionalIndexWhereTheTipTouchesIt()
    {
        var stroke = CreateStroke(0, StrokeLength);
        var result = stroke.GetEraseResult([new Point(MiddleX, 0)], new RectangleStylusShape(EraserSize, EraserSize));

        await Assert.That(result.Count).IsEqualTo(TwoPieces);
        await Assert.That(result[0].StylusPoints.Count).IsEqualTo(TwoPoints);
        await Assert.That(result[0].StylusPoints[0].X).IsEqualTo(0).Within(Tolerance);
        await Assert.That(result[0].StylusPoints[1].X).IsEqualTo(TouchedFrom).Within(Tolerance);
        await Assert.That(result[1].StylusPoints.Count).IsEqualTo(TwoPoints);
        await Assert.That(result[1].StylusPoints[0].X).IsEqualTo(TouchedTo).Within(Tolerance);
        await Assert.That(result[1].StylusPoints[1].X).IsEqualTo(StrokeLength).Within(Tolerance);
    }

    /// <summary>
    /// An eraser over an inner stylus point removes that point and cuts both neighbouring segments, which the two segments merge into one cut across the point.
    /// The cut of the first segment runs from the fractional index 0.88 to the end of the segment, the cut of the second from its start to 1.12.
    /// The eraser touches the spine points 44 to 56, which are 0.88 and 1.12 of the way along the stroke of points 0, 50 and 100.
    /// </summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EraserOverAnInnerPointMergesTheCutsOfBothSegments()
    {
        var stroke = CreateStroke(0, MiddleX, StrokeLength);
        var result = stroke.GetEraseResult([new Point(MiddleX, 0)], new RectangleStylusShape(EraserSize, EraserSize));

        await Assert.That(result.Count).IsEqualTo(TwoPieces);
        await Assert.That(result[0].StylusPoints.Count).IsEqualTo(TwoPoints);
        await Assert.That(result[0].StylusPoints[^1].X).IsEqualTo(TouchedFrom).Within(Tolerance);
        await Assert.That(result[1].StylusPoints.Count).IsEqualTo(TwoPoints);
        await Assert.That(result[1].StylusPoints[0].X).IsEqualTo(TouchedTo).Within(Tolerance);
    }

    /// <summary>
    /// An eraser that is swept along a path cuts the stroke along the whole sweep.
    /// The eraser moves from 30 to 70 and covers 25 to 75, so the spine points 24 to 76 are touched, which is one cut that was merged from the cuts of both nodes of the path.
    /// </summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SweptEraserCutsTheStrokeAlongTheWholePath()
    {
        var stroke = CreateStroke(0, StrokeLength);
        var result = stroke.GetEraseResult([new Point(SweepStart, 0), new Point(SweepEnd, 0)], new RectangleStylusShape(EraserSize, EraserSize));

        await Assert.That(result.Count).IsEqualTo(TwoPieces);
        await Assert.That(result[0].StylusPoints[^1].X).IsEqualTo(SweptFrom).Within(Tolerance);
        await Assert.That(result[1].StylusPoints[0].X).IsEqualTo(SweptTo).Within(Tolerance);
    }

    /// <summary>
    /// An eraser over the first point leaves only the part after it, which starts where the eraser lets go of the stroke.
    /// The eraser covers -5 to 5, so the spine points up to 6 are touched and the range begins before the first point.
    /// </summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EraserOverTheStartLeavesOnlyTheRest()
    {
        var stroke = CreateStroke(0, StrokeLength);
        var result = stroke.GetEraseResult([new Point(0, 0)], new RectangleStylusShape(EraserSize, EraserSize));

        await Assert.That(result.Count).IsEqualTo(1);
        await Assert.That(result[0].StylusPoints.Count).IsEqualTo(TwoPoints);
        await Assert.That(result[0].StylusPoints[0].X).IsEqualTo(StartTouchedTo).Within(Tolerance);
        await Assert.That(result[0].StylusPoints[1].X).IsEqualTo(StrokeLength).Within(Tolerance);
    }

    /// <summary>An eraser that covers the whole stroke leaves nothing.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EraserThatCoversTheStrokeLeavesNothing()
    {
        var stroke = CreateStroke(0, StrokeLength);
        var result = stroke.GetEraseResult([new Point(MiddleX, 0)], new RectangleStylusShape(HugeEraserSize, HugeEraserSize));

        await Assert.That(result.Count).IsEqualTo(0);
    }

    /// <summary>An eraser that does not touch the stroke leaves a copy of it, which has the same points.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EraserThatMissesTheStrokeLeavesACopy()
    {
        var stroke = CreateStroke(0, StrokeLength);
        var result = stroke.GetEraseResult([new Point(MiddleX, SecondStrokeY)], new RectangleStylusShape(EraserSize, EraserSize));

        await Assert.That(result.Count).IsEqualTo(1);
        await Assert.That(result[0]).IsNotSameReferenceAs(stroke);
        await Assert.That(result[0].StylusPoints.Count).IsEqualTo(TwoPoints);
        await Assert.That(result[0].StylusPoints[1].X).IsEqualTo(StrokeLength).Within(Tolerance);
    }

    /// <summary>
    /// A rectangle erases the part of the stroke whose tip touches it, and cuts where the tip first touches the sides of the rectangle.
    /// The stroke has the points 0, 6 and 12 with a tip that reaches 1 on each side, and the rectangle covers x from 4 to 8 and y from -2 to 2,
    /// so it is wider and taller than the tip and no side of the tip lies on a side of the rectangle.
    /// The tip touches the left side while the spine is between 3 and 5 and the right side between 7 and 9, so the cut runs from the fractional index 0.5 to 1.5.
    /// That removes the middle point, and the pieces end at 3 and begin at 9.
    /// </summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RectangleErasesTheSpineInsideItAndCutsAtItsSides()
    {
        var stroke = CreateStroke(0, ShortStep, ShortEnd);
        var result = stroke.GetEraseResult(new Rect(RectLeft, RectTop, RectRight - RectLeft, RectHeight));

        await Assert.That(result.Count).IsEqualTo(TwoPieces);
        await Assert.That(result[0].StylusPoints.Count).IsEqualTo(TwoPoints);
        await Assert.That(result[0].StylusPoints[^1].X).IsEqualTo(RectLeft - HalfTip).Within(Tolerance);
        await Assert.That(result[1].StylusPoints.Count).IsEqualTo(TwoPoints);
        await Assert.That(result[1].StylusPoints[0].X).IsEqualTo(RectRight + HalfTip).Within(Tolerance);
        await Assert.That(result[1].StylusPoints[^1].X).IsEqualTo(ShortEnd).Within(Tolerance);
    }

    /// <summary>An erase with an empty path or an empty lasso is rejected where WPF rejects it, and a null argument is rejected.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task InvalidArgumentsAreRejected()
    {
        var stroke = CreateStroke(0, StrokeLength);
        var shape = new RectangleStylusShape(EraserSize, EraserSize);

        await Assert.That(() => stroke.GetEraseResult((IEnumerable<Point>)null!)).Throws<ArgumentNullException>();
        await Assert.That(() => stroke.GetEraseResult([])).Throws<ArgumentException>();
        await Assert.That(() => stroke.GetEraseResult([new Point(0, 0)], null!)).Throws<ArgumentNullException>();
        await Assert.That(() => stroke.GetEraseResult((IEnumerable<Point>)null!, shape)).Throws<ArgumentNullException>();
    }

    /// <summary>
    /// A collection replaces a stroke that was cut by the pieces, in its position, with one change that lists the stroke as removed and the pieces as added.
    /// A stroke that the eraser misses is replaced by a copy of itself, as in WPF, so every stroke of the collection raises one change.
    /// </summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CollectionReplacesACutStrokeWithItsPieces()
    {
        var first = CreateStroke(0, StrokeLength);
        var second = CreateStrokeAt(SecondStrokeY, 0, StrokeLength);
        var collection = new StrokeCollection { first, second };
        var changes = new List<StrokeCollectionChangedEventArgs>();
        collection.StrokesChanged += (_, e) => changes.Add(e);

        collection.Erase([new Point(MiddleX, 0)], new RectangleStylusShape(EraserSize, EraserSize));

        await Assert.That(changes.Count).IsEqualTo(TwoPieces);
        await Assert.That(changes[0].Removed.Count).IsEqualTo(1);
        await Assert.That(changes[0].Removed[0]).IsSameReferenceAs(first);
        await Assert.That(changes[0].Added.Count).IsEqualTo(TwoPieces);
        await Assert.That(changes[1].Removed[0]).IsSameReferenceAs(second);
        await Assert.That(changes[1].Added.Count).IsEqualTo(1);
        await Assert.That(collection.Count).IsEqualTo(TwoPieces + 1);
        await Assert.That(collection[0].StylusPoints[^1].X).IsEqualTo(TouchedFrom).Within(Tolerance);
        await Assert.That(collection[1].StylusPoints[0].X).IsEqualTo(TouchedTo).Within(Tolerance);
        await Assert.That(collection[ThirdStrokeIndex].StylusPoints[0].Y).IsEqualTo(SecondStrokeY).Within(Tolerance);
    }

    /// <summary>A collection removes a stroke that was erased completely, with one change that lists it as removed.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CollectionRemovesAStrokeThatIsErasedCompletely()
    {
        var stroke = CreateStroke(0, StrokeLength);
        var collection = new StrokeCollection { stroke };
        var changes = new List<StrokeCollectionChangedEventArgs>();
        collection.StrokesChanged += (_, e) => changes.Add(e);

        collection.Erase([new Point(MiddleX, 0)], new RectangleStylusShape(HugeEraserSize, HugeEraserSize));

        await Assert.That(collection.Count).IsEqualTo(0);
        await Assert.That(changes.Count).IsEqualTo(1);
        await Assert.That(changes[0].Removed[0]).IsSameReferenceAs(stroke);
        await Assert.That(changes[0].Added.Count).IsEqualTo(0);
    }

    /// <summary>A collection erases the part that the tip of the stroke touches in a rectangle,
    /// so the pieces end where the tip first touches the sides, which gives the pieces of the lasso erase.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CollectionErasesARectangleAtFractionalIndices()
    {
        var collection = new StrokeCollection { CreateStroke(0, ShortStep, ShortEnd) };

        collection.Erase(new Rect(RectLeft, RectTop, RectRight - RectLeft, RectHeight));

        await Assert.That(collection.Count).IsEqualTo(TwoPieces);
        await Assert.That(collection[0].StylusPoints[^1].X).IsEqualTo(RectLeft - HalfTip).Within(Tolerance);
        await Assert.That(collection[1].StylusPoints[0].X).IsEqualTo(RectRight + HalfTip).Within(Tolerance);
    }

    /// <summary>An erase of a stroke that has the curve fit switched on cuts over the points of the fitted curve, and the pieces are not fitted again.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FittedStrokeIsCutOverTheFittedPoints()
    {
        var attributes = new DrawingAttributes { StylusTip = StylusTip.Rectangle, Width = TipSize, Height = TipSize, IgnorePressure = true, FitToCurve = true };
        var stroke = new Stroke(new StylusPointCollection([new Point(0, 0), new Point(MiddleX, 0), new Point(StrokeLength, 0)]), attributes);

        var result = stroke.GetEraseResult([new Point(MiddleX, 0)], new RectangleStylusShape(EraserSize, EraserSize));

        await Assert.That(result.Count).IsEqualTo(TwoPieces);
        await Assert.That(result[0].DrawingAttributes.FitToCurve).IsFalse();
        await Assert.That(result[0].StylusPoints[^1].X).IsEqualTo(TouchedFrom).Within(Tolerance);
        await Assert.That(result[1].StylusPoints[0].X).IsEqualTo(TouchedTo).Within(Tolerance);
        await Assert.That(stroke.DrawingAttributes.FitToCurve).IsTrue();
    }

    /// <summary>Creates a horizontal stroke with a square tip, which has a stylus point at each given X.</summary>
    /// <param name="xs">The X coordinates of the stylus points.</param>
    /// <returns>The stroke.</returns>
    private static Stroke CreateStroke(params double[] xs) => CreateStrokeAt(0, xs);

    /// <summary>Creates a stroke with a square tip, which has a stylus point at each given X on one line.</summary>
    /// <param name="y">The Y coordinate of the line.</param>
    /// <param name="xs">The X coordinates of the stylus points.</param>
    /// <returns>The stroke.</returns>
    private static Stroke CreateStrokeAt(double y, params double[] xs)
    {
        var points = new Point[xs.Length];
        for (var i = 0; i < xs.Length; i++)
        {
            points[i] = new(xs[i], y);
        }

        var attributes = new DrawingAttributes { StylusTip = StylusTip.Rectangle, Width = TipSize, Height = TipSize, IgnorePressure = true };
        return new(new StylusPointCollection(points), attributes);
    }
}

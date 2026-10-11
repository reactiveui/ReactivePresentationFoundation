// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Ink;
using System.Windows.Input;

namespace RPF.Presentation.Tests;

/// <summary>
/// Verifies that clipping and the lasso erase cut strokes at the fractional indices where the lasso crosses the spine, which follows the WPF ink engine.
/// The strokes lie on the X axis, so the crossings of the vertical sides of the lasso are the X coordinates of those sides.
/// </summary>
public sealed class InkClipTests
{
    /// <summary>The distance between the points of the stroke that the rectangle checks cut.</summary>
    private const double ShortStep = 5;

    /// <summary>The left side of the rectangle that clips the middle of the short stroke.</summary>
    private const double RectLeft = 3;

    /// <summary>The width of the rectangle that clips the middle of the short stroke.</summary>
    private const double RectWidth = 4;

    /// <summary>The top of the rectangle that clips the middle of the short stroke, which lies above the tip.</summary>
    private const double RectTop = -2;

    /// <summary>The height of the rectangle that clips the middle of the short stroke, which is taller than the tip.</summary>
    private const double RectHeight = 4;

    /// <summary>The width and height of the square tip of the strokes.</summary>
    private const double TipSize = 2;

    /// <summary>The distance that the square tip reaches from its spine point.</summary>
    private const double HalfTip = 1;

    /// <summary>The last point of the short stroke, which is two steps from its start.</summary>
    private const double ShortEnd = 10;

    /// <summary>The width of the lasso that surrounds the short stroke.</summary>
    private const double LassoWidth = 20;

    /// <summary>The index of the last stylus point of a part that has three points.</summary>
    private const int LastClippedIndex = 2;

    /// <summary>The third point of the long stroke.</summary>
    private const double ThirdX = 20;

    /// <summary>The fourth point of the long stroke.</summary>
    private const double FourthX = 30;

    /// <summary>The fifth point of the long stroke.</summary>
    private const double FifthX = 40;

    /// <summary>The distance between the points of the long stroke that the notched lasso cuts.</summary>
    private const double LongStep = 10;

    /// <summary>The left side of the notch of the lasso.</summary>
    private const double NotchLeft = 15;

    /// <summary>The right side of the notch of the lasso.</summary>
    private const double NotchRight = 25;

    /// <summary>The distance from the X axis to the top and bottom of the lasso.</summary>
    private const double LassoReach = 5;

    /// <summary>The depth of the notch below the X axis.</summary>
    private const double NotchDepth = 3;

    /// <summary>The left side of the lasso.</summary>
    private const double LassoLeft = -2;

    /// <summary>The right side of the lasso.</summary>
    private const double LassoRight = 42;

    /// <summary>The distance of the stroke from the lasso that misses it.</summary>
    private const double FarAway = 100;

    /// <summary>The tolerance of the comparisons of coordinates.</summary>
    private const double Tolerance = 0.001;

    /// <summary>The number of stylus points of the clipped middle of the short stroke: both cuts and the point between them.</summary>
    private const int ThreePoints = 3;

    /// <summary>The number of strokes that remain when the lasso is cut by the notch.</summary>
    private const int TwoPieces = 2;

    /// <summary>
    /// A rectangle clips the stroke to the part whose tip does not touch the sides of the rectangle, with the ends of the part where the tip leaves the sides.
    /// The stroke has the points 0, 5 and 10 with a tip that reaches 1 on each side, and the rectangle covers x from 3 to 7 and y from -2 to 2.
    /// The tip touches the left side while the spine is between 2 and 4 and the right side between 6 and 8, so the part runs from the fractional index 0.8 to 1.2.
    /// It keeps the stylus point 5 between its ends and moves the first point to 0 + 5 * 0.8 = 4 and the last to 10 - 5 * 0.8 = 6.
    /// The old behaviour kept only the stylus points inside the rectangle, which is the single point 5.
    /// </summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RectangleClipsAtTheSidesOfTheRectangle()
    {
        var result = CreateStroke(0, ShortStep, ShortEnd).GetClipResult(new Rect(RectLeft, RectTop, RectWidth, RectHeight));

        await Assert.That(result.Count).IsEqualTo(1);
        await Assert.That(result[0].StylusPoints.Count).IsEqualTo(ThreePoints);
        await Assert.That(result[0].StylusPoints[0].X).IsEqualTo(RectLeft + HalfTip).Within(Tolerance);
        await Assert.That(result[0].StylusPoints[1].X).IsEqualTo(ShortStep).Within(Tolerance);
        await Assert.That(result[0].StylusPoints[LastClippedIndex].X).IsEqualTo(RectLeft + RectWidth - HalfTip).Within(Tolerance);
    }

    /// <summary>A collection clips every stroke in place, so a clipped stroke is replaced by its part and a stroke outside the rectangle is removed.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CollectionClipsStrokesAndRemovesTheOnesOutside()
    {
        var inside = CreateStroke(0, ShortStep, ShortEnd);
        var outside = CreateStrokeAt(FarAway, 0, ShortStep, ShortEnd);
        var collection = new StrokeCollection { inside, outside };
        var changes = new List<StrokeCollectionChangedEventArgs>();
        collection.StrokesChanged += (_, e) => changes.Add(e);

        collection.Clip(new Rect(RectLeft, RectTop, RectWidth, RectHeight));

        await Assert.That(collection.Count).IsEqualTo(1);
        await Assert.That(collection[0].StylusPoints.Count).IsEqualTo(ThreePoints);
        await Assert.That(collection[0].StylusPoints[0].X).IsEqualTo(RectLeft + HalfTip).Within(Tolerance);
        await Assert.That(changes.Count).IsEqualTo(TwoPieces);
        await Assert.That(changes[0].Removed[0]).IsSameReferenceAs(inside);
        await Assert.That(changes[1].Removed[0]).IsSameReferenceAs(outside);
        await Assert.That(changes[1].Added.Count).IsEqualTo(0);
    }

    /// <summary>A lasso that contains the whole stroke clips it to a copy of itself, and does not keep the original in the collection.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LassoAroundTheWholeStrokeKeepsACopy()
    {
        var stroke = CreateStroke(0, ShortStep, ShortEnd);
        var collection = new StrokeCollection { stroke };

        collection.Clip(new Rect(-ShortStep, -ShortStep, LassoWidth, ShortEnd));

        await Assert.That(collection.Count).IsEqualTo(1);
        await Assert.That(collection[0]).IsNotSameReferenceAs(stroke);
        await Assert.That(collection[0].StylusPoints.Count).IsEqualTo(ThreePoints);
        await Assert.That(collection[0].StylusPoints[LastClippedIndex].X).IsEqualTo(ShortEnd).Within(Tolerance);
    }

    /// <summary>
    /// A lasso with a notch that the stroke passes through clips the stroke to two parts, one on each side of the notch.
    /// The stroke has the points 0, 10, 20, 30 and 40 with a tip that reaches 1 on each side, and the notch covers 15 to 25.
    /// The tip touches the left side of the notch
    /// while the spine is between 14 and 16 and the right side between 24 and 26, so the parts run from the start to the fractional index 1.4 and from 2.6 to the end.
    /// The first part keeps the points 0 and 10 and ends at 10 + 10 * 0.4 = 14, and the second begins at 20 + 10 * 0.6 = 26 and keeps the points 30 and 40.
    /// </summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NotchedLassoClipsTheStrokeToTwoParts()
    {
        var result = CreateStroke(0, LongStep, ThirdX, FourthX, FifthX).GetClipResult(CreateNotchedLasso());

        await Assert.That(result.Count).IsEqualTo(TwoPieces);
        await Assert.That(result[0].StylusPoints.Count).IsEqualTo(ThreePoints);
        await Assert.That(result[0].StylusPoints[0].X).IsEqualTo(0).Within(Tolerance);
        await Assert.That(result[0].StylusPoints[1].X).IsEqualTo(LongStep).Within(Tolerance);
        await Assert.That(result[0].StylusPoints[LastClippedIndex].X).IsEqualTo(NotchLeft - HalfTip).Within(Tolerance);
        await Assert.That(result[1].StylusPoints.Count).IsEqualTo(ThreePoints);
        await Assert.That(result[1].StylusPoints[0].X).IsEqualTo(NotchRight + HalfTip).Within(Tolerance);
        await Assert.That(result[1].StylusPoints[1].X).IsEqualTo(FourthX).Within(Tolerance);
        await Assert.That(result[1].StylusPoints[LastClippedIndex].X).IsEqualTo(FifthX).Within(Tolerance);
    }

    /// <summary>
    /// The lasso erase with the same notched lasso removes the parts inside the lasso and keeps the part in the notch.
    /// The erase removes the stroke from the first to the last touch of the tip, so what is kept runs from the fractional index 1.6 to 2.4.
    /// It begins at 16, keeps the point 20, and ends at 24.
    /// </summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NotchedLassoErasesEverythingExceptTheNotch()
    {
        var result = CreateStroke(0, LongStep, ThirdX, FourthX, FifthX).GetEraseResult(CreateNotchedLasso());

        await Assert.That(result.Count).IsEqualTo(1);
        await Assert.That(result[0].StylusPoints.Count).IsEqualTo(ThreePoints);
        await Assert.That(result[0].StylusPoints[0].X).IsEqualTo(NotchLeft + HalfTip).Within(Tolerance);
        await Assert.That(result[0].StylusPoints[1].X).IsEqualTo(ThirdX).Within(Tolerance);
        await Assert.That(result[0].StylusPoints[LastClippedIndex].X).IsEqualTo(NotchRight - HalfTip).Within(Tolerance);
    }

    /// <summary>A lasso of fewer than three points has no area, so clipping with it removes every stroke and erasing with it changes nothing.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LassoWithoutAreaClipsEverythingAndErasesNothing()
    {
        var collection = new StrokeCollection { CreateStroke(0, ShortStep, ShortEnd) };
        collection.Erase([new Point(0, 0), new Point(ShortStep, 0)]);
        await Assert.That(collection.Count).IsEqualTo(1);

        collection.Clip([new Point(0, 0), new Point(ShortStep, 0)]);
        await Assert.That(collection.Count).IsEqualTo(0);
    }

    /// <summary>A clip or an erase with an empty lasso is rejected where WPF rejects it, and a null lasso is rejected.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task InvalidLassosAreRejected()
    {
        var collection = new StrokeCollection { CreateStroke(0, ShortStep) };
        var stroke = collection[0];

        await Assert.That(() => collection.Clip((IEnumerable<Point>)null!)).Throws<ArgumentNullException>();
        await Assert.That(() => collection.Clip([])).Throws<ArgumentException>();
        await Assert.That(() => collection.Erase((IEnumerable<Point>)null!)).Throws<ArgumentNullException>();
        await Assert.That(() => collection.Erase([])).Throws<ArgumentException>();
        await Assert.That(() => stroke.GetClipResult([])).Throws<ArgumentException>();
        await Assert.That(() => stroke.GetClipResult((IEnumerable<Point>)null!)).Throws<ArgumentNullException>();
    }

    /// <summary>A clip with empty bounds does nothing, as WPF does.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EmptyBoundsClipNothing()
    {
        var collection = new StrokeCollection { CreateStroke(0, ShortStep) };

        collection.Clip(Rect.Empty);
        collection.Erase(Rect.Empty);

        await Assert.That(collection.Count).IsEqualTo(1);
    }

    /// <summary>Creates a lasso around the X axis from -2 to 42 that has a notch at 15 to 25, which excludes the part of the axis inside the notch.</summary>
    /// <returns>The vertices of the lasso.</returns>
    private static Point[] CreateNotchedLasso() =>
    [
        new(LassoLeft, -LassoReach),
        new(LassoRight, -LassoReach),
        new(LassoRight, LassoReach),
        new(NotchRight, LassoReach),
        new(NotchRight, -NotchDepth),
        new(NotchLeft, -NotchDepth),
        new(NotchLeft, LassoReach),
        new(LassoLeft, LassoReach),
    ];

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

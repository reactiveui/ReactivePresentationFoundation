// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Ink;
using System.Windows.Input;

namespace RPF.Presentation.Tests;

/// <summary>
/// Verifies the incremental hit testers against the WPF ink engine: the fractional results of the stroke hit event, the cache of strokes that follows the collection,
/// the percentage rule of the lasso, and the invalid use of the testers.
/// The strokes have a square tip of 2 by 2 without pressure, so a tip at a spine point x reaches from x - 1 to x + 1.
/// </summary>
public sealed class IncrementalHitTesterFractionalTests
{
    /// <summary>The length of the strokes.</summary>
    private const double StrokeLength = 100;

    /// <summary>The middle of the strokes.</summary>
    private const double MiddleX = 50;

    /// <summary>The width and height of the tip of the strokes.</summary>
    private const double TipSize = 2;

    /// <summary>The width and height of the eraser.</summary>
    private const double EraserSize = 10;

    /// <summary>The first spine point whose tip is touched by the eraser at the middle.</summary>
    private const double TouchedFrom = 44;

    /// <summary>The last spine point whose tip is touched by the eraser at the middle.</summary>
    private const double TouchedTo = 56;

    /// <summary>The distance of the second stroke from the first.</summary>
    private const double SecondStrokeY = 100;

    /// <summary>The right side of the lasso that covers the first two points of the three point stroke.</summary>
    private const double LassoRight = 75;

    /// <summary>The distance of the top and the bottom of the lasso from the stroke.</summary>
    private const double LassoReach = 10;

    /// <summary>The percentage of the length of the stroke that the lasso covers, rounded down: 76.41 of 102.83 is 74.31 percent.</summary>
    private const int CoveredPercentage = 74;

    /// <summary>A percentage above the length that the lasso covers.</summary>
    private const int UncoveredPercentage = 75;

    /// <summary>The tolerance of the comparisons of coordinates.</summary>
    private const double Tolerance = 0.001;

    /// <summary>The number of strokes that two strokes that were both cut in two make.</summary>
    private const int FourStrokes = 4;

    /// <summary>The number of pieces that erasing the middle of a stroke leaves.</summary>
    private const int TwoPieces = 2;

    /// <summary>
    /// The stroke hit event gives the fractional result of the erase, which cuts the stroke where the tip touches the eraser.
    /// The eraser covers 45 to 55 and the tip reaches 1 on each side, so the pieces end at 44 and begin at 56, with no stylus point at the eraser.
    /// The old behaviour reported the stroke and cut it again from the whole path of the eraser.
    /// </summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task StrokeHitEventGivesTheFractionalEraseResult()
    {
        var stroke = CreateStroke(0, StrokeLength);
        var collection = new StrokeCollection { stroke };
        var tester = collection.GetIncrementalStrokeHitTester(new RectangleStylusShape(EraserSize, EraserSize));
        var hits = new List<StrokeHitEventArgs>();
        var results = new List<StrokeCollection>();
        tester.StrokeHit += (_, e) =>
        {
            hits.Add(e);
            results.Add(e.GetPointEraseResults());
        };

        tester.AddPoint(new(MiddleX, 0));
        tester.EndHitTesting();

        await Assert.That(hits.Count).IsEqualTo(1);
        await Assert.That(hits[0].HitStroke).IsSameReferenceAs(stroke);
        await Assert.That(results[0].Count).IsEqualTo(TwoPieces);
        await Assert.That(results[0][0].StylusPoints[^1].X).IsEqualTo(TouchedFrom).Within(Tolerance);
        await Assert.That(results[0][1].StylusPoints[0].X).IsEqualTo(TouchedTo).Within(Tolerance);
    }

    /// <summary>The stroke hit event is raised after all strokes were tested, so a handler may change the collection, and a stroke it removed is not tested again.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task HandlerMayChangeTheCollectionDuringTheEvent()
    {
        var collection = new StrokeCollection { CreateStroke(0, StrokeLength), CreateStrokeAt(0, 0, StrokeLength) };
        var tester = collection.GetIncrementalStrokeHitTester(new RectangleStylusShape(EraserSize, EraserSize));
        var hits = 0;
        tester.StrokeHit += (_, e) =>
        {
            hits++;
            collection.Replace(e.HitStroke, e.GetPointEraseResults());
        };

        tester.AddPoint(new(MiddleX, 0));
        await Assert.That(hits).IsEqualTo(TwoPieces);
        await Assert.That(collection.Count).IsEqualTo(FourStrokes);

        // The strokes were replaced during the event, which the cache follows, so a point far from the pieces finds nothing.
        hits = 0;
        tester.AddPoint(new(MiddleX, SecondStrokeY));
        await Assert.That(hits).IsEqualTo(0);
        tester.EndHitTesting();
    }

    /// <summary>The tester follows the collection: a stroke that is added later is tested, and a stroke that is removed is not.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TesterFollowsStrokesThatAreAddedAndRemoved()
    {
        var collection = new StrokeCollection { CreateStroke(0, StrokeLength) };
        var tester = collection.GetIncrementalStrokeHitTester(new RectangleStylusShape(EraserSize, EraserSize));
        var hitStrokes = new List<Stroke>();
        tester.StrokeHit += (_, e) => hitStrokes.Add(e.HitStroke);

        var added = CreateStrokeAt(SecondStrokeY, 0, StrokeLength);
        collection.Add(added);
        tester.AddPoint(new(MiddleX, SecondStrokeY));
        await Assert.That(hitStrokes.Count).IsEqualTo(1);
        await Assert.That(hitStrokes[0]).IsSameReferenceAs(added);

        _ = collection.Remove(added);
        hitStrokes.Clear();
        tester.AddPoint(new(MiddleX + 1, SecondStrokeY));
        await Assert.That(hitStrokes.Count).IsEqualTo(0);
        tester.EndHitTesting();
    }

    /// <summary>The tester notices that the points of a stroke were replaced, so the stroke is found where it is now and not where it was.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TesterFollowsTheStylusPointsOfAStroke()
    {
        var stroke = CreateStroke(0, StrokeLength);
        var collection = new StrokeCollection { stroke };
        var tester = collection.GetIncrementalStrokeHitTester(new RectangleStylusShape(EraserSize, EraserSize));
        var hits = 0;
        tester.StrokeHit += (_, _) => hits++;

        Point[] replacement = [new(0, SecondStrokeY), new(StrokeLength, SecondStrokeY)];
        stroke.StylusPoints = new(replacement);
        tester.AddPoint(new(MiddleX, 0));
        await Assert.That(hits).IsEqualTo(0);

        tester.AddPoint(new(MiddleX, SecondStrokeY));
        await Assert.That(hits).IsEqualTo(1);
        tester.EndHitTesting();
    }

    /// <summary>Adding no points is an argument error, and adding points after the testing ended is an invalid operation, for both kinds of points.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task InvalidUseIsRejected()
    {
        var collection = new StrokeCollection { CreateStroke(0, StrokeLength) };
        var tester = collection.GetIncrementalStrokeHitTester(new RectangleStylusShape(EraserSize, EraserSize));

        await Assert.That(() => tester.AddPoints((IEnumerable<Point>)null!)).Throws<ArgumentNullException>();
        await Assert.That(() => tester.AddPoints((IEnumerable<Point>)[])).Throws<ArgumentException>();
        await Assert.That(() => tester.AddPoints(new StylusPointCollection())).Throws<ArgumentException>();
        await Assert.That(() => tester.AddPoints((StylusPointCollection)null!)).Throws<ArgumentNullException>();
        await Assert.That(tester.IsValid).IsTrue();

        tester.EndHitTesting();
        tester.EndHitTesting();
        await Assert.That(tester.IsValid).IsFalse();
        await Assert.That(() => tester.AddPoint(new(0, 0))).Throws<InvalidOperationException>();
        await Assert.That(() => tester.AddPoints(new StylusPointCollection([new Point(0, 0)]))).Throws<InvalidOperationException>();
    }

    /// <summary>
    /// A lasso selects a stroke when the share of its length inside the lasso reaches the percentage, which is measured by weights.
    /// The tip is 2 by 2, so the ends weigh 1.414 more, and the three points of the stroke weigh 26.41, 50 and 26.41, which is 102.83 in all.
    /// The lasso covers the first two points, which weigh 76.41, that is 74.31 percent: a lasso of 74 percent selects the stroke and one of 75 percent does not.
    /// </summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LassoSelectsByTheShareOfTheLengthInside()
    {
        var covered = SelectWith(CoveredPercentage);
        var uncovered = SelectWith(UncoveredPercentage);

        await Assert.That(covered.Selected).IsEqualTo(1);
        await Assert.That(covered.Deselected).IsEqualTo(0);
        await Assert.That(uncovered.Selected).IsEqualTo(0);
    }

    /// <summary>
    /// A lasso that grows point by point only tests the part that was added.
    /// The first three vertices enclose the middle point of the stroke, which is 48.6 percent, so nothing is selected.
    /// The fourth vertex adds a triangle that encloses the first point, which brings it to 74.31 percent and selects the stroke with one event.
    /// </summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task GrowingLassoReportsTheSelectionOnceWhenTheShareIsReached()
    {
        var collection = new StrokeCollection { CreateThreePointStroke() };
        var tester = collection.GetIncrementalLassoHitTester(CoveredPercentage);
        var events = new List<LassoSelectionChangedEventArgs>();
        tester.SelectionChanged += (_, e) => events.Add(e);

        tester.AddPoints(new Point[] { new(-LassoReach, -LassoReach), new(LassoRight, -LassoReach), new(LassoRight, LassoReach) });
        await Assert.That(events.Count).IsEqualTo(0);

        tester.AddPoint(new(-LassoReach, LassoReach));
        await Assert.That(events.Count).IsEqualTo(1);
        await Assert.That(events[0].SelectedStrokes.Count).IsEqualTo(1);
        await Assert.That(events[0].DeselectedStrokes.Count).IsEqualTo(0);
        await Assert.That(events[0].SelectedStrokes[0]).IsSameReferenceAs(collection[0]);
        tester.EndHitTesting();
    }

    /// <summary>The strokes of the event are copies, so changing them does not change what the event reports, and an event that selected nothing has empty collections.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LassoEventGivesNewCollections()
    {
        var collection = new StrokeCollection { CreateThreePointStroke() };
        var tester = collection.GetIncrementalLassoHitTester(CoveredPercentage);
        LassoSelectionChangedEventArgs? seen = null;
        tester.SelectionChanged += (_, e) => seen = e;

        tester.AddPoints(CreateLasso());

        await Assert.That(seen).IsNotNull();
        var first = seen!.SelectedStrokes;
        first.Clear();
        await Assert.That(seen.SelectedStrokes.Count).IsEqualTo(1);
        await Assert.That(seen.DeselectedStrokes.Count).IsEqualTo(0);
        tester.EndHitTesting();
    }

    /// <summary>Runs a lasso that covers the first two points of the stroke with a percentage, and counts the selected and deselected strokes.</summary>
    /// <param name="percentage">The percentage of the stroke that must be inside the lasso.</param>
    /// <returns>The numbers of selected and deselected strokes.</returns>
    private static (int Selected, int Deselected) SelectWith(int percentage)
    {
        var collection = new StrokeCollection { CreateThreePointStroke() };
        var tester = collection.GetIncrementalLassoHitTester(percentage);
        var selected = 0;
        var deselected = 0;
        tester.SelectionChanged += (_, e) =>
        {
            selected += e.SelectedStrokes.Count;
            deselected += e.DeselectedStrokes.Count;
        };

        tester.AddPoints(CreateLasso());
        tester.EndHitTesting();
        return (selected, deselected);
    }

    /// <summary>Creates a rectangular lasso from -10 to 75 along the stroke, which covers its first two points and not the third.</summary>
    /// <returns>The vertices of the lasso.</returns>
    private static Point[] CreateLasso() =>
    [
        new(-LassoReach, -LassoReach),
        new(LassoRight, -LassoReach),
        new(LassoRight, LassoReach),
        new(-LassoReach, LassoReach),
    ];

    /// <summary>Creates a stroke with the points 0, 50 and 100 and a square tip.</summary>
    /// <returns>The stroke.</returns>
    private static Stroke CreateThreePointStroke() => CreateStrokeAt(0, 0, MiddleX, StrokeLength);

    /// <summary>Creates a stroke with a square tip, which has a stylus point at each given X on one line.</summary>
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

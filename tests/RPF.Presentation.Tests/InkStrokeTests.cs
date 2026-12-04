// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.IO;
using System.Windows.Ink;
using System.Windows.Input;
using System.Windows.Media;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the stroke and stroke collection, their hit tests, edits, and events, the incremental hit testers, and the gesture recognizer.</summary>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1189", Justification = "The check assigns the same attributes to confirm that no event is raised.")]
[System.Diagnostics.CodeAnalysis.SuppressMessage("Readability", "SST1471", Justification = "The checks use literal geometry values that document the expected results.")]
[System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST2202", Justification = "The checks construct the geometry types explicitly to document the expected values.")]
[System.Diagnostics.CodeAnalysis.SuppressMessage("Performance", "PSH1000", Justification = "The checks capture local state in their assertions for readability.")]
public sealed class InkStrokeTests
{
    /// <summary>The length of the segment the checks draw.</summary>
    private const double SegmentLength = 10;

    /// <summary>A distance that lies outside the stroke's tip.</summary>
    private const double FarOffset = 5;

    /// <summary>The horizontal translation the transform check applies.</summary>
    private const double Offset = 5;

    /// <summary>A percentage that a half-inside stroke meets.</summary>
    private const int HalfPercentage = 50;

    /// <summary>The percentage that covers a whole stroke.</summary>
    private const int FullPercentage = 100;

    /// <summary>A percentage above the allowed range.</summary>
    private const int OverPercentage = 150;

    /// <summary>The number of stroke hits the incremental check expects.</summary>
    private const int ExpectedHits = 1;

    /// <summary>The number of stylus points of the part of the stroke that a clip rectangle keeps: both cuts and the point between them.</summary>
    private const int ClippedPoints = 3;

    /// <summary>The width and height of the eraser shape the checks use.</summary>
    private const double EraserSize = 2;

    /// <summary>The left side of the clip rectangle, which lies two tip widths from the middle of the stroke.</summary>
    private const double ClipLeft = 3;

    /// <summary>The top side of the clip rectangle, which lies above the tip of the stroke.</summary>
    private const double ClipTop = -2;

    /// <summary>The width and height of the clip rectangle, which is wider than the tip of the stroke.</summary>
    private const double ClipSize = 4;

    /// <summary>The value the property data checks store.</summary>
    private const int PropertyValue = 7;

    /// <summary>The number of strokes that remain after an erase in the middle of a stroke.</summary>
    private const int ErasedPieces = 2;

    /// <summary>The identifier of the property data the checks use.</summary>
    private static readonly Guid DataId = new("33333333-3333-3333-3333-333333333333");

    /// <summary>A stroke requires at least one stylus point, and rejects a null collection.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task StrokeRequiresStylusPoints()
    {
        await Assert.That(static () => new Stroke(new StylusPointCollection())).Throws<ArgumentException>();
        await Assert.That(static () => new Stroke(null!)).Throws<ArgumentNullException>();
    }

    /// <summary>A new stroke has default drawing attributes, which equal new attributes.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task StrokeHasDefaultDrawingAttributes()
    {
        var stroke = CreateLine();
        await Assert.That(stroke.DrawingAttributes.Equals(new DrawingAttributes())).IsTrue();
    }

    /// <summary>A stroke is hit near its segment, and missed away from it, and a diameter widens the hit.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task HitTestFollowsTheSegment()
    {
        var stroke = CreateLine();
        await Assert.That(stroke.HitTest(new Point(SegmentLength / 2, 0))).IsTrue();
        await Assert.That(stroke.HitTest(new Point(SegmentLength / 2, FarOffset))).IsFalse();
        await Assert.That(stroke.HitTest(new Point(SegmentLength / 2, FarOffset), FarOffset * 2)).IsTrue();
    }

    /// <summary>The bounds of a stroke extend beyond its points by the tip.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BoundsAreExpandedByTheTip()
    {
        var bounds = CreateLine().GetBounds();
        await Assert.That(bounds.Width).IsGreaterThan(SegmentLength);
        await Assert.That(bounds.Left).IsLessThan(0);
    }

    /// <summary>A percentage of points inside bounds is checked against the stroke, and a percentage above 100 is rejected.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BoundsHitTestUsesPercentages()
    {
        var stroke = CreateLine();
        await Assert.That(stroke.HitTest(new Rect(-1, -1, 7, 2), HalfPercentage)).IsTrue();
        await Assert.That(stroke.HitTest(new Rect(-1, -1, 7, 2), FullPercentage)).IsFalse();
        await Assert.That(() => stroke.HitTest(new Rect(0, 0, 1, 1), OverPercentage)).Throws<ArgumentOutOfRangeException>();
    }

    /// <summary>A clone keeps the points and property data, and shares no mutable state with the original.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CloneCopiesPointsAndPropertyData()
    {
        var stroke = CreateLine();
        stroke.AddPropertyData(DataId, PropertyValue);

        var clone = stroke.Clone();
        await Assert.That(clone).IsNotSameReferenceAs(stroke);
        await Assert.That(clone.StylusPoints).IsNotSameReferenceAs(stroke.StylusPoints);
        await Assert.That(clone.GetPropertyData(DataId)).IsEqualTo(PropertyValue);
    }

    /// <summary>Property data on a stroke rejects an empty identifier, and a missing identifier cannot be read or removed.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task StrokePropertyDataIsValidated()
    {
        var stroke = CreateLine();
        await Assert.That(() => stroke.AddPropertyData(Guid.Empty, PropertyValue)).Throws<ArgumentException>();
        await Assert.That(() => stroke.GetPropertyData(DataId)).Throws<ArgumentException>();
        await Assert.That(() => stroke.RemovePropertyData(DataId)).Throws<ArgumentException>();
    }

    /// <summary>Replacing the drawing attributes raises the replaced event each time, also when the same attributes are set again, as WPF does.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReplacingDrawingAttributesRaisesAnEvent()
    {
        var stroke = CreateLine();
        var replaced = 0;
        stroke.DrawingAttributesReplaced += (_, _) => replaced++;

        stroke.DrawingAttributes = new DrawingAttributes();
        await Assert.That(replaced).IsEqualTo(ExpectedHits);
        stroke.DrawingAttributes = stroke.DrawingAttributes;
        await Assert.That(replaced).IsEqualTo(ExpectedHits + 1);
    }

    /// <summary>Transforming a stroke moves its stylus points.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TransformMovesStylusPoints()
    {
        var stroke = CreateLine();
        stroke.Transform(new Matrix(1, 0, 0, 1, Offset, 0), false);
        await Assert.That(stroke.StylusPoints[0].X).IsEqualTo(Offset);
    }

    /// <summary>A stroke draws into a drawing context.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task StrokeDrawsIntoAContext()
    {
        var visual = new DrawingVisual();
        using (var context = visual.RenderOpen())
        {
            CreateLine().Draw(context);
        }

        await Assert.That(visual.Drawing).IsNotNull();
    }

    /// <summary>A collection reports added and removed strokes, and its count changes with them.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CollectionReportsItsChanges()
    {
        var stroke = CreateLine();
        var collection = new StrokeCollection();
        var added = 0;
        var removed = 0;
        collection.StrokesChanged += (_, args) =>
        {
            added += args.Added.Count;
            removed += args.Removed.Count;
        };

        collection.Add(stroke);
        await Assert.That(collection.Count).IsEqualTo(ExpectedHits);
        collection.Remove(new StrokeCollection { stroke });
        await Assert.That(collection.Count).IsEqualTo(0);
        await Assert.That(added).IsEqualTo(ExpectedHits);
        await Assert.That(removed).IsEqualTo(ExpectedHits);
    }

    /// <summary>Erasing a rectangle that covers the middle point of a stroke leaves the points on either side.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EraseSplitsTheStrokeAroundTheRectangle()
    {
        var collection = new StrokeCollection { CreateLine(SegmentLength) };
        collection.Erase(new Rect((SegmentLength / 2) - 1, -1, EraserSize, EraserSize));
        await Assert.That(collection.Count).IsEqualTo(ErasedPieces);
    }

    /// <summary>
    /// Clipping a collection to a rectangle keeps the part of the stroke inside it, with its ends on the sides of the rectangle.
    /// The stroke has the points 0, 5 and 10 and the rectangle covers 3 to 7, which is wider than the tip of 2.0031496 (53 HIMETRIC units), whose half is 1.0015748.
    /// The tip touches the left side while the spine is between 3 - 1.0015748 and 3 + 1.0015748 and the right side between 7 - 1.0015748 and 7 + 1.0015748,
    /// so the part runs from the spine at 4.0016 to the spine at 5.9984 and has the points 4.0016, 5 and 5.9984.
    /// This changed from the point based result, which kept only the point 5 of a rectangle that covered 4 to 6, which is narrower than the tip and keeps nothing in WPF.
    /// </summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ClipKeepsOnlyThePointsInside()
    {
        var collection = new StrokeCollection { CreateLine(SegmentLength) };
        collection.Clip(new Rect(ClipLeft, ClipTop, ClipSize, ClipSize));
        await Assert.That(collection.Count).IsEqualTo(ExpectedHits);
        await Assert.That(collection[0].StylusPoints.Count).IsEqualTo(ClippedPoints);
    }

    /// <summary>A collection's hit test returns the strokes that a point lies within, and its bounds cover them.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CollectionHitTestAndBoundsCoverItsStrokes()
    {
        var collection = new StrokeCollection { CreateLine() };
        await Assert.That(collection.HitTest(new Point(SegmentLength / 2, 0)).Count).IsEqualTo(ExpectedHits);
        await Assert.That(collection.HitTest(new Point(FarOffset * 10, FarOffset * 10)).Count).IsEqualTo(0);
        await Assert.That(collection.GetBounds().Contains(new Point(SegmentLength / 2, 0))).IsTrue();
        await Assert.That(new StrokeCollection().GetBounds().IsEmpty).IsTrue();
    }

    /// <summary>A collection rejects a null stroke, and keeps property data on itself.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CollectionRejectsNullsAndKeepsPropertyData()
    {
        var collection = new StrokeCollection();
        await Assert.That(() => collection.Add((Stroke)null!)).Throws<ArgumentNullException>();

        collection.AddPropertyData(DataId, PropertyValue);
        await Assert.That(collection.GetPropertyData(DataId)).IsEqualTo(PropertyValue);
        collection.RemovePropertyData(DataId);
        await Assert.That(collection.ContainsPropertyData(DataId)).IsFalse();
    }

    /// <summary>The Ink Serialized Format is named, a stream without data is rejected, and a collection is saved to a stream.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SerializedFormatIsNamedAndSaved()
    {
        await Assert.That(StrokeCollection.InkSerializedFormat).IsEqualTo("Ink Serialized Format");
        await Assert.That(static () => new StrokeCollection(new MemoryStream())).Throws<ArgumentException>();
        var collection = new StrokeCollection { CreateLine() };
        await using var stream = new MemoryStream();
        collection.Save(stream);
        stream.Position = 0;
        await Assert.That(new StrokeCollection(stream).Count).IsEqualTo(1);
    }

    /// <summary>The stroke collection converter turns a collection into base 64 text and back, and describes how to construct it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ConverterConvertsToAndFromBase64Text()
    {
        var converter = new StrokeCollectionConverter();
        await Assert.That(converter.CanConvertFrom(typeof(string))).IsTrue();
        await Assert.That(converter.CanConvertTo(typeof(System.ComponentModel.Design.Serialization.InstanceDescriptor))).IsTrue();
        var text = (string)converter.ConvertTo(null, CultureInfo.InvariantCulture, new StrokeCollection { CreateLine() }, typeof(string))!;
        var strokes = (StrokeCollection)converter.ConvertFrom(null, CultureInfo.InvariantCulture, text)!;
        await Assert.That(strokes.Count).IsEqualTo(1);
        await Assert.That(((StrokeCollection)converter.ConvertFrom(null, CultureInfo.InvariantCulture, " ")!).Count).IsEqualTo(0);
        var descriptor = converter.ConvertTo(null, CultureInfo.InvariantCulture, new StrokeCollection { CreateLine() }, typeof(System.ComponentModel.Design.Serialization.InstanceDescriptor));
        await Assert.That(descriptor).IsNotNull();
    }

    /// <summary>The stroke hit tester tests the segments that were added, so a stroke is reported each time a new segment passes over it and not for segments elsewhere.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task StrokeHitTesterReportsEachSegmentThatPassesOverAStroke()
    {
        var collection = new StrokeCollection { CreateLine() };
        var tester = collection.GetIncrementalStrokeHitTester(new EllipseStylusShape(EraserSize, EraserSize));
        var hits = 0;
        tester.StrokeHit += (_, _) => hits++;

        Point[] first = [new(SegmentLength / 2, 0)];
        Point[] second = [new((SegmentLength / 2) + 1, 0)];
        tester.AddPoints(first);
        var afterFirst = hits;
        tester.AddPoints(second);
        await Assert.That(afterFirst).IsEqualTo(ExpectedHits);
        await Assert.That(hits).IsEqualTo(ExpectedHits + 1);
        tester.AddPoint(new Point(SegmentLength * 3, SegmentLength * 3));
        tester.AddPoint(new Point((SegmentLength * 3) + 1, SegmentLength * 3));
        await Assert.That(hits).IsEqualTo(ExpectedHits + 2);

        tester.EndHitTesting();
        await Assert.That(tester.IsValid).IsFalse();
        await Assert.That(() => tester.AddPoint(new Point(0, 0))).Throws<InvalidOperationException>();
    }

    /// <summary>The lasso hit tester reports the strokes a lasso selects.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LassoHitTesterReportsSelection()
    {
        var collection = new StrokeCollection { CreateLine() };
        var tester = collection.GetIncrementalLassoHitTester(FullPercentage);
        var selected = 0;
        tester.SelectionChanged += (_, args) => selected += args.SelectedStrokes.Count;

        Point[] lasso =
        [
            new(-FarOffset, -FarOffset),
            new(SegmentLength + FarOffset, -FarOffset),
            new(SegmentLength + FarOffset, FarOffset),
            new(-FarOffset, FarOffset),
        ];
        tester.AddPoints(lasso);
        await Assert.That(selected).IsEqualTo(ExpectedHits);
        tester.EndHitTesting();
    }

    /// <summary>The gesture recognizer has no recognizer available, so recognizing throws as WPF does without one, and it refuses use after disposal.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task GestureRecognizerNeedsARecognizer()
    {
        using var scope = GestureEngineOverride.WithoutRecognizer();
        var recognizer = new GestureRecognizer();
        await Assert.That(recognizer.IsRecognizerAvailable).IsFalse();
        await Assert.That(() => recognizer.Recognize(new StrokeCollection())).Throws<InvalidOperationException>();

        recognizer.Dispose();
        await Assert.That(() => recognizer.Recognize(new StrokeCollection())).Throws<ObjectDisposedException>();
        await Assert.That(() => recognizer.IsRecognizerAvailable).Throws<ObjectDisposedException>();
    }

    /// <summary>Creates a stroke along a horizontal segment.</summary>
    /// <returns>The stroke.</returns>
    private static Stroke CreateLine() => CreateLine(SegmentLength);

    /// <summary>Creates a stroke along a horizontal segment that ends at a given length, with a point at its start.</summary>
    /// <param name="length">The length of the segment.</param>
    /// <returns>The stroke.</returns>
    private static Stroke CreateLine(double length)
    {
        Point[] points = [new(0, 0), new(length / 2, 0), new(length, 0)];
        return new(new StylusPointCollection(points));
    }
}

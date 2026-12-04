// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Ink;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the gesture recognizer that is written in C#, which every system but a Windows system with the Tablet PC component uses.</summary>
public sealed class ManagedGestureRecognizerTests
{
    /// <summary>The distance a position moves by the shake of a hand, which is small against the size of the shapes.</summary>
    private const double Shake = 1.5;

    /// <summary>A turn that the recognizer has to accept.</summary>
    private const double SmallTurn = 12;

    /// <summary>The number of gestures that are enabled by the list of two.</summary>
    private const int TwoGestures = 2;

    /// <summary>The largest number of gestures a recognition reports.</summary>
    private const int MaximumResults = 3;

    /// <summary>The length of a stroke that is too long for a tap and too short for a shape.</summary>
    private const double Short = 9;

    /// <summary>The number of positions of a stroke that is a little off.</summary>
    private const int Wobbles = 20;

    /// <summary>The size of the wobble of a stroke that is a little off.</summary>
    private const double WobbleSize = 3;

    /// <summary>The length of a line.</summary>
    private const double LineLength = 100;

    /// <summary>The number that tells every other position.</summary>
    private const int Alternate = 2;

    /// <summary>The width of a flat rectangle.</summary>
    private const double Flat = 200;

    /// <summary>The height of a flat rectangle.</summary>
    private const double Low = 20;

    /// <summary>Every gesture is recognized from its shape when all gestures are enabled, and the recognition is strong.</summary>
    /// <param name="gesture">The gesture.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [MethodDataSource(typeof(GestureShapeStrokes), nameof(GestureShapeStrokes.AllGestures))]
    public async Task EveryGestureIsRecognizedFromItsShape(ApplicationGesture gesture)
    {
        using var recognizer = new GestureRecognizer();
        var results = recognizer.Recognize(GestureShapeStrokes.ToStrokes(GestureShapes.Perfect[gesture]));

        await Assert.That(results[0].ApplicationGesture).IsEqualTo(gesture);
        await Assert.That(results[0].RecognitionConfidence).IsEqualTo(RecognitionConfidence.Strong);
    }

    /// <summary>Shapes that are shaken a little are still recognized.</summary>
    /// <param name="gesture">The gesture.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(ApplicationGesture.Circle)]
    [Arguments(ApplicationGesture.Square)]
    [Arguments(ApplicationGesture.Triangle)]
    [Arguments(ApplicationGesture.Star)]
    [Arguments(ApplicationGesture.Check)]
    [Arguments(ApplicationGesture.ArrowRight)]
    [Arguments(ApplicationGesture.ChevronUp)]
    [Arguments(ApplicationGesture.ScratchOut)]
    public async Task ShakenShapesAreRecognized(ApplicationGesture gesture)
    {
        using var recognizer = new GestureRecognizer();
        var shaken = GestureShapes.Shake(GestureShapes.Perfect[gesture], Shake);
        var results = recognizer.Recognize(GestureShapeStrokes.ToStrokes(shaken));

        await Assert.That(results[0].ApplicationGesture).IsEqualTo(gesture);
    }

    /// <summary>Shapes that are turned a little are still recognized, as they are turned by the hand that draws them.</summary>
    /// <param name="gesture">The gesture.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(ApplicationGesture.Circle)]
    [Arguments(ApplicationGesture.Square)]
    [Arguments(ApplicationGesture.Triangle)]
    [Arguments(ApplicationGesture.Star)]
    public async Task TurnedShapesAreRecognized(ApplicationGesture gesture)
    {
        using var recognizer = new GestureRecognizer();
        var turned = GestureShapes.Rotate(GestureShapes.Perfect[gesture], SmallTurn);
        var results = recognizer.Recognize(GestureShapeStrokes.ToStrokes(turned));

        await Assert.That(results[0].ApplicationGesture).IsEqualTo(gesture);
    }

    /// <summary>A square drawn in two strokes and an arrow drawn in two strokes are recognized.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TwoStrokesAreRecognized()
    {
        using var recognizer = new GestureRecognizer();
        var square = recognizer.Recognize(GestureShapeStrokes.ToStrokes(GestureShapes.TwoStrokeSquare));
        var arrow = recognizer.Recognize(GestureShapeStrokes.ToStrokes(GestureShapes.TwoStrokeArrow));

        await Assert.That(square[0].ApplicationGesture).IsEqualTo(ApplicationGesture.Square);
        await Assert.That(arrow[0].ApplicationGesture).IsEqualTo(ApplicationGesture.ArrowRight);
    }

    /// <summary>A circle that is open and three sides of a square are not recognized as a circle or a square.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OpenShapesAreNotClosedShapes()
    {
        using var recognizer = new GestureRecognizer();
        var circle = recognizer.Recognize(GestureShapeStrokes.ToStrokes(GestureShapes.OpenCircle));
        var square = recognizer.Recognize(GestureShapeStrokes.ToStrokes(GestureShapes.OpenSquare));

        await Assert.That(circle[0].ApplicationGesture).IsNotEqualTo(ApplicationGesture.Circle);
        await Assert.That(square[0].ApplicationGesture).IsNotEqualTo(ApplicationGesture.Square);
    }

    /// <summary>A stroke that is longer than a tap and shorter than a shape is not a gesture.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AStrokeBetweenATapAndAShapeIsNoGesture()
    {
        using var recognizer = new GestureRecognizer();
        var results = recognizer.Recognize(GestureShapeStrokes.ToStrokes([GestureShapes.Densify([0, 0, Short, 0])]));

        await Assert.That(results.Count).IsEqualTo(1);
        await Assert.That(results[0].ApplicationGesture).IsEqualTo(ApplicationGesture.NoGesture);
    }

    /// <summary>A line that wobbles is still a line, and a flat rectangle is no square.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ALineThatWobblesIsALine()
    {
        using var recognizer = new GestureRecognizer();
        var wobbly = new (double X, double Y)[Wobbles + 1];
        for (var index = 0; index <= Wobbles; index++)
        {
            wobbly[index] = (index * LineLength / Wobbles, index % Alternate == 0 ? 0 : WobbleSize);
        }

        var line = recognizer.Recognize(GestureShapeStrokes.ToStrokes([wobbly]));
        var flat = recognizer.Recognize(GestureShapeStrokes.ToStrokes([GestureShapes.Densify([0, 0, Flat, 0, Flat, Low, 0, Low, 0, 0])]));

        await Assert.That(line[0].ApplicationGesture).IsEqualTo(ApplicationGesture.Right);
        await Assert.That(flat[0].ApplicationGesture).IsNotEqualTo(ApplicationGesture.Square);
    }

    /// <summary>Only the enabled gestures are reported, and a shape that is not enabled is no gesture.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OnlyEnabledGesturesAreReported()
    {
        using var recognizer = new GestureRecognizer([ApplicationGesture.Tap]);
        var circle = GestureShapeStrokes.ToStrokes(GestureShapes.Perfect[ApplicationGesture.Circle]);
        var tap = GestureShapeStrokes.ToStrokes(GestureShapes.Perfect[ApplicationGesture.Tap]);

        await Assert.That(recognizer.Recognize(circle)[0].ApplicationGesture).IsEqualTo(ApplicationGesture.NoGesture);
        await Assert.That(recognizer.Recognize(tap)[0].ApplicationGesture).IsEqualTo(ApplicationGesture.Tap);

        recognizer.SetEnabledGestures([ApplicationGesture.Circle, ApplicationGesture.Square]);
        await Assert.That(recognizer.Recognize(circle)[0].ApplicationGesture).IsEqualTo(ApplicationGesture.Circle);
        await Assert.That(recognizer.Recognize(tap)[0].ApplicationGesture).IsEqualTo(ApplicationGesture.NoGesture);
        await Assert.That(recognizer.GetEnabledGestures().Count).IsEqualTo(TwoGestures);
    }

    /// <summary>The results are ordered, never repeat a gesture and have at most three entries.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ResultsAreFewAndDistinct()
    {
        using var recognizer = new GestureRecognizer();
        foreach (var gesture in GestureShapes.Perfect.Keys)
        {
            var results = recognizer.Recognize(GestureShapeStrokes.ToStrokes(GestureShapes.Perfect[gesture]));
            await Assert.That(results.Count).IsGreaterThan(0);
            await Assert.That(results.Count).IsLessThanOrEqualTo(MaximumResults);
            for (var index = 1; index < results.Count; index++)
            {
                await Assert.That(results[index].ApplicationGesture).IsNotEqualTo(results[0].ApplicationGesture);
            }
        }
    }

    /// <summary>No strokes give no results.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EmptyInput()
    {
        using var recognizer = new GestureRecognizer();
        await Assert.That(recognizer.Recognize([]).Count).IsEqualTo(0);
    }

    /// <summary>The recognizer of the process is available and is the managed one on this system.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TheRecognizerIsAvailable()
    {
        using var recognizer = new GestureRecognizer();

        await Assert.That(recognizer.IsRecognizerAvailable).IsTrue();
        await Assert.That(recognizer.GetEnabledGestures()[0]).IsEqualTo(ApplicationGesture.AllGestures);
    }
}

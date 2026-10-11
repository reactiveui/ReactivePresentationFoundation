// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls;
using System.Windows.Ink;
using RPF.Presentation.Input;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the gesture modes of an ink canvas that has a gesture recognizer.</summary>
[NotInParallel]
public sealed class InkCanvasGestureTests
{
    /// <summary>The offset that moves the shapes into the canvas.</summary>
    private const double Offset = 40;

    /// <summary>The canvas has a recognizer and all gestures are enabled.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TheCanvasHasARecognizer()
    {
        var canvas = new InkCanvas();

        await Assert.That(canvas.IsGestureRecognizerAvailable).IsTrue();
        await Assert.That(canvas.GetEnabledGestures()[0]).IsEqualTo(ApplicationGesture.AllGestures);
        canvas.SetEnabledGestures([ApplicationGesture.Circle]);
        await Assert.That(canvas.GetEnabledGestures().Count).IsEqualTo(1);
        await Assert.That(() => canvas.SetEnabledGestures([])).Throws<ArgumentException>();
        await Assert.That(() => canvas.SetEnabledGestures(null!)).Throws<ArgumentNullException>();
    }

    /// <summary>In the gesture only mode a recognized stroke raises the gesture event and is not added or collected.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task GestureOnlyRaisesTheGesture()
    {
        var result = InkCanvasPenHarness.Run(static host =>
        {
            host.Canvas.EditingMode = InkCanvasEditingMode.GestureOnly;
            var gestures = new List<ApplicationGesture>();
            host.Canvas.Gesture += (_, e) => gestures.Add(e.GetGestureRecognitionResults()[0].ApplicationGesture);
            Draw(host, GestureShapes.Perfect[ApplicationGesture.Circle]);
            return (strokes: host.Strokes.Count, gestures);
        });

        await Assert.That(result.strokes).IsEqualTo(0);
        await Assert.That(result.gestures.Count).IsEqualTo(1);
        await Assert.That(result.gestures[0]).IsEqualTo(ApplicationGesture.Circle);
    }

    /// <summary>In the ink and gesture mode a recognized stroke raises the gesture event and is not collected as ink.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task InkAndGestureConsumesARecognizedStroke()
    {
        var result = InkCanvasPenHarness.Run(static host =>
        {
            host.Canvas.EditingMode = InkCanvasEditingMode.InkAndGesture;
            var gestures = 0;
            host.Canvas.Gesture += (_, _) => gestures++;
            Draw(host, GestureShapes.Perfect[ApplicationGesture.Square]);
            return (strokes: host.Strokes.Count, log: host.Joined(), gestures);
        });

        await Assert.That(result.gestures).IsEqualTo(1);
        await Assert.That(result.strokes).IsEqualTo(0);
        await Assert.That(result.log.Contains("collected", StringComparison.Ordinal)).IsFalse();
    }

    /// <summary>Cancelling the gesture keeps the stroke as ink in the ink and gesture mode, and the gesture comes before the collected stroke.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CancellingTheGestureKeepsTheInk()
    {
        var result = InkCanvasPenHarness.Run(static host =>
        {
            host.Canvas.EditingMode = InkCanvasEditingMode.InkAndGesture;
            host.Canvas.Gesture += (_, e) =>
            {
                host.Log.Add("gesture");
                e.Cancel = true;
            };
            Draw(host, GestureShapes.Perfect[ApplicationGesture.Triangle]);
            return (strokes: host.Strokes.Count, gestureAt: host.Log.IndexOf("gesture"), collectedAt: host.Log.FindIndex(static entry => entry.StartsWith("collected", StringComparison.Ordinal)));
        });

        await Assert.That(result.strokes).IsEqualTo(1);
        await Assert.That(result.gestureAt).IsGreaterThanOrEqualTo(0);
        await Assert.That(result.collectedAt).IsGreaterThan(result.gestureAt);
    }

    /// <summary>Cancelling the gesture in the gesture only mode adds nothing, as the mode does not collect ink.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CancellingInGestureOnlyCollectsNothing()
    {
        var result = InkCanvasPenHarness.Run(static host =>
        {
            host.Canvas.EditingMode = InkCanvasEditingMode.GestureOnly;
            host.Canvas.Gesture += static (_, e) => e.Cancel = true;
            Draw(host, GestureShapes.Perfect[ApplicationGesture.Triangle]);
            return host.Strokes.Count;
        });

        await Assert.That(result).IsEqualTo(0);
    }

    /// <summary>A stroke that is no gesture is reported as no gesture, which is cancelled by default so the ink is kept in the ink and gesture mode.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AStrokeThatIsNoGestureStaysInk()
    {
        var result = InkCanvasPenHarness.Run(static host =>
        {
            host.Canvas.EditingMode = InkCanvasEditingMode.InkAndGesture;
            host.Canvas.SetEnabledGestures([ApplicationGesture.Tap]);
            var gestures = new List<ApplicationGesture>();
            host.Canvas.Gesture += (_, e) => gestures.Add(e.GetGestureRecognitionResults()[0].ApplicationGesture);
            Draw(host, GestureShapes.Perfect[ApplicationGesture.Circle]);
            return (strokes: host.Strokes.Count, gestures);
        });

        await Assert.That(result.strokes).IsEqualTo(1);
        await Assert.That(result.gestures.Count).IsEqualTo(1);
        await Assert.That(result.gestures[0]).IsEqualTo(ApplicationGesture.NoGesture);
    }

    /// <summary>The ink mode does not recognize gestures.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task InkModeDoesNotRecognize()
    {
        var result = InkCanvasPenHarness.Run(static host =>
        {
            var gestures = 0;
            host.Canvas.Gesture += (_, _) => gestures++;
            Draw(host, GestureShapes.Perfect[ApplicationGesture.Circle]);
            return (strokes: host.Strokes.Count, gestures);
        });

        await Assert.That(result.strokes).IsEqualTo(1);
        await Assert.That(result.gestures).IsEqualTo(0);
    }

    /// <summary>Draws a shape with the pen of a harness, moved into the canvas.</summary>
    /// <param name="host">The harness.</param>
    /// <param name="shape">The positions of the strokes; only the first stroke is drawn.</param>
    private static void Draw(InkCanvasPenHarness host, (double X, double Y)[][] shape)
    {
        var points = new Point[shape[0].Length];
        for (var index = 0; index < points.Length; index++)
        {
            points[index] = new(shape[0][index].X + Offset, shape[0][index].Y + Offset);
        }

        host.Stroke(HostPenState.None, points);
    }
}

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls;
using System.Windows.Ink;
using RPF.Presentation.Input;

namespace RPF.Presentation.Tests;

/// <summary>Verifies that the gesture modes of an ink canvas behave as in WPF on a system without a gesture recognizer, which the tests make with an engine that has no recognizer.</summary>
[NotInParallel]
public sealed class InkCanvasGestureWithoutRecognizerTests
{
    /// <summary>The horizontal start of a stroke.</summary>
    private const double StartX = 20;

    /// <summary>The horizontal end of a stroke.</summary>
    private const double EndX = 120;

    /// <summary>The height of a stroke.</summary>
    private const double Level = 50;

    /// <summary>The recognizer reports that it is not available, and its members throw as WPF does without a recognizer, even for arguments that are not valid.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TheGestureMembersThrowWithoutARecognizer()
    {
        using var scope = GestureEngineOverride.WithoutRecognizer();
        var canvas = new InkCanvas();

        await Assert.That(canvas.IsGestureRecognizerAvailable).IsFalse();
        await Assert.That(() => canvas.GetEnabledGestures()).Throws<InvalidOperationException>();
        await Assert.That(() => canvas.SetEnabledGestures([ApplicationGesture.Tap])).Throws<InvalidOperationException>();
        await Assert.That(() => canvas.SetEnabledGestures(null!)).Throws<InvalidOperationException>();
        await Assert.That(() => canvas.SetEnabledGestures([])).Throws<InvalidOperationException>();
    }

    /// <summary>In the gesture only mode the stroke is not recognized and not added, and no event is raised.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task GestureOnlyCollectsNothingWithoutARecognizer()
    {
        using var scope = GestureEngineOverride.WithoutRecognizer();
        var result = InkCanvasPenHarness.Run(static host =>
        {
            host.Canvas.EditingMode = InkCanvasEditingMode.GestureOnly;
            var gestures = 0;
            var collected = 0;
            host.Canvas.Gesture += (_, _) => gestures++;
            host.Canvas.StrokeCollected += (_, _) => collected++;
            host.Stroke(HostPenState.None, new(StartX, Level), new(EndX, Level));
            return (strokes: host.Strokes.Count, collected, gestures);
        });

        await Assert.That(result.strokes).IsEqualTo(0);
        await Assert.That(result.collected).IsEqualTo(0);
        await Assert.That(result.gestures).IsEqualTo(0);
    }

    /// <summary>In the ink and gesture mode the stroke is collected as ink, because no gesture is recognized.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task InkAndGestureCollectsInkWithoutARecognizer()
    {
        using var scope = GestureEngineOverride.WithoutRecognizer();
        var result = InkCanvasPenHarness.Run(static host =>
        {
            host.Canvas.EditingMode = InkCanvasEditingMode.InkAndGesture;
            var gestures = 0;
            var collected = 0;
            host.Canvas.Gesture += (_, _) => gestures++;
            host.Canvas.StrokeCollected += (_, _) => collected++;
            host.Stroke(HostPenState.None, new(StartX, Level), new(EndX, Level));
            return (strokes: host.Strokes.Count, collected, gestures);
        });

        await Assert.That(result.strokes).IsEqualTo(1);
        await Assert.That(result.collected).IsEqualTo(1);
        await Assert.That(result.gestures).IsEqualTo(0);
    }
}

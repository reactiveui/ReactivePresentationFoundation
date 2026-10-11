// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls;
using System.Windows.Ink;
using System.Windows.Input;
using RPF.Presentation.Input;

namespace RPF.Presentation.Tests;

/// <summary>Verifies that an editing mode that changes in the middle of a stroke takes over the stroke as WPF does, and that erasing uses an incremental hit test.</summary>
[NotInParallel]
public sealed class InkCanvasModeSwitchTests
{
    /// <summary>The vertical position of the stroke that the tests erase or select.</summary>
    private const double Level = 100;

    /// <summary>The left end of the stroke that the tests erase or select.</summary>
    private const double Left = 40;

    /// <summary>The right end of the stroke that the tests erase or select.</summary>
    private const double Right = 160;

    /// <summary>The horizontal position of the pen when it crosses the stroke.</summary>
    private const double CrossX = 100;

    /// <summary>The near edge of the loop that the pen draws around the stroke.</summary>
    private const double Near = 10;

    /// <summary>The far edge of the loop that the pen draws around the stroke.</summary>
    private const double Far = 190;

    /// <summary>The number that halves a distance.</summary>
    private const double Halve = 2;

    /// <summary>The log entry of an eraser that is about to erase a stroke.</summary>
    private const string ErasingEntry = "erasing";

    /// <summary>The log entry of an eraser that erased a stroke.</summary>
    private const string ErasedEntry = "erased";

    /// <summary>The start of the log entry of a collected stroke.</summary>
    private const string CollectedEntry = "collected";

    /// <summary>The number of points that a stroke has when the points before the change of the mode are kept.</summary>
    private const int MinimumPoints = 3;

    /// <summary>Ink that goes on as another ink mode is collected whole when the pen lifts.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task InkGoesOnWhenTheNewModeCollectsInkToo()
    {
        using var scope = GestureEngineOverride.WithoutRecognizer();
        var result = InkCanvasPenHarness.Run(static host =>
        {
            host.Pen(HostPointerAction.ProximityIn, Near, Near);
            host.Pen(HostPointerAction.Down, Near, Near);
            host.Pen(HostPointerAction.Move, CrossX, Near);
            host.Canvas.EditingMode = InkCanvasEditingMode.InkAndGesture;
            host.Pen(HostPointerAction.Move, Far, Near);
            host.Pen(HostPointerAction.Up, Far, Near);
            return (host.Strokes.Count, Points: host.Strokes.Count > 0 ? host.Strokes[0].StylusPoints.Count : 0);
        });

        await Assert.That(result.Count).IsEqualTo(1);
        await Assert.That(result.Points).IsGreaterThanOrEqualTo(MinimumPoints);
    }

    /// <summary>The points of ink that was collected before the select mode took over are the first points of the lasso.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task InkTurnsIntoALassoWithItsPoints()
    {
        var result = InkCanvasPenHarness.Run(static host =>
        {
            host.Strokes.Add(CreateStroke());
            host.Pen(HostPointerAction.ProximityIn, Near, Near);
            host.Pen(HostPointerAction.Down, Near, Near);
            host.Pen(HostPointerAction.Move, Far, Near);
            host.Pen(HostPointerAction.Move, Far, Far);
            host.Canvas.EditingMode = InkCanvasEditingMode.Select;
            host.Pen(HostPointerAction.Move, Near, Far);
            host.Pen(HostPointerAction.Up, Near, Far);
            return (Selected: host.Canvas.GetSelectedStrokes().Count, Collected: host.Joined().Contains(CollectedEntry, StringComparison.Ordinal));
        });

        await Assert.That(result.Selected).IsEqualTo(1);
        await Assert.That(result.Collected).IsFalse();
    }

    /// <summary>Ink that turns into an eraser collects nothing and erases from the next point on.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task InkTurnsIntoAnEraser()
    {
        var result = InkCanvasPenHarness.Run(static host =>
        {
            host.Strokes.Add(CreateStroke());
            host.Pen(HostPointerAction.ProximityIn, CrossX, Near);
            host.Pen(HostPointerAction.Down, CrossX, Near);
            host.Pen(HostPointerAction.Move, CrossX, Level / Halve);
            host.Canvas.EditingMode = InkCanvasEditingMode.EraseByStroke;
            host.Pen(HostPointerAction.Move, CrossX, Level - 1);
            host.Pen(HostPointerAction.Move, CrossX, Level + 1);
            host.Pen(HostPointerAction.Up, CrossX, Level + 1);
            return (host.Strokes.Count, Collected: host.Joined().Contains(CollectedEntry, StringComparison.Ordinal), Erased: host.Count(ErasedEntry));
        });

        await Assert.That(result.Count).IsEqualTo(0);
        await Assert.That(result.Collected).IsFalse();
        await Assert.That(result.Erased).IsEqualTo(1);
    }

    /// <summary>An eraser that turns into ink keeps what it erased and collects ink from the next point on.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AnEraserTurnsIntoInk()
    {
        var result = InkCanvasPenHarness.Run(static host =>
        {
            host.Canvas.EditingMode = InkCanvasEditingMode.EraseByStroke;
            host.Strokes.Add(CreateStroke());
            host.Pen(HostPointerAction.ProximityIn, CrossX, Near);
            host.Pen(HostPointerAction.Down, CrossX, Near);
            host.Pen(HostPointerAction.Move, CrossX, Level + 1);
            host.Canvas.EditingMode = InkCanvasEditingMode.Ink;
            host.Pen(HostPointerAction.Move, Near, Far);
            host.Pen(HostPointerAction.Move, Far, Far);
            host.Pen(HostPointerAction.Up, Far, Far);
            return (host.Strokes.Count, Erased: host.Count(ErasedEntry), Collected: host.Joined().Contains(CollectedEntry, StringComparison.Ordinal));
        });

        await Assert.That(result.Count).IsEqualTo(1);
        await Assert.That(result.Erased).IsEqualTo(1);
        await Assert.That(result.Collected).IsTrue();
    }

    /// <summary>A mode of none in the middle of a stroke discards the ink and ends the interaction.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NoneDiscardsTheInk()
    {
        var result = InkCanvasPenHarness.Run(static host =>
        {
            host.Pen(HostPointerAction.ProximityIn, Near, Near);
            host.Pen(HostPointerAction.Down, Near, Near);
            host.Pen(HostPointerAction.Move, CrossX, Near);
            host.Canvas.EditingMode = InkCanvasEditingMode.None;
            host.Pen(HostPointerAction.Move, Far, Near);
            host.Pen(HostPointerAction.Up, Far, Near);
            return (host.Strokes.Count, Captured: host.Canvas.IsStylusCaptured || host.Canvas.IsMouseCaptured);
        });

        await Assert.That(result.Count).IsEqualTo(0);
        await Assert.That(result.Captured).IsFalse();
    }

    /// <summary>The eraser reports each stroke through the erasing event before the erased event, and a cancelled erasing keeps the stroke.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ErasingEventsComeInOrderAndCanBeCancelled()
    {
        var result = InkCanvasPenHarness.Run(static host =>
        {
            host.Canvas.EditingMode = InkCanvasEditingMode.EraseByStroke;
            host.Strokes.Add(CreateStroke());
            var cancel = true;
            host.Canvas.StrokeErasing += (_, e) => e.Cancel = cancel;
            host.Stroke(HostPenState.None, new(CrossX, Near), new(CrossX, Level - 1), new(CrossX, Level + 1));
            var keptAfterCancel = host.Strokes.Count;
            var cancelledLog = host.Joined();
            cancel = false;
            host.Log.Clear();
            host.Stroke(HostPenState.None, new(CrossX, Near), new(CrossX, Level - 1), new(CrossX, Level + 1));
            return (keptAfterCancel, cancelledLog, host.Strokes.Count, Log: host.Joined());
        });

        await Assert.That(result.keptAfterCancel).IsEqualTo(1);
        await Assert.That(result.cancelledLog.Contains(ErasedEntry, StringComparison.Ordinal)).IsFalse();
        await Assert.That(result.cancelledLog.Contains(ErasingEntry, StringComparison.Ordinal)).IsTrue();
        await Assert.That(result.Count).IsEqualTo(0);
        await Assert.That(result.Log.IndexOf(ErasingEntry, StringComparison.Ordinal)).IsLessThan(result.Log.IndexOf(ErasedEntry, StringComparison.Ordinal));
    }

    /// <summary>An eraser that is still does not hit a stroke that it passed before and that is not under the new segments.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OnlyNewSegmentsAreTested()
    {
        var erasing = InkCanvasPenHarness.Run(static host =>
        {
            host.Canvas.EditingMode = InkCanvasEditingMode.EraseByStroke;
            host.Strokes.Add(CreateStroke());
            host.Canvas.StrokeErasing += static (_, e) => e.Cancel = true;
            host.Pen(HostPointerAction.ProximityIn, CrossX, Near);
            host.Pen(HostPointerAction.Down, CrossX, Near);
            host.Pen(HostPointerAction.Move, CrossX, Level);
            host.Pen(HostPointerAction.Move, Far, Far);
            var afterCross = host.Count(ErasingEntry);
            host.Pen(HostPointerAction.Move, Far, Far - 1);
            host.Pen(HostPointerAction.Move, Far - 1, Far);
            var afterMore = host.Count(ErasingEntry);
            host.Pen(HostPointerAction.Up, Far - 1, Far);
            return (afterCross, afterMore);
        });

        await Assert.That(erasing.afterCross).IsGreaterThan(0);
        await Assert.That(erasing.afterMore).IsEqualTo(erasing.afterCross);
    }

    /// <summary>Creates a horizontal stroke.</summary>
    /// <returns>The stroke.</returns>
    private static Stroke CreateStroke() => new(new StylusPointCollection([new Point(Left, Level), new Point(Right, Level)]));
}

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Ink;
using System.Windows.Input;
using RPF.Presentation.Input;

namespace RPF.Presentation.Tests;

/// <summary>Verifies that the inverted tip of a pen switches an ink canvas to <see cref="InkCanvas.EditingModeInverted"/> and that the eraser uses the eraser shape.</summary>
[NotInParallel]
public sealed class InkCanvasInvertedTipTests
{
    /// <summary>The horizontal position of the start of a stroke.</summary>
    private const double StartX = 20;

    /// <summary>The vertical position of a stroke.</summary>
    private const double Level = 30;

    /// <summary>The horizontal position where the eraser crosses a stroke.</summary>
    private const double CrossX = 60;

    /// <summary>The horizontal position of the end of a stroke.</summary>
    private const double EndX = 100;

    /// <summary>The extent of the tip of a thin stroke.</summary>
    private const double ThinWidth = 2;

    /// <summary>The extent of an eraser that covers the whole canvas.</summary>
    private const double HugeEraser = 400;

    /// <summary>The number of strokes that remain when an eraser cuts a stroke in two.</summary>
    private const int CutPieces = 2;

    /// <summary>The distance of the eraser path from the stroke.</summary>
    private const double Reach = 10;

    /// <summary>The active editing mode follows the inverted tip: it changes once when the inverted pen comes into range and returns when the pen leaves.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ActiveEditingModeFollowsTheInvertedTip()
    {
        var result = InkCanvasPenHarness.Run(static host =>
        {
            var initial = host.Canvas.ActiveEditingMode;
            host.Pen(HostPointerAction.ProximityIn, StartX, Level, InkCanvasPenHarness.DefaultPressure, HostPenState.Inverted);
            var inverted = host.Canvas.ActiveEditingMode;
            host.Pen(HostPointerAction.Move, CrossX, Level, InkCanvasPenHarness.DefaultPressure, HostPenState.Inverted);
            host.Pen(HostPointerAction.ProximityOut, CrossX, Level, InkCanvasPenHarness.DefaultPressure, HostPenState.Inverted);
            return (initial, inverted, Final: host.Canvas.ActiveEditingMode, ToErase: host.Count("active:EraseByStroke"), ToInk: host.Count("active:Ink"), host.Canvas.EditingMode);
        });
        await Assert.That(result.initial).IsEqualTo(InkCanvasEditingMode.Ink);
        await Assert.That(result.inverted).IsEqualTo(InkCanvasEditingMode.EraseByStroke);
        await Assert.That(result.Final).IsEqualTo(InkCanvasEditingMode.Ink);
        await Assert.That(result.ToErase).IsEqualTo(1);
        await Assert.That(result.ToInk).IsEqualTo(1);
        await Assert.That(result.EditingMode).IsEqualTo(InkCanvasEditingMode.Ink);
    }

    /// <summary>An inverted pen erases the stroke it crosses and collects no ink.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task InvertedPenErasesByStroke()
    {
        var result = InkCanvasPenHarness.Run(static host =>
        {
            host.Strokes.Add(CreateStroke());
            host.Log.Clear();
            host.Stroke(HostPenState.Inverted, new(CrossX, Level - Reach), new(CrossX, Level), new(CrossX, Level + Reach));
            return (host.Strokes.Count, Erased: host.Count("erased"), Collected: host.Count("collected:3"), Active: host.Canvas.ActiveEditingMode);
        });
        await Assert.That(result.Count).IsEqualTo(0);
        await Assert.That(result.Erased).IsEqualTo(1);
        await Assert.That(result.Collected).IsEqualTo(0);
        await Assert.That(result.Active).IsEqualTo(InkCanvasEditingMode.Ink);
    }

    /// <summary>The inverted mode applies the eraser shape: a small eraser cuts the stroke in two, a huge one removes it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task InvertedPointEraserUsesTheEraserShape()
    {
        var small = InkCanvasPenHarness.Run(static host =>
        {
            host.Canvas.EditingModeInverted = InkCanvasEditingMode.EraseByPoint;
            host.Canvas.EraserShape = new RectangleStylusShape(ThinWidth, ThinWidth);
            host.Strokes.Add(CreateStroke());
            host.Stroke(HostPenState.Inverted, new(CrossX, Level - ThinWidth), new(CrossX, Level), new(CrossX, Level + ThinWidth));
            return host.Strokes.Count;
        });
        var huge = InkCanvasPenHarness.Run(static host =>
        {
            host.Canvas.EditingModeInverted = InkCanvasEditingMode.EraseByPoint;
            host.Canvas.EraserShape = new RectangleStylusShape(HugeEraser, HugeEraser);
            host.Strokes.Add(CreateStroke());
            host.Stroke(HostPenState.Inverted, new(CrossX, Level - ThinWidth), new(CrossX, Level), new(CrossX, Level + ThinWidth));
            return host.Strokes.Count;
        });
        await Assert.That(small).IsEqualTo(CutPieces);
        await Assert.That(huge).IsEqualTo(0);
    }

    /// <summary>An inverted pen collects ink when the inverted mode is ink.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task InvertedPenInksWhenTheInvertedModeIsInk()
    {
        var count = InkCanvasPenHarness.Run(static host =>
        {
            host.Canvas.EditingModeInverted = InkCanvasEditingMode.Ink;
            host.Stroke(HostPenState.Inverted, new(StartX, Level), new(CrossX, Level), new(EndX, Level));
            return host.Strokes.Count;
        });
        await Assert.That(count).IsEqualTo(1);
    }

    /// <summary>Changing the mode of the end that is not in use leaves the active mode alone, and changing the mode of the end in use changes it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OnlyTheModeOfTheActiveEndChangesTheActiveMode()
    {
        var result = InkCanvasPenHarness.Run(static host =>
        {
            host.Pen(HostPointerAction.ProximityIn, StartX, Level, InkCanvasPenHarness.DefaultPressure, HostPenState.Inverted);
            host.Canvas.EditingMode = InkCanvasEditingMode.None;
            var afterNormal = host.Canvas.ActiveEditingMode;
            host.Canvas.EditingModeInverted = InkCanvasEditingMode.EraseByPoint;
            return (afterNormal, afterInverted: host.Canvas.ActiveEditingMode, Log: host.Joined());
        });
        await Assert.That(result.afterNormal).IsEqualTo(InkCanvasEditingMode.EraseByStroke);
        await Assert.That(result.afterInverted).IsEqualTo(InkCanvasEditingMode.EraseByPoint);
        await Assert.That(result.Log).IsEqualTo("active:EraseByStroke,mode,active:EraseByPoint,inverted");
    }

    /// <summary>A stroke that started with the normal tip stays ink when the report flags change in the middle of the stroke.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TheTipDoesNotSwitchInTheMiddleOfAStroke()
    {
        var result = InkCanvasPenHarness.Run(static host =>
        {
            host.Pen(HostPointerAction.ProximityIn, StartX, Level);
            host.Pen(HostPointerAction.Down, StartX, Level);
            host.Pen(HostPointerAction.Move, CrossX, Level, InkCanvasPenHarness.DefaultPressure, HostPenState.Inverted);
            var active = host.Canvas.ActiveEditingMode;
            host.Pen(HostPointerAction.Up, EndX, Level, InkCanvasPenHarness.DefaultPressure, HostPenState.Inverted);
            return (active, host.Strokes.Count);
        });
        await Assert.That(result.active).IsEqualTo(InkCanvasEditingMode.Ink);
        await Assert.That(result.Count).IsEqualTo(1);
    }

    /// <summary>Creates a thin level stroke through the crossing.</summary>
    /// <returns>The stroke.</returns>
    private static Stroke CreateStroke()
    {
        List<Point> points = [new(0, Level), new(StartX, Level), new(StartX + StartX, Level), new(CrossX, Level), new(CrossX + StartX, Level), new(EndX + EndX, Level)];
        return new(new StylusPointCollection(points), new DrawingAttributes { Width = ThinWidth, Height = ThinWidth });
    }
}

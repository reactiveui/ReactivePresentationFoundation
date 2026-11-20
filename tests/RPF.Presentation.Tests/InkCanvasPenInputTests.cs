// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Ink;
using System.Windows.Input;
using RPF.Presentation.Input;

namespace RPF.Presentation.Tests;

/// <summary>Verifies that an ink canvas collects, erases and selects from the stylus events of a pen and keeps the mouse path as a fallback.</summary>
[NotInParallel]
public sealed class InkCanvasPenInputTests
{
    /// <summary>The horizontal position of the start of a stroke.</summary>
    private const double StartX = 20;

    /// <summary>The vertical position of the start of a stroke.</summary>
    private const double StartY = 30;

    /// <summary>The horizontal position of the middle of a stroke.</summary>
    private const double MiddleX = 60;

    /// <summary>The vertical position of the middle of a stroke.</summary>
    private const double MiddleY = 50;

    /// <summary>The horizontal position of the end of a stroke.</summary>
    private const double EndX = 100;

    /// <summary>The vertical position of the end of a stroke.</summary>
    private const double EndY = 30;

    /// <summary>The low pressure of a stroke.</summary>
    private const float LowPressure = 0.2F;

    /// <summary>The medium pressure of a stroke.</summary>
    private const float MediumPressure = 0.6F;

    /// <summary>The high pressure of a stroke.</summary>
    private const float HighPressure = 1F;

    /// <summary>The tolerance of a stored pressure.</summary>
    private const float PressureTolerance = 0.01F;

    /// <summary>The width of a thin test stroke.</summary>
    private const double ThinWidth = 2;

    /// <summary>The left side of the lasso.</summary>
    private const double LassoLeft = 10;

    /// <summary>The top of the lasso.</summary>
    private const double LassoTop = 60;

    /// <summary>The right side of the lasso.</summary>
    private const double LassoRight = 160;

    /// <summary>The bottom of the lasso.</summary>
    private const double LassoBottom = 150;

    /// <summary>The height of the stroke inside the lasso.</summary>
    private const double InsideY = 100;

    /// <summary>The height of the stroke outside the lasso.</summary>
    private const double OutsideY = 190;

    /// <summary>The extent of an eraser that covers the whole canvas.</summary>
    private const double HugeEraser = 400;

    /// <summary>The identifier of the touch contact that goes down while the pen draws.</summary>
    private const int TouchId = 2;

    /// <summary>The number of points of a stroke that was collected up to its second move.</summary>
    private const int TwoPoints = 2;

    /// <summary>The number of strokes that remain when the eraser cuts a stroke in two.</summary>
    private const int CutPieces = 2;

    /// <summary>The distance of the eraser path from the stroke it erases.</summary>
    private const double EraserReach = 10;

    /// <summary>The number of strokes that the eraser test starts with.</summary>
    private const int EraserVictims = 2;

    /// <summary>The number of strokes that the pressure test draws.</summary>
    private const int FourStrokes = 4;

    /// <summary>The number of strokes the lasso test starts with.</summary>
    private const int LassoStrokes = 2;

    /// <summary>A pen stroke becomes one stroke with the pressure and the positions of the pen, and the promoted mouse input does not add a second one.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PenStrokeIsCollectedOnceWithItsPressure()
    {
        var result = InkCanvasPenHarness.Run(static host =>
        {
            host.Pen(HostPointerAction.ProximityIn, StartX, StartY);
            host.Pen(HostPointerAction.Down, StartX, StartY, LowPressure);
            host.Pen(HostPointerAction.Move, MiddleX, MiddleY, MediumPressure);
            host.Pen(HostPointerAction.Move, EndX, EndY, HighPressure);
            var capturedWhileDown = host.Canvas.IsStylusCaptured;
            host.Pen(HostPointerAction.Up, EndX, EndY, HighPressure);
            var points = host.Strokes.Count == 1 ? host.Strokes[0].StylusPoints : [];
            return (
                host.Strokes.Count,
                Collected: host.Count("collected:3"),
                capturedWhileDown,
                CapturedAfter: host.Canvas.IsStylusCaptured,
                MouseCaptured: host.Canvas.IsMouseCaptured,
                First: points.Count > 0 ? points[0] : default,
                Last: points.Count > 0 ? points[^1] : default,
                Middle: points.Count > 1 ? points[1] : default,
                Calls: string.Join(",", host.Promotion.Calls));
        });
        await Assert.That(result.Count).IsEqualTo(1);
        await Assert.That(result.Collected).IsEqualTo(1);
        await Assert.That(result.capturedWhileDown).IsTrue();
        await Assert.That(result.CapturedAfter).IsFalse();
        await Assert.That(result.MouseCaptured).IsFalse();
        await Assert.That(result.First.X).IsEqualTo(StartX);
        await Assert.That(result.First.Y).IsEqualTo(StartY);
        await Assert.That(result.First.PressureFactor).IsEqualTo(LowPressure).Within(PressureTolerance);
        await Assert.That(result.Middle.PressureFactor).IsEqualTo(MediumPressure).Within(PressureTolerance);
        await Assert.That(result.Last.PressureFactor).IsEqualTo(HighPressure).Within(PressureTolerance);
        await Assert.That(result.Calls).Contains("down");
    }

    /// <summary>The ignore pressure setting of the drawing attributes decides whether the pressure of the points changes the width of the stroke.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task IgnorePressureDecidesWhetherPressureChangesTheWidth()
    {
        var result = InkCanvasPenHarness.Run(static host =>
        {
            host.Canvas.DefaultDrawingAttributes.Width = ThinWidth;
            host.Canvas.DefaultDrawingAttributes.Height = ThinWidth;
            DrawLevelStroke(host, LowPressure, StartY);
            DrawLevelStroke(host, HighPressure, MiddleY);
            host.Canvas.DefaultDrawingAttributes.IgnorePressure = true;
            DrawLevelStroke(host, LowPressure, EndY + MiddleY);
            DrawLevelStroke(host, HighPressure, EndY + EndY + MiddleY);
            return (
                host.Strokes.Count,
                LowHeight: host.Strokes[0].GetGeometry().Bounds.Height,
                HighHeight: host.Strokes[1].GetGeometry().Bounds.Height,
                IgnoredLowHeight: host.Strokes[2].GetGeometry().Bounds.Height,
                IgnoredHighHeight: host.Strokes[3].GetGeometry().Bounds.Height,
                IgnoredPressure: host.Strokes[3].StylusPoints[0].PressureFactor);
        });
        await Assert.That(result.Count).IsEqualTo(FourStrokes);
        await Assert.That(result.HighHeight).IsGreaterThan(result.LowHeight);
        await Assert.That(result.IgnoredHighHeight).IsEqualTo(result.IgnoredLowHeight);
        await Assert.That(result.IgnoredPressure).IsEqualTo(HighPressure).Within(PressureTolerance);
    }

    /// <summary>The mouse still draws a stroke with the default pressure when no stylus is involved.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MouseStillCollectsAStroke()
    {
        var result = InkCanvasPenHarness.Run(static host =>
        {
            host.Canvas.DispatchPointerPressed(new(StartX, StartY));
            host.Canvas.DispatchPointerMoved(new(MiddleX, MiddleY));
            host.Canvas.DispatchPointerMoved(new(EndX, EndY));
            var capturedWhileDown = host.Canvas.IsMouseCaptured;
            host.Canvas.DispatchPointerReleased(new(EndX, EndY));
            var points = host.Strokes.Count == 1 ? host.Strokes[0].StylusPoints : [];
            return (
                host.Strokes.Count,
                Collected: host.Count("collected:3"),
                capturedWhileDown,
                CapturedAfter: host.Canvas.IsMouseCaptured,
                Last: points.Count > 0 ? points[^1] : default,
                First: points.Count > 0 ? points[0] : default);
        });
        await Assert.That(result.Count).IsEqualTo(1);
        await Assert.That(result.Collected).IsEqualTo(1);
        await Assert.That(result.capturedWhileDown).IsTrue();
        await Assert.That(result.CapturedAfter).IsFalse();
        await Assert.That(result.First.X).IsEqualTo(StartX);
        await Assert.That(result.Last.X).IsEqualTo(EndX);
        await Assert.That(result.First.PressureFactor).IsEqualTo(InkCanvasPenHarness.DefaultPressure).Within(PressureTolerance);
    }

    /// <summary>Releasing the stylus capture in the middle of a stroke commits what was collected, as WPF does.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LosingTheStylusCaptureCommitsTheStroke()
    {
        var result = InkCanvasPenHarness.Run(static host =>
        {
            host.Pen(HostPointerAction.ProximityIn, StartX, StartY);
            host.Pen(HostPointerAction.Down, StartX, StartY);
            host.Pen(HostPointerAction.Move, MiddleX, MiddleY);
            host.Canvas.ReleaseStylusCapture();
            host.Pen(HostPointerAction.Move, EndX, EndY);
            host.Pen(HostPointerAction.Up, EndX, EndY);
            return (host.Strokes.Count, Points: host.Strokes.Count == 1 ? host.Strokes[0].StylusPoints.Count : 0);
        });
        await Assert.That(result.Count).IsEqualTo(1);
        await Assert.That(result.Points).IsEqualTo(TwoPoints);
    }

    /// <summary>The first device that goes down edits the canvas; a touch contact that goes down meanwhile does not add points.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OnlyTheFirstDeviceEditsTheCanvas()
    {
        var result = InkCanvasPenHarness.Run(static host =>
        {
            host.Pen(HostPointerAction.ProximityIn, StartX, StartY);
            host.Pen(HostPointerAction.Down, StartX, StartY);
            host.Touch(TouchId, HostPointerAction.Down, EndX, EndY);
            host.Touch(TouchId, HostPointerAction.Move, EndX, EndY + MiddleY);
            host.Pen(HostPointerAction.Move, MiddleX, MiddleY);
            host.Touch(TouchId, HostPointerAction.Up, EndX, EndY + MiddleY);
            host.Pen(HostPointerAction.Up, MiddleX, MiddleY);
            return (host.Strokes.Count, Points: host.Strokes.Count == 1 ? host.Strokes[0].StylusPoints.Count : 0);
        });
        await Assert.That(result.Count).IsEqualTo(1);
        await Assert.That(result.Points).IsEqualTo(TwoPoints);
    }

    /// <summary>The none mode ignores the pen and does not capture it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NoneModeIgnoresThePen()
    {
        var result = InkCanvasPenHarness.Run(static host =>
        {
            host.Canvas.EditingMode = InkCanvasEditingMode.None;
            host.Pen(HostPointerAction.ProximityIn, StartX, StartY);
            host.Pen(HostPointerAction.Down, StartX, StartY);
            var captured = host.Canvas.IsStylusCaptured;
            host.Pen(HostPointerAction.Move, MiddleX, MiddleY);
            host.Pen(HostPointerAction.Up, MiddleX, MiddleY);
            return (host.Strokes.Count, captured);
        });
        await Assert.That(result.Count).IsEqualTo(0);
        await Assert.That(result.captured).IsFalse();
    }

    /// <summary>The erase by stroke mode removes the stroke that the pen touches, raising the erasing and erased events once for each stroke, and a cancelled erasing keeps the stroke.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EraseByStrokeRaisesTheEventsForEachStroke()
    {
        var result = InkCanvasPenHarness.Run(static host =>
        {
            host.Canvas.EditingMode = InkCanvasEditingMode.EraseByStroke;
            host.Strokes.Add(CreateStroke(StartY));
            host.Strokes.Add(CreateStroke(StartY + 1));
            host.Strokes.Add(CreateStroke(EndY + MiddleY));
            host.Log.Clear();
            host.Stroke(HostPenState.None, new(MiddleX, StartY - EraserReach), new(MiddleX, StartY), new(MiddleX, StartY + EraserReach));
            return (Remaining: host.Strokes.Count, Erasing: host.Count("erasing"), Erased: host.Count("erased"), Collected: host.Count("collected:2"));
        });
        await Assert.That(result.Remaining).IsEqualTo(1);
        await Assert.That(result.Erasing).IsEqualTo(EraserVictims);
        await Assert.That(result.Erased).IsEqualTo(EraserVictims);
        await Assert.That(result.Collected).IsEqualTo(0);

        var cancelled = InkCanvasPenHarness.Run(static host =>
        {
            host.Canvas.EditingMode = InkCanvasEditingMode.EraseByStroke;
            host.Canvas.StrokeErasing += static (_, e) => e.Cancel = true;
            host.Strokes.Add(CreateStroke(StartY));
            host.Log.Clear();
            host.Stroke(HostPenState.None, new(MiddleX, StartY - EraserReach), new(MiddleX, StartY), new(MiddleX, StartY + EraserReach));
            return (Remaining: host.Strokes.Count, Erased: host.Count("erased"));
        });
        await Assert.That(cancelled.Remaining).IsEqualTo(1);
        await Assert.That(cancelled.Erased).IsEqualTo(0);
    }

    /// <summary>The erase by point mode cuts the stroke at the eraser and the eraser shape decides how much is cut.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EraseByPointCutsTheStrokeWithTheEraserShape()
    {
        var narrow = InkCanvasPenHarness.Run(static host =>
        {
            host.Canvas.EditingMode = InkCanvasEditingMode.EraseByPoint;
            host.Canvas.EraserShape = new RectangleStylusShape(ThinWidth, ThinWidth);
            host.Strokes.Add(CreateLongStroke());
            host.Stroke(HostPenState.None, new(MiddleX, StartY - ThinWidth), new(MiddleX, StartY), new(MiddleX, StartY + ThinWidth));
            return host.Strokes.Count;
        });
        var wide = InkCanvasPenHarness.Run(static host =>
        {
            host.Canvas.EditingMode = InkCanvasEditingMode.EraseByPoint;
            host.Canvas.EraserShape = new RectangleStylusShape(HugeEraser, HugeEraser);
            host.Strokes.Add(CreateLongStroke());
            host.Stroke(HostPenState.None, new(MiddleX, StartY - ThinWidth), new(MiddleX, StartY), new(MiddleX, StartY + ThinWidth));
            return host.Strokes.Count;
        });
        await Assert.That(narrow).IsEqualTo(CutPieces);
        await Assert.That(wide).IsEqualTo(0);
    }

    /// <summary>The select mode draws a lasso with the pen and selects the strokes inside it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SelectModeLassosWithThePen()
    {
        var result = InkCanvasPenHarness.Run(static host =>
        {
            host.Canvas.EditingMode = InkCanvasEditingMode.Select;
            host.Strokes.Add(CreateStroke(InsideY));
            host.Strokes.Add(CreateStroke(OutsideY));
            host.Stroke(
                HostPenState.None,
                new(LassoLeft, LassoTop),
                new(LassoRight, LassoTop),
                new(LassoRight, LassoBottom),
                new(LassoLeft, LassoBottom),
                new(LassoLeft, LassoTop));
            return (host.Canvas.GetSelectedStrokes().Count, host.Strokes.Count);
        });
        await Assert.That(result.Item1).IsEqualTo(1);
        await Assert.That(result.Item2).IsEqualTo(LassoStrokes);
    }

    /// <summary>The editing mode events are raised once and in the order of WPF: the active mode, then the mode.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ChangingTheEditingModeRaisesTheModeEvents()
    {
        var result = InkCanvasPenHarness.Run(static host =>
        {
            host.Canvas.EditingMode = InkCanvasEditingMode.Select;
            return host.Joined();
        });
        await Assert.That(result).IsEqualTo("active:Select,mode");
    }

    /// <summary>Creates a short horizontal stroke at a height.</summary>
    /// <param name="y">The vertical position.</param>
    /// <returns>The stroke.</returns>
    private static Stroke CreateStroke(double y) => CreateLevelStroke(y, StartX, EndX);

    /// <summary>Creates a long horizontal stroke through the start height.</summary>
    /// <returns>The stroke.</returns>
    private static Stroke CreateLongStroke() => CreateLevelStroke(StartY, 0, StartX, MiddleX - StartX, MiddleX, MiddleX + StartX, EndX + EndX);

    /// <summary>Creates a thin horizontal stroke through points at the given horizontal positions.</summary>
    /// <param name="y">The vertical position.</param>
    /// <param name="xs">The horizontal positions.</param>
    /// <returns>The stroke.</returns>
    private static Stroke CreateLevelStroke(double y, params double[] xs)
    {
        List<Point> points = [];
        foreach (var x in xs)
        {
            points.Add(new(x, y));
        }

        return new(new StylusPointCollection(points), CreateThin());
    }

    /// <summary>Creates thin drawing attributes.</summary>
    /// <returns>The attributes.</returns>
    private static DrawingAttributes CreateThin() => new() { Width = ThinWidth, Height = ThinWidth };

    /// <summary>Draws a level stroke with the pen at a constant pressure.</summary>
    /// <param name="host">The harness.</param>
    /// <param name="pressure">The pressure.</param>
    /// <param name="y">The vertical position.</param>
    private static void DrawLevelStroke(InkCanvasPenHarness host, float pressure, double y)
    {
        host.Pen(HostPointerAction.ProximityIn, StartX, y);
        host.Pen(HostPointerAction.Down, StartX, y, pressure);
        host.Pen(HostPointerAction.Move, MiddleX, y, pressure);
        host.Pen(HostPointerAction.Move, EndX, y, pressure);
        host.Pen(HostPointerAction.Up, EndX, y, pressure);
        host.Pen(HostPointerAction.ProximityOut, EndX, y, pressure);
    }
}

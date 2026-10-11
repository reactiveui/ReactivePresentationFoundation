// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Ink;
using System.Windows.Input;
using RPF.Presentation.Input;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the cursors that an ink canvas supplies: the pen, the two erasers and the selection, and when it leaves the cursor to the application.</summary>
[NotInParallel]
public sealed class InkCanvasCursorTests
{
    /// <summary>The name of the cursor of the default pen.</summary>
    private const string DefaultPen = "InkPen 8x8";

    /// <summary>The width and height of a large pen tip.</summary>
    private const double LargeTip = 20;

    /// <summary>The width of a wide pen tip.</summary>
    private const double WideTip = 10;

    /// <summary>The height of a tall pen tip.</summary>
    private const double TallTip = 30;

    /// <summary>The factor that a layout transform scales the tip by.</summary>
    private const double Zoom = 2;

    /// <summary>The width of a rectangular eraser.</summary>
    private const double EraserWidth = 30;

    /// <summary>The height of a rectangular eraser.</summary>
    private const double EraserHeight = 10;

    /// <summary>The extent of the small round eraser.</summary>
    private const double SmallEraser = 5;

    /// <summary>The extent of the square eraser that is rotated.</summary>
    private const double TurnedEraser = 10;

    /// <summary>The rotation of the square eraser in degrees.</summary>
    private const double Turn = 45;

    /// <summary>The position of the selected stroke.</summary>
    private const double StrokeY = 100;

    /// <summary>The top of the selected stroke, which makes the selection tall enough to have a middle.</summary>
    private const double StrokeTop = 40;

    /// <summary>The horizontal start of the selected stroke.</summary>
    private const double StrokeStart = 40;

    /// <summary>The horizontal end of the selected stroke.</summary>
    private const double StrokeEnd = 140;

    /// <summary>The width and height of the tip of the selected stroke.</summary>
    private const double StrokeWidth = 4;

    /// <summary>The position of the empty area outside the selection.</summary>
    private const double EmptyY = 10;

    /// <summary>The pen cursor shows the tip: its size follows the drawing attributes, the transform of the canvas and the tip shape, and it is made once until something changes.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ThePenCursorShowsTheTip()
    {
        var result = InkCanvasPenHarness.Run(static host =>
        {
            var small = Query(host.Canvas).Cursor;
            var again = Query(host.Canvas).Cursor;
            host.Canvas.DefaultDrawingAttributes.Width = LargeTip;
            host.Canvas.DefaultDrawingAttributes.Height = LargeTip;
            var large = Query(host.Canvas).Cursor;
            host.Canvas.DefaultDrawingAttributes.Width = WideTip;
            host.Canvas.DefaultDrawingAttributes.Height = TallTip;
            host.Canvas.DefaultDrawingAttributes.StylusTip = StylusTip.Rectangle;
            var rectangle = Query(host.Canvas).Cursor;
            host.Canvas.LayoutTransform = new ScaleTransform(Zoom, Zoom);
            var zoomed = Query(host.Canvas).Cursor;
            return (small: small?.ToString(), same: ReferenceEquals(small, again), large: large?.ToString(), rectangle: rectangle?.ToString(), zoomed: zoomed?.ToString());
        });
        await Assert.That(result.small).IsEqualTo(DefaultPen);
        await Assert.That(result.same).IsTrue();
        await Assert.That(result.large).IsEqualTo("InkPen 24x24");
        await Assert.That(result.rectangle).IsEqualTo("InkPen 16x32");
        await Assert.That(result.zoomed).IsEqualTo("InkPen 24x64");
    }

    /// <summary>The stroke eraser has its own cursor and the point eraser shows the shape of the eraser, which follows the eraser shape when it is replaced.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TheEraserCursorsShowTheEraser()
    {
        var result = InkCanvasPenHarness.Run(static host =>
        {
            host.Canvas.EditingMode = InkCanvasEditingMode.EraseByStroke;
            var stroke = Query(host.Canvas).Cursor;
            var strokeAgain = Query(host.Canvas).Cursor;
            host.Canvas.EditingMode = InkCanvasEditingMode.EraseByPoint;
            host.Canvas.EraserShape = new RectangleStylusShape(EraserWidth, EraserHeight);
            var rectangle = Query(host.Canvas).Cursor;
            host.Canvas.EraserShape = new EllipseStylusShape(SmallEraser, SmallEraser);
            var ellipse = Query(host.Canvas).Cursor;
            host.Canvas.EraserShape = new RectangleStylusShape(TurnedEraser, TurnedEraser, Turn);
            var turned = Query(host.Canvas).Cursor;
            return (stroke: stroke?.ToString(), same: ReferenceEquals(stroke, strokeAgain), rectangle: rectangle?.ToString(), ellipse: ellipse?.ToString(), turned: turned?.ToString());
        });
        await Assert.That(result.stroke).IsEqualTo("InkStrokeEraser 32x24");
        await Assert.That(result.same).IsTrue();
        await Assert.That(result.rectangle).IsEqualTo("InkPointEraser 32x16");
        await Assert.That(result.ellipse).IsEqualTo("InkPointEraser 8x8");
        await Assert.That(result.turned).IsEqualTo("InkPointEraser 16x16");
    }

    /// <summary>The none mode shows the arrow, and an application that uses its own cursor keeps it unless the cursor is forced.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NoneModeAndCustomCursorsAreRespected()
    {
        var result = InkCanvasPenHarness.Run(static host =>
        {
            host.Canvas.EditingMode = InkCanvasEditingMode.None;
            var none = Query(host.Canvas).Cursor;
            host.Canvas.EditingMode = InkCanvasEditingMode.Ink;
            host.Canvas.UseCustomCursor = true;
            var custom = Query(host.Canvas);
            host.Canvas.UseCustomCursor = false;
            var handled = Query(host.Canvas, true);
            host.Canvas.ForceCursor = true;
            var forced = Query(host.Canvas, true);
            return (none, customHandled: custom.Handled, customCursor: custom.Cursor, handledCursor: handled.Cursor, forcedCursor: forced.Cursor?.ToString());
        });
        await Assert.That(ReferenceEquals(result.none, Cursors.Arrow)).IsTrue();
        await Assert.That(result.customHandled).IsFalse();
        await Assert.That(result.customCursor).IsNull();
        await Assert.That(result.handledCursor).IsNull();
        await Assert.That(result.forcedCursor).IsEqualTo(DefaultPen);
    }

    /// <summary>The cursor is hidden while ink is collected and comes back when the stroke ends.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TheCursorIsHiddenWhileInkIsCollected()
    {
        var result = InkCanvasPenHarness.Run(static host =>
        {
            host.Pen(HostPointerAction.ProximityIn, StrokeStart, StrokeY);
            host.Pen(HostPointerAction.Down, StrokeStart, StrokeY);
            host.Pen(HostPointerAction.Move, StrokeEnd, StrokeY);
            var during = Query(host.Canvas).Cursor;
            host.Pen(HostPointerAction.Up, StrokeEnd, StrokeY);
            var after = Query(host.Canvas).Cursor;
            return (during, after: after?.ToString());
        });
        await Assert.That(ReferenceEquals(result.during, Cursors.None)).IsTrue();
        await Assert.That(result.after).IsEqualTo(DefaultPen);
    }

    /// <summary>The inverted tip shows the cursor of the inverted mode.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TheInvertedTipShowsTheEraserCursor()
    {
        var result = InkCanvasPenHarness.Run(static host =>
        {
            host.Pen(HostPointerAction.ProximityIn, StrokeStart, StrokeY, InkCanvasPenHarness.DefaultPressure, HostPenState.Inverted);
            var inverted = Query(host.Canvas).Cursor;
            host.Pen(HostPointerAction.ProximityOut, StrokeStart, StrokeY);
            return (inverted: inverted?.ToString(), normal: Query(host.Canvas).Cursor?.ToString());
        });
        await Assert.That(result.inverted).IsEqualTo("InkStrokeEraser 32x24");
        await Assert.That(result.normal).IsEqualTo(DefaultPen);
    }

    /// <summary>The select mode leaves the cursor to the system away from the selection, shows the handle under the pointer over it and the cross while a lasso is drawn.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TheSelectModeShowsTheHandleUnderThePointer()
    {
        var result = InkCanvasPenHarness.Run(static host =>
        {
            host.Canvas.EditingMode = InkCanvasEditingMode.Select;
            var stroke = new Stroke(
                new StylusPointCollection(new List<Point> { new(StrokeStart, StrokeTop), new(StrokeEnd, StrokeY) }),
                new DrawingAttributes { Width = StrokeWidth, Height = StrokeWidth });
            host.Strokes.Add(stroke);
            StrokeCollection selection = [stroke];
            host.Canvas.Select(selection);
            var bounds = host.Canvas.GetSelectionBounds();
            host.Canvas.DispatchPointerMoved(new(EmptyY, EmptyY));
            var away = Query(host.Canvas);
            host.Canvas.DispatchPointerMoved(new(bounds.Left + (bounds.Width / Zoom), bounds.Top + (bounds.Height / Zoom)));
            var inside = Query(host.Canvas).Cursor;
            host.Pen(HostPointerAction.ProximityIn, EmptyY, EmptyY);
            host.Pen(HostPointerAction.Down, EmptyY, EmptyY);
            host.Pen(HostPointerAction.Move, EmptyY + EmptyY, EmptyY);
            var lasso = Query(host.Canvas).Cursor;
            return (awayHandled: away.Handled, inside, lasso);
        });
        await Assert.That(result.awayHandled).IsFalse();
        await Assert.That(ReferenceEquals(result.inside, Cursors.SizeAll)).IsTrue();
        await Assert.That(ReferenceEquals(result.lasso, Cursors.Cross)).IsTrue();
    }

    /// <summary>A change inside a transform of the canvas that is not replaced gives the pen cursor of the new size.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ChangeInsideAKeptTransformGivesTheNewPenCursor()
    {
        var result = InkCanvasPenHarness.Run(static host =>
        {
            ScaleTransform scale = new(1, 1);
            host.Canvas.RenderTransform = scale;
            var before = Query(host.Canvas).Cursor;
            scale.ScaleX = Zoom;
            var after = Query(host.Canvas).Cursor;
            return (before, after);
        });
        await Assert.That(result.before).IsNotNull();
        await Assert.That(ReferenceEquals(result.before, result.after)).IsFalse();
    }

    /// <summary>A change inside a child of a transform group of the layout transform gives the pen cursor of the new size.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ChangeInsideAChildOfATransformGroupGivesTheNewPenCursor()
    {
        var result = InkCanvasPenHarness.Run(static host =>
        {
            ScaleTransform scale = new(1, 1);
            TransformGroup group = new();
            group.Children.Add(scale);
            host.Canvas.LayoutTransform = group;
            var before = Query(host.Canvas).Cursor;
            scale.ScaleY = Zoom;
            var after = Query(host.Canvas).Cursor;
            return (before, after);
        });
        await Assert.That(result.before).IsNotNull();
        await Assert.That(ReferenceEquals(result.before, result.after)).IsFalse();
    }

    /// <summary>Asks a canvas for its cursor, as the host does when the pointer moves over it.</summary>
    /// <param name="canvas">The canvas.</param>
    /// <param name="handled">Whether an element in front already supplied a cursor.</param>
    /// <returns>The event data with the answer.</returns>
    private static QueryCursorEventArgs Query(InkCanvas canvas, bool handled = false)
    {
        var args = new QueryCursorEventArgs(Mouse.PrimaryDevice, 0) { RoutedEvent = Mouse.QueryCursorEvent, Source = canvas, Handled = handled };
        canvas.RaiseEvent(args);
        return args;
    }
}

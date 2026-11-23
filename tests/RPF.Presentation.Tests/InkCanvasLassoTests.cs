// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls;
using System.Windows.Ink;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using RPF.Presentation.Input;

namespace RPF.Presentation.Tests;

/// <summary>Verifies how the select mode picks strokes and elements as WPF does: a lasso that marks strokes while it is drawn, and a tap.</summary>
[NotInParallel]
public sealed class InkCanvasLassoTests
{
    /// <summary>The number of times a refused lasso asks to clear the selection: when it starts, and when the pen lifts.</summary>
    private const int TwoAttempts = 2;

    /// <summary>The left edge of the lasso.</summary>
    private const double LassoLeft = 20;

    /// <summary>The right edge of the lasso.</summary>
    private const double LassoRight = 180;

    /// <summary>The top edge of the lasso.</summary>
    private const double LassoTop = 40;

    /// <summary>The bottom edge of the lasso.</summary>
    private const double LassoBottom = 140;

    /// <summary>The height of the stroke inside the lasso.</summary>
    private const double InsideY = 90;

    /// <summary>The height of the stroke outside the lasso.</summary>
    private const double OutsideY = 180;

    /// <summary>The left end of the strokes.</summary>
    private const double StrokeLeft = 50;

    /// <summary>The right end of the strokes.</summary>
    private const double StrokeRight = 150;

    /// <summary>The distance of the first move of a lasso, which is more than the distance at which the lasso starts.</summary>
    private const double FirstStep = 10;

    /// <summary>The distance of a tap from a stroke that still hits it.</summary>
    private const double TapDistance = 3;

    /// <summary>The distance of a small movement of a tap.</summary>
    private const double Wobble = 2;

    /// <summary>The position and size of a hosted element.</summary>
    private const double ChildLeft = 60;

    /// <summary>The top of a hosted element.</summary>
    private const double ChildTop = 150;

    /// <summary>The width and height of a hosted element.</summary>
    private const double ChildExtent = 40;

    /// <summary>The right edge of a lasso that encloses a small part of the element.</summary>
    private const double SmallLassoRight = 70;

    /// <summary>The right edge of a lasso that encloses the element.</summary>
    private const double WideLassoRight = 120;

    /// <summary>The top of a lasso around the element.</summary>
    private const double ElementLassoTop = 140;

    /// <summary>The bottom of a lasso around the element.</summary>
    private const double ElementLassoBottom = 195;

    /// <summary>The left edge of a lasso around the element.</summary>
    private const double ElementLassoLeft = 50;

    /// <summary>Strokes the lasso encloses are marked as selected while it is drawn, but selected only when the pen lifts, which raises the selection events once.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task StrokesAreMarkedWhileTheLassoIsDrawn()
    {
        var result = InkCanvasPenHarness.Run(static host =>
        {
            host.Canvas.EditingMode = InkCanvasEditingMode.Select;
            var inside = AddStroke(host, InsideY);
            var outside = AddStroke(host, OutsideY);
            var changing = 0;
            var changed = 0;
            host.Canvas.SelectionChanging += (_, _) => changing++;
            host.Canvas.SelectionChanged += (_, _) => changed++;
            host.Pen(HostPointerAction.ProximityIn, LassoLeft, LassoTop);
            host.Pen(HostPointerAction.Down, LassoLeft, LassoTop);
            host.Pen(HostPointerAction.Move, LassoLeft + FirstStep, LassoTop);
            host.Pen(HostPointerAction.Move, LassoRight, LassoTop);
            host.Pen(HostPointerAction.Move, LassoRight, LassoBottom);
            host.Pen(HostPointerAction.Move, LassoLeft, LassoBottom);
            var during = (marked: IsMarked(inside), other: IsMarked(outside), selected: host.Canvas.GetSelectedStrokes().Count, changing, changed);
            host.Pen(HostPointerAction.Up, LassoLeft, LassoBottom);
            return (during, afterSelected: host.Canvas.GetSelectedStrokes().Count, changing, changed, marked: IsMarked(inside), other: IsMarked(outside));
        });

        await Assert.That(result.during.marked).IsTrue();
        await Assert.That(result.during.other).IsFalse();
        await Assert.That(result.during.selected).IsEqualTo(0);
        await Assert.That(result.during.changed).IsEqualTo(0);
        await Assert.That(result.afterSelected).IsEqualTo(1);
        await Assert.That(result.changing).IsEqualTo(1);
        await Assert.That(result.changed).IsEqualTo(1);
        await Assert.That(result.marked).IsTrue();
        await Assert.That(result.other).IsFalse();
    }

    /// <summary>A lasso that starts clears the selection first, and when the application cancels that, no lasso is drawn.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TheLassoStartsByClearingTheSelection()
    {
        var result = InkCanvasPenHarness.Run(static host =>
        {
            host.Canvas.EditingMode = InkCanvasEditingMode.Select;
            var inside = AddStroke(host, InsideY);
            var outside = AddStroke(host, OutsideY);
            host.Canvas.Select([outside]);
            var cancel = true;
            var changing = 0;
            host.Canvas.SelectionChanging += (_, e) =>
            {
                changing++;
                e.Cancel = cancel;
            };
            host.Stroke(HostPenState.None, new(LassoLeft, LassoTop), new(LassoLeft + FirstStep, LassoTop), new(LassoRight, LassoTop), new(LassoRight, LassoBottom), new(LassoLeft, LassoBottom));
            var refused = (selected: host.Canvas.GetSelectedStrokes().Count, marked: IsMarked(inside), changing);
            cancel = false;
            host.Stroke(HostPenState.None, new(LassoLeft, LassoTop), new(LassoLeft + FirstStep, LassoTop), new(LassoRight, LassoTop), new(LassoRight, LassoBottom), new(LassoLeft, LassoBottom));
            return (refused, accepted: host.Canvas.GetSelectedStrokes().Count, onlyInside: host.Canvas.GetSelectedStrokes().Contains(inside), marked: IsMarked(outside));
        });

        await Assert.That(result.refused.changing).IsEqualTo(TwoAttempts);
        await Assert.That(result.refused.selected).IsEqualTo(1);
        await Assert.That(result.refused.marked).IsFalse();
        await Assert.That(result.accepted).IsEqualTo(1);
        await Assert.That(result.onlyInside).IsTrue();
        await Assert.That(result.marked).IsFalse();
    }

    /// <summary>Elements are selected when most of their area is inside the lasso, and not when only a small part is.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ElementsAreSelectedWhenMostOfThemIsEnclosed()
    {
        var result = InkCanvasPenHarness.Run(static host =>
        {
            host.Canvas.EditingMode = InkCanvasEditingMode.Select;
            var child = AddChild(host);
            host.Stroke(
                HostPenState.None,
                new(ElementLassoLeft, ElementLassoTop),
                new(ElementLassoLeft + FirstStep, ElementLassoTop),
                new(SmallLassoRight, ElementLassoTop),
                new(SmallLassoRight, ElementLassoBottom),
                new(ElementLassoLeft, ElementLassoBottom));
            var small = host.Canvas.GetSelectedElements().Count;
            host.Stroke(
                HostPenState.None,
                new(ElementLassoLeft, ElementLassoTop),
                new(ElementLassoLeft + FirstStep, ElementLassoTop),
                new(WideLassoRight, ElementLassoTop),
                new(WideLassoRight, ElementLassoBottom),
                new(ElementLassoLeft, ElementLassoBottom));
            return (small, wide: host.Canvas.GetSelectedElements().Count, selectedChild: host.Canvas.GetSelectedElements().Contains(child));
        });

        await Assert.That(result.small).IsEqualTo(0);
        await Assert.That(result.wide).IsEqualTo(1);
        await Assert.That(result.selectedChild).IsTrue();
    }

    /// <summary>A pen that goes down and up without leaving the tap distance selects the stroke or the element it touched, as a tap does in WPF.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ATapSelectsTheStrokeOrTheElementUnderIt()
    {
        var result = InkCanvasPenHarness.Run(static host =>
        {
            host.Canvas.EditingMode = InkCanvasEditingMode.Select;
            var stroke = AddStroke(host, InsideY);
            var child = AddChild(host);
            host.Stroke(HostPenState.None, new(StrokeLeft + ChildExtent, InsideY + TapDistance), new(StrokeLeft + ChildExtent + Wobble, InsideY + TapDistance));
            var strokeTap = (strokes: host.Canvas.GetSelectedStrokes().Count, hit: host.Canvas.GetSelectedStrokes().Contains(stroke), elements: host.Canvas.GetSelectedElements().Count);
            host.Stroke(HostPenState.None, new(ChildLeft + Wobble, ChildTop + Wobble), new(ChildLeft + Wobble + Wobble, ChildTop + Wobble));
            var elementTap = (strokes: host.Canvas.GetSelectedStrokes().Count, elements: host.Canvas.GetSelectedElements().Count, hit: host.Canvas.GetSelectedElements().Contains(child));
            host.Stroke(HostPenState.None, new(StrokeRight, OutsideY - ChildExtent), new(StrokeRight + Wobble, OutsideY - ChildExtent));
            return (strokeTap, elementTap, empty: host.Canvas.GetSelectedStrokes().Count + host.Canvas.GetSelectedElements().Count);
        });

        await Assert.That(result.strokeTap.strokes).IsEqualTo(1);
        await Assert.That(result.strokeTap.hit).IsTrue();
        await Assert.That(result.strokeTap.elements).IsEqualTo(0);
        await Assert.That(result.elementTap.strokes).IsEqualTo(0);
        await Assert.That(result.elementTap.elements).IsEqualTo(1);
        await Assert.That(result.elementTap.hit).IsTrue();
        await Assert.That(result.empty).IsEqualTo(0);
    }

    /// <summary>Reads the flag that marks a stroke as selected while it is drawn.</summary>
    /// <param name="stroke">The stroke.</param>
    /// <returns>Whether the stroke is marked.</returns>
    private static bool IsMarked(Stroke stroke) =>
        (bool)typeof(Stroke).GetProperty("IsSelected", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!.GetValue(stroke)!;

    /// <summary>Adds a horizontal stroke.</summary>
    /// <param name="host">The harness.</param>
    /// <param name="y">The height of the stroke.</param>
    /// <returns>The stroke.</returns>
    private static Stroke AddStroke(InkCanvasPenHarness host, double y)
    {
        var stroke = new Stroke(new StylusPointCollection(new List<Point> { new(StrokeLeft, y), new(StrokeRight, y) }));
        host.Strokes.Add(stroke);
        return stroke;
    }

    /// <summary>Adds a child element and lays the canvas out.</summary>
    /// <param name="host">The harness.</param>
    /// <returns>The element.</returns>
    private static Rectangle AddChild(InkCanvasPenHarness host)
    {
        var child = new Rectangle { Width = ChildExtent, Height = ChildExtent, Fill = Brushes.Red };
        _ = host.Canvas.Children.Add(child);
        InkCanvas.SetLeft(child, ChildLeft);
        InkCanvas.SetTop(child, ChildTop);
        host.Root.Measure(new(InkCanvasPenHarness.Size, InkCanvasPenHarness.Size));
        host.Root.Arrange(new(0, 0, InkCanvasPenHarness.Size, InkCanvasPenHarness.Size));
        host.Root.UpdateLayout();
        return child;
    }
}

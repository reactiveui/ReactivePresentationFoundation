// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Ink;
using System.Windows.Input;
using RPF.Presentation.Input;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the visual tree an ink canvas builds as WPF does: the adorner decorator, the presenter, the inner canvas and the selection and feedback adorners.</summary>
[NotInParallel]
public sealed class InkCanvasVisualTreeTests
{
    /// <summary>The name of the type of the inner canvas.</summary>
    private const string InnerCanvasName = "InkCanvasInnerCanvas";

    /// <summary>The name of the type of the selection adorner.</summary>
    private const string SelectionAdornerName = "InkCanvasSelectionAdorner";

    /// <summary>The name of the type of the feedback adorner.</summary>
    private const string FeedbackAdornerName = "InkCanvasFeedbackAdorner";

    /// <summary>The distance between the selection and the middle of the handles.</summary>
    private const double FrameMargin = 8;

    /// <summary>The size of the available layout space.</summary>
    private const double Extent = 400;

    /// <summary>The left end of the stroke that is selected.</summary>
    private const double StrokeLeft = 60;

    /// <summary>The right end of the stroke that is selected.</summary>
    private const double StrokeRight = 160;

    /// <summary>The top of the stroke that is selected.</summary>
    private const double StrokeTop = 60;

    /// <summary>The bottom of the stroke that is selected.</summary>
    private const double StrokeBottom = 120;

    /// <summary>The width and height of the tip of the stroke that is selected.</summary>
    private const double TipSize = 4;

    /// <summary>The number that halves an extent.</summary>
    private const double Halve = 2;

    /// <summary>The distance that a handle is dragged down.</summary>
    private const double SmallDrag = 2;

    /// <summary>The distance that the selection is dragged.</summary>
    private const double Drag = 30;

    /// <summary>The distance from the selection at which nothing is hit.</summary>
    private const double Far = 80;

    /// <summary>The position and size of a hosted element.</summary>
    private const double ChildExtent = 40;

    /// <summary>The number of handles of the selection adorner.</summary>
    private const int HandleCount = 8;

    /// <summary>The constructor builds the tree of WPF: decorator, presenter, inner canvas, and the selection adorner in the adorner layer.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TheConstructorBuildsTheTreeOfWpf()
    {
        var canvas = new InkCanvas();

        var decorator = (AdornerDecorator)VisualTreeHelper.GetChild(canvas, 0);
        var presenter = decorator.Child as InkPresenter;
        var inner = presenter is null ? null : VisualTreeHelper.GetChild(presenter, 0);
        await Assert.That(VisualTreeHelper.GetChildrenCount(canvas)).IsEqualTo(1);
        await Assert.That(presenter).IsNotNull();
        await Assert.That(inner?.GetType().Name).IsEqualTo(InnerCanvasName);
        await Assert.That(VisualTreeHelper.GetChildrenCount(decorator.AdornerLayer)).IsEqualTo(1);
        await Assert.That(VisualTreeHelper.GetChild(decorator.AdornerLayer, 0).GetType().Name).IsEqualTo(SelectionAdornerName);
    }

    /// <summary>The inner canvas hosts the children, the canvas stays their logical parent, and the canvas grows with them.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TheInnerCanvasHostsTheChildren()
    {
        var canvas = new InkCanvas { Width = Extent, Height = Extent };
        var child = new Border { Width = ChildExtent, Height = ChildExtent };
        _ = canvas.Children.Add(child);
        InkCanvas.SetLeft(child, StrokeLeft);
        InkCanvas.SetTop(child, StrokeTop);

        canvas.Measure(new(Extent, Extent));
        canvas.Arrange(new(0, 0, Extent, Extent));

        var parent = VisualTreeHelper.GetParent(child);
        await Assert.That(parent?.GetType().Name).IsEqualTo(InnerCanvasName);
        await Assert.That(LogicalTreeHelper.GetParent(child)).IsEqualTo(canvas);
        await Assert.That(VisualTreeHelper.GetOffset(child).X).IsEqualTo(StrokeLeft);
        await Assert.That(((FrameworkElement)parent!).DesiredSize.Width).IsEqualTo(StrokeLeft + ChildExtent);
        await Assert.That(((FrameworkElement)parent).DesiredSize.Height).IsEqualTo(StrokeTop + ChildExtent);
    }

    /// <summary>The eight handles of the selection adorner are found around the selection, and the inside is the selection.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TheSelectionAdornerHitTestsItsEightHandles()
    {
        var result = InkCanvasPenHarness.Run(static host =>
        {
            _ = SelectStroke(host);
            var frame = Rect.Inflate(host.Canvas.GetSelectionBounds(), FrameMargin, FrameMargin);
            var middleX = frame.Left + (frame.Width / Halve);
            var middleY = frame.Top + (frame.Height / Halve);
            List<InkCanvasSelectionHitResult> hits =
            [
                host.Canvas.HitTestSelection(new(frame.Left, frame.Top)),
                host.Canvas.HitTestSelection(new(middleX, frame.Top)),
                host.Canvas.HitTestSelection(new(frame.Right, frame.Top)),
                host.Canvas.HitTestSelection(new(frame.Right, middleY)),
                host.Canvas.HitTestSelection(new(frame.Right, frame.Bottom)),
                host.Canvas.HitTestSelection(new(middleX, frame.Bottom)),
                host.Canvas.HitTestSelection(new(frame.Left, frame.Bottom)),
                host.Canvas.HitTestSelection(new(frame.Left, middleY)),
            ];
            return (hits, inside: host.Canvas.HitTestSelection(new(middleX, middleY)), outside: host.Canvas.HitTestSelection(new(frame.Right + Far, middleY)));
        });

        await Assert.That(result.hits.Count).IsEqualTo(HandleCount);
        for (var index = 0; index < result.hits.Count; index++)
        {
            await Assert.That(result.hits[index]).IsEqualTo((InkCanvasSelectionHitResult)(index + 1));
        }

        await Assert.That(result.inside).IsEqualTo(InkCanvasSelectionHitResult.Selection);
        await Assert.That(result.outside).IsEqualTo(InkCanvasSelectionHitResult.None);
    }

    /// <summary>With one selected element the inside of the element is not the selection, so the element gets the input.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TheInsideOfASingleSelectedElementIsNotHit()
    {
        var result = InkCanvasPenHarness.Run(static host =>
        {
            var child = new Border { Width = StrokeRight - StrokeLeft, Height = StrokeBottom - StrokeTop };
            _ = host.Canvas.Children.Add(child);
            InkCanvas.SetLeft(child, StrokeLeft);
            InkCanvas.SetTop(child, StrokeTop);
            host.Root.Measure(new(InkCanvasPenHarness.Size, InkCanvasPenHarness.Size));
            host.Root.Arrange(new(0, 0, InkCanvasPenHarness.Size, InkCanvasPenHarness.Size));
            host.Canvas.Select([child]);
            var inside = host.Canvas.HitTestSelection(new((StrokeLeft + StrokeRight) / Halve, (StrokeTop + StrokeBottom) / Halve));
            var frame = host.Canvas.HitTestSelection(new(StrokeLeft - FrameMargin, (StrokeTop + StrokeBottom) / Halve));
            return (inside, frame, bounds: host.Canvas.GetSelectionBounds());
        });

        await Assert.That(result.inside).IsEqualTo(InkCanvasSelectionHitResult.None);
        await Assert.That(result.frame).IsEqualTo(InkCanvasSelectionHitResult.Left);
        await Assert.That(result.bounds.Left).IsEqualTo(StrokeLeft);
        await Assert.That(result.bounds.Width).IsEqualTo(StrokeRight - StrokeLeft);
    }

    /// <summary>The selection adorner is hidden when the active editing mode is none and shown otherwise.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TheSelectionAdornerFollowsTheActiveEditingMode()
    {
        var result = InkCanvasPenHarness.Run(static host =>
        {
            var adorner = (FrameworkElement)FindAdorner(host.Canvas, SelectionAdornerName)!;
            var ink = adorner.Visibility;
            host.Canvas.EditingMode = InkCanvasEditingMode.None;
            var none = adorner.Visibility;
            host.Canvas.EditingMode = InkCanvasEditingMode.Select;
            return (ink, none, select: adorner.Visibility);
        });

        await Assert.That(result.ink).IsEqualTo(Visibility.Visible);
        await Assert.That(result.none).IsEqualTo(Visibility.Collapsed);
        await Assert.That(result.select).IsEqualTo(Visibility.Visible);
    }

    /// <summary>The feedback adorner is in the adorner layer while the selection is dragged and leaves it when the drag ends.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TheFeedbackAdornerFollowsADrag()
    {
        var result = InkCanvasPenHarness.Run(static host =>
        {
            _ = SelectStroke(host);
            var bounds = host.Canvas.GetSelectionBounds();
            var x = bounds.Left + (bounds.Width / Halve);
            var y = bounds.Top + (bounds.Height / Halve);
            var before = FindAdorner(host.Canvas, FeedbackAdornerName) is not null;
            host.Pen(HostPointerAction.ProximityIn, x, y);
            host.Pen(HostPointerAction.Down, x, y);
            host.Pen(HostPointerAction.Move, x + Drag, y);
            var during = FindAdorner(host.Canvas, FeedbackAdornerName) is not null;
            host.Pen(HostPointerAction.Up, x + Drag, y);
            var after = FindAdorner(host.Canvas, FeedbackAdornerName) is not null;
            return (before, during, after, moved: host.Canvas.GetSelectionBounds().Left - bounds.Left);
        });

        await Assert.That(result.before).IsFalse();
        await Assert.That(result.during).IsTrue();
        await Assert.That(result.after).IsFalse();
        await Assert.That(result.moved).IsEqualTo(Drag);
    }

    /// <summary>Dragging a handle resizes the selection by the distance the pointer moved, and the feedback adorner is gone afterwards.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DraggingAHandleResizesByTheDistanceMoved()
    {
        var result = InkCanvasPenHarness.Run(static host =>
        {
            var child = new Border { Width = ChildExtent, Height = ChildExtent };
            _ = host.Canvas.Children.Add(child);
            InkCanvas.SetLeft(child, StrokeLeft);
            InkCanvas.SetTop(child, StrokeTop);
            host.Root.Measure(new(InkCanvasPenHarness.Size, InkCanvasPenHarness.Size));
            host.Root.Arrange(new(0, 0, InkCanvasPenHarness.Size, InkCanvasPenHarness.Size));
            host.Canvas.Select([child]);
            const double handleX = StrokeLeft + ChildExtent + FrameMargin;
            const double handleY = StrokeTop + ChildExtent + FrameMargin;
            host.Pen(HostPointerAction.ProximityIn, handleX, handleY);
            host.Pen(HostPointerAction.Down, handleX, handleY);
            host.Pen(HostPointerAction.Move, handleX + Drag, handleY + SmallDrag);
            host.Pen(HostPointerAction.Up, handleX + Drag, handleY + SmallDrag);
            return (child.Width, child.Height, left: InkCanvas.GetLeft(child), top: InkCanvas.GetTop(child), feedback: FindAdorner(host.Canvas, FeedbackAdornerName) is not null);
        });

        await Assert.That(result.Width).IsEqualTo(ChildExtent + Drag);
        await Assert.That(result.Height).IsEqualTo(ChildExtent + SmallDrag);
        await Assert.That(result.left).IsEqualTo(StrokeLeft);
        await Assert.That(result.top).IsEqualTo(StrokeTop);
        await Assert.That(result.feedback).IsFalse();
    }

    /// <summary>An element that is removed from the children leaves the selection.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RemovingASelectedChildDeselectsIt()
    {
        var result = InkCanvasPenHarness.Run(static host =>
        {
            var child = new Border { Width = ChildExtent, Height = ChildExtent };
            _ = host.Canvas.Children.Add(child);
            host.Canvas.Select([child]);
            var selected = host.Canvas.GetSelectedElements().Count;
            host.Canvas.Children.Remove(child);
            return (selected, remaining: host.Canvas.GetSelectedElements().Count);
        });

        await Assert.That(result.selected).IsEqualTo(1);
        await Assert.That(result.remaining).IsEqualTo(0);
    }

    /// <summary>A selected stroke is drawn as an outline while the select mode is active, and as a solid stroke again once it is deselected.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SelectedStrokesAreDrawnHollow()
    {
        var result = InkCanvasPenHarness.Run(static host =>
        {
            var stroke = SelectStroke(host);
            var selected = IsSelected(stroke);
            host.Canvas.EditingMode = InkCanvasEditingMode.Ink;
            return (selected, afterModeChange: IsSelected(stroke));
        });

        await Assert.That(result.selected).IsTrue();
        await Assert.That(result.afterModeChange).IsFalse();
    }

    /// <summary>Reads the flag that makes a stroke be drawn as an outline.</summary>
    /// <param name="stroke">The stroke.</param>
    /// <returns>Whether the stroke is marked as selected.</returns>
    private static bool IsSelected(Stroke stroke) =>
        (bool)typeof(Stroke).GetProperty(nameof(IsSelected), System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!.GetValue(stroke)!;

    /// <summary>Adds a stroke and selects it.</summary>
    /// <param name="host">The harness.</param>
    /// <returns>The stroke.</returns>
    private static Stroke SelectStroke(InkCanvasPenHarness host)
    {
        var stroke = new Stroke(
            new StylusPointCollection(new List<Point> { new(StrokeLeft, StrokeTop), new(StrokeRight, StrokeBottom) }),
            new DrawingAttributes { Width = TipSize, Height = TipSize });
        host.Strokes.Add(stroke);
        host.Canvas.Select([stroke]);
        return stroke;
    }

    /// <summary>Finds an adorner of the canvas by the name of its type.</summary>
    /// <param name="canvas">The canvas, which has been laid out.</param>
    /// <param name="name">The name of the type.</param>
    /// <returns>The adorner, or <see langword="null"/>.</returns>
    private static DependencyObject? FindAdorner(InkCanvas canvas, string name)
    {
        var decorator = (AdornerDecorator)VisualTreeHelper.GetChild(canvas, 0);
        var layer = decorator.AdornerLayer;
        for (var index = 0; index < VisualTreeHelper.GetChildrenCount(layer); index++)
        {
            var child = VisualTreeHelper.GetChild(layer, index);
            if (child.GetType().Name == name)
            {
                return child;
            }
        }

        return null;
    }
}

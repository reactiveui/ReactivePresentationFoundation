// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Presentation.Tests;

/// <summary>Checks retained visual drawing queries without running render callbacks.</summary>
public sealed class VisualTreeHelperDrawingTests
{
    /// <summary>The retained local rectangle.</summary>
    private static readonly Rect Content = new(10, 20, 30, 40);

    /// <summary>Null and empty references follow the canonical query contract.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NullAndEmptyContent()
    {
        await Assert.That(static () => VisualTreeHelper.GetDrawing(null!)).Throws<ArgumentNullException>();
        await Assert.That(VisualTreeHelper.GetDrawing(new DrawingVisual())).IsNull();
        await Assert.That(VisualTreeHelper.GetDrawing(new UIElement())).IsNull();
        await Assert.That(VisualTreeHelper.GetDrawing(new())).IsNull();
        var visual = new DrawingVisual();
        using var context = visual.RenderOpen();
        context.Close();

        await Assert.That(VisualTreeHelper.GetDrawing(visual)).IsNull();
    }

    /// <summary>Drawing nodes are independent while retained resource identities remain shared.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FreshTreeRetainsResourcesAndClip()
    {
        var visual = new DrawingVisual();
        var brush = new SolidColorBrush(Colors.Red);
        var geometry = new RectangleGeometry(Content);
        var clip = new RectangleGeometry(Content);
        using (var context = visual.RenderOpen())
        {
            context.PushClip(clip);
            context.DrawGeometry(brush, null, geometry);
            context.Pop();
        }

        var first = VisualTreeHelper.GetDrawing(visual)!;
        var second = VisualTreeHelper.GetDrawing(visual)!;
        var scope = (DrawingGroup)first.Children[0];
        var leaf = (GeometryDrawing)scope.Children[0];
        await Assert.That(ReferenceEquals(first, second)).IsFalse();
        await Assert.That(ReferenceEquals(scope.ClipGeometry, clip)).IsTrue();
        await Assert.That(ReferenceEquals(leaf.Brush, brush)).IsTrue();
        await Assert.That(ReferenceEquals(leaf.Geometry, geometry)).IsTrue();
        scope.Children.Clear();
        first.Children.Clear();
        await Assert.That(((DrawingGroup)second.Children[0]).Children.Count).IsEqualTo(1);
        await Assert.That(VisualTreeHelper.GetDrawing(visual)!.Bounds).IsEqualTo(Content);
    }

    /// <summary>Hidden and invalidated elements expose previous completed ink without rendering.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task QueryUsesPreviousRetainedContent()
    {
        var element = new RetainedElement();
        await Assert.That(VisualTreeHelper.GetDrawing(element)).IsNull();
        await Assert.That(element.RenderCount).IsEqualTo(0);
        using (DrawingRecorder context = new())
        {
            element.RenderDrawing(context);
        }

        element.InvalidateVisual();
        element.Visibility = Visibility.Hidden;
        var drawing = VisualTreeHelper.GetDrawing(element)!;
        await Assert.That(drawing.Bounds).IsEqualTo(Content);
        await Assert.That(element.RenderCount).IsEqualTo(1);
        element.Visibility = Visibility.Visible;
        await Assert.That(VisualTreeHelper.GetDrawing(element)!.Bounds).IsEqualTo(Content);
        await Assert.That(element.RenderCount).IsEqualTo(1);
    }

    /// <summary>Queries reject access from a different dispatcher thread.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task QueryVerifiesThreadAccess()
    {
        var visual = new DrawingVisual();
        Exception? failure = null;
        Thread worker = new(() =>
        {
            try
            {
                _ = VisualTreeHelper.GetDrawing(visual);
            }
            catch (Exception exception)
            {
                failure = exception;
            }
        });
        worker.Start();
        worker.Join();
        await Assert.That(failure is InvalidOperationException).IsTrue();
    }

    /// <summary>Records callback invocations and a fixed rectangle.</summary>
    private sealed class RetainedElement : UIElement
    {
        /// <summary>Gets the number of render callback invocations.</summary>
        public int RenderCount { get; private set; }

        /// <summary>Records local ink.</summary>
        /// <param name="drawingContext">The recording context.</param>
        protected override void OnRender(DrawingContext drawingContext)
        {
            RenderCount++;
            drawingContext.DrawRectangle(Brushes.Red, null, Content);
        }
    }
}

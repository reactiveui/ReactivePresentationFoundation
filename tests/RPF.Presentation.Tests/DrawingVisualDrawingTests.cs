// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Presentation.Tests;

/// <summary>Checks the public retained drawing query on drawing visuals.</summary>
public sealed class DrawingVisualDrawingTests
{
    /// <summary>The original retained rectangle.</summary>
    private static readonly Rect Original = new(10, 20, 30, 40);

    /// <summary>The replacement retained rectangle.</summary>
    private static readonly Rect Replacement = new(100, 120, 30, 40);

    /// <summary>New and explicitly cleared visuals expose no retained tree.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EmptyDrawingReturnsNull()
    {
        var visual = new DrawingVisual();
        var initial = visual.Drawing;
        using (var context = visual.RenderOpen())
        {
            context.DrawRectangle(Brushes.Red, null, Original);
        }

        visual.RenderOpen().Close();
        await Assert.That(initial).IsNull();
        await Assert.That(visual.Drawing).IsNull();
    }

    /// <summary>Only completed recordings replace the tree, and prior snapshots retain their structure.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OpenTransactionKeepsPreviousCompletedDrawing()
    {
        var visual = new DrawingVisual();
        using (var context = visual.RenderOpen())
        {
            context.DrawRectangle(Brushes.Red, null, Original);
        }

        var completed = visual.Drawing!;
        using var replacement = visual.RenderOpen();
        replacement.DrawRectangle(Brushes.Blue, null, Replacement);
        var whileOpen = visual.Drawing!;
        replacement.Close();
        var replaced = visual.Drawing!;

        await Assert.That(completed.Bounds).IsEqualTo(Original);
        await Assert.That(whileOpen.Bounds).IsEqualTo(Original);
        await Assert.That(replaced.Bounds).IsEqualTo(Replacement);
        await Assert.That(VisualTreeHelper.GetDrawing(visual)!.Bounds).IsEqualTo(replaced.Bounds);
    }

    /// <summary>Fresh nodes isolate edits while brush, pen, geometry, and clip identities remain shared.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SnapshotNodesAreIndependentAndResourcesAreShared()
    {
        var visual = new DrawingVisual();
        var brush = new SolidColorBrush(Colors.Red);
        var pen = new Pen(brush, 0);
        var geometry = new RectangleGeometry(Original);
        var clip = new RectangleGeometry(Original);
        using (var context = visual.RenderOpen())
        {
            context.PushClip(clip);
            context.DrawGeometry(brush, pen, geometry);
            context.Pop();
        }

        var first = visual.Drawing!;
        var second = visual.Drawing!;
        var scope = (DrawingGroup)first.Children[0];
        var leaf = (GeometryDrawing)scope.Children[0];
        var otherScope = (DrawingGroup)second.Children[0];
        var otherLeaf = (GeometryDrawing)otherScope.Children[0];
        var sharesBrush = ReferenceEquals(leaf.Brush, brush);
        leaf.Brush = Brushes.Blue;
        scope.Children.Clear();
        first.Children.Clear();
        brush.Color = Colors.Green;

        await Assert.That(ReferenceEquals(first, second)).IsFalse();
        await Assert.That(ReferenceEquals(scope, otherScope)).IsFalse();
        await Assert.That(ReferenceEquals(leaf, otherLeaf)).IsFalse();
        await Assert.That(ReferenceEquals(scope.ClipGeometry, clip)).IsTrue();
        await Assert.That(sharesBrush).IsTrue();
        await Assert.That(ReferenceEquals(otherLeaf.Brush, brush)).IsTrue();
        await Assert.That(ReferenceEquals(otherLeaf.Pen, pen)).IsTrue();
        await Assert.That(ReferenceEquals(otherLeaf.Geometry, geometry)).IsTrue();
        await Assert.That(((SolidColorBrush)otherLeaf.Brush!).Color).IsEqualTo(Colors.Green);
        await Assert.That(otherScope.Children.Count).IsEqualTo(1);
        await Assert.That(visual.Drawing!.Bounds).IsEqualTo(Original);
    }

    /// <summary>The property enforces its visual owner's dispatcher access.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DrawingVerifiesThreadAccess()
    {
        var visual = new DrawingVisual();
        Exception? failure = null;
        Thread worker = new(() =>
        {
            try
            {
                _ = visual.Drawing;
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
}

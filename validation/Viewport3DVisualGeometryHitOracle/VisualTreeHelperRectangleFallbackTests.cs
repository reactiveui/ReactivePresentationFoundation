// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Presentation.Tests;

/// <summary>Checks fallback traversal when rectangle bounds cannot be safely classified.</summary>
#if NATIVE_WPF
[TUnit.Core.Executors.STAThreadExecutor]
#endif
public sealed class VisualTreeHelperRectangleFallbackTests
{
    /// <summary>The extent of finite test ink.</summary>
    private const int Extent = 5;

    /// <summary>A populated visual cannot be queried from another dispatcher thread.</summary>
    /// <param name="geometry">Whether the query is a geometry.</param>
    /// <returns>A task representing the assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ForeignThreadCannotHitTestPopulatedDrawing(bool geometry)
    {
        const int TimeoutSeconds = 10;
        var root = CreateDrawing();
        var ownerAccess = root.CheckAccess();
        var foreignAccess = true;
        var enteredHitTest = false;
        var filters = 0;
        var hits = 0;
        Exception? failure = null;
        var thread = new Thread(() =>
        {
            try
            {
                foreignAccess = root.CheckAccess();
                var parameters = Parameters(geometry);
                enteredHitTest = true;
                VisualTreeHelper.HitTest(
                    root,
                    _ =>
                    {
                        filters++;
                        return HitTestFilterBehavior.Continue;
                    },
                    _ =>
                    {
                        hits++;
                        return HitTestResultBehavior.Continue;
                    },
                    parameters);
            }
            catch (Exception exception)
            {
                failure = exception;
            }
        }) { IsBackground = true };
        thread.Start();
        var completed = thread.Join(TimeSpan.FromSeconds(TimeoutSeconds));

        await Assert.That(completed).IsTrue();
        await Assert.That(ownerAccess).IsTrue();
        await Assert.That(foreignAccess).IsFalse();
        await Assert.That(enteredHitTest).IsTrue();
        await Assert.That(failure).IsTypeOf<InvalidOperationException>();
        await Assert.That(filters).IsEqualTo(0);
        await Assert.That(hits).IsEqualTo(0);
    }

    /// <summary>Indeterminate local ink prevents the finite drawing from pruning the root.</summary>
    /// <param name="geometry">Whether the query is a geometry.</param>
    /// <returns>A task representing the assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task NonfiniteRectangleStillReachesRootFilter(bool geometry)
    {
        var root = new DrawingVisual();
        using (var drawing = root.RenderOpen())
        {
            drawing.DrawRectangle(Brushes.Red, null, new(0, 0, Extent, Extent));
            drawing.DrawRectangle(Brushes.Red, null, new(0, 0, double.PositiveInfinity, Extent));
        }

        var filters = QueryRootAndStop(root, geometry);
        await Assert.That(filters).IsEqualTo(1);
    }

    /// <summary>Indeterminate descendant placement prevents the finite root drawing from pruning traversal.</summary>
    /// <param name="geometry">Whether the query is a geometry.</param>
    /// <returns>A task representing the assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task NonfiniteChildOffsetStillReachesRootFilter(bool geometry)
    {
        var root = CreateDrawing();
        var child = CreateDrawing();
        child.Offset = new(double.PositiveInfinity, 0);
        _ = root.Children.Add(child);

        var filters = QueryRootAndStop(root, geometry);
        await Assert.That(filters).IsEqualTo(1);
    }

    /// <summary>Creates a finite populated drawing.</summary>
    /// <returns>The drawing visual.</returns>
    private static DrawingVisual CreateDrawing()
    {
        var visual = new DrawingVisual();
        using var drawing = visual.RenderOpen();
        drawing.DrawRectangle(Brushes.Red, null, new(0, 0, Extent, Extent));
        return visual;
    }

    /// <summary>Queries a position far outside the finite local drawing and stops at the root.</summary>
    /// <param name="root">The drawing queried.</param>
    /// <param name="geometry">Whether to use a geometry.</param>
    /// <returns>The number of filter callbacks.</returns>
    private static int QueryRootAndStop(DrawingVisual root, bool geometry)
    {
        var filters = 0;
        VisualTreeHelper.HitTest(
            root,
            _ =>
            {
                filters++;
                return HitTestFilterBehavior.Stop;
            },
            static _ => HitTestResultBehavior.Continue,
            Parameters(geometry));
        return filters;
    }

    /// <summary>Creates query parameters on the caller's dispatcher thread.</summary>
    /// <param name="geometry">Whether to use a geometry.</param>
    /// <returns>The parameters.</returns>
    private static HitTestParameters Parameters(bool geometry)
    {
        const int Coordinate = 50;
        return geometry
            ? new GeometryHitTestParameters(new RectangleGeometry(new Rect(Coordinate, 1, 1, 1)))
            : new PointHitTestParameters(new Point(Coordinate, 1));
    }
}

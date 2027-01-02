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

    /// <summary>A positive infinite child offset expands the bounds past the finite drawing.</summary>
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

    /// <summary>Checks a raw inner union and the bounds it contributes through a parent.</summary>
    /// <param name="nested">Whether the union is measured through its parent.</param>
    /// <param name="clipped">Whether the nested branch is clipped.</param>
    /// <param name="geometry">Whether the query is a geometry.</param>
    /// <param name="expectedFilters">The expected number of filter callbacks.</param>
    /// <returns>A task representing the assertions.</returns>
    [Test]
    [Arguments(false, false, false, 0)]
    [Arguments(false, false, true, 0)]
    [Arguments(true, false, false, 1)]
    [Arguments(true, false, true, 0)]
    [Arguments(true, true, false, 0)]
    [Arguments(true, true, true, 0)]
    public async Task IndeterminateInnerUnionNormalizesOnlyAfterPlacement(bool nested, bool clipped, bool geometry, int expectedFilters)
    {
        var branch = new ContainerVisual();
        var first = CreateDrawing();
        var second = CreateDrawing();
        first.Offset = new(double.PositiveInfinity, 0);
        second.Offset = first.Offset;
        _ = branch.Children.Add(first);
        _ = branch.Children.Add(second);

        if (clipped)
        {
            var clip = new RectangleGeometry(new Rect(0, 0, Extent, Extent));
            clip.Freeze();
            branch.Clip = clip;
        }

        var root = new ContainerVisual();
        _ = root.Children.Add(branch);
        var filters = QueryRootAndStop(nested ? root : branch, geometry);
        await Assert.That(filters).IsEqualTo(expectedFilters);
    }

    /// <summary>Checks that the first infinite child can determine the result of a later union.</summary>
    /// <param name="negativeFirst">Whether the negative-infinity child precedes the two positive-infinity children.</param>
    /// <param name="expectedFilters">The expected number of filter callbacks.</param>
    /// <returns>A task representing the assertions.</returns>
    [Test]
    [Arguments(false, 0)]
    [Arguments(true, 1)]
    public async Task InfiniteChildUnionUsesDeclaredOrder(bool negativeFirst, int expectedFilters)
    {
        var root = new ContainerVisual();
        var positive = CreateDrawing();
        var secondPositive = CreateDrawing();
        var negative = CreateDrawing();
        positive.Offset = new(double.PositiveInfinity, 0);
        secondPositive.Offset = positive.Offset;
        negative.Offset = new(double.NegativeInfinity, 0);
        _ = root.Children.Add(negativeFirst ? negative : positive);
        _ = root.Children.Add(secondPositive);
        _ = root.Children.Add(negativeFirst ? positive : negative);

        var filters = QueryRootAndStop(root, geometry: false);
        await Assert.That(filters).IsEqualTo(expectedFilters);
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
    /// <param name="root">The visual queried.</param>
    /// <param name="geometry">Whether to use a geometry.</param>
    /// <returns>The number of filter callbacks.</returns>
    private static int QueryRootAndStop(Visual root, bool geometry)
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

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Presentation.Tests;

/// <summary>Checks hit-test filtering for indeterminate visual offsets.</summary>
#if NATIVE_WPF
[TUnit.Core.Executors.STAThreadExecutor]
#endif
public sealed class VisualTreeHelperNaNOffsetBoundsTests
{
    /// <summary>The extent of finite ink.</summary>
    private const int Extent = 5;

    /// <summary>A query position outside finite ink.</summary>
    private const int Coordinate = 50;

    /// <summary>A finite coordinate and offset that overflow when added.</summary>
    private const double LargeCoordinate = 1e308;

    /// <summary>A finite extent that retains finite edges before translation.</summary>
    private const double LargeExtent = 1e307;

    /// <summary>A finite origin and extent whose translated far edge can overflow.</summary>
    private const double FarEdgeOrigin = 8e307;

    /// <summary>A finite offset leaving the translated origin finite.</summary>
    private const double FarEdgeOffset = 4e307;

#if NATIVE_WPF
    /// <summary>Indeterminate drawing coordinates normalize subtree bounds before filtering.</summary>
    /// <param name="geometry">Whether the query is a geometry.</param>
    /// <param name="expectedFilters">The expected number of root filter callbacks.</param>
    /// <returns>A task representing the assertions.</returns>
    [Test]
    [Arguments(false, 1)]
    [Arguments(true, 0)]
    public async Task NaNDrawingCoordinateFilters(bool geometry, int expectedFilters)
    {
        var root = new DrawingVisual();
        using (var drawing = root.RenderOpen())
        {
            drawing.DrawRectangle(Brushes.Red, null, new(double.NaN, 0, Extent, Extent));
        }

        await Assert.That(Query(root, geometry)).IsEqualTo(expectedFilters);
    }
#endif

    /// <summary>A populated child with a NaN offset normalizes the root subtree bounds.</summary>
    /// <param name="geometry">Whether the query is a geometry.</param>
    /// <param name="expectedFilters">The expected number of root filter callbacks.</param>
    /// <returns>A task representing the assertions.</returns>
    [Test]
    [Arguments(false, 1)]
    [Arguments(true, 0)]
    public async Task NaNChildOffsetFilters(bool geometry, int expectedFilters)
    {
        var root = CreateDrawing();
        var child = CreateDrawing();
        child.Offset = new(double.NaN, 0);
        _ = root.Children.Add(child);

        await Assert.That(Query(root, geometry)).IsEqualTo(expectedFilters);
    }

    /// <summary>Normalized descendant bounds prune geometry even over the root's own ink.</summary>
    /// <param name="geometry">Whether the query is a geometry.</param>
    /// <param name="expectedFilters">The expected number of root filter callbacks.</param>
    /// <returns>A task representing the assertions.</returns>
    [Test]
    [Arguments(false, 1)]
    [Arguments(true, 0)]
    public async Task NaNChildOffsetFiltersInsideRootInk(bool geometry, int expectedFilters)
    {
        var root = CreateDrawing();
        var child = CreateDrawing();
        child.Offset = new(double.NaN, 0);
        _ = root.Children.Add(child);

        await Assert.That(Query(root, geometry, 1)).IsEqualTo(expectedFilters);
    }

    /// <summary>Both offset components can be indeterminate under an empty container.</summary>
    /// <param name="geometry">Whether the query is a geometry.</param>
    /// <param name="expectedFilters">The expected number of root filter callbacks.</param>
    /// <returns>A task representing the assertions.</returns>
    [Test]
    [Arguments(false, 1)]
    [Arguments(true, 0)]
    public async Task NaNChildOffsetUnderEmptyContainerFilters(bool geometry, int expectedFilters)
    {
        var root = new ContainerVisual();
        var child = CreateDrawing();
        child.Offset = new(double.NaN, double.NaN);
        _ = root.Children.Add(child);

        await Assert.That(Query(root, geometry, 1)).IsEqualTo(expectedFilters);
    }

    /// <summary>Changing a child's offset invalidates previously computed subtree bounds.</summary>
    /// <param name="geometry">Whether the query is a geometry.</param>
    /// <param name="indeterminateFilters">The expected root filter count with a NaN offset.</param>
    /// <returns>A task representing the assertions.</returns>
    [Test]
    [Arguments(false, 1)]
    [Arguments(true, 0)]
    public async Task ChildOffsetMutationRefreshesBounds(bool geometry, int indeterminateFilters)
    {
        var root = CreateDrawing();
        var child = CreateDrawing();
        _ = root.Children.Add(child);
        var initial = Query(root, geometry, 1);
        child.Offset = new(double.NaN, 0);
        var indeterminate = Query(root, geometry, 1);
        child.Offset = new(0, 0);
        var restored = Query(root, geometry, 1);

        await Assert.That(initial).IsEqualTo(1);
        await Assert.That(indeterminate).IsEqualTo(indeterminateFilters);
        await Assert.That(restored).IsEqualTo(1);
    }

    /// <summary>Finite siblings preserve normalized nested bounds in either declaration order.</summary>
    /// <param name="nanFirst">Whether the indeterminate branch is the first declared child.</param>
    /// <param name="geometry">Whether the query is a geometry.</param>
    /// <param name="expectedFilters">The expected number of root filter callbacks.</param>
    /// <returns>A task representing the assertions.</returns>
    [Test]
    [Arguments(false, false, 1)]
    [Arguments(false, true, 0)]
    [Arguments(true, false, 1)]
    [Arguments(true, true, 0)]
    public async Task NestedNaNOffsetWithFiniteSiblingsFilters(bool nanFirst, bool geometry, int expectedFilters)
    {
        var root = CreateDrawing();
        var branch = new ContainerVisual { Offset = new(Extent, Extent) };
        var indeterminate = CreateDrawing();
        indeterminate.Offset = new(0, double.NaN);
        _ = branch.Children.Add(indeterminate);
        var sibling = CreateDrawing();
        sibling.Offset = new(Extent, 0);
        _ = root.Children.Add(nanFirst ? branch : sibling);
        _ = root.Children.Add(nanFirst ? sibling : branch);

        await Assert.That(Query(root, geometry)).IsEqualTo(expectedFilters);
    }

    /// <summary>An empty child has no bounds to contaminate with its indeterminate offset.</summary>
    /// <param name="geometry">Whether the query is a geometry.</param>
    /// <returns>A task representing the assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task EmptyChildWithNaNOffsetDoesNotExpandParent(bool geometry)
    {
        var root = CreateDrawing();
        var child = new DrawingVisual { Offset = new(double.NaN, 0) };
        _ = root.Children.Add(child);

        await Assert.That(Query(root, geometry)).IsEqualTo(0);
    }

    /// <summary>The root is queried in its own inner coordinate space.</summary>
    /// <param name="geometry">Whether the query is a geometry.</param>
    /// <returns>A task representing the assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task NaNRootOffsetDoesNotExpandInnerBounds(bool geometry)
    {
        var root = CreateDrawing();
        root.Offset = new(double.NaN, double.NaN);

        await Assert.That(Query(root, geometry)).IsEqualTo(0);
    }

    /// <summary>Infinite offsets retain their separately observed filtering behavior.</summary>
    /// <param name="offset">The child's horizontal offset.</param>
    /// <param name="geometry">Whether the query is a geometry.</param>
    /// <param name="expectedFilters">The expected number of root filter callbacks.</param>
    /// <returns>A task representing the assertions.</returns>
    [Test]
    [Arguments(double.NegativeInfinity, false, 1)]
    [Arguments(double.PositiveInfinity, false, 1)]
    [Arguments(double.PositiveInfinity, true, 1)]
#if NATIVE_WPF
    [Arguments(double.NegativeInfinity, true, 0)]
#endif
    public async Task InfiniteChildOffsetFilters(double offset, bool geometry, int expectedFilters)
    {
        var root = CreateDrawing();
        var child = CreateDrawing();
        child.Offset = new(offset, 0);
        _ = root.Children.Add(child);

        await Assert.That(Query(root, geometry)).IsEqualTo(expectedFilters);
    }

    /// <summary>Overflowing child placement affects filtering over the root's finite ink.</summary>
    /// <param name="vertical">Whether the overflow is vertical.</param>
    /// <param name="negative">Whether the coordinate and offset are negative.</param>
    /// <param name="geometry">Whether the query is a geometry.</param>
    /// <param name="farEdge">Whether only the translated far edge overflows.</param>
    /// <param name="expected">The expected number of root filters and hits.</param>
    /// <returns>A task representing the assertions.</returns>
    [Test]
    [Arguments(false, false, false, false, 1)]
    [Arguments(false, false, true, false, 1)]
    [Arguments(true, false, false, false, 1)]
    [Arguments(true, false, true, false, 1)]
    [Arguments(false, true, false, false, 1)]
    [Arguments(true, true, false, false, 1)]
    [Arguments(false, false, false, true, 1)]
    [Arguments(false, false, true, true, 1)]
    [Arguments(true, false, false, true, 1)]
    [Arguments(true, false, true, true, 1)]
#if NATIVE_WPF
    [Arguments(false, true, true, false, 0)]
    [Arguments(true, true, true, false, 0)]
#endif
    public async Task FiniteChildPlacementOverflowFiltersRootHit(bool vertical, bool negative, bool geometry, bool farEdge, int expected)
    {
        var root = CreateDrawing();
        var child = new DrawingVisual();
        var position = negative ? -LargeCoordinate : LargeCoordinate;
        position = farEdge ? FarEdgeOrigin : position;
        var extent = farEdge ? FarEdgeOrigin : LargeExtent;
        var offset = farEdge ? FarEdgeOffset : position;
        using (var drawing = child.RenderOpen())
        {
            drawing.DrawRectangle(Brushes.Red, null, vertical ? new(0, position, Extent, extent) : new(position, 0, extent, Extent));
        }

        child.Offset = vertical ? new(0, offset) : new(offset, 0);
        _ = root.Children.Add(child);
        var filters = 0;
        var hits = 0;
        DependencyObject? hitVisual = null;
        HitTestParameters parameters = geometry
            ? new GeometryHitTestParameters(new RectangleGeometry(new Rect(1, 1, 1, 1)))
            : new PointHitTestParameters(new Point(1, 1));
        VisualTreeHelper.HitTest(
            root,
            _ =>
            {
                filters++;
                return HitTestFilterBehavior.ContinueSkipChildren;
            },
            hit =>
            {
                hits++;
                hitVisual = hit.VisualHit;
                return HitTestResultBehavior.Continue;
            },
            parameters);

        await Assert.That(filters).IsEqualTo(expected);
        await Assert.That(hits).IsEqualTo(expected);
        if (expected == 0)
        {
            await Assert.That(hitVisual).IsNull();
        }
        else
        {
            await Assert.That(hitVisual).IsSameReferenceAs(root);
        }
    }

    /// <summary>Creates finite retained ink.</summary>
    /// <returns>A populated visual.</returns>
    private static DrawingVisual CreateDrawing()
    {
        var visual = new DrawingVisual();
        using var drawing = visual.RenderOpen();
        drawing.DrawRectangle(Brushes.Red, null, new(0, 0, Extent, Extent));
        return visual;
    }

    /// <summary>Queries outside finite ink and stops at the root filter.</summary>
    /// <param name="root">The visual to query.</param>
    /// <param name="geometry">Whether the query is a geometry.</param>
    /// <param name="coordinate">The horizontal query coordinate.</param>
    /// <returns>The number of root filter invocations.</returns>
    private static int Query(Visual root, bool geometry, int coordinate = Coordinate)
    {
        var filters = 0;
        HitTestParameters parameters = geometry
            ? new GeometryHitTestParameters(new RectangleGeometry(new Rect(coordinate, 1, 1, 1)))
            : new PointHitTestParameters(new Point(coordinate, 1));
        VisualTreeHelper.HitTest(
            root,
            _ =>
            {
                filters++;
                return HitTestFilterBehavior.Stop;
            },
            static _ => HitTestResultBehavior.Continue,
            parameters);
        return filters;
    }
}

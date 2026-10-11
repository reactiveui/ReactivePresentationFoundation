// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Presentation.Tests;

/// <summary>Checks ancestor filtering for frozen general and non-finite child transforms.</summary>
#if NATIVE_WPF
[TUnit.Core.Executors.STAThreadExecutor]
#endif
public sealed class VisualTreeHelperFrozenTransformEdgeTests
{
    /// <summary>A general matrix transforms clipped local bounds before the visual offset.</summary>
    /// <param name="geometry">Whether the query uses geometry.</param>
    /// <returns>A task representing the assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task GeneralTransformFollowsClipAndPrecedesOffset(bool geometry)
    {
        const int Width = 4;
        const int ClipWidth = 2;
        const int Translation = 10;
        const int OffsetX = 20;
        const int OffsetY = 30;
        const double InsideX = 29.5;
        const double InsideY = 42.5;
        const double OutsideX = 32.5;
        const int OutsideY = 41;
        var root = new ContainerVisual();
        var child = CreateDrawing(new(0, 0, Width, ClipWidth));
        var transform = new MatrixTransform(new Matrix(1, 1, -1, 1, Translation, Translation));
        transform.Freeze();
        var clip = new RectangleGeometry(new Rect(0, 0, ClipWidth, 1));
        clip.Freeze();
        child.Transform = transform;
        child.Clip = clip;
        child.Offset = new(OffsetX, OffsetY);
        _ = root.Children.Add(child);

        await Assert.That(Query(root, geometry, new(InsideX, InsideY))).IsEqualTo(1);
        await Assert.That(Query(root, geometry, new(OutsideX, OutsideY))).IsEqualTo(0);
    }

    /// <summary>A NaN transform normalizes parent bounds after a finite sibling union.</summary>
    /// <param name="geometry">Whether the query uses geometry.</param>
    /// <param name="expected">The expected root filter count.</param>
    /// <returns>A task representing the assertions.</returns>
    [Test]
    [Arguments(false, 1)]
    [Arguments(true, 0)]
    public async Task NaNTransformNormalizesBounds(bool geometry, int expected)
    {
        const int Extent = 4;
        var root = CreateDrawing(new(0, 0, Extent, Extent));
        var child = CreateDrawing(new(0, 0, Extent, Extent));
        var transform = new MatrixTransform(new Matrix(double.NaN, 0, 0, 1, 0, 0));
        transform.Freeze();
        child.Transform = transform;
        _ = root.Children.Add(child);

        await Assert.That(Query(root, geometry, new(1, 1))).IsEqualTo(expected);
    }

    /// <summary>Transform overflow preserves rejection on the finite axis.</summary>
    /// <param name="geometry">Whether the query uses geometry.</param>
    /// <param name="y">The query's vertical position.</param>
    /// <param name="expectedFilters">The expected number of root filter callbacks.</param>
    /// <returns>A task representing the assertions.</returns>
    [Test]
    [Arguments(false, 1, 1)]
    [Arguments(true, 1, 1)]
    [Arguments(false, 10, 0)]
    [Arguments(true, 10, 0)]
    public async Task FiniteTransformOverflowRetainsVerticalBounds(bool geometry, int y, int expectedFilters)
    {
        const int Extent = 4;
        const int Origin = 2;
        const double Scale = 1e308;
        var root = CreateDrawing(new(0, 0, Extent, Extent));
        var child = CreateDrawing(new(Origin, 0, Extent, Extent));
        var transform = new MatrixTransform(new Matrix(Scale, 0, 0, 1, 0, 0));
        transform.Freeze();
        child.Transform = transform;
        _ = root.Children.Add(child);

        await Assert.That(Query(root, geometry, new(1, y))).IsEqualTo(expectedFilters);
    }

    /// <summary>Creates a retained rectangle visual.</summary>
    /// <param name="rect">The drawing rectangle.</param>
    /// <returns>The visual.</returns>
    private static DrawingVisual CreateDrawing(Rect rect)
    {
        var visual = new DrawingVisual();
        using var context = visual.RenderOpen();
        context.DrawRectangle(Brushes.Red, null, rect);
        return visual;
    }

    /// <summary>Counts root filters without traversing into the children.</summary>
    /// <param name="root">The query root.</param>
    /// <param name="geometry">Whether the query uses geometry.</param>
    /// <param name="point">The root-local query point.</param>
    /// <returns>The number of filter callbacks.</returns>
    private static int Query(Visual root, bool geometry, Point point)
    {
        const double QueryExtent = 0.1;
        var filters = 0;
        HitTestParameters parameters = geometry
            ? new GeometryHitTestParameters(new RectangleGeometry(new Rect(point.X, point.Y, QueryExtent, QueryExtent)))
            : new PointHitTestParameters(point);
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

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Presentation.Tests;

/// <summary>Checks root filtering for retained rectangular clips.</summary>
#if NATIVE_WPF
[TUnit.Core.Executors.STAThreadExecutor]
#endif
public sealed class VisualTreeHelperFrozenClipRootTests
{
    /// <summary>A child's local clip is applied before the child offset places its bounds.</summary>
    /// <param name="geometry">Whether to query geometry instead of a point.</param>
    /// <param name="explicitIdentity">Whether the clip has an explicit frozen identity transform.</param>
    /// <returns>A task representing the assertions.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(false, true)]
    [Arguments(true, false)]
    [Arguments(true, true)]
    public async Task FrozenChildClipUsesLocalSpaceBeforeOffset(bool geometry, bool explicitIdentity)
    {
        const int OffsetX = 20;
        const int ClipLeft = 2;
        const int ClipWidth = 2;
        const int MissLocalX = 7;
        var root = new ContainerVisual();
        var child = CreateDrawing();
        var clip = new RectangleGeometry(new Rect(ClipLeft, 0, ClipWidth, ClipWidth));
        if (explicitIdentity)
        {
            var identity = new MatrixTransform(Matrix.Identity);
            identity.Freeze();
            clip.Transform = identity;
        }

        clip.Freeze();
        child.Clip = clip;
        child.Offset = new(OffsetX, 0);
        _ = root.Children.Add(child);

        var (inside, insideHits) = Query(root, geometry, new(OffsetX + ClipLeft + 1, 1));
        var (outside, outsideHits) = Query(root, geometry, new(OffsetX + MissLocalX, 1));

        await Assert.That(clip.IsFrozen).IsTrue();
        await Assert.That(inside.Count).IsEqualTo(1);
        await Assert.That(inside[0]).IsSameReferenceAs(root);
        await Assert.That(insideHits).IsEqualTo(0);
        await Assert.That(outside.Count).IsEqualTo(0);
        await Assert.That(outsideHits).IsEqualTo(0);
    }

    /// <summary>Disjoint child content and clip yield empty ancestor hit bounds.</summary>
    /// <param name="geometry">Whether to query geometry instead of a point.</param>
    /// <returns>A task representing the assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task DisjointFrozenChildClipExcludesRoot(bool geometry)
    {
        const int ClipX = 20;
        const int ClipSize = 2;
        var root = new ContainerVisual();
        var child = CreateDrawing();
        var clip = new RectangleGeometry(new Rect(ClipX, 0, ClipSize, ClipSize));
        clip.Freeze();
        child.Clip = clip;
        _ = root.Children.Add(child);

        var (filters, hits) = Query(root, geometry, new(1, 1));
        await Assert.That(filters.Count).IsEqualTo(0);
        await Assert.That(hits).IsEqualTo(0);
    }

    /// <summary>Intersecting normalized NaN bounds with a frozen child clip yields empty bounds.</summary>
    /// <param name="geometry">Whether to query geometry instead of a point.</param>
    /// <returns>A task representing the assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task FrozenChildClipExcludesIndeterminateSubtree(bool geometry)
    {
        const int ClipSize = 4;
        var root = new ContainerVisual();
        var clip = new RectangleGeometry(new Rect(0, 0, ClipSize, ClipSize));
        clip.Freeze();
        var branch = new ContainerVisual { Clip = clip };
        var drawing = CreateDrawing();
        drawing.Offset = new(double.NaN, 0);
        _ = branch.Children.Add(drawing);
        _ = root.Children.Add(branch);

        var (indeterminateFilters, indeterminateHits) = Query(root, geometry, new(1, 1));
        drawing.Offset = new(0, 0);
        var (finiteFilters, finiteHits) = Query(root, geometry, new(1, 1));

        await Assert.That(indeterminateFilters.Count).IsEqualTo(0);
        await Assert.That(indeterminateHits).IsEqualTo(0);
        await Assert.That(finiteFilters.Count).IsEqualTo(1);
        await Assert.That(finiteFilters[0]).IsSameReferenceAs(root);
        await Assert.That(finiteHits).IsEqualTo(0);
    }

    /// <summary>Replacing a frozen child clip changes the root bounds on the next query.</summary>
    /// <param name="geometry">Whether to query geometry instead of a point.</param>
    /// <returns>A task representing the assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ReplacingFrozenChildClipUpdatesNextQuery(bool geometry)
    {
        const int InitialExtent = 2;
        const int ExpandedExtent = 10;
        const int QueryX = 7;
        var root = new ContainerVisual();
        var child = CreateDrawing();
        var initial = new RectangleGeometry(new Rect(0, 0, InitialExtent, InitialExtent));
        initial.Freeze();
        child.Clip = initial;
        _ = root.Children.Add(child);

        var (before, beforeHits) = Query(root, geometry, new(QueryX, 1));
        var expanded = new RectangleGeometry(new Rect(0, 0, ExpandedExtent, ExpandedExtent));
        expanded.Freeze();
        child.Clip = expanded;
        var (after, afterHits) = Query(root, geometry, new(QueryX, 1));

        await Assert.That(before.Count).IsEqualTo(0);
        await Assert.That(beforeHits).IsEqualTo(0);
        await Assert.That(after.Count).IsEqualTo(1);
        await Assert.That(after[0]).IsSameReferenceAs(root);
        await Assert.That(afterHits).IsEqualTo(0);
    }

    /// <summary>Touching a clipped descendant's bounds still reaches its ancestor filter.</summary>
    /// <param name="geometry">Whether to query geometry instead of a point.</param>
    /// <returns>A task representing the assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ChildClipBoundaryReachesRoot(bool geometry)
    {
        const int OffsetX = 20;
        const int ClipSize = 4;
        var root = new ContainerVisual();
        var child = CreateDrawing();
        var clip = new RectangleGeometry(new Rect(0, 0, ClipSize, ClipSize));
        clip.Freeze();
        child.Clip = clip;
        child.Offset = new(OffsetX, 0);
        _ = root.Children.Add(child);

        var (filters, hits) = Query(root, geometry, new(OffsetX + ClipSize, 1));
        await Assert.That(filters.Count).IsEqualTo(1);
        await Assert.That(filters[0]).IsSameReferenceAs(root);
        await Assert.That(hits).IsEqualTo(0);
    }

    /// <summary>A root's own clip excludes the query before its filter runs.</summary>
    /// <param name="geometry">Whether to query geometry instead of a point.</param>
    /// <returns>A task representing the assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task FrozenRootClipExcludesOutsideQuery(bool geometry)
    {
        const int ClipSize = 2;
        const int OutsideX = 7;
        var root = CreateDrawing();
        var clip = new RectangleGeometry(new Rect(0, 0, ClipSize, ClipSize));
        clip.Freeze();
        root.Clip = clip;

        var (inside, insideHits) = Query(root, geometry, new(1, 1));
        var (outside, outsideHits) = Query(root, geometry, new(OutsideX, 1));
        await Assert.That(inside.Count).IsEqualTo(1);
        await Assert.That(inside[0]).IsSameReferenceAs(root);
        await Assert.That(insideHits).IsEqualTo(0);
        await Assert.That(outside.Count).IsEqualTo(0);
        await Assert.That(outsideHits).IsEqualTo(0);
    }

    /// <summary>Unrecognized clips and visual transforms cannot hide a populated child.</summary>
    /// <param name="kind">The mutable clip, transformed clip, nonrectangle clip, or visual transform.</param>
    /// <param name="geometry">Whether to query geometry instead of a point.</param>
    /// <returns>A task representing the assertions.</returns>
    [Test]
    [Arguments(0, false)]
    [Arguments(0, true)]
    [Arguments(1, false)]
    [Arguments(1, true)]
    [Arguments(2, false)]
    [Arguments(2, true)]
    [Arguments(3, false)]
    [Arguments(3, true)]
    public async Task UnsupportedResourceDoesNotPruneRoot(int kind, bool geometry)
    {
        const int TransformedClip = 1;
        const int EllipseClip = 2;
        const int VisualTransform = 3;
        const int Translation = 5;
        const int Extent = 4;
        const int Scale = 2;
        const int Center = 2;
        var root = new ContainerVisual();
        var child = CreateDrawing();
        Point point = new(1, 1);
        if (kind == EllipseClip)
        {
            var ellipse = new EllipseGeometry(new Rect(0, 0, Extent, Extent));
            ellipse.Freeze();
            child.Clip = ellipse;
            point = new(Center, Center);
        }
        else if (kind == VisualTransform)
        {
            var scale = new MatrixTransform(new Matrix(Scale, 0, 0, Scale, 0, 0));
            scale.Freeze();
            child.Transform = scale;
            point = new(Translation, 1);
        }
        else
        {
            var clip = new RectangleGeometry(new Rect(0, 0, Extent, Extent));
            if (kind == TransformedClip)
            {
                clip.Transform = new MatrixTransform(new Matrix(1, 0, 0, 1, Translation, 0));
                clip.Freeze();
                point = new(Translation + 1, 1);
            }

            child.Clip = clip;
        }

        _ = root.Children.Add(child);
        var (filters, hits) = Query(root, geometry, point);
        await Assert.That(filters.Count).IsEqualTo(1);
        await Assert.That(filters[0]).IsSameReferenceAs(root);
        await Assert.That(hits).IsEqualTo(0);
    }

    /// <summary>Creates a visual with a filled rectangle.</summary>
    /// <returns>The populated drawing.</returns>
    private static DrawingVisual CreateDrawing()
    {
        const int Extent = 10;
        var visual = new DrawingVisual();
        using var context = visual.RenderOpen();
        context.DrawRectangle(Brushes.Red, null, new(0, 0, Extent, Extent));
        return visual;
    }

    /// <summary>Records root filter calls and stops before any descendants are visited.</summary>
    /// <param name="root">The query root.</param>
    /// <param name="geometry">Whether to use a geometry query.</param>
    /// <param name="point">The query position.</param>
    /// <returns>The filter calls and result count.</returns>
    private static (List<DependencyObject> Filters, int Hits) Query(Visual root, bool geometry, Point point)
    {
        const double QueryExtent = 0.25;
        List<DependencyObject> filters = [];
        var hits = 0;
        HitTestParameters parameters = geometry
            ? new GeometryHitTestParameters(new RectangleGeometry(new Rect(point.X, point.Y, QueryExtent, QueryExtent)))
            : new PointHitTestParameters(point);
        VisualTreeHelper.HitTest(
            root,
            visual =>
            {
                filters.Add(visual);
                return HitTestFilterBehavior.Stop;
            },
            _ =>
            {
                hits++;
                return HitTestResultBehavior.Continue;
            },
            parameters);
        return (filters, hits);
    }
}

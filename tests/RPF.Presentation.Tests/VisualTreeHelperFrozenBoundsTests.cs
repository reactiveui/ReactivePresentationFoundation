// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Presentation.Tests;

/// <summary>Checks hit-test traversal through frozen matrix and rectangle clip resources.</summary>
#if NATIVE_WPF
[TUnit.Core.Executors.STAThreadExecutor]
#endif
public sealed class VisualTreeHelperFrozenBoundsTests
{
    /// <summary>Clip, matrix, and offset place descendant bounds before the parent filter.</summary>
    /// <param name="negativeScale">Whether the x scale is negative.</param>
    /// <param name="geometry">Whether the query is a geometry instead of a point.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(false, true)]
    [Arguments(true, false)]
    [Arguments(true, true)]
    public async Task FrozenChildClipPrecedesMatrixAndOffset(bool negativeScale, bool geometry)
    {
        const int OffsetX = 20;
        const int OffsetY = 30;
        const int ScaleX = 2;
        const int ScaleY = 3;
        const int TranslateX = 5;
        const int TranslateY = 7;
        const int ScaleHitX = 26;
        const int ScaleHitY = 38;
        const int ScaleMissX = 34;
        const int NegativeHitX = 23;
        const int NegativeMissX = 16;
        const int ExpectedFilters = 2;
        Matrix matrix = new(negativeScale ? -ScaleX : ScaleX, 0, 0, ScaleY, TranslateX, TranslateY);
        var transform = new MatrixTransform(matrix);
        transform.Freeze();
        var clip = CreateFrozenClip();
        var child = CreateDrawing();
        child.Transform = transform;
        child.Clip = clip;
        child.Offset = new(OffsetX, OffsetY);
        var root = new ContainerVisual { Opacity = 0 };
        child.OpacityMask = Brushes.Transparent;
        _ = root.Children.Add(child);

        Point hitPoint = negativeScale ? new(NegativeHitX, ScaleHitY) : new(ScaleHitX, ScaleHitY);
        Point missPoint = negativeScale ? new(NegativeMissX, ScaleHitY) : new(ScaleMissX, ScaleHitY);
        var (filters, hits) = Query(root, geometry, hitPoint);
        var (missFilters, missHits) = Query(root, geometry, missPoint);

        await Assert.That(transform.IsFrozen).IsTrue();
        await Assert.That(clip.IsFrozen).IsTrue();
        await Assert.That(filters.Count).IsEqualTo(ExpectedFilters);
        await Assert.That(filters[0]).IsSameReferenceAs(root);
        await Assert.That(filters[1]).IsSameReferenceAs(child);
        await Assert.That(hits.Count).IsEqualTo(1);
        await Assert.That(hits[0].VisualHit).IsSameReferenceAs(child);
        await Assert.That(missFilters.Count).IsEqualTo(0);
        await Assert.That(missHits.Count).IsEqualTo(0);
    }

    /// <summary>A root clip is applied in local query coordinates before its filter.</summary>
    /// <param name="geometry">Whether the query is a geometry instead of a point.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task FrozenRootClipUsesRootLocalCoordinates(bool geometry)
    {
        const int MissX = 8;
        const int OffsetX = 20;
        const int OffsetY = 30;
        const int Scale = 2;
        var root = CreateDrawing();
        var transform = new MatrixTransform(new Matrix(Scale, 0, 0, Scale, 0, 0));
        transform.Freeze();
        root.Transform = transform;
        root.Offset = new(OffsetX, OffsetY);
        root.Clip = CreateFrozenClip();

        var (filters, hits) = Query(root, geometry, new(1, 1));
        var (missFilters, missHits) = Query(root, geometry, new(MissX, 1));
        await Assert.That(filters.Count).IsEqualTo(1);
        await Assert.That(filters[0]).IsSameReferenceAs(root);
        await Assert.That(hits.Count).IsEqualTo(1);
        await Assert.That(hits[0].VisualHit).IsSameReferenceAs(root);
        await Assert.That(missFilters.Count).IsEqualTo(0);
        await Assert.That(missHits.Count).IsEqualTo(0);
    }

    /// <summary>Replacing a frozen child resource updates ancestor bounds for the next query.</summary>
    /// <param name="geometry">Whether the query is a geometry instead of a point.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ReplacingFrozenChildTransformUpdatesNextQuery(bool geometry)
    {
        const int TranslationX = 20;
        const int QueryX = 21;
        const int ExpectedFilters = 2;
        var root = new ContainerVisual();
        var child = CreateDrawing();
        var initial = new MatrixTransform(Matrix.Identity);
        initial.Freeze();
        child.Transform = initial;
        _ = root.Children.Add(child);

        var (beforeFilters, beforeHits) = Query(root, geometry, new(QueryX, 1));
        var replacement = new MatrixTransform(new Matrix(1, 0, 0, 1, TranslationX, 0));
        replacement.Freeze();
        child.Transform = replacement;
        var (afterFilters, afterHits) = Query(root, geometry, new(QueryX, 1));
        await Assert.That(beforeFilters.Count).IsEqualTo(0);
        await Assert.That(beforeHits.Count).IsEqualTo(0);
        await Assert.That(afterFilters.Count).IsEqualTo(ExpectedFilters);
        await Assert.That(afterFilters[0]).IsSameReferenceAs(root);
        await Assert.That(afterFilters[1]).IsSameReferenceAs(child);
        await Assert.That(afterHits.Count).IsEqualTo(1);
        await Assert.That(afterHits[0].VisualHit).IsSameReferenceAs(child);
    }

    /// <summary>Unrecognized mutable and derived resources remain reachable.</summary>
    /// <param name="kind">The unsupported clip, transform, or derived visual case.</param>
    /// <param name="geometry">Whether the query is a geometry instead of a point.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(0, false)]
    [Arguments(0, true)]
    [Arguments(1, false)]
    [Arguments(1, true)]
    [Arguments(2, false)]
    [Arguments(2, true)]
    public async Task MutableAndDerivedResourcesRemainReachable(int kind, bool geometry)
    {
        const int TranslationX = 20;
        const int QueryX = 21;
        const int ExpectedFilters = 2;
        const int DerivedKind = 2;
        var root = new ContainerVisual();
        var child = CreateDrawing(kind == DerivedKind);
        var transform = new MatrixTransform(new Matrix(1, 0, 0, 1, TranslationX, 0));
        if (kind != 1)
        {
            transform.Freeze();
        }

        const int Width = 4;
        const int Height = 3;
        var clip = new RectangleGeometry(new Rect(0, 0, Width, Height));
        if (kind != 0)
        {
            clip.Freeze();
        }

        child.Transform = transform;
        child.Clip = clip;
        _ = root.Children.Add(child);
        var (filters, hits) = Query(root, geometry, new(QueryX, 1));

        await Assert.That(filters.Count).IsEqualTo(ExpectedFilters);
        await Assert.That(filters[0]).IsSameReferenceAs(root);
        await Assert.That(filters[1]).IsSameReferenceAs(child);
        await Assert.That(hits.Count).IsEqualTo(1);
        await Assert.That(hits[0].VisualHit).IsSameReferenceAs(child);
    }

    /// <summary>Creates frozen local rectangle clipping.</summary>
    /// <returns>The immutable clip.</returns>
    private static RectangleGeometry CreateFrozenClip()
    {
        const int Width = 4;
        const int Height = 3;
        var clip = new RectangleGeometry(new Rect(0, 0, Width, Height));
        clip.Freeze();
        return clip;
    }

    /// <summary>Creates one visual with a filled local rectangle.</summary>
    /// <param name="derived">Whether to create a derived visual.</param>
    /// <returns>The populated visual.</returns>
    private static DrawingVisual CreateDrawing(bool derived = false)
    {
        const int Extent = 10;
        DrawingVisual visual = derived ? new DerivedDrawingVisual() : new DrawingVisual();
        using var context = visual.RenderOpen();
        context.DrawRectangle(Brushes.Red, null, new(0, 0, Extent, Extent));
        return visual;
    }

    /// <summary>Records root-local hit-test callbacks.</summary>
    /// <param name="root">The query root.</param>
    /// <param name="geometry">Whether to use a geometry query.</param>
    /// <param name="point">The query position.</param>
    /// <returns>The filters and hit results.</returns>
    private static (List<DependencyObject> Filters, List<HitTestResult> Hits) Query(Visual root, bool geometry, Point point)
    {
        const double QueryExtent = 0.1;
        List<DependencyObject> filters = [];
        List<HitTestResult> hits = [];
        HitTestParameters parameters = geometry
            ? new GeometryHitTestParameters(new RectangleGeometry(new Rect(point.X, point.Y, QueryExtent, QueryExtent)))
            : new PointHitTestParameters(point);
        VisualTreeHelper.HitTest(
            root,
            visual =>
            {
                filters.Add(visual);
                return HitTestFilterBehavior.Continue;
            },
            hit =>
            {
                hits.Add(hit);
                return HitTestResultBehavior.Stop;
            },
            parameters);
        return (filters, hits);
    }

    /// <summary>Provides an unrecognized visual type without changing its drawing behavior.</summary>
    private sealed class DerivedDrawingVisual : DrawingVisual;
}

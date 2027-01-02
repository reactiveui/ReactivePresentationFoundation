// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Media.Tests;

/// <summary>Verifies DrawingVisual's canonical container inheritance and retained local content.</summary>
public sealed class DrawingVisualContainerTests
{
    /// <summary>The stroke width used to distinguish join geometry.</summary>
    private const double StrokeWidth = 4;

    /// <summary>The scale applied while entering a child visual.</summary>
    private const int ScaleFactor = 2;

    /// <summary>The two results delivered when the child overlaps its parent.</summary>
    private const int OverlappingHitCount = 2;

    /// <summary>The parent visual's retained local rectangle.</summary>
    private static readonly Rect ParentRectangle = new(0, 0, 10, 10);

    /// <summary>The child visual's retained local rectangle.</summary>
    private static readonly Rect ChildRectangle = new(0, 0, 6, 6);

    /// <summary>The clipped child rectangle before its transform.</summary>
    private static readonly Rect ChildClip = new(0, 0, 4, 4);

    /// <summary>The union of parent ink and positioned, clipped child ink.</summary>
    private static readonly Rect CombinedRectangle = new(0, 0, 16, 10);

    /// <summary>The query entirely inside the ellipse's painted center.</summary>
    private static readonly Rect CenterQuery = new(4, 4, 2, 2);

    /// <summary>The query extending beyond all parent ink.</summary>
    private static readonly Rect EnclosingRectangle = new(-1, -1, 12, 12);

    /// <summary>The corner occupied by a miter join and excluded by a bevel join.</summary>
    private static readonly Rect StrokeCornerQuery = new(-1.8, -1.8, 0.2, 0.2);

    /// <summary>The parent's offset in the root coordinate system.</summary>
    private static readonly Vector ParentOffset = new(20, 30);

    /// <summary>The child offset relative to its parent.</summary>
    private static readonly Vector ChildOffset = new(8, 2);

    /// <summary>The point in root coordinates that intersects only the parent's ink.</summary>
    private static readonly Point ParentHitPoint = new(24, 34);

    /// <summary>The point in root coordinates that intersects the child's foremost ink.</summary>
    private static readonly Point ChildHitPoint = new(38, 36);

    /// <summary>The point in root coordinates excluded by the parent's clip.</summary>
    private static readonly Point ClippedPoint = new(44, 36);

    /// <summary>Container APIs are inherited and retain the pinned WPF defaults.</summary>
    /// <returns>Completion of the assertions.</returns>
    [Test]
    public async Task InheritsCanonicalContainerStateAndBoundsProperties()
    {
        var visual = new DrawingVisual();
        await Assert.That(typeof(DrawingVisual).BaseType).IsEqualTo(typeof(ContainerVisual));
        await Assert.That(typeof(DrawingVisual).GetProperty(nameof(ContainerVisual.ContentBounds))?.DeclaringType).IsEqualTo(typeof(ContainerVisual));
        await Assert.That(typeof(DrawingVisual).GetProperty(nameof(ContainerVisual.Children))?.DeclaringType).IsEqualTo(typeof(ContainerVisual));
        await Assert.That(visual.Parent).IsNull();
        await Assert.That(visual.Children.Count).IsEqualTo(0);
        await Assert.That(visual.Opacity).IsEqualTo(1);
        await Assert.That(visual.Offset).IsEqualTo(default(Vector));
        await Assert.That(visual.Transform).IsNull();
        await Assert.That(visual.Clip).IsNull();
        await Assert.That(visual.OpacityMask).IsNull();
        await Assert.That(visual.CacheMode).IsNull();
        await Assert.That(visual.Effect).IsNull();
        await Assert.That(visual.XSnappingGuidelines).IsNull();
        await Assert.That(visual.YSnappingGuidelines).IsNull();
        await Assert.That(visual.ContentBounds).IsEqualTo(Rect.Empty);
        await Assert.That(visual.DescendantBounds).IsEqualTo(Rect.Empty);
    }

    /// <summary>Local content excludes children while descendant bounds include positioned clipped child ink.</summary>
    /// <returns>Completion of the assertions.</returns>
    [Test]
    public async Task BoundsCombineLocalDrawingAndTransformedChildWithoutRecursion()
    {
        var parent = CreateDrawing(ParentRectangle);
        var child = CreateDrawing(ChildRectangle);
        child.Offset = ChildOffset;
        child.Transform = new ScaleTransform(ScaleFactor, ScaleFactor);
        child.Clip = new RectangleGeometry(ChildClip);
        _ = parent.Children.Add(child);

        await Assert.That(parent.ContentBounds).IsEqualTo(ParentRectangle);
        await Assert.That(VisualTreeHelper.GetContentBounds(parent)).IsEqualTo(ParentRectangle);
        await Assert.That(parent.DescendantBounds).IsEqualTo(CombinedRectangle);
        await Assert.That(VisualTreeHelper.GetDescendantBounds(parent)).IsEqualTo(CombinedRectangle);
        await Assert.That(child.Parent).IsSameReferenceAs(parent);
        await Assert.That(VisualTreeHelper.GetChild(parent, 0)).IsSameReferenceAs(child);
    }

    /// <summary>DrawingVisual inherited state transforms both its own ink and its descendants during traversal.</summary>
    /// <returns>Completion of the assertions.</returns>
    [Test]
    public async Task TransformedHitTestingFindsChildBeforeParentAndHonorsParentClip()
    {
        var root = new ContainerVisual();
        var parent = CreateDrawing(ParentRectangle);
        parent.Offset = ParentOffset;
        parent.Transform = new ScaleTransform(ScaleFactor, ScaleFactor);
        parent.Clip = new RectangleGeometry(ParentRectangle);
        var child = CreateDrawing(ChildRectangle);
        child.Offset = ChildOffset;
        _ = parent.Children.Add(child);
        _ = root.Children.Add(parent);

        await Assert.That(root.HitTest(ParentHitPoint)?.VisualHit).IsSameReferenceAs(parent);
        var childHit = root.HitTest(ChildHitPoint) as PointHitTestResult;
        await Assert.That(childHit?.VisualHit).IsSameReferenceAs(child);
        await Assert.That(childHit?.PointHit).IsEqualTo(new Point(1, 1));
        await Assert.That(root.HitTest(ClippedPoint)).IsNull();
    }

    /// <summary>Closing a replacement drawing updates only local retained content and preserves owned children.</summary>
    /// <returns>Completion of the assertions.</returns>
    [Test]
    public async Task ClearingRetainedDrawingPreservesContainerChildren()
    {
        var parent = CreateDrawing(ParentRectangle);
        var child = CreateDrawing(ChildRectangle);
        _ = parent.Children.Add(child);
        parent.RenderOpen().Close();

        await Assert.That(parent.Drawing).IsNull();
        await Assert.That(parent.ContentBounds).IsEqualTo(Rect.Empty);
        await Assert.That(parent.DescendantBounds).IsEqualTo(ChildRectangle);
        await Assert.That(parent.Children.Count).IsEqualTo(1);
        await Assert.That(parent.HitTest(new(1, 1))?.VisualHit).IsSameReferenceAs(child);
    }

    /// <summary>Geometry queries classify actual curved ink instead of its bounding rectangle.</summary>
    /// <returns>Completion of the assertions.</returns>
    [Test]
    public async Task GeometryHitsDistinguishCurvedInkFromItsBounds()
    {
        var visual = new DrawingVisual();
        using (var context = visual.RenderOpen())
        {
            context.DrawGeometry(Brushes.Red, null!, new EllipseGeometry(ParentRectangle));
        }

        var cornerHits = QueryGeometry(visual, new RectangleGeometry(new(0, 0, 1, 1)));
        var centerHits = QueryGeometry(visual, new RectangleGeometry(CenterQuery));
        var enclosingHits = QueryGeometry(visual, new RectangleGeometry(EnclosingRectangle));
        await Assert.That(cornerHits.Count).IsEqualTo(0);
        await Assert.That(centerHits.Count).IsEqualTo(1);
        await Assert.That(centerHits[0].IntersectionDetail).IsEqualTo(IntersectionDetail.FullyContains);
        await Assert.That(enclosingHits.Count).IsEqualTo(1);
        await Assert.That(enclosingHits[0].IntersectionDetail).IsEqualTo(IntersectionDetail.FullyInside);
    }

    /// <summary>WPF prunes queries outside a visual clip but classifies surviving queries using their original extent.</summary>
    /// <returns>Completion of the assertions.</returns>
    [Test]
    public async Task GeometryClipPruningRetainsOriginalQueryForContainmentClassification()
    {
        var visual = CreateDrawing(ParentRectangle);
        visual.Clip = new RectangleGeometry(ChildClip);
        var hits = QueryGeometry(visual, new RectangleGeometry(EnclosingRectangle));

        await Assert.That(hits.Count).IsEqualTo(1);
        await Assert.That(hits[0].VisualHit).IsSameReferenceAs(visual);
        await Assert.That(hits[0].IntersectionDetail).IsEqualTo(IntersectionDetail.FullyInside);
    }

    /// <summary>Primitive retained ink preserves the original pen's joins and follows later pen changes.</summary>
    /// <returns>Completion of the assertions.</returns>
    [Test]
    public async Task RectangleGeometryHitsRetainLivePenJoinState()
    {
        var visual = new DrawingVisual();
        var pen = new Pen(Brushes.Red, StrokeWidth) { LineJoin = PenLineJoin.Bevel };
        using (var context = visual.RenderOpen())
        {
            context.DrawRectangle(null!, pen, ParentRectangle);
        }

        var beveled = QueryGeometry(visual, new RectangleGeometry(StrokeCornerQuery));
        pen.LineJoin = PenLineJoin.Miter;
        var mitered = QueryGeometry(visual, new RectangleGeometry(StrokeCornerQuery));

        await Assert.That(beveled.Count).IsEqualTo(0);
        await Assert.That(mitered.Count).IsEqualTo(1);
        await Assert.That(mitered[0].VisualHit).IsSameReferenceAs(visual);
    }

    /// <summary>Queries are mapped through inherited transforms and clipped before testing parent and child ink.</summary>
    /// <returns>Completion of the assertions.</returns>
    [Test]
    public async Task GeometryHitsTraverseTransformedDrawingVisualChildrenInPainterOrder()
    {
        var root = new ContainerVisual();
        var parent = CreateDrawing(ParentRectangle);
        parent.Offset = ParentOffset;
        parent.Transform = new ScaleTransform(ScaleFactor, ScaleFactor);
        parent.Clip = new RectangleGeometry(ParentRectangle);
        var child = CreateDrawing(ChildRectangle);
        child.Offset = ChildOffset;
        _ = parent.Children.Add(child);
        _ = root.Children.Add(parent);

        var hits = QueryGeometry(root, new RectangleGeometry(new(ChildHitPoint, new Size(1, 1))));
        var excluded = QueryGeometry(root, new RectangleGeometry(new(ClippedPoint, new Size(1, 1))));
        await Assert.That(hits.Count).IsEqualTo(OverlappingHitCount);
        await Assert.That(hits[0].VisualHit).IsSameReferenceAs(child);
        await Assert.That(hits[1].VisualHit).IsSameReferenceAs(parent);
        await Assert.That(excluded.Count).IsEqualTo(0);
    }

    /// <summary>Protected point and geometry overrides participate in public traversal.</summary>
    /// <returns>Completion of the assertions.</returns>
    [Test]
    public async Task PublicHitTestingDispatchesDrawingVisualOverrides()
    {
        var visual = new OverrideDrawingVisual();
        await Assert.That(visual.HitTest(new(1, 1))).IsNull();
        await Assert.That(QueryGeometry(visual, new RectangleGeometry(ChildRectangle)).Count).IsEqualTo(0);
        using (var drawing = visual.RenderOpen())
        {
            drawing.DrawRectangle(Brushes.Red, null, ChildRectangle);
        }

        await Assert.That(visual.HitTest(new(1, 1))?.VisualHit).IsSameReferenceAs(visual);
        var hits = QueryGeometry(visual, new RectangleGeometry(ChildRectangle));
        await Assert.That(hits.Count).IsEqualTo(1);
        await Assert.That(hits[0].VisualHit).IsSameReferenceAs(visual);
        await Assert.That(visual.PointCalls).IsEqualTo(1);
        await Assert.That(visual.GeometryCalls).IsEqualTo(1);
    }

    /// <summary>Collects the synchronous geometry results without stopping traversal.</summary>
    /// <param name="visual">The visual root.</param>
    /// <param name="geometry">The root-local query region.</param>
    /// <returns>The intersections in foremost-first order.</returns>
    private static List<GeometryHitTestResult> QueryGeometry(ContainerVisual visual, Geometry geometry)
    {
        List<GeometryHitTestResult> hits = [];
        visual.HitTest(
            null!,
            hit =>
            {
                hits.Add((GeometryHitTestResult)hit);
                return HitTestResultBehavior.Continue;
            },
            new GeometryHitTestParameters(geometry));
        return hits;
    }

    /// <summary>Creates retained filled ink at the requested local coordinates.</summary>
    /// <param name="rectangle">The local rectangle.</param>
    /// <returns>The drawing visual after the recording is committed.</returns>
    private static DrawingVisual CreateDrawing(Rect rectangle)
    {
        var visual = new DrawingVisual();
        using var context = visual.RenderOpen();
        context.DrawRectangle(Brushes.Red, null, rectangle);
        return visual;
    }

    /// <summary>Demonstrates the canonical public derivation and protected override slots.</summary>
    private sealed class OverrideDrawingVisual : DrawingVisual
    {
        /// <summary>Gets the dispatched point calls.</summary>
        internal int PointCalls { get; private set; }

        /// <summary>Gets the dispatched geometry calls.</summary>
        internal int GeometryCalls { get; private set; }

        /// <inheritdoc/>
        protected override HitTestResult HitTestCore(PointHitTestParameters hitTestParameters)
        {
            PointCalls++;
            return new PointHitTestResult(this, hitTestParameters.HitPoint);
        }

        /// <inheritdoc/>
        protected override GeometryHitTestResult HitTestCore(GeometryHitTestParameters hitTestParameters)
        {
            GeometryCalls++;
            return new(this, IntersectionDetail.FullyContains);
        }
    }
}

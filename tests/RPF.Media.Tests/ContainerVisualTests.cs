// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Media.Tests;

/// <summary>Verifies retained container rendering properties, bounds, and traversal.</summary>
public sealed class ContainerVisualTests
{
    /// <summary>The scale and hit-test offset used by transformed traversal checks.</summary>
    private const int Two = 2;

    /// <summary>The retained child rectangle.</summary>
    private static readonly Rect ChildRectangle = new(0, 0, 10, 10);

    /// <summary>The local clip rectangle.</summary>
    private static readonly Rect ClipRectangle = new(0, 0, 5, 5);

    /// <summary>The expected transformed clipped rectangle.</summary>
    private static readonly Rect TransformedRectangle = new(20, 30, 10, 10);

    /// <summary>Containers start with no local content or rendering resources.</summary>
    /// <returns>Completion of the assertions.</returns>
    [Test]
    public async Task DefaultsMatchCanonicalContainerState()
    {
        var visual = new ContainerVisual();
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

    /// <summary>Subtree bounds apply child clipping, transform, and then parent-relative offset.</summary>
    /// <returns>Completion of the assertions.</returns>
    [Test]
    public async Task DescendantBoundsApplyClipTransformAndOffset()
    {
        var root = new ContainerVisual();
        var group = new ContainerVisual
        {
            Clip = new RectangleGeometry(ClipRectangle),
            Transform = new ScaleTransform(Two, Two),
            Offset = new(TransformedRectangle.X, TransformedRectangle.Y),
        };
        _ = group.Children.Add(CreateDrawing());
        _ = root.Children.Add(group);

        await Assert.That(group.ContentBounds).IsEqualTo(Rect.Empty);
        await Assert.That(group.DescendantBounds).IsEqualTo(ChildRectangle);
        await Assert.That(root.DescendantBounds).IsEqualTo(TransformedRectangle);
        await Assert.That(group.Bounds.X).IsEqualTo(TransformedRectangle.X);
        await Assert.That(group.Bounds.Y).IsEqualTo(TransformedRectangle.Y);
    }

    /// <summary>Point traversal inverts the container transform and honors its geometry clip.</summary>
    /// <returns>Completion of the assertions.</returns>
    [Test]
    public async Task HitTestingTraversesTransformedClippedChildrenAndNullSlots()
    {
        var root = new ContainerVisual();
        var group = new ContainerVisual
        {
            Clip = new RectangleGeometry(ClipRectangle),
            Transform = new ScaleTransform(Two, Two),
            Offset = new(TransformedRectangle.X, TransformedRectangle.Y),
        };
        var drawing = CreateDrawing();
        _ = group.Children.Add(drawing);
        _ = root.Children.Add(null!);
        _ = root.Children.Add(group);
        var hit = root.HitTest(new(TransformedRectangle.X + Two, TransformedRectangle.Y + Two));
        var miss = root.HitTest(new(TransformedRectangle.Right + Two, TransformedRectangle.Bottom + Two));
        await Assert.That(hit?.VisualHit).IsSameReferenceAs(drawing);
        await Assert.That(miss).IsNull();
        var callbacks = 0;
        root.HitTest(
            null!,
            result =>
            {
                if (ReferenceEquals(result.VisualHit, drawing))
                {
                    callbacks++;
                }

                return HitTestResultBehavior.Continue;
            },
            new PointHitTestParameters(new(TransformedRectangle.X + Two, TransformedRectangle.Y + Two)));
        await Assert.That(callbacks).IsEqualTo(1);
    }

    /// <summary>Changes to retained mutable resources invalidate ancestors and replaced resources detach.</summary>
    /// <returns>Completion of the assertions.</returns>
    [Test]
    public async Task MutableRenderingResourcesInvalidateRetainedAncestors()
    {
        var root = new ContainerVisual();
        var group = new ContainerVisual();
        var transform = new ScaleTransform(1, 1);
        var clip = new RectangleGeometry(ChildRectangle);
        group.Transform = transform;
        group.Clip = clip;
        _ = root.Children.Add(group);
        var invalidations = 0;
        root.Invalidated += (_, _) => invalidations++;
        transform.ScaleX = Two;
        await Assert.That(invalidations > 0).IsTrue();
        invalidations = 0;
        clip.Rect = ClipRectangle;
        await Assert.That(invalidations > 0).IsTrue();
        group.Transform = null!;
        invalidations = 0;
        transform.ScaleX = 1;
        await Assert.That(invalidations).IsEqualTo(0);
        group.Clip = null!;
        invalidations = 0;
        clip.Rect = ChildRectangle;
        await Assert.That(invalidations).IsEqualTo(0);
    }

    /// <summary>Records a visual with an unambiguous filled local rectangle.</summary>
    /// <returns>The completed retained drawing.</returns>
    private static DrawingVisual CreateDrawing()
    {
        var visual = new DrawingVisual();
        using var drawing = visual.RenderOpen();
        drawing.DrawRectangle(Brushes.Blue, null, ChildRectangle);
        return visual;
    }
}

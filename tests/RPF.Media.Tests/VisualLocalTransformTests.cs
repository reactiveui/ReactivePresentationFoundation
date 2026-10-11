// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Media.Tests;

/// <summary>Verifies affine placement shared by containers and framework visuals.</summary>
public sealed class VisualLocalTransformTests
{
    /// <summary>The horizontal scale applied by the affine transform.</summary>
    private const double HorizontalScale = 2;

    /// <summary>The vertical scale and replacement resource value.</summary>
    private const double VerticalScale = 3;

    /// <summary>The allocated rectangle before applying the local transform.</summary>
    private static readonly Rect LayoutRectangle = new(7, 9, 10, 10);

    /// <summary>The affine scale, skew, and translation.</summary>
    private static readonly Matrix Placement = new(2, 0, 1, 3, 20, 30);

    /// <summary>The point inside the element's local ink.</summary>
    private static readonly Point LocalPoint = new(2, 2);

    /// <summary>The transformed and clipped subtree rectangle.</summary>
    private static readonly Rect ExpectedBounds = new(27, 39, 30, 30);

    /// <summary>The public visual accessor exposes the shared retained transform without copying it.</summary>
    /// <returns>Completion of the assertions.</returns>
    [Test]
    public async Task PublicAccessorReturnsRetainedTransformOrNull()
    {
        UIElement visual = new();
        await Assert.That(VisualTreeHelper.GetTransform(visual)).IsNull();
        ScaleTransform transform = new(HorizontalScale, VerticalScale);
        visual.LocalTransform = transform;
        await Assert.That(VisualTreeHelper.GetTransform(visual)).IsSameReferenceAs(transform);
        ContainerVisual container = new() { Transform = transform };
        await Assert.That(VisualTreeHelper.GetTransform(container)).IsSameReferenceAs(transform);
        await Assert.That(static () => VisualTreeHelper.GetTransform(null!)).ThrowsExactly<ArgumentNullException>();
    }

    /// <summary>Non-container visuals apply skew, scale, and translation to bounds and hits.</summary>
    /// <returns>Completion of the assertions.</returns>
    [Test]
    public async Task AffinePlacementTransformsBoundsAndPointHits()
    {
        ContainerVisual root = new();
        InkElement visual = new();
        visual.Arrange(LayoutRectangle);
        visual.LocalTransform = new MatrixTransform(Placement);
        _ = root.Children.Add(visual);
        var point = visual.LocalTransform.Transform(LocalPoint);
        point.Offset(LayoutRectangle.X, LayoutRectangle.Y);
        var hit = VisualTreeHelper.HitTest(root, point);
        await Assert.That(hit?.VisualHit).IsSameReferenceAs(visual);
        await Assert.That(((PointHitTestResult)hit!).PointHit).IsEqualTo(LocalPoint);
        visual.LocalTransform = new ScaleTransform(0, 1);
        await Assert.That(VisualTreeHelper.HitTest(root, point)).IsNull();
    }

    /// <summary>Framework visual ink is clipped locally before its affine placement is applied.</summary>
    /// <returns>Completion of the assertions.</returns>
    [Test]
    public async Task ClippedInkUsesLocalCoordinatesBeforeAffinePlacement()
    {
        ContainerVisual root = new();
        InkElement visual = new() { ClipToBounds = true };
        visual.Arrange(LayoutRectangle);
        visual.LocalTransform = new MatrixTransform(Placement);
        _ = root.Children.Add(visual);
        await Assert.That(root.DescendantBounds).IsEqualTo(ExpectedBounds);
    }

    /// <summary>Transform mutation invalidates the owner and replacement releases observation.</summary>
    /// <returns>Completion of the assertions.</returns>
    [Test]
    public async Task MutableTransformInvalidatesAndReplacementUnsubscribes()
    {
        InkElement visual = new();
        ScaleTransform transform = new(1, 1);
        visual.LocalTransform = transform;
        var count = 0;
        visual.Invalidated += (_, _) => count++;
        transform.ScaleX = HorizontalScale;
        await Assert.That(count).IsEqualTo(1);
        visual.LocalTransform = null;
        count = 0;
        transform.ScaleX = VerticalScale;
        await Assert.That(count).IsEqualTo(0);
    }

    /// <summary>Draws ink extending beyond its allocated layout bounds.</summary>
    private sealed class InkElement : UIElement
    {
        /// <summary>The ink extending beyond the allocated rectangle.</summary>
        private static readonly Rect InkRectangle = new(0, 0, 20, 20);

        /// <summary>Records filled local ink.</summary>
        /// <param name="drawingContext">The drawing recorder.</param>
        protected override void OnRender(DrawingContext drawingContext) =>
            drawingContext.DrawRectangle(Brushes.Blue, null, InkRectangle);
    }
}

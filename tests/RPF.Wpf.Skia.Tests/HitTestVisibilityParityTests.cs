// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Wpf.Skia.Tests;

/// <summary>Checks UI hit-test visibility without changing low-level visual hit testing.</summary>
public sealed class HitTestVisibilityParityTests
{
    /// <summary>The size of the arranged test surface.</summary>
    private const double Extent = 30;

    /// <summary>A point strictly inside the arranged surface.</summary>
    private const double Interior = 10;

    /// <summary>A disabled top subtree yields to the sibling behind while low-level hit testing remains geometric.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FalseTopSiblingYieldsToUnderlyingSiblingAndRestores()
    {
        var root = new Controls.Grid();
        var bottom = new Controls.Border { Background = Brushes.Blue };
        var top = new Controls.Border { Background = Brushes.Red };
        _ = root.Children.Add(bottom);
        _ = root.Children.Add(top);
        root.Measure(new(Extent, Extent));
        root.Arrange(new(0, 0, Extent, Extent));
        var point = new Point(Interior, Interior);
        var before = VisualHitTester.HitTest(root, point);
        top.IsHitTestVisible = false;
        var disabledHit = VisualHitTester.HitTest(root, point);
        var geometricHit = VisualTreeHelper.HitTest(root, point)?.VisualHit;
        top.IsHitTestVisible = true;
        var restored = VisualHitTester.HitTest(root, point);

        await Assert.That(before).IsSameReferenceAs(top);
        await Assert.That(disabledHit).IsSameReferenceAs(bottom);
        await Assert.That(geometricHit).IsSameReferenceAs(top);
        await Assert.That(restored).IsSameReferenceAs(top);
    }

    /// <summary>A false root suppresses its whole subtree and its true restoration admits the child.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FalseRootPrunesSubtreeAndRestores()
    {
        var child = new Controls.Border { Background = Brushes.Red };
        var root = new Controls.Border { Child = child };
        root.Measure(new(Extent, Extent));
        root.Arrange(new(0, 0, Extent, Extent));
        var point = new Point(Interior, Interior);
        var initial = VisualHitTester.HitTest(root, point);
        root.IsHitTestVisible = false;
        var disabled = VisualHitTester.HitTest(root, point);
        var geometric = VisualTreeHelper.HitTest(root, point)?.VisualHit;
        root.IsHitTestVisible = true;
        var restored = VisualHitTester.HitTest(root, point);

        await Assert.That(initial).IsSameReferenceAs(child);
        await Assert.That(disabled).IsNull();
        await Assert.That(geometric).IsSameReferenceAs(child);
        await Assert.That(restored).IsSameReferenceAs(child);
    }

    /// <summary>A raw visual bridge does not interrupt descendant pruning or restoration.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RootPruningIncludesDescendantBehindRawVisual()
    {
        var root = new VisualRoot();
        var bridge = new RawVisual();
        var child = new UIElement();
        root.Add(bridge);
        bridge.Add(child);
        root.Measure(new(Extent, Extent));
        root.Arrange(new(0, 0, Extent, Extent));
        child.Measure(new(Extent, Extent));
        child.Arrange(new(0, 0, Extent, Extent));
        var point = new Point(Interior, Interior);
        var initial = VisualHitTester.HitTest(root, point);
        root.IsHitTestVisible = false;
        var childSuppressed = child.IsHitTestVisible;
        var disabled = VisualHitTester.HitTest(root, point);
        root.IsHitTestVisible = true;
        var childRestored = child.IsHitTestVisible;
        var restored = VisualHitTester.HitTest(root, point);

        await Assert.That(initial).IsSameReferenceAs(child);
        await Assert.That(childSuppressed).IsFalse();
        await Assert.That(disabled).IsNull();
        await Assert.That(childRestored).IsTrue();
        await Assert.That(restored).IsSameReferenceAs(child);
    }

    /// <summary>Existing visibility and clipping restrictions remain in force with hit-test visibility changes.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OverflowClippingAndVisibilityContinueToPrune()
    {
        const double ChildExtent = 20;
        const double ChildOffset = 40;
        const double OverflowX = 45;
        var root = new Controls.Canvas { Width = Extent, Height = Extent };
        var child = new Controls.Border { Width = ChildExtent, Height = ChildExtent, Background = Brushes.Red };
        Controls.Canvas.SetLeft(child, ChildOffset);
        _ = root.Children.Add(child);
        root.Measure(new(Extent, Extent));
        root.Arrange(new(0, 0, Extent, Extent));
        var point = new Point(OverflowX, Interior);
        var overflow = VisualHitTester.HitTest(root, point);
        child.IsHitTestVisible = false;
        var disabledChild = VisualHitTester.HitTest(root, point);
        child.IsHitTestVisible = true;
        root.ClipToBounds = true;
        var beforeClippingArrange = VisualHitTester.HitTest(root, point);
        root.Arrange(new(0, 0, Extent, Extent));
        var clipped = VisualHitTester.HitTest(root, point);
        root.ClipToBounds = false;
        var beforeUnclippingArrange = VisualHitTester.HitTest(root, point);
        root.Arrange(new(0, 0, Extent, Extent));
        root.Visibility = Visibility.Hidden;
        var hidden = VisualHitTester.HitTest(root, point);
        root.Visibility = Visibility.Visible;
        var restored = VisualHitTester.HitTest(root, point);

        await Assert.That(overflow).IsSameReferenceAs(child);
        await Assert.That(disabledChild).IsNull();
        await Assert.That(beforeClippingArrange).IsSameReferenceAs(child);
        await Assert.That(clipped).IsNull();
        await Assert.That(beforeUnclippingArrange).IsNull();
        await Assert.That(hidden).IsNull();
        await Assert.That(restored).IsSameReferenceAs(child);
    }

    /// <summary>A UIElement root exposing its declared raw visual child.</summary>
    private sealed class VisualRoot : UIElement
    {
        /// <summary>The declared children.</summary>
        private readonly List<Visual> _children = [];

        /// <inheritdoc/>
        protected override int VisualChildrenCount => _children.Count;

        /// <summary>Attaches a visual child.</summary>
        /// <param name="child">The child visual.</param>
        internal void Add(Visual child)
        {
            _children.Add(child);
            AddVisualChild(child);
        }

        /// <inheritdoc/>
        protected override Visual GetVisualChild(int index) => _children[index];
    }

    /// <summary>A non-UIElement visual between the root and child.</summary>
    private sealed class RawVisual : Visual
    {
        /// <summary>The declared children.</summary>
        private readonly List<Visual> _children = [];

        /// <summary>Initializes a new instance of the <see cref="RawVisual"/> class.</summary>
        internal RawVisual() => Bounds = new(0, 0, Extent, Extent);

        /// <inheritdoc/>
        protected override int VisualChildrenCount => _children.Count;

        /// <summary>Attaches a visual child.</summary>
        /// <param name="child">The child visual.</param>
        internal void Add(Visual child)
        {
            _children.Add(child);
            AddVisualChild(child);
        }

        /// <inheritdoc/>
        protected override Visual GetVisualChild(int index) => _children[index];
    }
}

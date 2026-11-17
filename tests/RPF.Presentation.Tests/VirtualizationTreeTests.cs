// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls.Primitives;

namespace RPF.Presentation.Tests;

/// <summary>Verifies a virtualizing tree view realizes only the children of an expanded item that its viewport and cache reach.</summary>
[NotInParallel]
public sealed class VirtualizationTreeTests
{
    /// <summary>The number of children of the large tree.</summary>
    private const int Children = 10_000;

    /// <summary>The number of children of the small tree.</summary>
    private const int SmallChildren = 40;

    /// <summary>The most children realized for a viewport of ten items and a cache of one page on each side.</summary>
    private const int RealizedLimit = 60;

    /// <summary>The child in the middle of the large tree.</summary>
    private const int Middle = 5_000;

    /// <summary>The children the tree is scrolled to one after the other, the last of which is the middle.</summary>
    private static readonly int[] Jumps = [1_000, 2_000, 3_000, 4_000, Middle];

    /// <summary>Stores the previous text measurement service.</summary>
    private ITextMeasurer? _previousMeasurer;

    /// <summary>Installs deterministic text measurement.</summary>
    [Before(Test)]
    public void BeforeTest()
    {
        _previousMeasurer = TextServices.Measurer;
        TextServices.Measurer = new BrowserTestTextMeasurer();
    }

    /// <summary>Restores the previous text measurement service.</summary>
    [After(Test)]
    public void AfterTest() => TextServices.Measurer = _previousMeasurer;

    /// <summary>Verifies only the viewport and its cache are realized for the children of an expanded item.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task RealizesTheChildrenInTheViewportAndTheCache()
    {
        var tree = new VirtualizationTestTree(Children);
        tree.Layout();
        var realized = tree.RealizedChildren();

        await Assert.That(realized.Count).IsGreaterThan(0);
        await Assert.That(realized.Count).IsLessThan(RealizedLimit);
        await Assert.That(realized[0]).IsEqualTo(0);
        await Assert.That(tree.Root.ItemContainerGenerator.ContainerFromIndex(Middle)).IsNull();
    }

    /// <summary>Verifies the extent counts the children that are not realized.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task ExtentCountsEveryChild()
    {
        var tree = new VirtualizationTestTree(Children);
        tree.Layout();

        await Assert.That(tree.Viewer.ExtentHeight).IsEqualTo((Children + 1) * VirtualizationTestTree.ItemLength);
        await Assert.That(tree.Viewer.ViewportHeight).IsEqualTo(VirtualizationTestTree.ViewportLength);
    }

    /// <summary>Verifies scrolling to the middle realizes the children there and removes the ones that left the cache.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task ScrollingRealizesTheChildrenInView()
    {
        var tree = new VirtualizationTestTree(Children);
        tree.Layout();
        var first = tree.Root.ItemContainerGenerator.ContainerFromIndex(0);
        foreach (var jump in Jumps)
        {
            tree.Viewer.ScrollToVerticalOffset((jump + 1) * VirtualizationTestTree.ItemLength);
            tree.Layout();
        }

        tree.LayoutAndPump();

        await Assert.That(tree.Root.ItemContainerGenerator.ContainerFromIndex(Middle)).IsNotNull();
        await Assert.That(tree.Root.ItemContainerGenerator.ContainerFromIndex(0)).IsNull();
        await Assert.That(VisualTreeHelper.GetParent(first!)).IsNull();
        await Assert.That(tree.RealizedChildren().Count).IsLessThan(RealizedLimit);
    }

    /// <summary>Verifies the root item receives the constraints of the viewport and reports the sizes of its children.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task TheItemReceivesConstraintsAndReportsItemSizes()
    {
        var tree = new VirtualizationTestTree(Children);
        tree.Layout();
        var item = (IHierarchicalVirtualizationAndScrollInfo)tree.Root;

        await Assert.That(item.Constraints.Viewport.Height).IsEqualTo(VirtualizationTestTree.ViewportLength);
        await Assert.That(item.MustDisableVirtualization).IsFalse();
        await Assert.That(item.ItemDesiredSizes.LogicalSize.Height).IsEqualTo(Children);
        await Assert.That(item.ItemDesiredSizes.PixelSize.Height).IsEqualTo(Children * VirtualizationTestTree.ItemLength);
    }

    /// <summary>Verifies a collapsed item realizes no children and expanding it realizes the children in view.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task ExpandingAndCollapsingRealizesAndKeepsTheChildrenInView()
    {
        var tree = new VirtualizationTestTree(Children, expanded: false);
        tree.Layout();
        var collapsed = tree.RealizedChildren().Count;
        var collapsedExtent = tree.Viewer.ExtentHeight;
        tree.Root.IsExpanded = true;
        tree.Layout();
        var expanded = tree.RealizedChildren().Count;
        var expandedExtent = tree.Viewer.ExtentHeight;
        tree.Root.IsExpanded = false;
        tree.Layout();

        await Assert.That(collapsed).IsEqualTo(0);
        await Assert.That(collapsedExtent).IsEqualTo(VirtualizationTestTree.ItemLength);
        await Assert.That(expanded).IsGreaterThan(0);
        await Assert.That(expanded).IsLessThan(RealizedLimit);
        await Assert.That(expandedExtent).IsEqualTo((Children + 1) * VirtualizationTestTree.ItemLength);
        await Assert.That(tree.Viewer.ExtentHeight).IsEqualTo(VirtualizationTestTree.ItemLength);
    }

    /// <summary>Verifies a tree view that does not virtualize realizes every child.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task RealizesEveryChildWhenNotVirtualizing()
    {
        var tree = new VirtualizationTestTree(SmallChildren, false);
        tree.Layout();

        await Assert.That(tree.RealizedChildren().Count).IsEqualTo(SmallChildren);
    }
}

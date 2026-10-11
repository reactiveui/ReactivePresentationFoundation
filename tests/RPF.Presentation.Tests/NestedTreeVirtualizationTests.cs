// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Controls.Primitives;

namespace RPF.Presentation.Tests;

/// <summary>Checks virtualization through more than one expanded tree level.</summary>
[NotInParallel]
public sealed class NestedTreeVirtualizationTests
{
    /// <summary>The number of sensor records beneath a line.</summary>
    private const int SensorCount = 1_200;

    /// <summary>A conservative bound for the visible rows and their cache.</summary>
    private const int RealizedLimit = 200;

    /// <summary>The middle sensor used to exercise nested scrolling.</summary>
    private const int Middle = 600;

    /// <summary>The root and line headers before the first sensor.</summary>
    private const int AncestorCount = 2;

    /// <summary>Checks that an expanded nested branch realizes only its viewport and cache.</summary>
    /// <param name="virtualizing">Whether the tree requests virtualization.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task ExpandedNestedBranchFollowsVirtualizationSetting(bool virtualizing)
    {
        var previous = TextServices.Measurer;
        TextServices.Measurer = new BrowserTestTextMeasurer();
        try
        {
            var sensors = new int[SensorCount];
            for (var index = 0; index < sensors.Length; index++)
            {
                sensors[index] = index;
            }

            var tree = new VirtualizationTestTree(0, virtualizing);
            var line = new TreeViewItem { Header = "line", ItemsSource = sensors, IsExpanded = true };
            tree.Root.ItemsSource = new[] { line };
            VirtualizingPanel.SetScrollUnit(tree, ScrollUnit.Pixel);
            tree.LayoutAndPump();
            await Assert.That(VirtualizingPanel.GetIsVirtualizing(tree.Root)).IsEqualTo(virtualizing);
            await Assert.That(VirtualizingPanel.GetIsVirtualizing(line)).IsEqualTo(virtualizing);
            if (virtualizing)
            {
                await Assert.That(((IHierarchicalVirtualizationAndScrollInfo)line).Constraints.Viewport.Height).IsGreaterThan(0);
            }

            var realized = 0;
            for (var index = 0; index < sensors.Length; index++)
            {
                if (line.ItemContainerGenerator.ContainerFromIndex(index) is not null)
                {
                    realized++;
                }
            }

            await Assert.That(realized).IsGreaterThan(0);
            if (virtualizing)
            {
                await Assert.That(realized).IsLessThan(RealizedLimit);
            }
            else
            {
                await Assert.That(realized).IsEqualTo(SensorCount);
            }
        }
        finally
        {
            TextServices.Measurer = previous;
        }
    }

    /// <summary>Checks that scrolling a nested branch realizes the destination and releases the first row.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ScrollingNestedBranchReplacesRealizedRows()
    {
        var previous = TextServices.Measurer;
        TextServices.Measurer = new BrowserTestTextMeasurer();
        try
        {
            var sensors = new int[SensorCount];
            for (var index = 0; index < sensors.Length; index++)
            {
                sensors[index] = index;
            }

            var tree = new VirtualizationTestTree(0);
            VirtualizingPanel.SetVirtualizationMode(tree, VirtualizationMode.Recycling);
            var rowTemplate = new DataTemplate { Factory = static _ => new Border { Height = VirtualizationTestTree.ItemLength } };
            var line = new TreeViewItem { Header = new Border { Height = VirtualizationTestTree.ItemLength }, ItemTemplate = rowTemplate, ItemsSource = sensors, IsExpanded = true };
            tree.Root.ItemsSource = new[] { line };
            VirtualizingPanel.SetScrollUnit(tree, ScrollUnit.Pixel);
            tree.LayoutAndPump();
            await Assert.That(line.ItemContainerGenerator.ContainerFromIndex(0)).IsNotNull();
            tree.Viewer.ScrollToVerticalOffset((Middle + AncestorCount) * VirtualizationTestTree.ItemLength);
            tree.LayoutAndPump();
            await Assert.That(line.ItemContainerGenerator.ContainerFromIndex(Middle)).IsNotNull();
            await Assert.That(line.ItemContainerGenerator.ContainerFromIndex(0)).IsNull();
        }
        finally
        {
            TextServices.Measurer = previous;
        }
    }
}

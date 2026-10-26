// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls.Primitives;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the overflow panel single-row, wrap-width and available-width layout rules.</summary>
public sealed class ToolBarOverflowPanelTests
{
    /// <summary>The fixed width of each probe item.</summary>
    private const double ItemWidth = 30;

    /// <summary>The fixed height of each probe item.</summary>
    private const double ItemHeight = 10;

    /// <summary>The number of probe items.</summary>
    private const int ItemCount = 3;

    /// <summary>The wrap width that places one item per row after the first.</summary>
    private const double WrapWidth = 50;

    /// <summary>The narrow available width used to force wrapping without an explicit wrap width.</summary>
    private const double NarrowWidth = 40;

    /// <summary>The finite space offered during measurement.</summary>
    private const double AvailableSize = 200;

    /// <summary>Without a wrap width the overflow panel lays items out in a single row.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task WithoutWrapWidthUsesSingleRow()
    {
        var panel = CreatePanel();
        panel.Measure(new(AvailableSize, AvailableSize));
        await Assert.That(panel.WrapWidth).IsNaN();
        await Assert.That(panel.DesiredSize).IsEqualTo(new(ItemWidth * ItemCount, ItemHeight));
    }

    /// <summary>An explicit wrap width starts a new row before items would exceed it.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task WrapsAtWrapWidth()
    {
        var panel = CreatePanel();
        panel.WrapWidth = WrapWidth;
        panel.Measure(new(AvailableSize, AvailableSize));
        await Assert.That(panel.DesiredSize).IsEqualTo(new(ItemWidth, ItemHeight * ItemCount));
    }

    /// <summary>Without a wrap width the overflow panel wraps at the available width.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task WrapsAtAvailableWidthWhenWrapWidthIsUnset()
    {
        var panel = CreatePanel();
        panel.Measure(new(NarrowWidth, AvailableSize));
        await Assert.That(panel.DesiredSize).IsEqualTo(new(ItemWidth, ItemHeight * ItemCount));
    }

    /// <summary>Each item keeps its desired size after the overflow panel arranges it.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task KeepsItemSizesAfterArrange()
    {
        var panel = CreatePanel();
        panel.WrapWidth = WrapWidth;
        panel.Measure(new(AvailableSize, AvailableSize));
        panel.Arrange(new(0, 0, panel.DesiredSize.Width, panel.DesiredSize.Height));
        foreach (UIElement child in panel.Children)
        {
            await Assert.That(child.RenderSize).IsEqualTo(new(ItemWidth, ItemHeight));
        }
    }

    /// <summary>Creates an overflow panel holding fixed-size probe items.</summary>
    /// <returns>The populated panel.</returns>
    private static ToolBarOverflowPanel CreatePanel()
    {
        var panel = new ToolBarOverflowPanel();
        for (var index = 0; index < ItemCount; index++)
        {
            _ = panel.Children.Add(new Border { Width = ItemWidth, Height = ItemHeight });
        }

        return panel;
    }
}

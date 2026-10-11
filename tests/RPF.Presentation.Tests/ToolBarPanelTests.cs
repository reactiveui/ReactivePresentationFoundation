// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls.Primitives;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the tool bar panel defaults and vertical stack layout.</summary>
public sealed class ToolBarPanelTests
{
    /// <summary>The fixed width of each probe item.</summary>
    private const double ItemWidth = 30;

    /// <summary>The fixed height of each probe item.</summary>
    private const double ItemHeight = 10;

    /// <summary>The number of stacked probe items.</summary>
    private const int StackedItemCount = 2;

    /// <summary>The finite space offered during measurement.</summary>
    private const double AvailableSize = 200;

    /// <summary>The tool bar panel is a stack panel that stacks its items vertically by default.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task StacksItemsVerticallyByDefault()
    {
        var panel = new ToolBarPanel();
        await Assert.That(panel is StackPanel).IsTrue();
        await Assert.That(panel.Orientation).IsEqualTo(Orientation.Vertical);
        for (var index = 0; index < StackedItemCount; index++)
        {
            _ = panel.Children.Add(new Border { Width = ItemWidth, Height = ItemHeight });
        }

        panel.Measure(new(AvailableSize, AvailableSize));
        await Assert.That(panel.DesiredSize).IsEqualTo(new(ItemWidth, ItemHeight * StackedItemCount));
    }
}

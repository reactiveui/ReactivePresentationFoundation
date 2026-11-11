// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Presentation.Tests;

/// <summary>Verifies the StackPanel scrolling surface added for WPF parity.</summary>
[NotInParallel]
public sealed class StackPanelScrollingTests
{
    /// <summary>The child height.</summary>
    private const double ChildHeight = 50;

    /// <summary>The panel width.</summary>
    private const double PanelWidth = 100;

    /// <summary>The viewport height.</summary>
    private const double ViewHeight = 120;

    /// <summary>The number of children.</summary>
    private const int ChildCount = 6;

    /// <summary>The expected extent.</summary>
    private const double ExtentTotal = 300;

    /// <summary>The line step.</summary>
    private const double LineStep = 16;

    /// <summary>The scrollable limit.</summary>
    private const double MaxOffset = 180;

    /// <summary>Scrolling publishes extent, viewport and clamped offsets.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ScrollingPublishesMetricsAndClampsOffsets()
    {
        var panel = Create();

        await Assert.That(panel.ExtentHeight).IsEqualTo(ExtentTotal);
        await Assert.That(panel.ViewportHeight).IsEqualTo(ViewHeight);
        await Assert.That(panel.HasLogicalOrientationPublic).IsTrue();
        await Assert.That(panel.LogicalOrientationPublic).IsEqualTo(Orientation.Vertical);

        panel.LineDown();
        await Assert.That(panel.VerticalOffset).IsEqualTo(LineStep);
        panel.SetVerticalOffset(double.PositiveInfinity);
        await Assert.That(panel.VerticalOffset).IsEqualTo(MaxOffset);
        panel.PageUp();
        await Assert.That(panel.VerticalOffset).IsEqualTo(MaxOffset - ViewHeight);
        await Assert.That(() => panel.SetHorizontalOffset(double.NaN)).Throws<ArgumentOutOfRangeException>();
    }

    /// <summary>MakeVisible reveals a child that is below the viewport.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task MakeVisibleRevealsChild()
    {
        var panel = Create();
        var last = panel.Children[ChildCount - 1];

        _ = panel.MakeVisible(last, new(0, 0, PanelWidth, ChildHeight));

        await Assert.That(panel.VerticalOffset).IsEqualTo(ExtentTotal - ViewHeight);
    }

    /// <summary>Creates a measured, scroll-enabled panel.</summary>
    /// <returns>The panel.</returns>
    private static StackPanel Create()
    {
        StackPanel panel = new() { CanVerticallyScroll = true, ScrollOwner = new() };
        for (var i = 0; i < ChildCount; i++)
        {
            _ = panel.Children.Add(new Border { Height = ChildHeight, Width = PanelWidth });
        }

        panel.Measure(new(PanelWidth, ViewHeight));
        panel.Arrange(new(0, 0, PanelWidth, ViewHeight));
        return panel;
    }
}

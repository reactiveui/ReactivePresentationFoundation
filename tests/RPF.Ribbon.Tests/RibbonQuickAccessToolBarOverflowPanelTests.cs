// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls;
using System.Windows.Controls.Ribbon.Primitives;
using System.Windows.Media;

namespace RPF.Ribbon.Tests;

/// <summary>Tests the panel that shows the controls of the quick access toolbar that do not fit, side by side, in the overflow popup.</summary>
public sealed class RibbonQuickAccessToolBarOverflowPanelTests
{
    /// <summary>The width of the first control.</summary>
    private const double FirstWidth = 30;

    /// <summary>The width of the second control.</summary>
    private const double SecondWidth = 50;

    /// <summary>The height of the first control.</summary>
    private const double FirstHeight = 10;

    /// <summary>The height of the second control, which is the larger one.</summary>
    private const double SecondHeight = 24;

    /// <summary>The height the panel is arranged with.</summary>
    private const double FinalHeight = 40;

    /// <summary>The width the panel is arranged with.</summary>
    private const double FinalWidth = 200;

    /// <summary>Verifies the panel is as wide as its controls together and as high as the highest one, without a limit of width.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task DesiredSizeSumsTheWidthsAndTakesTheLargestHeight()
    {
        var panel = CreatePanel();

        panel.Measure(new(double.PositiveInfinity, FinalHeight));

        await Assert.That(panel.DesiredSize).IsEqualTo(new(FirstWidth + SecondWidth, SecondHeight));
    }

    /// <summary>Verifies the controls are arranged side by side, each as wide as it asks for and at least as high as the panel.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ControlsAreArrangedSideBySide()
    {
        var panel = CreatePanel();
        panel.Measure(new(FinalWidth, FinalHeight));

        panel.Arrange(new(0, 0, FinalWidth, FinalHeight));
        var first = panel.Children[0];
        var second = panel.Children[1];

        await Assert.That(VisualTreeHelper.GetOffset(first).X).IsEqualTo(0);
        await Assert.That(first.RenderSize).IsEqualTo(new(FirstWidth, FinalHeight));
        await Assert.That(VisualTreeHelper.GetOffset(second).X).IsEqualTo(FirstWidth);
        await Assert.That(second.RenderSize).IsEqualTo(new(SecondWidth, FinalHeight));
    }

    /// <summary>Verifies an empty panel needs no room.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task EmptyPanelNeedsNoRoom()
    {
        var panel = new RibbonQuickAccessToolBarOverflowPanel();

        panel.Measure(new(FinalWidth, FinalHeight));

        await Assert.That(panel.DesiredSize).IsEqualTo(default(Size));
    }

    /// <summary>Creates a panel with two controls of different sizes.</summary>
    /// <returns>The panel.</returns>
    private static RibbonQuickAccessToolBarOverflowPanel CreatePanel()
    {
        var panel = new RibbonQuickAccessToolBarOverflowPanel();
        _ = panel.Children.Add(new Border { Width = FirstWidth, Child = new Border { Height = FirstHeight } });
        _ = panel.Children.Add(new Border { Width = SecondWidth, Child = new Border { Height = SecondHeight } });
        return panel;
    }
}

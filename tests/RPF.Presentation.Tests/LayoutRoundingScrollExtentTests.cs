// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls;
using System.Windows.Media;

namespace RPF.Presentation.Tests;

/// <summary>
/// Pins the extent rounding of dotnet/wpf v11.0.0 VirtualizingStackPanel.cs (IScrollInfo.ExtentWidth and ExtentHeight): with layout rounding the extent
/// is rounded so that it agrees with the rounded desired size.
/// </summary>
public sealed class LayoutRoundingScrollExtentTests
{
    /// <summary>The tolerance of the expected values.</summary>
    private const double Tolerance = 1e-9;

    /// <summary>The number of children.</summary>
    private const int ChildCount = 3;

    /// <summary>The height of each child, which keeps the extent fractional.</summary>
    private const double ChildHeight = 10.4;

    /// <summary>The size of the viewport.</summary>
    private const double Viewport = 100;

    /// <summary>The scale of a 96 DPI screen.</summary>
    private const double Scale100 = 1.0;

    /// <summary>The scale of a 144 DPI screen.</summary>
    private const double Scale150 = 1.5;

    /// <summary>The extent height at scale 1: 31.2 rounds to 31.</summary>
    private const double RoundedHeight100 = 31;

    /// <summary>The extent height at scale 1.5: 46.8 pixels round to 47 pixels.</summary>
    private const double RoundedHeightPixels150 = 47;

    /// <summary>The extent width at scale 1: 12.3 rounds to 12.</summary>
    private const double RoundedWidth100 = 12;

    /// <summary>Pixel scrolling reports the extent rounded to a device pixel with layout rounding (VirtualizingStackPanel, IScrollInfo.ExtentHeight).</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ExtentHeightIsRounded()
    {
        var panel = CreatePanel(true, Scale100);

        await Assert.That(panel.ExtentHeight).IsEqualTo(RoundedHeight100).Within(Tolerance);
        await Assert.That(panel.ExtentWidth).IsEqualTo(RoundedWidth100).Within(Tolerance);
    }

    /// <summary>The extent is rounded to the pixel grid of a high DPI screen (UIElement.RoundLayoutValue).</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ExtentHeightIsRoundedAtHighDpi()
    {
        var panel = CreatePanel(true, Scale150);

        await Assert.That(panel.ExtentHeight).IsEqualTo(RoundedHeightPixels150 / Scale150).Within(Tolerance);
    }

    /// <summary>Without layout rounding the extent is the sum of the child lengths.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ExtentHeightIsNotRoundedWithoutTheProperty()
    {
        var panel = CreatePanel(false, Scale100);

        await Assert.That(panel.ExtentHeight).IsEqualTo(ChildCount * ChildHeight).Within(Tolerance);
    }

    /// <summary>Builds a pixel scrolling panel of fractional children.</summary>
    /// <param name="rounding">Whether the panel turns layout rounding on.</param>
    /// <param name="scale">The DPI scale of the root.</param>
    /// <returns>The laid out panel.</returns>
    private static VirtualizingStackPanel CreatePanel(bool rounding, double scale)
    {
        var panel = new VirtualizingStackPanel { CanVerticallyScroll = true, UseLayoutRounding = rounding };
        VirtualizingPanel.SetScrollUnit(panel, ScrollUnit.Pixel);
        for (var index = 0; index < ChildCount; index++)
        {
            _ = panel.Children.Add(new Box());
        }

        VisualTreeHelper.SetRootDpi(panel, new(scale, scale));
        panel.Measure(new(Viewport, Viewport));
        panel.Arrange(new(0, 0, Viewport, Viewport));
        return panel;
    }

    /// <summary>Provides a child of a fractional size that layout rounding does not touch.</summary>
    private sealed class Box : UIElement
    {
        /// <summary>The width of the child, which keeps the extent fractional.</summary>
        private const double ChildWidth = 12.3;

        /// <summary>Measures to the fractional size.</summary>
        /// <param name="availableSize">The available size.</param>
        /// <returns>The fractional size.</returns>
        protected override Size MeasureCore(Size availableSize) => new(ChildWidth, ChildHeight);
    }
}

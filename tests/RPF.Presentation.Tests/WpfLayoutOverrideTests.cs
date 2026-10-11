// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Verifies existing WPF custom layout overrides dispatch through RPF.</summary>
public sealed class WpfLayoutOverrideTests
{
    /// <summary>The native probe's available width.</summary>
    private const double AvailableWidth = 120;

    /// <summary>The native probe's available height.</summary>
    private const double AvailableHeight = 90;

    /// <summary>The native probe's desired dimension.</summary>
    private const double DesiredDimension = 10;

    /// <summary>The native probe's arranged width.</summary>
    private const double ArrangedWidth = 20;

    /// <summary>The native probe's arranged height.</summary>
    private const double ArrangedHeight = 30;

    /// <summary>The native probe's horizontal offset.</summary>
    private const double OffsetX = 50;

    /// <summary>The overflowing width observed in the native probe.</summary>
    private const double OverflowWidth = 300;

    /// <summary>The overflowing height observed in the native probe.</summary>
    private const double OverflowHeight = 200;

    /// <summary>Verifies custom measure and arrange overrides and the native observed alignment.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CustomWpfOverridesSupplyDesiredAndRenderSizes()
    {
        var element = new CustomElement(new(ArrangedWidth, ArrangedHeight));
        element.Measure(new(AvailableWidth, AvailableHeight));
        element.Arrange(new(0, 0, AvailableWidth, AvailableHeight));

        await Assert.That(element.DesiredSize).IsEqualTo(new(DesiredDimension, DesiredDimension));
        await Assert.That(element.RenderSize).IsEqualTo(new(ArrangedWidth, ArrangedHeight));
        await Assert.That(element.Bounds).IsEqualTo(new(OffsetX, ArrangedHeight, ArrangedWidth, ArrangedHeight));
        await Assert.That(element.MeasureCount).IsEqualTo(1);
        await Assert.That(element.ArrangeCount).IsEqualTo(1);
    }

    /// <summary>Verifies alignment against native layout when the returned size exceeds the measured desire or the allocated space.</summary>
    /// <param name="alignment">The horizontal alignment.</param>
    /// <param name="overflow">Whether the returned size exceeds the allocated space.</param>
    /// <param name="expectedX">The native observed horizontal offset.</param>
    /// <param name="expectedY">The native observed vertical offset.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(HorizontalAlignment.Left, false, 0D, 30D)]
    [Arguments(HorizontalAlignment.Center, false, 50D, 30D)]
    [Arguments(HorizontalAlignment.Right, false, 100D, 30D)]
    [Arguments(HorizontalAlignment.Stretch, false, 50D, 30D)]
    [Arguments(HorizontalAlignment.Left, true, 0D, 0D)]
    [Arguments(HorizontalAlignment.Center, true, -90D, 0D)]
    [Arguments(HorizontalAlignment.Right, true, -180D, 0D)]
    [Arguments(HorizontalAlignment.Stretch, true, 0D, 0D)]
    public async Task CustomArrangeResultMatchesNativeAlignment(HorizontalAlignment alignment, bool overflow, double expectedX, double expectedY)
    {
        var size = overflow ? new Size(OverflowWidth, OverflowHeight) : new(ArrangedWidth, ArrangedHeight);
        var element = new CustomElement(size) { HorizontalAlignment = alignment };
        element.Measure(new(AvailableWidth, AvailableHeight));
        element.Arrange(new(0, 0, AvailableWidth, AvailableHeight));

        await Assert.That(element.RenderSize).IsEqualTo(size);
        await Assert.That(element.Bounds).IsEqualTo(new(expectedX, expectedY, size.Width, size.Height));
    }

    /// <summary>Provides custom WPF layout hooks without RPF-specific overrides.</summary>
    /// <param name="arrangedSize">The returned arrangement size.</param>
    private sealed class CustomElement(Size arrangedSize) : FrameworkElement
    {
        /// <summary>Gets the number of measurement calls.</summary>
        public int MeasureCount { get; private set; }

        /// <summary>Gets the number of arrangement calls.</summary>
        public int ArrangeCount { get; private set; }

        /// <inheritdoc/>
        protected override Size MeasureOverride(Size availableSize)
        {
            MeasureCount++;
            return new(DesiredDimension, DesiredDimension);
        }

        /// <inheritdoc/>
        protected override Size ArrangeOverride(Size finalSize)
        {
            ArrangeCount++;
            return arrangedSize;
        }
    }
}

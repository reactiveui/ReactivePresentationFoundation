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

    /// <summary>Verifies custom measure and arrange overrides and the native observed alignment.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CustomWpfOverridesSupplyDesiredAndRenderSizes()
    {
        var element = new CustomElement();
        element.Measure(new(AvailableWidth, AvailableHeight));
        element.Arrange(new(0, 0, AvailableWidth, AvailableHeight));

        await Assert.That(element.DesiredSize).IsEqualTo(new(DesiredDimension, DesiredDimension));
        await Assert.That(element.RenderSize).IsEqualTo(new(ArrangedWidth, ArrangedHeight));
        await Assert.That(element.Bounds).IsEqualTo(new(OffsetX, ArrangedHeight, ArrangedWidth, ArrangedHeight));
        await Assert.That(element.MeasureCount).IsEqualTo(1);
        await Assert.That(element.ArrangeCount).IsEqualTo(1);
    }

    /// <summary>Provides custom WPF layout hooks without RPF-specific overrides.</summary>
    private sealed class CustomElement : FrameworkElement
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
            return new(ArrangedWidth, ArrangedHeight);
        }
    }
}

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;

namespace RPF.Presentation.Tests;

/// <summary>Verifies <see cref="BorderGapMaskConverter"/> against WPF behavior.</summary>
public sealed class BorderGapMaskConverterTests
{
    /// <summary>The header width used by the valid-input cases.</summary>
    private const double HeaderWidth = 10D;

    /// <summary>The border width used by the valid-input cases.</summary>
    private const double BorderWidth = 100D;

    /// <summary>The border height used by the valid-input cases.</summary>
    private const double BorderHeight = 50D;

    /// <summary>The line width used by the valid-input cases.</summary>
    private const double LineWidth = 5D;

    /// <summary>Verifies that numeric and string line widths both produce a visual brush mask.</summary>
    /// <returns>A task that completes when the checks pass.</returns>
    [Test]
    public async Task ValidValuesProduceVisualBrush()
    {
        var converter = new BorderGapMaskConverter();
        var values = new object[] { HeaderWidth, BorderWidth, BorderHeight };

        await Assert.That(converter.Convert(values, typeof(Brush), LineWidth, CultureInfo.InvariantCulture)).IsTypeOf<VisualBrush>();
        await Assert.That(converter.Convert(values, typeof(Brush), "5", CultureInfo.InvariantCulture)).IsTypeOf<VisualBrush>();
    }

    /// <summary>Verifies that a zero-sized border returns null.</summary>
    /// <returns>A task that completes when the checks pass.</returns>
    [Test]
    public async Task ZeroSizedBorderReturnsNull()
    {
        var converter = new BorderGapMaskConverter();
        var result = converter.Convert([HeaderWidth, 0D, BorderHeight], typeof(Brush), LineWidth, CultureInfo.InvariantCulture);

        await Assert.That(result).IsNull();
    }

    /// <summary>Verifies that invalid input returns the unset value.</summary>
    /// <returns>A task that completes when the checks pass.</returns>
    [Test]
    public async Task InvalidInputReturnsUnsetValue()
    {
        var converter = new BorderGapMaskConverter();

        await Assert.That(converter.Convert([HeaderWidth, BorderWidth], typeof(Brush), LineWidth, CultureInfo.InvariantCulture)).IsSameReferenceAs(DependencyProperty.UnsetValue);
        await Assert.That(converter.Convert([HeaderWidth, BorderWidth, BorderHeight], typeof(Brush), null, CultureInfo.InvariantCulture)).IsSameReferenceAs(DependencyProperty.UnsetValue);
        await Assert.That(converter.Convert([HeaderWidth, BorderWidth, BorderHeight], typeof(Brush), true, CultureInfo.InvariantCulture)).IsSameReferenceAs(DependencyProperty.UnsetValue);
    }

    /// <summary>Verifies that ConvertBack returns the do-nothing marker.</summary>
    /// <returns>A task that completes when the checks pass.</returns>
    [Test]
    public async Task ConvertBackReturnsDoNothing()
    {
        var converter = new BorderGapMaskConverter();
        var result = converter.ConvertBack(new(), [typeof(double)], null, CultureInfo.InvariantCulture);

        await Assert.That(result).IsEquivalentTo(new object[] { Binding.DoNothing });
    }
}

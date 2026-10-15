// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;

namespace NameCompatibilityFixture;

/// <summary>Uses the same converter caller with the Windows WPF and portable source SDK backends.</summary>
public static class KnownSignatureGaps
{
    /// <summary>Builds a border from documented string forms and verifies mutable value reassignment.</summary>
    /// <returns>The successful fixture marker when conversion, discovery, and assignment work.</returns>
    public static int ConverterSourceSdkExample()
    {
        const int Success = 31;
        const double UpdatedLeftPadding = 10;
        const double ExpectedTopPadding = 4;
        const double ExpectedRadius = 8;
        const double Tolerance = 1e-12;
        var thickness = new ThicknessConverter();
        var radius = new CornerRadiusConverter();
        var border = new Border
        {
            Margin = (Thickness)thickness.ConvertFrom(typeDescriptorContext: null, cultureInfo: CultureInfo.InvariantCulture, source: "4,8")!,
            Padding = (Thickness)thickness.ConvertFromInvariantString("6px,3pt")!,
            BorderThickness = (Thickness)thickness.ConvertFromInvariantString("1")!,
            CornerRadius = (CornerRadius)radius.ConvertFromInvariantString("8")!,
        };
        var padding = border.Padding;
        padding.Left = UpdatedLeftPadding;
        border.Padding = padding;
        var text = thickness.ConvertTo(typeDescriptorContext: null, cultureInfo: CultureInfo.InvariantCulture, value: padding, destinationType: typeof(string)) as string;
        var roundTrip = text is null ? default : (Thickness)thickness.ConvertFromInvariantString(text)!;
        var discovered = TypeDescriptor.GetConverter(typeof(CornerRadius));
        return border.Margin == new Thickness(ExpectedTopPadding, ExpectedRadius, ExpectedTopPadding, ExpectedRadius)
            && Math.Abs(border.Padding.Left - UpdatedLeftPadding) <= Tolerance && Math.Abs(border.Padding.Top - ExpectedTopPadding) <= Tolerance
            && roundTrip == border.Padding && border.CornerRadius == new CornerRadius(ExpectedRadius)
            && discovered.GetType() == typeof(CornerRadiusConverter) ? Success : 0;
    }
}

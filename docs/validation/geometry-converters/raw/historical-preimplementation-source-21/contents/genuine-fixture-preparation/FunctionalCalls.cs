// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Globalization;
using System.Windows;

namespace NameCompatibilityFixture;

/// <summary>Shared callers prepared against public WPF contracts before any candidate converter class.</summary>
public static partial class KnownSignatureGaps
{
    private const int Success = 31;

    public static int ThicknessDocumentedStringGrammar()
    {
        var converter = new ThicknessConverter();
        var uniform = converter.ConvertFrom(typeDescriptorContext: null, cultureInfo: CultureInfo.InvariantCulture, source: "5");
        var pair = converter.ConvertFromInvariantString("1,2");
        var four = converter.ConvertFromInvariantString("1,2,3,4");
        return IsThickness(uniform, 5, 5, 5, 5) && IsThickness(pair, 1, 2, 1, 2)
            && IsThickness(four, 1, 2, 3, 4) ? Success : 0;
    }

    public static int ThicknessDocumentedLengthUnits()
    {
        var converter = new ThicknessConverter();
        var four = converter.ConvertFromInvariantString("1in,2.54cm,72pt,96px");
        var pair = converter.ConvertFromInvariantString("0.5in,36pt");
        return IsThickness(four, 96, 96, 96, 96) && IsThickness(pair, 48, 48, 48, 48) ? Success : 0;
    }

    public static int CornerRadiusDocumentedStringGrammar()
    {
        var converter = new CornerRadiusConverter();
        var uniform = converter.ConvertFrom(typeDescriptorContext: null, cultureInfo: CultureInfo.InvariantCulture, source: "7");
        var four = converter.ConvertFromInvariantString("1,2,3,4");
        return IsRadius(uniform, 7, 7, 7, 7) && IsRadius(four, 1, 2, 3, 4) ? Success : 0;
    }

    public static int TypeDescriptorFindsFunctionalConverters()
    {
        var thickness = TypeDescriptor.GetConverter(typeof(Thickness));
        var radius = TypeDescriptor.GetConverter(typeof(CornerRadius));
        return thickness.GetType() == typeof(ThicknessConverter) && radius.GetType() == typeof(CornerRadiusConverter)
            && thickness.CanConvertFrom(typeof(string)) && radius.CanConvertFrom(typeof(string))
            && IsThickness(thickness.ConvertFromInvariantString("1,2"), 1, 2, 1, 2)
            && IsRadius(radius.ConvertFromInvariantString("1,2,3,4"), 1, 2, 3, 4) ? Success : 0;
    }

    public static int InvariantFiniteStringRoundTrips()
    {
        var thickness = new ThicknessConverter();
        var radius = new CornerRadiusConverter();
        var t = new Thickness(1.25, 2.5, 3.75, 4);
        var r = new CornerRadius(4, 3.75, 2.5, 1.25);
        var tText = thickness.ConvertTo(typeDescriptorContext: null, cultureInfo: CultureInfo.InvariantCulture, value: t, destinationType: typeof(string));
        var rText = radius.ConvertTo(typeDescriptorContext: null, cultureInfo: CultureInfo.InvariantCulture, value: r, destinationType: typeof(string));
        return thickness.CanConvertTo(typeDescriptorContext: null, destinationType: typeof(string))
            && radius.CanConvertTo(typeDescriptorContext: null, destinationType: typeof(string))
            && tText is string ts && rText is string rs
            && IsThickness(thickness.ConvertFromInvariantString(ts), 1.25, 2.5, 3.75, 4)
            && IsRadius(radius.ConvertFromInvariantString(rs), 4, 3.75, 2.5, 1.25) ? Success : 0;
    }

    private static bool Near(double actual, double expected) => Math.Abs(actual - expected) <= 1e-12;
    private static bool IsThickness(object? value, double left, double top, double right, double bottom) => value is Thickness t
        && Near(t.Left, left) && Near(t.Top, top) && Near(t.Right, right) && Near(t.Bottom, bottom);
    private static bool IsRadius(object? value, double topLeft, double topRight, double bottomRight, double bottomLeft) => value is CornerRadius r
        && Near(r.TopLeft, topLeft) && Near(r.TopRight, topRight) && Near(r.BottomRight, bottomRight) && Near(r.BottomLeft, bottomLeft);
}

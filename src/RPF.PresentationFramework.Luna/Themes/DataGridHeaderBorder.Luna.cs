// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/Themes/PresentationFramework.Luna/Microsoft/Windows/Themes/DataGridHeaderBorder.cs.
using System.Windows;
using System.Windows.Media;

namespace Microsoft.Windows.Themes;

/// <content>Gives the data grid header the color scheme of the Luna theme.</content>
public sealed partial class DataGridHeaderBorder
{
    /// <summary>Identifies the <see cref="ThemeColor"/> dependency property.</summary>
    public static readonly DependencyProperty ThemeColorProperty = DependencyProperty.Register(
        nameof(ThemeColor),
        typeof(ThemeColor),
        typeof(DataGridHeaderBorder),
        new FrameworkPropertyMetadata(ThemeColor.NormalColor, OnThemeColorChanged),
        IsValidThemeColor);

    /// <summary>The colors of the blue color scheme.</summary>
    private static readonly HeaderPalette Blue = new(
        Fill(Color.FromArgb(0xFF, 0xEB, 0xEA, 0xDB), Color.FromArgb(0xFF, 0xCB, 0xC7, 0xB8)),
        Fill(Color.FromArgb(0xFF, 0xFA, 0xF9, 0xF4), Color.FromArgb(0xFF, 0xEC, 0xE9, 0xD8)),
        PressedFill(Color.FromArgb(0xFF, 0xC1, 0xC2, 0xB8), Color.FromArgb(0xFF, 0xDE, 0xDF, 0xD8)),
        Solid(Color.FromArgb(0xFF, 0xA5, 0xA5, 0x97)),
        CreateOrangeTabStroke(),
        CreateOrangeTabFill());

    /// <summary>The colors of the olive color scheme, which differs from the blue one in its tab.</summary>
    private static readonly HeaderPalette Olive = Blue with
    {
        TabStroke = CreatePen(Color.FromArgb(0xFF, 0xCF, 0x72, 0x25)),
        TabFill = Gradient(new(1, 0), (Color.FromArgb(0xFF, 0xE3, 0x91, 0x4F), 0), (Color.FromArgb(0xFF, 0xE3, 0x91, 0x4F), 1)),
    };

    /// <summary>Gets or sets the color scheme of the header: blue, olive or silver.</summary>
    /// <exception cref="ArgumentException">The value is no color scheme.</exception>
    public ThemeColor ThemeColor
    {
        get => (ThemeColor)GetValue(ThemeColorProperty)!;
        set => SetValue(ThemeColorProperty, value);
    }

    /// <summary>Gets the colors of the color scheme.</summary>
    private HeaderPalette Palette
    {
        get
        {
            var themeColor = ThemeColor;
            if (themeColor == ThemeColor.Metallic)
            {
                return Silver;
            }

            return themeColor == ThemeColor.Homestead ? Olive : Blue;
        }
    }

    /// <summary>Determines whether a value is a color scheme.</summary>
    /// <param name="o">The value.</param>
    /// <returns>Whether the value can be set.</returns>
    private static bool IsValidThemeColor(object? o) => o is ThemeColor.NormalColor or ThemeColor.Homestead or ThemeColor.Metallic;

    /// <summary>Lays the header out and draws it again in its new color scheme.</summary>
    /// <param name="d">The header.</param>
    /// <param name="e">The change.</param>
    private static void OnThemeColorChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var border = (DataGridHeaderBorder)d;
        border.InvalidateMeasure();
        border.InvalidateArrange();
        border.InvalidateVisual();
    }
}

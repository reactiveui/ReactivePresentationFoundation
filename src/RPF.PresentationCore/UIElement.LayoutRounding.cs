// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/UIElement.cs.
using System.Windows.Media;

namespace System.Windows;

/// <summary>Provides the layout rounding helpers that snap layout values to device pixels.</summary>
public partial class UIElement
{
    /// <summary>The DPI scale at which values are rounded to whole numbers.</summary>
    private const double UnitDpiScale = 1.0;

    /// <summary>Gets whether layout rounding applies to this element.</summary>
    internal virtual bool IsLayoutRoundingEnabled => false;

    /// <summary>Rounds a size to integer values for layout purposes, compensating for high DPI screen coordinates.</summary>
    /// <param name="size">The size to round.</param>
    /// <param name="dpiScaleX">The DPI scale along the x dimension.</param>
    /// <param name="dpiScaleY">The DPI scale along the y dimension.</param>
    /// <returns>The size rounded under the screen DPI.</returns>
    internal static Size RoundLayoutSize(Size size, double dpiScaleX, double dpiScaleY) =>
        new(RoundLayoutValue(size.Width, dpiScaleX), RoundLayoutValue(size.Height, dpiScaleY));

    /// <summary>Calculates the value to be used for layout rounding at high DPI.</summary>
    /// <param name="value">The value to round.</param>
    /// <param name="dpiScale">The ratio of the screen DPI to the layout DPI.</param>
    /// <returns>The value that produces layout rounding on screen, or the value itself when rounding produces one that layout cannot use.</returns>
    internal static double RoundLayoutValue(double value, double dpiScale)
    {
        // If the DPI scale is 1, DPI-aware rounding is not needed.
        if (AreLayoutCoordinatesClose(dpiScale, UnitDpiScale))
        {
            return Math.Round(value);
        }

        var newValue = Math.Round(value * dpiScale) / dpiScale;

        // If rounding produces a value unacceptable to layout (NaN, Infinity or MaxValue), use the original value.
        return double.IsNaN(newValue) || double.IsInfinity(newValue) || AreLayoutCoordinatesClose(newValue, double.MaxValue) ? value : newValue;
    }

    /// <summary>Rounds the size and the offset of a rectangle.</summary>
    /// <param name="rect">The rectangle to round.</param>
    /// <param name="dpiScaleX">The DPI scale along the x dimension.</param>
    /// <param name="dpiScaleY">The DPI scale along the y dimension.</param>
    /// <returns>The rounded rectangle.</returns>
    internal static Rect RoundLayoutRect(Rect rect, double dpiScaleX, double dpiScaleY) => new(
        RoundLayoutValue(rect.X, dpiScaleX),
        RoundLayoutValue(rect.Y, dpiScaleY),
        RoundLayoutValue(rect.Width, dpiScaleX),
        RoundLayoutValue(rect.Height, dpiScaleY));

    /// <summary>Gets the DPI scale of the root of this element's visual tree.</summary>
    /// <returns>The DPI scale.</returns>
    internal DpiScale GetDpi() => VisualTreeHelper.GetDpi(this);

    /// <summary>Rounds the slot an arrangement was asked for when layout rounding applies, as UIElement.Arrange does before ArrangeCore.</summary>
    /// <param name="finalRect">The slot the parent allocated.</param>
    /// <returns>The slot to arrange in.</returns>
    private Rect RoundArrangeSlot(Rect finalRect)
    {
        if (finalRect.IsEmpty || !IsLayoutRoundingEnabled)
        {
            return finalRect;
        }

        var dpi = GetDpi();
        return RoundLayoutRect(finalRect, dpi.DpiScaleX, dpi.DpiScaleY);
    }
}

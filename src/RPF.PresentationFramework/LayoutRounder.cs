// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Rounds layout values to device pixels when layout rounding is enabled and returns them unchanged otherwise.</summary>
/// <param name="IsEnabled">Whether values are rounded.</param>
/// <param name="ScaleX">The DPI scale along the x dimension.</param>
/// <param name="ScaleY">The DPI scale along the y dimension.</param>
internal readonly record struct LayoutRounder(bool IsEnabled, double ScaleX, double ScaleY)
{
    /// <summary>Rounds a value along the x dimension.</summary>
    /// <param name="value">The value.</param>
    /// <returns>The rounded value, or the value itself when rounding is disabled.</returns>
    internal double RoundX(double value) => IsEnabled ? UIElement.RoundLayoutValue(value, ScaleX) : value;

    /// <summary>Rounds a value along the y dimension.</summary>
    /// <param name="value">The value.</param>
    /// <returns>The rounded value, or the value itself when rounding is disabled.</returns>
    internal double RoundY(double value) => IsEnabled ? UIElement.RoundLayoutValue(value, ScaleY) : value;

    /// <summary>Rounds both dimensions of a size.</summary>
    /// <param name="size">The size.</param>
    /// <returns>The rounded size, or the size itself when rounding is disabled or the size is empty.</returns>
    internal Size RoundSize(Size size) => IsEnabled && !size.IsEmpty ? UIElement.RoundLayoutSize(size, ScaleX, ScaleY) : size;

    /// <summary>Rounds the offset and the size of a rectangle.</summary>
    /// <param name="rect">The rectangle.</param>
    /// <returns>The rounded rectangle, or the rectangle itself when rounding is disabled or the rectangle is empty.</returns>
    internal Rect RoundRect(Rect rect) => IsEnabled && !rect.IsEmpty ? UIElement.RoundLayoutRect(rect, ScaleX, ScaleY) : rect;

    /// <summary>Computes the combined horizontal and vertical extent of a margin, rounded as a whole.</summary>
    /// <param name="margin">The margin.</param>
    /// <returns>The horizontal extent in x and the vertical extent in y.</returns>
    internal Vector GetMarginExtent(Thickness margin) => new(RoundX(margin.Left + margin.Right), RoundY(margin.Top + margin.Bottom));
}

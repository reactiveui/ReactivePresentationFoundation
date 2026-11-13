// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Windows.Media;

namespace System.Windows.Xps.Serialization;

/// <summary>Formats values the way XPS markup writes them: culture-invariant, with commas between the numbers of a value.</summary>
internal static class XpsMarkupText
{
    /// <summary>Formats a number.</summary>
    /// <param name="value">The number.</param>
    /// <returns>The shortest text that reads back as the same number.</returns>
    internal static string Number(double value) => value.ToString("R", CultureInfo.InvariantCulture);

    /// <summary>Formats a point as <c>x,y</c>.</summary>
    /// <param name="point">The point.</param>
    /// <returns>The text.</returns>
    internal static string Point(Point point) => string.Create(CultureInfo.InvariantCulture, $"{point.X:R},{point.Y:R}");

    /// <summary>Formats a rectangle as <c>x,y,width,height</c>.</summary>
    /// <param name="rect">The rectangle.</param>
    /// <returns>The text.</returns>
    internal static string Rect(Rect rect) => string.Create(CultureInfo.InvariantCulture, $"{rect.X:R},{rect.Y:R},{rect.Width:R},{rect.Height:R}");

    /// <summary>Formats a matrix as its six numbers.</summary>
    /// <param name="matrix">The matrix.</param>
    /// <returns>The text.</returns>
    internal static string Matrix(Matrix matrix) =>
        string.Create(CultureInfo.InvariantCulture, $"{matrix.M11:R},{matrix.M12:R},{matrix.M21:R},{matrix.M22:R},{matrix.OffsetX:R},{matrix.OffsetY:R}");

    /// <summary>Formats a color as <c>#AARRGGBB</c>, or in the <c>sc#</c> form for a color given in scRGB.</summary>
    /// <param name="color">The color.</param>
    /// <returns>The text.</returns>
    internal static string Color(Color color) => color.ToString(CultureInfo.InvariantCulture).Replace(" ", string.Empty, StringComparison.Ordinal);

    /// <summary>Determines whether a rectangle has a position and a size that can be written.</summary>
    /// <param name="rect">The rectangle.</param>
    /// <returns>Whether the rectangle is not empty and all its numbers are finite.</returns>
    internal static bool IsRenderable(Rect rect) =>
        !rect.IsEmpty && double.IsFinite(rect.X) && double.IsFinite(rect.Y) && double.IsFinite(rect.Width) && double.IsFinite(rect.Height);
}

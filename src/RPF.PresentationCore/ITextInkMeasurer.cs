// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media;

/// <summary>Measures visible glyph ink independently of text advance and line spacing.</summary>
public interface ITextInkMeasurer : IFormattedTextMeasurer
{
    /// <summary>Measures visible ink using the default font face.</summary>
    /// <param name="text">The text.</param>
    /// <param name="fontSize">The font size.</param>
    /// <returns>The visible ink bounds relative to the drawing origin.</returns>
    Rect MeasureInk(string text, double fontSize);

    /// <summary>Measures visible ink using a requested font face.</summary>
    /// <param name="text">The text.</param>
    /// <param name="fontSize">The font size.</param>
    /// <param name="typeface">The requested font face.</param>
    /// <returns>The visible ink bounds relative to the drawing origin.</returns>
    Rect MeasureInk(string text, double fontSize, Typeface typeface);
}

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media;

namespace RPF.Media;

/// <summary>Supplies the shaped glyphs and outlines of a run of text, which the XPS serializer writes as glyph runs.</summary>
public interface ITextGlyphProvider
{
    /// <summary>Shapes a run of text into the glyphs the renderer draws for it.</summary>
    /// <param name="text">The text of the run.</param>
    /// <param name="fontSize">The font size in device-independent units.</param>
    /// <param name="typeface">The requested font face, or null for the font of plain text drawn without a face.</param>
    /// <param name="options">The direction and features.</param>
    /// <returns>The glyphs with the distance from the top of the text to its baseline, or null when the text cannot be shaped.</returns>
    ShapedText? ShapeGlyphs(string text, double fontSize, Typeface? typeface, TextShapingOptions options);

    /// <summary>Builds the outlines of the glyphs the renderer draws for a run of text.</summary>
    /// <param name="text">The text of the run.</param>
    /// <param name="fontSize">The font size in device-independent units.</param>
    /// <param name="typeface">The requested font face, or null for the font of plain text drawn without a face.</param>
    /// <param name="options">The direction and features.</param>
    /// <returns>The outlines relative to the top left of the text, whose baseline is at the distance <see cref="ShapedText.Baseline"/> below it; or null when there are none.</returns>
    Geometry? BuildOutline(string text, double fontSize, Typeface? typeface, TextShapingOptions options);
}

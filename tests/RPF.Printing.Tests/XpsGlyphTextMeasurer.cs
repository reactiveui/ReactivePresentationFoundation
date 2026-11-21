// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Media;
using RPF.Media;

namespace RPF.Printing.Tests;

/// <summary>A measurer that also shapes glyphs, as the Skia measurer does: one glyph for each character, in one run.</summary>
/// <param name="face">The face whose glyphs and advances the text takes.</param>
/// <param name="fontFile">The font file the runs name, or null for runs that name none.</param>
internal sealed class XpsGlyphTextMeasurer(GlyphTypeface face, string? fontFile) : XpsTextMeasurer(face), ITextGlyphProvider
{
    /// <summary>The distance from the top of plain text to its baseline, as a multiple of the font size; it differs from the baseline of text with a face.</summary>
    internal const double PlainBaselineFactor = 0.5;

    /// <summary>Gets or sets the outline that <see cref="BuildOutline"/> returns.</summary>
    internal Geometry? Outline { get; set; }

    /// <summary>Gets or sets the family name the runs name, or null for none.</summary>
    internal string? Family { get; set; }

    /// <summary>Gets or sets the face of the font file the runs name when it is a collection.</summary>
    internal int FaceIndex { get; set; }

    /// <inheritdoc/>
    public ShapedText? ShapeGlyphs(string text, double fontSize, Typeface? typeface, TextShapingOptions options)
    {
        var map = Face.CharacterToGlyphMap;
        var advances = Face.AdvanceWidths;
        var glyphs = new ushort[text.Length];
        var widths = new double[text.Length];
        var clusters = new int[text.Length];
        for (var index = 0; index < text.Length; index++)
        {
            glyphs[index] = map.TryGetValue(text[index], out var glyph) ? glyph : (ushort)0;
            widths[index] = advances[glyphs[index]] * fontSize;
            clusters[index] = index;
        }

        // Right-to-left glyphs are listed from left to right, like the renderer lists them.
        var rightToLeft = options.IsRightToLeft == true;
        if (rightToLeft)
        {
            Array.Reverse(glyphs);
            Array.Reverse(widths);
            Array.Reverse(clusters);
        }

        ShapedTextRun run = new(
            0,
            text.Length,
            fontFile,
            Family,
            FontWeights.Normal,
            FontStyles.Normal,
            StyleSimulations.None,
            rightToLeft,
            0,
            Measure(text, fontSize).Width,
            glyphs,
            widths,
            null,
            clusters)
        {
            FaceIndex = FaceIndex,
        };
        return new(typeface is null ? fontSize * PlainBaselineFactor : fontSize * BaselineFactor, [run]);
    }

    /// <inheritdoc/>
    public Geometry? BuildOutline(string text, double fontSize, Typeface? typeface, TextShapingOptions options) => Outline;
}

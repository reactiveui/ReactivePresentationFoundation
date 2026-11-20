// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Media;
using RPF.Media;

namespace RPF.Printing.Tests;

/// <summary>Measures text with the advances of a font file: a line is one and a fifth times as high as the font size, and its baseline is at four fifths of that size.</summary>
/// <param name="face">The face whose advances the text takes.</param>
internal class XpsTextMeasurer(GlyphTypeface face) : IFormattedTextMeasurer, ITextBaselineProvider, ITextDecorationMetricsProvider
{
    /// <summary>The height of a line, as a multiple of the font size.</summary>
    internal const double LineHeightFactor = 1.2;

    /// <summary>The distance from the top of a line to its baseline, as a multiple of the font size.</summary>
    internal const double BaselineFactor = 0.8;

    /// <summary>The underline position of the test font.</summary>
    private const double UnderlinePosition = 2;

    /// <summary>The strikethrough position of the test font.</summary>
    private const double StrikethroughPosition = -5;

    /// <summary>Gets the face.</summary>
    protected GlyphTypeface Face { get; } = face;

    /// <inheritdoc/>
    public Size Measure(string text, double fontSize)
    {
        var map = Face.CharacterToGlyphMap;
        var advances = Face.AdvanceWidths;
        var width = 0.0;
        foreach (var character in text)
        {
            width += advances[map.TryGetValue(character, out var glyph) ? glyph : (ushort)0] * fontSize;
        }

        return new(width, fontSize * LineHeightFactor);
    }

    /// <inheritdoc/>
    public Size Measure(string text, double fontSize, Typeface typeface) => Measure(text, fontSize);

    /// <inheritdoc/>
    public double MeasureBaseline(string text, double fontSize, Typeface typeface) => fontSize * BaselineFactor;

    /// <inheritdoc/>
    public TextDecorationMetrics MeasureDecorationMetrics(double fontSize, Typeface typeface) => new(UnderlinePosition, 1, StrikethroughPosition, 1);
}

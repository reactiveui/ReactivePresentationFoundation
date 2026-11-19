// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Media;

namespace RPF.Presentation.Tests;

/// <summary>Provides deterministic uniform glyph measurements, one em per character, for tests that place a pointer over text.</summary>
internal sealed class ContentPointerTextMeasurer : ITextShaper, ITextBaselineProvider, ITextDecorationMetricsProvider
{
    /// <summary>Places the underline below the baseline at one tenth of the font size.</summary>
    private const double UnderlineRatio = 0.1;

    /// <summary>Scales both decoration strokes with the font size.</summary>
    private const double ThicknessRatio = 0.05;

    /// <summary>Places the strike above the baseline.</summary>
    private const double StrikeRatio = -0.3;

    /// <inheritdoc/>
    public Size Measure(string text, double fontSize) => new(text.Length * fontSize, fontSize);

    /// <inheritdoc/>
    public Size Measure(string text, double fontSize, Typeface typeface) => Measure(text, fontSize);

    /// <inheritdoc/>
    public double MeasureBaseline(string text, double fontSize, Typeface typeface) => fontSize;

    /// <inheritdoc/>
    public TextDecorationMetrics MeasureDecorationMetrics(double fontSize, Typeface typeface) =>
        new(fontSize * UnderlineRatio, fontSize * ThicknessRatio, fontSize * StrikeRatio, fontSize * ThicknessRatio);

    /// <inheritdoc/>
    public IReadOnlyList<TextCluster> Shape(string text, double fontSize, Typeface typeface)
    {
        List<TextCluster> result = [];
        for (var index = 0; index < text.Length; index++)
        {
            result.Add(new(index, 1, index * fontSize, fontSize, false));
        }

        return result;
    }
}

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Measures every UTF-16 code unit as one em wide, so that positions reveal the visual order of text.</summary>
internal sealed class FixedAdvanceTextMeasurer : IFormattedTextMeasurer, RPF.Media.ITextBaselineProvider
{
    /// <summary>The baseline as a fraction of the font size.</summary>
    private const double AscentRatio = 0.8;

    /// <inheritdoc/>
    public Size Measure(string text, double fontSize) => new(text.Length * fontSize, fontSize);

    /// <inheritdoc/>
    public Size Measure(string text, double fontSize, Typeface typeface) => Measure(text, fontSize);

    /// <inheritdoc/>
    public double MeasureBaseline(string text, double fontSize, Typeface typeface) => fontSize * AscentRatio;
}

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Media;

namespace RPF.Presentation.Tests;

/// <summary>A measurer with fractional advances and a line height that depends on the font family.</summary>
internal class FractionalTextMeasurer : IFormattedTextMeasurer, ITextBaselineProvider
{
    /// <summary>The name of the family whose lines are taller.</summary>
    internal const string TallFamily = "Tall";

    /// <summary>The advance of a character as a fraction of the font size.</summary>
    internal const double AdvanceRatio = 0.44;

    /// <summary>The height of a line as a fraction of the font size.</summary>
    internal const double HeightRatio = 1.13;

    /// <summary>The height of a line of the tall family as a fraction of the font size.</summary>
    internal const double TallHeightRatio = 2;

    /// <summary>The baseline as a fraction of the font size.</summary>
    private const double BaselineRatio = 0.83;

    /// <inheritdoc/>
    public Size Measure(string text, double fontSize) => new(text.Length * fontSize * AdvanceRatio, fontSize * HeightRatio);

    /// <inheritdoc/>
    public Size Measure(string text, double fontSize, Typeface typeface) =>
        new(text.Length * fontSize * AdvanceRatio, fontSize * (typeface.FontFamily.Source == TallFamily ? TallHeightRatio : HeightRatio));

    /// <inheritdoc/>
    public double MeasureBaseline(string text, double fontSize, Typeface typeface) => fontSize * BaselineRatio;
}

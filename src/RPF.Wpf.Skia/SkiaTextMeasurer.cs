// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Wpf.Skia;

/// <summary>Provides skia text measurer behavior.</summary>
public sealed class SkiaTextMeasurer : ITextShaper, ITextInkMeasurer, RPF.Media.ITextBaselineProvider
{
    /// <inheritdoc/>
    /// <param name = "text">The text value.</param>
    /// <param name = "fontSize">The fontSize value.</param>
    /// <param name = "typeface">The typeface value.</param>
    public Size Measure(string text, double fontSize, Typeface typeface)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(typeface);
        ValidateFontSize(fontSize);
        using var layout = SkiaTextLayout.Create(text, fontSize, typeface);
        return new(layout.Width, layout.Height);
    }

    /// <summary>Performs the measure operation.</summary>
    /// <param name = "text">The text value.</param>
    /// <param name = "fontSize">The fontSize value.</param>
    /// <returns>The operation result.</returns>
    public Size Measure(string text, double fontSize)
    {
        ArgumentNullException.ThrowIfNull(text);
        ValidateFontSize(fontSize);
        using var font = new SKFont(SkiaFontProvider.Default, (float)fontSize);
        if (SkiaFontProvider.Covers(font, text))
        {
            return new(font.MeasureText(text), font.Spacing);
        }

        using var layout = SkiaTextLayout.Create(text, fontSize, SkiaFontProvider.DefaultTypeface);
        return new(layout.Width, layout.Height);
    }

    /// <inheritdoc/>
    public Rect MeasureInk(string text, double fontSize)
    {
        ArgumentNullException.ThrowIfNull(text);
        ValidateFontSize(fontSize);
        using var layout = SkiaTextLayout.Create(text, fontSize, SkiaFontProvider.DefaultTypeface);
        return layout.GetInkBounds(fontSize);
    }

    /// <inheritdoc/>
    public Rect MeasureInk(string text, double fontSize, Typeface typeface)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(typeface);
        ValidateFontSize(fontSize);
        using var layout = SkiaTextLayout.Create(text, fontSize, typeface);
        return layout.GetInkBounds(fontSize);
    }

    /// <inheritdoc/>
    /// <param name = "text">The text value.</param>
    /// <param name = "fontSize">The fontSize value.</param>
    /// <param name = "typeface">The typeface value.</param>
    public IReadOnlyList<TextCluster> Shape(string text, double fontSize, Typeface typeface)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(typeface);
        ValidateFontSize(fontSize);
        using var layout = SkiaTextLayout.Create(text, fontSize, typeface);
        return layout.GetClusters(text);
    }

    /// <inheritdoc/>
    double RPF.Media.ITextBaselineProvider.MeasureBaseline(string text, double fontSize, Typeface typeface)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(typeface);
        ValidateFontSize(fontSize);
        using var layout = SkiaTextLayout.Create(text, fontSize, typeface);
        return layout.Ascent;
    }

    /// <summary>Validates a font size representable by Skia.</summary>
    /// <param name="fontSize">The requested font size.</param>
    private static void ValidateFontSize(double fontSize)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(fontSize);
        if (double.IsFinite(fontSize) && fontSize <= float.MaxValue)
        {
            return;
        }

        throw new ArgumentOutOfRangeException(nameof(fontSize));
    }
}

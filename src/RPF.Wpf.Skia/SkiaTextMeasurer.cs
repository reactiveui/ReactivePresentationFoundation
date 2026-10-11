// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Wpf.Skia;

/// <summary>Provides skia text measurer behavior.</summary>
public sealed class SkiaTextMeasurer : ITextMeasurer
{
    /// <summary>Performs the measure operation.</summary>
    /// <param name = "text">The text value.</param>
    /// <param name = "fontSize">The fontSize value.</param>
    /// <returns>The operation result.</returns>
    public Size Measure(string text, double fontSize)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(fontSize);
        using var font = new SKFont(SkiaFontProvider.Default, (float)fontSize);
        return new(font.MeasureText(text), font.Spacing);
    }
}

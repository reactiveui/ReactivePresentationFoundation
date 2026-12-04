// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Wpf.Skia;

/// <content>Applies the language and the display metrics mode of the text options to the shaped runs.</content>
internal sealed partial class SkiaTextLayout
{
    /// <summary>Gives a buffer the language of the text, which selects the language system of the OpenType features (<c>locl</c>) of the face.</summary>
    /// <param name="buffer">The buffer whose segment properties were guessed.</param>
    private void ApplyLanguage(HarfBuzzSharp.Buffer buffer)
    {
        if (_language is null)
        {
            return;
        }

        buffer.Language = new(_language);
    }

    /// <summary>Rounds the advances of a shaped run to whole device pixels when the text is measured in display mode.</summary>
    /// <param name="result">The shaped run.</param>
    /// <returns>The run with its glyphs at whole pixel positions, or the run itself in ideal mode.</returns>
    private SkiaShapingResult RoundAdvances(SkiaShapingResult result)
    {
        if (_displayScale <= 0 || result.Points.Length == 0)
        {
            return result;
        }

        var scale = (float)_displayScale;
        var points = new SKPoint[result.Points.Length];
        var x = 0F;
        for (var index = 0; index < points.Length; index++)
        {
            var next = index + 1 < points.Length ? result.Points[index + 1].X : result.Width;
            points[index] = new(x, result.Points[index].Y);
            x += MathF.Round((next - result.Points[index].X) * scale) / scale;
        }

        return new(result.Codepoints, result.Clusters, points, x);
    }
}

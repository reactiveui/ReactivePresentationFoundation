// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using SkiaSharp.HarfBuzz;

namespace RPF.Wpf.Skia;

/// <summary>Shapes with OpenType features, which <see cref="SKShaper"/> cannot pass to HarfBuzz, using the same font scale and glyph placement.</summary>
internal sealed class SkiaFeatureShaper : IDisposable
{
    /// <summary>The HarfBuzz scale of the font, in units per em, that positions are divided by.</summary>
    private const int FontSizeScale = 512;

    /// <summary>The HarfBuzz font of the face.</summary>
    private readonly HarfBuzzSharp.Font _font;

    /// <summary>Initializes a new instance of the <see cref="SkiaFeatureShaper"/> class.</summary>
    /// <param name="typeface">The face to shape with.</param>
    internal SkiaFeatureShaper(SKTypeface typeface)
    {
        // The blob takes ownership of the stream, as in SKShaper.
        using var blob = typeface.OpenStream(out var index).ToHarfBuzzBlob();
        using var face = new HarfBuzzSharp.Face(blob, index) { Index = index, UnitsPerEm = typeface.UnitsPerEm };
        _font = new(face);
        _font.SetScale(FontSizeScale, FontSizeScale);
        _font.SetFunctionsOpenType();
    }

    /// <inheritdoc/>
    public void Dispose() => _font.Dispose();

    /// <summary>Shapes a configured buffer with features and converts the glyphs to the positions of <see cref="SKShaper"/>.</summary>
    /// <param name="buffer">The unshaped buffer.</param>
    /// <param name="font">The native font that gives the size and horizontal scale.</param>
    /// <param name="features">The OpenType features.</param>
    /// <returns>The glyphs, clusters, positions and advance width.</returns>
    internal SKShaper.Result Shape(HarfBuzzSharp.Buffer buffer, SKFont font, HarfBuzzSharp.Feature[] features)
    {
        _font.Shape(buffer, features);
        var info = buffer.GetGlyphInfoSpan();
        var positions = buffer.GetGlyphPositionSpan();
        var scaleY = font.Size / FontSizeScale;
        var scaleX = scaleY * font.ScaleX;
        var codepoints = new uint[info.Length];
        var clusters = new uint[info.Length];
        var points = new SKPoint[info.Length];
        var x = 0F;
        var y = 0F;
        for (var index = 0; index < info.Length; index++)
        {
            codepoints[index] = info[index].Codepoint;
            clusters[index] = info[index].Cluster;
            points[index] = new(x + (positions[index].XOffset * scaleX), y - (positions[index].YOffset * scaleY));
            x += positions[index].XAdvance * scaleX;
            y += positions[index].YAdvance * scaleY;
        }

        return new(codepoints, clusters, points, x);
    }
}

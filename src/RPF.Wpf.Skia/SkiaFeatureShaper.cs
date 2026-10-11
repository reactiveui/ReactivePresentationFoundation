// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using HarfBuzzSharp;

namespace RPF.Wpf.Skia;

/// <summary>Shapes configured buffers with the font's default or explicit OpenType features.</summary>
internal sealed class SkiaFeatureShaper : IDisposable
{
    /// <summary>The HarfBuzz scale of the font, in units per em, that positions are divided by.</summary>
    private const int FontSizeScale = 512;

    /// <summary>The HarfBuzz font of the face.</summary>
    private readonly Font _font;

    /// <summary>Initializes a new instance of the <see cref="SkiaFeatureShaper"/> class.</summary>
    /// <param name="typeface">The face to shape with.</param>
    internal SkiaFeatureShaper(SKTypeface typeface)
    {
        using var blob = OpenFontBlob(typeface, out var index);
        using var face = new Face(blob, index) { Index = index, UnitsPerEm = typeface.UnitsPerEm };
        _font = new(face);
        _font.SetScale(FontSizeScale, FontSizeScale);
        _font.SetFunctionsOpenType();
    }

    /// <inheritdoc/>
    public void Dispose() => _font.Dispose();

    /// <summary>Shapes a configured buffer and converts the glyphs to Skia positions.</summary>
    /// <param name="buffer">The unshaped buffer.</param>
    /// <param name="font">The native font that gives the size and horizontal scale.</param>
    /// <param name="features">The OpenType features.</param>
    /// <returns>The glyphs, clusters, positions and advance width.</returns>
    internal SkiaShapingResult Shape(HarfBuzzSharp.Buffer buffer, SKFont font, Feature[]? features)
    {
        _font.Shape(buffer, features ?? []);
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

    /// <summary>Opens font data whose lifetime is owned by the HarfBuzz blob.</summary>
    /// <param name="typeface">The source font face.</param>
    /// <param name="index">The face index in the font data.</param>
    /// <returns>The font blob.</returns>
    private static Blob OpenFontBlob(SKTypeface typeface, out int index)
    {
        var stream = typeface.OpenStream(out index);
        var memory = stream.GetMemoryBase();
        if (memory != 0)
        {
            try
            {
                return new(memory, stream.Length, MemoryMode.ReadOnly, stream.Dispose);
            }
            catch
            {
                stream.Dispose();
                throw;
            }
        }

        using (stream)
        {
            var size = stream.Length;
            var data = SKData.Create(stream, size);
            try
            {
                return new(data.Data, size, MemoryMode.ReadOnly, data.Dispose);
            }
            catch
            {
                data.Dispose();
                throw;
            }
        }
    }
}

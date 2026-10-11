// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO.Compression;

namespace System.Windows.Media.Imaging;

/// <summary>Encodes an indexed frame as a PNG image with a palette, so that the palette chunks can be described by metadata.</summary>
internal static class IndexedPngEncoder
{
    /// <summary>The PNG color type of palette images.</summary>
    private const byte PaletteColorType = 3;

    /// <summary>The bytes of a palette entry.</summary>
    private const int EntrySize = 3;

    /// <summary>The offset of the green sample in a palette entry.</summary>
    private const int GreenOffset = 1;

    /// <summary>The offset of the blue sample in a palette entry.</summary>
    private const int BlueOffset = 2;

    /// <summary>The bits in a byte.</summary>
    private const int BitsPerByte = 8;

    /// <summary>Encodes an indexed frame.</summary>
    /// <param name="frame">The frame, which holds its palette indices and palette.</param>
    /// <returns>The PNG image bytes with a <c>PLTE</c> chunk, and a <c>tRNS</c> chunk when a palette entry is not opaque.</returns>
    internal static byte[] Encode(EncoderFrame frame)
    {
        var colors = frame.PaletteColors ?? throw new InvalidOperationException("The frame has no palette.");
        var indices = frame.Indices ?? throw new InvalidOperationException("The frame has no palette indices.");
        using var output = new MemoryStream();
        BgraPngEncoder.WriteHeader(output, frame.Width, frame.Height, (byte)frame.IndexBits, PaletteColorType);
        BgraPngEncoder.WriteDensity(output, frame.DpiX, frame.DpiY);
        WritePalette(output, colors);
        using var compressed = new MemoryStream();
        using (var zlib = new ZLibStream(compressed, CompressionLevel.Optimal, leaveOpen: true))
        {
            var stride = ((frame.Width * frame.IndexBits) + BitsPerByte - 1) / BitsPerByte;
            var row = new byte[stride + 1];
            for (var y = 0; y < frame.Height; y++)
            {
                indices.AsSpan(y * stride, stride).CopyTo(row.AsSpan(1));
                zlib.Write(row);
            }
        }

        BgraPngEncoder.WriteChunk(output, "IDAT"u8, compressed.GetBuffer().AsSpan(0, checked((int)compressed.Length)));
        BgraPngEncoder.WriteChunk(output, "IEND"u8, ReadOnlySpan<byte>.Empty);
        return output.ToArray();
    }

    /// <summary>Writes the palette chunk and, when an entry has alpha, the transparency chunk that ends with the last entry that is not opaque.</summary>
    /// <param name="output">The destination.</param>
    /// <param name="colors">The palette.</param>
    private static void WritePalette(Stream output, Color[] colors)
    {
        var palette = new byte[colors.Length * EntrySize];
        var lastTransparent = -1;
        for (var i = 0; i < colors.Length; i++)
        {
            palette[i * EntrySize] = colors[i].R;
            palette[(i * EntrySize) + GreenOffset] = colors[i].G;
            palette[(i * EntrySize) + BlueOffset] = colors[i].B;
            if (colors[i].A != byte.MaxValue)
            {
                lastTransparent = i;
            }
        }

        BgraPngEncoder.WriteChunk(output, "PLTE"u8, palette);
        if (lastTransparent < 0)
        {
            return;
        }

        var alpha = new byte[lastTransparent + 1];
        for (var i = 0; i < alpha.Length; i++)
        {
            alpha[i] = colors[i].A;
        }

        BgraPngEncoder.WriteChunk(output, "tRNS"u8, alpha);
    }
}

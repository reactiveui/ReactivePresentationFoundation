// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace RPF.Wpf.Skia.Tests;

/// <summary>Compares decoded TIFF color-map pixels with WPF.</summary>
[NotInParallel]
public sealed class TiffPaletteContractTests
{
    /// <summary>Checks every pixel of a libtiff-generated 8-bit palette image in either byte order.</summary>
    /// <param name="bigEndian">Whether the TIFF directory uses big-endian values.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task LzwPalettePixelsDecode(bool bigEndian)
    {
        const int Width = 64;
        const int Height = 32;
        const int PixelBytes = 4;
        const int Red = 2;
        const int Alpha = 3;
        const int GreenMultiplier = 73;
        const int BlueMultiplier = 31;
#if !WPF_ORACLE
        ImageServices.Decoder = new SkiaImageDecoder();
#endif
        string filename = bigEndian ? "palette-lzw-big.tiff" : "palette-lzw.tiff";
        await using var stream = File.OpenRead(Path.Combine(AppContext.BaseDirectory, filename));
        var source = BitmapDecoder.Create(stream, BitmapCreateOptions.None, BitmapCacheOption.OnLoad).Frames[0];
        var converted = new FormatConvertedBitmap(source, PixelFormats.Bgra32, null, 0);
        byte[] pixels = new byte[Width * Height * PixelBytes];
        converted.CopyPixels(pixels, Width * PixelBytes, 0);
        await Assert.That(source.Format).IsEqualTo(PixelFormats.Indexed8);
        await Assert.That(source.PixelWidth).IsEqualTo(Width);
        await Assert.That(source.PixelHeight).IsEqualTo(Height);
        bool matches = true;
        for (int index = 0; index < Width * Height; index++)
        {
            byte color = unchecked((byte)index);
            int offset = index * PixelBytes;
            matches &= pixels[offset] == unchecked((byte)(color * BlueMultiplier)) &&
                pixels[offset + 1] == unchecked((byte)(color * GreenMultiplier)) &&
                pixels[offset + Red] == color && pixels[offset + Alpha] == byte.MaxValue;
        }

        await Assert.That(matches).IsTrue();
    }

    /// <summary>Checks packed color-map samples and padded rows at each supported bit depth.</summary>
    /// <param name="bits">The palette index width.</param>
    /// <param name="compression">The fixture compression name.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(1, "lzw")]
    [Arguments(2, "lzw")]
    [Arguments(4, "lzw")]
    [Arguments(4, "packbits")]
    [Arguments(4, "raw")]
    [Arguments(1, "low-lzw")]
    [Arguments(2, "low-lzw")]
    [Arguments(4, "low-lzw")]
    [Arguments(4, "low-packbits")]
    [Arguments(4, "low-deflate")]
    [Arguments(4, "low-raw")]
    public async Task PackedPalettePixelsDecode(int bits, string compression)
    {
        const int Width = 17;
        const int Height = 19;
        const int PixelBytes = 4;
        const int Red = 2;
        const int Alpha = 3;
#if !WPF_ORACLE
        ImageServices.Decoder = new SkiaImageDecoder();
#endif
        await using var stream = File.OpenRead(Path.Combine(AppContext.BaseDirectory, $"palette{bits}-{compression}.tiff"));
        var source = BitmapDecoder.Create(stream, BitmapCreateOptions.None, BitmapCacheOption.OnLoad).Frames[0];
        var converted = new FormatConvertedBitmap(source, PixelFormats.Bgra32, null, 0);
        byte[] pixels = new byte[Width * Height * PixelBytes];
        converted.CopyPixels(pixels, Width * PixelBytes, 0);
        await Assert.That(source.PixelWidth).IsEqualTo(Width);
        await Assert.That(source.PixelHeight).IsEqualTo(Height);
        bool matches = true;
        for (int index = 0; index < Width * Height; index++)
        {
            var (red, green, blue) = ExpectedPackedColor(index, bits);
            int offset = index * PixelBytes;
            matches &= pixels[offset] == blue && pixels[offset + 1] == green && pixels[offset + Red] == red && pixels[offset + Alpha] == byte.MaxValue;
        }

        await Assert.That(matches).IsTrue();
    }

    /// <summary>Checks packed native indices, including WPF's two-bit to four-bit expansion.</summary>
    /// <param name="bits">The encoded palette width.</param>
    /// <param name="preserve">Whether to preserve the pixel format.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(1, false)]
    [Arguments(1, true)]
    [Arguments(2, false)]
    [Arguments(2, true)]
    [Arguments(4, false)]
    [Arguments(4, true)]
    public async Task NativePackedIndicesMatchWpf(int bits, bool preserve)
    {
        const int ByteBits = 8;
        const int Width = 17;
        const int LastBit = 7;
        const int NibbleBits = 4;
        const int Height = 19;
#if !WPF_ORACLE
        ImageServices.Decoder = new SkiaImageDecoder();
#endif
        await using var stream = File.OpenRead(Path.Combine(AppContext.BaseDirectory, $"palette{bits}-low-lzw.tiff"));
        var options = preserve ? BitmapCreateOptions.PreservePixelFormat : BitmapCreateOptions.None;
        var source = BitmapDecoder.Create(stream, options, BitmapCacheOption.OnLoad).Frames[0];
        int outputBits = bits == 1 ? 1 : NibbleBits;
        var expectedFormat = bits == 1 ? PixelFormats.Indexed1 : PixelFormats.Indexed4;
        int stride = ((Width * outputBits) + LastBit) / ByteBits;
        byte[] pixels = new byte[stride * Height];
        source.CopyPixels(pixels, stride, 0);
        bool matches = true;
        for (int y = 0; y < Height; y++)
        {
            for (int x = 0; x < Width; x++)
            {
                int bit = x * outputBits;
                int sample = (pixels[(y * stride) + (bit / ByteBits)] >> (ByteBits - outputBits - (bit % ByteBits))) & ((1 << outputBits) - 1);

                // WIC orders these palettes by interleaved B, G and R bits.
                int input = ((y * Width) + x) & ((1 << bits) - 1);
                const int BlueXor = 5;
                int expected = bits switch
                {
                    1 => input ^ 1,
                    NibbleBits => input ^ BlueXor,
                    _ => ((1 - (input & 1)) << 1) | (input >> 1),
                };
                matches &= sample == expected;
            }
        }

        await Assert.That(source.Format).IsEqualTo(expectedFormat);
        await Assert.That(source.PixelWidth).IsEqualTo(Width);
        await Assert.That(source.PixelHeight).IsEqualTo(Height);
        await Assert.That(matches).IsTrue();
    }

    /// <summary>Calculates the source PPM color for a packed fixture.</summary>
    /// <param name="index">The source pixel index.</param>
    /// <param name="bits">The palette index width.</param>
    /// <returns>The source RGB components.</returns>
    private static (byte Red, byte Green, byte Blue) ExpectedPackedColor(int index, int bits)
    {
        const int FourBits = 4;
        const int MaximumNibble = 15;
        const int Scale = 17;
        const int BlueXor = 5;
        const int GreenBit = 2;
        int color = index & ((1 << bits) - 1);
        if (bits == FourBits)
        {
            return ((byte)(color * Scale), (byte)((MaximumNibble - color) * Scale), (byte)((color ^ BlueXor) * Scale));
        }

        byte red = (color & 1) != 0 ? byte.MaxValue : (byte)0;
        byte green = (color & GreenBit) != 0 ? byte.MaxValue : (byte)0;
        byte blue = red == 0 ? byte.MaxValue : (byte)0;
        return (red, green, blue);
    }
}

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace RPF.Wpf.Skia.Tests;

/// <summary>Checks low-order-first TIFF pixels against independently encoded images.</summary>
[NotInParallel]
public sealed class TiffFillOrderContractTests
{
    /// <summary>Checks every grayscale pixel across multiple compression formats.</summary>
    /// <param name="compression">The fixture compression.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("raw")]
    [Arguments("packbits")]
    [Arguments("deflate")]
    [Arguments("lzw")]
    public async Task GrayscalePixelsDecode(string compression)
    {
        const int Width = 128;
        const int Height = 64;
        const int PixelBytes = 4;
        const int Red = 2;
        const int Alpha = 3;
        const int Multiplier = 73;
#if !WPF_ORACLE
        ImageServices.Decoder = new SkiaImageDecoder();
#endif
        await using var stream = File.OpenRead(Path.Combine(AppContext.BaseDirectory, $"gray8-low-{compression}.tiff"));
        var source = BitmapDecoder.Create(stream, BitmapCreateOptions.None, BitmapCacheOption.OnLoad).Frames[0];
        byte[] pixels = new byte[Width * Height * PixelBytes];
        new FormatConvertedBitmap(source, PixelFormats.Bgra32, null, 0).CopyPixels(pixels, Width * PixelBytes, 0);
        await Assert.That(source.Format).IsEqualTo(PixelFormats.Gray8);
        await Assert.That(source.PixelWidth).IsEqualTo(Width);
        await Assert.That(source.PixelHeight).IsEqualTo(Height);
        bool matches = true;
        for (int i = 0; i < Width * Height; i++)
        {
            byte value = unchecked((byte)((Multiplier * i) ^ (i >> 3) ^ (i >> 7)));
            int offset = i * PixelBytes;
            matches &= pixels[offset] == value && pixels[offset + 1] == value && pixels[offset + Red] == value && pixels[offset + Alpha] == byte.MaxValue;
        }

        await Assert.That(matches).IsTrue();
    }

    /// <summary>Checks RGB pixels when horizontal prediction follows LZW decompression.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PredictedRgbPixelsDecode()
    {
        const int Width = 64;
        const int Height = 32;
        const int PixelBytes = 4;
        const int Red = 2;
        const int Alpha = 3;
        const int RedMultiplier = 17;
        const int GreenMultiplier = 37;
        const int GreenOffset = 9;
        const int BlueMultiplier = 71;
        const int BlueOffset = 23;
#if !WPF_ORACLE
        ImageServices.Decoder = new SkiaImageDecoder();
#endif
        await using var stream = File.OpenRead(Path.Combine(AppContext.BaseDirectory, "rgb8-low-lzw.tiff"));
        var source = BitmapDecoder.Create(stream, BitmapCreateOptions.None, BitmapCacheOption.OnLoad).Frames[0];
        byte[] pixels = new byte[Width * Height * PixelBytes];
        new FormatConvertedBitmap(source, PixelFormats.Bgra32, null, 0).CopyPixels(pixels, Width * PixelBytes, 0);
        await Assert.That(source.PixelWidth).IsEqualTo(Width);
        await Assert.That(source.PixelHeight).IsEqualTo(Height);
        bool matches = true;
        for (int i = 0; i < Width * Height; i++)
        {
            int offset = i * PixelBytes;
            matches &= pixels[offset] == unchecked((byte)((BlueMultiplier * i) + BlueOffset)) && pixels[offset + 1] == unchecked((byte)((GreenMultiplier * i) + GreenOffset)) &&
                pixels[offset + Red] == unchecked((byte)(RedMultiplier * i)) && pixels[offset + Alpha] == byte.MaxValue;
        }

        await Assert.That(matches).IsTrue();
    }
}

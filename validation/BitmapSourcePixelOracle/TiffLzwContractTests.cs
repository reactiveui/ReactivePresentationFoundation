// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace RPF.Wpf.Skia.Tests;

/// <summary>Compares a libtiff LZW image with WPF decoding.</summary>
[NotInParallel]
public sealed class TiffLzwContractTests
{
    /// <summary>Verifies every straight-alpha pixel of a multi-strip predicted image.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MultiStripPredictedRgbaDecodes()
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
        const int AlphaMultiplier = 13;
        const int AlphaOffset = 127;
#if !WPF_ORACLE
        ImageServices.Decoder = new SkiaImageDecoder();
#endif
        await using var stream = File.OpenRead(Path.Combine(AppContext.BaseDirectory, "lzw-rgba.tiff"));
        var source = BitmapDecoder.Create(stream, BitmapCreateOptions.None, BitmapCacheOption.OnLoad).Frames[0];
        var converted = new FormatConvertedBitmap(source, PixelFormats.Bgra32, null, 0);
        byte[] pixels = new byte[Width * Height * PixelBytes];
        converted.CopyPixels(pixels, Width * PixelBytes, 0);
        await Assert.That(source.PixelWidth).IsEqualTo(Width);
        await Assert.That(source.PixelHeight).IsEqualTo(Height);
        bool matches = true;
        for (int index = 0; index < Width * Height; index++)
        {
            int offset = index * PixelBytes;
            matches &= pixels[offset] == unchecked((byte)((index * BlueMultiplier) + BlueOffset)) &&
                pixels[offset + 1] == unchecked((byte)((index * GreenMultiplier) + GreenOffset)) &&
                pixels[offset + Red] == unchecked((byte)(index * RedMultiplier)) &&
                pixels[offset + Alpha] == unchecked((byte)((index * AlphaMultiplier) + AlphaOffset));
        }

        await Assert.That(matches).IsTrue();
    }
}

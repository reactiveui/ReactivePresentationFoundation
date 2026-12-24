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
    /// <summary>Checks native TIFF RGB storage with and without pixel-format preservation.</summary>
    /// <param name="filename">The predicted RGB fixture.</param>
    /// <param name="preserve">Whether to preserve the native packed RGB format.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("lzw-rgb-predictor.tiff", false)]
    [Arguments("lzw-rgb-predictor.tiff", true)]
    [Arguments("rgb8-low-lzw.tiff", false)]
    [Arguments("rgb8-low-lzw.tiff", true)]
    public async Task RgbCopyPixelsUsesSelectedNativeFormat(string filename, bool preserve)
    {
        const int Height = 32;
        const int RedMultiplier = 17;
        const int RgbBytes = 3;
        const int GreenOffset = 9;
        const int Width = 64;
        const int BlueOffset = 23;
        const int BlueMultiplier = 71;
        const int GreenMultiplier = 37;
        const int RgbStorageBytes = 4;
        const int Red = 2;
#if !WPF_ORACLE
        ImageServices.Decoder = new SkiaImageDecoder();
#endif
        await using var stream = File.OpenRead(Path.Combine(AppContext.BaseDirectory, filename));
        var options = preserve ? BitmapCreateOptions.PreservePixelFormat : BitmapCreateOptions.None;
        var source = BitmapDecoder.Create(stream, options, BitmapCacheOption.OnLoad).Frames[0];
        var expectedFormat = preserve ? PixelFormats.Bgr24 : PixelFormats.Bgr32;
        int bytesPerPixel = preserve ? RgbBytes : RgbStorageBytes;
        int stride = source.PixelWidth * bytesPerPixel;
        byte[] pixels = new byte[stride * source.PixelHeight];
        source.CopyPixels(pixels, stride, 0);
        bool matches = true;
        for (int index = 0; index < source.PixelWidth * source.PixelHeight; index++)
        {
            int offset = index * bytesPerPixel;
            matches &= pixels[offset] == unchecked((byte)((index * BlueMultiplier) + BlueOffset)) &&
                pixels[offset + 1] == unchecked((byte)((index * GreenMultiplier) + GreenOffset)) &&
                pixels[offset + Red] == unchecked((byte)(index * RedMultiplier));
        }

        await Assert.That(source.Format).IsEqualTo(expectedFormat);
        await Assert.That(source.PixelWidth).IsEqualTo(Width);
        await Assert.That(source.PixelHeight).IsEqualTo(Height);
        await Assert.That(matches).IsTrue();
    }

    /// <summary>Wide, floating-point and ink layouts are converted unless storage preservation is requested.</summary>
    /// <param name="file">The fixture name.</param>
    /// <param name="native">The source pixel format.</param>
    /// <param name="alpha">Whether the format has an alpha channel.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("gray16-be-deflate-predictor.tiff", "Gray16", false)]
    [Arguments("grayfloat-deflate-predictor3.tiff", "Gray32Float", false)]
    [Arguments("rgb16-planar-deflate.tiff", "Rgb48", false)]
    [Arguments("rgba16-deflate.tiff", "Rgba64", true)]
    [Arguments("rgba16-assoc-deflate.tiff", "Prgba64", true)]
    [Arguments("cmyk-lzw.tiff", "Cmyk32", false)]
    public async Task WideFrameStorage(string file, string native, bool alpha)
    {
#if !WPF_ORACLE
        ImageServices.Decoder = new SkiaImageDecoder();
#endif
        string path = Path.Combine(AppContext.BaseDirectory, "TiffFixtures", file);
        await using var original = File.OpenRead(path);
        await using var display = File.OpenRead(path);
        var preserved = BitmapDecoder.Create(original, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad).Frames[0];
        var rendered = BitmapDecoder.Create(display, BitmapCreateOptions.None, BitmapCacheOption.OnLoad).Frames[0];
        await Assert.That(preserved.Format.ToString()).IsEqualTo(native);
        await Assert.That(rendered.Format).IsEqualTo(alpha ? PixelFormats.Pbgra32 : PixelFormats.Bgr32);
    }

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

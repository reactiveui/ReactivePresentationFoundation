// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace RPF.Media.Tests;

/// <summary>Checks color conversion of native PNG decoder frames.</summary>
[TUnit.Core.Executors.STAThreadExecutor]
public sealed class ColorConvertedEncodedPngContractTests
{
    /// <summary>The source RGB profile fixture.</summary>
    private const string Srgb = "sRGB-v2-nano.icc";

    /// <summary>The destination RGB profile fixture.</summary>
    private const string Adobe = "AdobeCompat-v2.icc";

    /// <summary>The CMYK profile fixture.</summary>
    private const string Cmyk = "CGATS001Compat-synthetic-bidirectional.icc";

    /// <summary>The CC0 sGrey-v2-nano profile from Compact-ICC-Profiles commit bdd84663061bc4ae95ca70decff54f581e27f702.</summary>
    /// <remarks>SHA-256 AC2805B9E07B6FA3BA7406AA48E84D87041097DA66220CC2A385E17BB2893CC1.</remarks>
    private const string GrayProfile = "AAABImxjbXMCEAAAbW50ckdSQVlYWVogB+IAAwAUAAkADgAdYWNzcE1TRlQAAAAAc2F3c2N0cmwAAAAAAAAAAAAAAAAAAPbWAAEAAAAA0y1oYW5kDpwPgWaRlx9g1IajPUb7X" +
        "AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAEZGVzYwAAALQAAABfd3RwdAAAANAAAAAUa1RSQwAAAOQAAAA0Y3BydAAAARgAAAAKZGVzYwAAAAAAAAAFbkdyeQAAAAAAAAAAAAAAAFhZWiAAAAAAAADz" +
        "VAABAAAAARbJY3VydgAAAAAAAAAUAAABBwK1BWsJNg5QFLEcgCXIMKE9GUtAWyds24BrleOtUMbC4jH//3RleHQAAAAAMAA=";

    /// <summary>Checks decoded RGB and RGBA frames against WPF color conversion.</summary>
    /// <param name="alpha">Whether the encoded PNG carries an alpha channel.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task EncodedRgbConvertsAndRejectsCmyk(bool alpha)
    {
        var source = await LoadPng(alpha ? PixelFormats.Bgra32 : PixelFormats.Rgb24, alpha ? "BF4080FFBF408080" : "8040BF8040BF");
        await Assert.That(source.Format).IsEqualTo(alpha ? PixelFormats.Bgra32 : PixelFormats.Bgr32);
        var rgb = Profile(Srgb);
        var adobe = Profile(Adobe);
        var cmyk = Profile(Cmyk);
        var converted = new ColorConvertedBitmap(source, rgb, adobe, PixelFormats.Bgra32);
        const int Stride = 8;
        byte[] output = new byte[Stride];
        converted.CopyPixels(output, Stride, 0);
        await Assert.That(Convert.ToHexString(output)).IsEqualTo(alpha ? "BB4172FFBB417280" : "BB4172FFBB4172FF");
        await Assert.That(() => new ColorConvertedBitmap(source, cmyk, rgb, PixelFormats.Bgra32)).Throws<FileFormatException>();
        await Assert.That(() => new ColorConvertedBitmap(source, rgb, cmyk, PixelFormats.Bgra32)).Throws<FileFormatException>();
    }

    /// <summary>Checks RGB and CMYK profiles against decoded grayscale pixels.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EncodedGrayRejectsRgbAndCmykProfiles()
    {
        var source = await LoadPng(PixelFormats.Gray8, "40C0");
        await Assert.That(source.Format).IsEqualTo(PixelFormats.Gray8);
        var rgb = Profile(Srgb);
        var cmyk = Profile(Cmyk);
        await Assert.That(() => new ColorConvertedBitmap(source, rgb, rgb, PixelFormats.Bgra32)).Throws<FileFormatException>();
        await Assert.That(() => new ColorConvertedBitmap(source, cmyk, rgb, PixelFormats.Bgra32)).Throws<FileFormatException>();
        await Assert.That(() => new ColorConvertedBitmap(source, rgb, cmyk, PixelFormats.Bgra32)).Throws<FileFormatException>();
    }

    /// <summary>Checks grayscale ICC contexts against encoded grayscale and RGB frames.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EncodedFramesWithGrayProfile()
    {
        string path = Path.Combine(Path.GetTempPath(), $"rpf-gray-{Guid.NewGuid():N}.icc");
        await File.WriteAllBytesAsync(path, Convert.FromBase64String(GrayProfile));
        try
        {
            var gray = new ColorContext(new Uri(path));
            var rgb = Profile(Srgb);
            var rgbSource = await LoadPng(PixelFormats.Rgb24, "8040BF8040BF");
            var graySource = await LoadPng(PixelFormats.Gray8, "40C0");
            await Assert.That(() => new ColorConvertedBitmap(rgbSource, gray, rgb, PixelFormats.Bgra32)).Throws<FileFormatException>();
            await Assert.That(() => new ColorConvertedBitmap(rgbSource, rgb, gray, PixelFormats.Bgra32)).Throws<FileFormatException>();
            var converted = new ColorConvertedBitmap(graySource, gray, rgb, PixelFormats.Bgra32);
            const int Stride = 8;
            byte[] pixels = new byte[Stride];
            converted.CopyPixels(pixels, Stride, 0);
            await Assert.That(Convert.ToHexString(pixels)).IsEqualTo("3F3F3FFFC0C0C0FF");
        }
        finally
        {
            try
            {
                File.Delete(path);
            }
            catch (IOException)
            {
                // WPF may retain the color profile file until the context is collected.
            }
        }
    }

    /// <summary>Encodes two pixels and returns a fully loaded WPF PNG frame.</summary>
    /// <param name="format">The input pixel format.</param>
    /// <param name="hex">The input pixel bytes.</param>
    /// <returns>The decoded frame.</returns>
    private static async Task<BitmapFrame> LoadPng(PixelFormat format, string hex)
    {
        const int Width = 2;
        const int Dpi = 96;
        byte[] pixels = Convert.FromHexString(hex);
        var source = BitmapSource.Create(Width, 1, Dpi, Dpi, format, null, pixels, pixels.Length);
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(source));
        await using var encoded = new MemoryStream();
        encoder.Save(encoded);
        const int ColorTypeOffset = 25;
        const byte Rgb = 2;
        const byte Rgba = 6;
        byte colorType = format == PixelFormats.Bgra32 ? Rgba : Rgb;
        if (format == PixelFormats.Gray8)
        {
            colorType = 0;
        }

        await Assert.That(encoded.ToArray()[ColorTypeOffset]).IsEqualTo(colorType);
        encoded.Position = 0;
        return new PngBitmapDecoder(encoded, BitmapCreateOptions.None, BitmapCacheOption.OnLoad).Frames[0];
    }

    /// <summary>Loads a copied ICC profile fixture.</summary>
    /// <param name="name">The fixture filename.</param>
    /// <returns>The WPF color context.</returns>
    private static ColorContext Profile(string name) => new(new Uri(Path.Combine(AppContext.BaseDirectory, name)));
}

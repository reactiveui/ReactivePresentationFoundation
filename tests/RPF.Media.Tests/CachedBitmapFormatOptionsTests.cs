// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace RPF.Media.Tests;

/// <summary>Tests that <see cref="CachedBitmap"/> converts to a rendering format unless the pixel format is preserved.</summary>
public sealed class CachedBitmapFormatOptionsTests
{
    /// <summary>The width of the test bitmaps.</summary>
    private const int Width = 3;

    /// <summary>The height of the test bitmaps.</summary>
    private const int Height = 2;

    /// <summary>Each format and the format a cache without PreservePixelFormat gives it.</summary>
    /// <param name="name">The source format name.</param>
    /// <param name="expected">The expected format name.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("Indexed1", "Indexed1")]
    [Arguments("Indexed2", "Indexed2")]
    [Arguments("Indexed4", "Indexed4")]
    [Arguments("Indexed8", "Indexed8")]
    [Arguments("BlackWhite", "BlackWhite")]
    [Arguments("Gray2", "Gray2")]
    [Arguments("Gray4", "Gray4")]
    [Arguments("Gray8", "Gray8")]
    [Arguments("Bgr555", "Bgr555")]
    [Arguments("Bgr565", "Bgr565")]
    [Arguments("Bgr32", "Bgr32")]
    [Arguments("Bgra32", "Bgra32")]
    [Arguments("Pbgra32", "Pbgra32")]
    [Arguments("Bgr24", "Bgr32")]
    [Arguments("Rgb24", "Bgr32")]
    [Arguments("Gray16", "Bgr32")]
    [Arguments("Gray32Float", "Bgr32")]
    [Arguments("Bgr101010", "Bgr32")]
    [Arguments("Rgb48", "Bgr32")]
    [Arguments("Rgb128Float", "Bgr32")]
    [Arguments("Cmyk32", "Bgr32")]
    [Arguments("Rgba64", "Pbgra32")]
    [Arguments("Prgba64", "Pbgra32")]
    [Arguments("Rgba128Float", "Pbgra32")]
    [Arguments("Prgba128Float", "Pbgra32")]
    public async Task UnpreservedCacheUsesTheClosestRenderingFormat(string name, string expected)
    {
        PixelFormat format = PixelFormatTestData.Format(name);
        int row = PixelFormatTestData.RowBytes(format, Width);
        var source = PixelFormatTestData.Create(format, (Width, Height), PixelFormatTestData.Pattern(row * Height, 1));
        var cached = new CachedBitmap(source, BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
        await Assert.That(cached.Format == PixelFormatTestData.Format(expected)).IsTrue();
        await Assert.That(cached.PixelWidth).IsEqualTo(Width);
        await Assert.That(cached.PixelHeight).IsEqualTo(Height);
    }

    /// <summary>A wide pixel with alpha becomes premultiplied 8-bit BGRA.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task WideAlphaBecomesPremultipliedBgra()
    {
        var source = PixelFormatTestData.One(PixelFormats.Rgba64, PixelFormatTestData.Hex("FF FF 00 80 00 00 00 80"));
        var cached = new CachedBitmap(source, BitmapCreateOptions.None, BitmapCacheOption.OnDemand);
        await Assert.That(PixelFormatTestData.Matches(PixelFormatTestData.Copy(cached), "0 64 128 128")).IsTrue();
    }

    /// <summary>The conversion applies whatever the cache option and the result survives cloning.</summary>
    /// <param name="option">The cache option.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(BitmapCacheOption.OnLoad)]
    [Arguments(BitmapCacheOption.OnDemand)]
    public async Task ConversionAppliesToEveryCacheOptionAndClones(BitmapCacheOption option)
    {
        const string Pixel = "1 2 3";
        var source = PixelFormatTestData.One(PixelFormats.Bgr24, PixelFormatTestData.Bytes(Pixel));
        var clone = new CachedBitmap(source, BitmapCreateOptions.None, option).Clone();
        await Assert.That(clone.Format == PixelFormats.Bgr32).IsTrue();
        await Assert.That(PixelFormatTestData.Copy(clone).AsSpan(0, PixelFormatTestData.Bytes(Pixel).Length).SequenceEqual(PixelFormatTestData.Bytes(Pixel))).IsTrue();
    }

    /// <summary>The cache option None returns the source as it is, as WPF does: no format conversion happens.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NoneKeepsTheSourceFormat()
    {
        const string Pixel = "1 2 3";
        var source = PixelFormatTestData.One(PixelFormats.Bgr24, PixelFormatTestData.Bytes(Pixel));
        var cached = new CachedBitmap(source, BitmapCreateOptions.None, BitmapCacheOption.None);
        await Assert.That(cached.Format == PixelFormats.Bgr24).IsTrue();
    }

    /// <summary>The preserving options keep the format of a source that rendering cannot use.</summary>
    /// <param name="options">The creation options.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(BitmapCreateOptions.PreservePixelFormat)]
    [Arguments(BitmapCreateOptions.PreservePixelFormat | BitmapCreateOptions.IgnoreColorProfile | BitmapCreateOptions.IgnoreImageCache)]
    public async Task PreservePixelFormatKeepsTheSourceFormat(BitmapCreateOptions options)
    {
        const string Pixel = "1 2 3 4";
        var source = PixelFormatTestData.One(PixelFormats.Cmyk32, PixelFormatTestData.Bytes(Pixel));
        var cached = new CachedBitmap(source, options, BitmapCacheOption.OnLoad);
        await Assert.That(cached.Format == PixelFormats.Cmyk32).IsTrue();
        await Assert.That(PixelFormatTestData.Matches(PixelFormatTestData.Copy(cached), Pixel)).IsTrue();
    }
}

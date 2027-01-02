// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Windows;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace RPF.Wpf.Skia.Tests;

/// <summary>Checks the first GIF image rectangle against WPF.</summary>
[NotInParallel]
#if WPF_ORACLE
[TUnit.Core.Executors.STAThreadExecutor]
#endif
public sealed class BitmapImageGifContractTests
{
    /// <summary>A 2x1 logical screen containing one blue pixel at x=1 and a transparent red palette entry.</summary>
    private const string SubrectangleGif = "R0lGODlhAgABAIAAAP8AAAAA/yH5BAkAAAAALAEAAAABAAEAAAICTAEAOw==";

    /// <summary>A larger GIF exercises LZW code growth and dictionary resets.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LargeLzwImagePreservesPixels()
    {
        const int Side = 128;
        const int Channels = 4;
        const string ExpectedHash = "98E5397FA9605C8B1185634A182B82F16A3C54E6107122A5609DD275378BC98F";
#if !WPF_ORACLE
        ImageServices.Decoder = new SkiaImageDecoder();
#endif
        await using var stream = File.OpenRead(Path.Combine(AppContext.BaseDirectory, "random16.gif"));
        var image = new BitmapImage();
        image.BeginInit();
        image.StreamSource = stream;
        image.EndInit();
        var converted = new FormatConvertedBitmap(image, PixelFormats.Bgra32, null, 0);
        byte[] pixels = new byte[Side * Side * Channels];
        converted.CopyPixels(pixels, Side * Channels, 0);
        await Assert.That(Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(pixels))).IsEqualTo(ExpectedHash);
    }

    /// <summary>Interlaced GIF rows are exposed in display order.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task InterlacedRowsAreRestored()
    {
        const int Side = 4;
        const string Interlaced = "R0lGODlhBAAEAIAAAP8AAAAA/ywAAAAABAAEAEACDQRBEARBEAzDMAzDMAUAOw==";
#if !WPF_ORACLE
        ImageServices.Decoder = new SkiaImageDecoder();
#endif
        await using var stream = new MemoryStream(Convert.FromBase64String(Interlaced));
        var image = new BitmapImage();
        image.BeginInit();
        image.StreamSource = stream;
        image.EndInit();
        byte[] indices = new byte[Side * Side];
        image.CopyPixels(indices, Side, 0);
        await Assert.That(Convert.ToHexString(indices)).IsEqualTo("00000000010101010000000001010101");
    }

    /// <summary>The color-converted markup extension uses the GIF image rectangle.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ColorConvertedExtensionUsesFirstImageRectangle()
    {
        const int BgraStride = 4;
#if !WPF_ORACLE
        ImageServices.Decoder = new SkiaImageDecoder();
#endif
        string path = Path.Combine(Path.GetTempPath(), $"rpf-gif-{Guid.NewGuid():N}.gif");
        await File.WriteAllBytesAsync(path, Convert.FromBase64String(SubrectangleGif));
        try
        {
            var imageUri = new Uri(path);
            var profile = new Uri(Path.Combine(AppContext.BaseDirectory, "sRGB-v2-nano.icc"));
            var extension = new ColorConvertedBitmapExtension($"{imageUri.AbsoluteUri} {profile.AbsoluteUri} {profile.AbsoluteUri}");
            var bitmap = (ColorConvertedBitmap)extension.ProvideValue(new UriService(new Uri(AppContext.BaseDirectory)));
            int width = bitmap.PixelWidth;
            int height = bitmap.PixelHeight;
            byte[] pixels = new byte[BgraStride];
            bitmap.Source.CopyPixels(pixels, BgraStride, 0);
            await Assert.That(width).IsEqualTo(1);
            await Assert.That(height).IsEqualTo(1);
            await Assert.That(Convert.ToHexString(pixels)).IsEqualTo("FF0000FF");
        }
        finally
        {
            try
            {
                File.Delete(path);
            }
            catch (IOException)
            {
                // WPF can retain the image file until its native decoder is finalized.
            }
        }
    }

    /// <summary>Transparent indices preserve their RGB and a local palette overrides the global palette.</summary>
    /// <param name="encoded">The GIF fixture.</param>
    /// <param name="expectedBgra">The expected straight-alpha BGRA pixel.</param>
    /// <param name="expectedColor">The expected transparent palette color.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("R0lGODlhAgABAIAAAP8AAAAA/yH5BAkAAAAALAEAAAABAAEAAAICRAEAOw==", "0000FF00", "#00FF0000")]
    [Arguments("R0lGODlhAgABAIAAAP8AAAAA/yH5BAkAAAAALAEAAAABAAEAgAD/AP//AAICRAEAOw==", "00FF0000", "#0000FF00")]
    public async Task TransparentPixelRetainsPaletteColor(string encoded, string expectedBgra, string expectedColor)
    {
        const int BgraStride = 4;
#if !WPF_ORACLE
        ImageServices.Decoder = new SkiaImageDecoder();
#endif
        await using var stream = new MemoryStream(Convert.FromBase64String(encoded));
        var image = new BitmapImage();
        image.BeginInit();
        image.StreamSource = stream;
        image.EndInit();
        Color first = image.Palette!.Colors[0];
        byte[] index = new byte[1];
        image.CopyPixels(index, 1, 0);
        var converted = new FormatConvertedBitmap(image, PixelFormats.Bgra32, null, 0);
        byte[] bgra = new byte[BgraStride];
        converted.CopyPixels(bgra, BgraStride, 0);
        await Assert.That(first.ToString(System.Globalization.CultureInfo.InvariantCulture)).IsEqualTo(expectedColor);
        await Assert.That(Convert.ToHexString(index)).IsEqualTo("00");
        await Assert.That(Convert.ToHexString(bgra)).IsEqualTo(expectedBgra);
    }

    /// <summary>BitmapImage reports the image rectangle and native indexed palette.</summary>
    /// <param name="preserve">Whether PreservePixelFormat was requested.</param>
    /// <param name="onLoad">Whether to use the OnLoad cache option.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(false, true)]
    [Arguments(true, false)]
    [Arguments(true, true)]
    public async Task FirstImageUsesItsOwnDimensionsAndPalette(bool preserve, bool onLoad)
    {
        const int Dpi = 96;
        const int BgraStride = 4;
        const int ColorCount = 2;
#if !WPF_ORACLE
        ImageServices.Decoder = new SkiaImageDecoder();
#endif
        await using var stream = new MemoryStream(Convert.FromBase64String(SubrectangleGif));
        var image = new BitmapImage();
        image.BeginInit();
        image.StreamSource = stream;
        image.CreateOptions = preserve ? BitmapCreateOptions.PreservePixelFormat : BitmapCreateOptions.None;
        image.CacheOption = onLoad ? BitmapCacheOption.OnLoad : BitmapCacheOption.Default;
        image.EndInit();
        int width = image.PixelWidth;
        int height = image.PixelHeight;
        double dpiX = image.DpiX;
        double dpiY = image.DpiY;
        var format = image.Format;
        int colorCount = image.Palette!.Colors.Count;
        Color firstColor = image.Palette.Colors[0];
        Color secondColor = image.Palette.Colors[1];
        byte[] indices = new byte[1];
        image.CopyPixels(indices, 1, 0);
        var converted = new FormatConvertedBitmap(image, PixelFormats.Bgra32, null, 0);
        byte[] bgra = new byte[BgraStride];
        converted.CopyPixels(bgra, BgraStride, 0);
        var clone = image.Clone();
        bool initiallyFrozen = image.IsFrozen;
        bool canFreeze = image.CanFreeze;
        image.Freeze();
        bool frozen = image.IsFrozen;
        bool cloneFrozen = clone.IsFrozen;
        int cloneWidth = clone.PixelWidth;
        PixelFormat cloneFormat = clone.Format;

        await Assert.That(width).IsEqualTo(1);
        await Assert.That(height).IsEqualTo(1);
        await Assert.That(dpiX).IsEqualTo(Dpi);
        await Assert.That(dpiY).IsEqualTo(Dpi);
        await Assert.That(format).IsEqualTo(PixelFormats.Indexed8);
        await Assert.That(colorCount).IsEqualTo(ColorCount);
        await Assert.That(firstColor).IsEqualTo(Color.FromArgb(0, byte.MaxValue, 0, 0));
        await Assert.That(secondColor).IsEqualTo(Color.FromArgb(byte.MaxValue, 0, 0, byte.MaxValue));
        await Assert.That(Convert.ToHexString(indices)).IsEqualTo("01");
        await Assert.That(Convert.ToHexString(bgra)).IsEqualTo("FF0000FF");
        await Assert.That(initiallyFrozen).IsFalse();
        await Assert.That(canFreeze).IsTrue();
        await Assert.That(frozen).IsTrue();
        await Assert.That(cloneFrozen).IsFalse();
        await Assert.That(cloneWidth).IsEqualTo(1);
        await Assert.That(cloneFormat).IsEqualTo(PixelFormats.Indexed8);
    }

    /// <summary>Provides a base URI to the markup extension.</summary>
    /// <param name="baseUri">The URI used to resolve relative markup values.</param>
    private sealed class UriService(Uri baseUri) : IServiceProvider, IUriContext
    {
        /// <inheritdoc/>
        public Uri BaseUri { get; set; } = baseUri;

        /// <inheritdoc/>
        public object? GetService(Type serviceType) => serviceType == typeof(IUriContext) ? this : null;
    }
}

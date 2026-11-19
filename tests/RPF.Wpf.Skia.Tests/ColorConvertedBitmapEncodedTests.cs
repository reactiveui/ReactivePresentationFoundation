// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media.Imaging;

namespace RPF.Wpf.Skia.Tests;

/// <summary>Checks color conversion from an encoded image through the host decoder.</summary>
[NotInParallel]
public sealed class ColorConvertedBitmapEncodedTests
{
    /// <summary>The sRGB ICC profile fixture.</summary>
    private const string SrgbProfile = "sRGB-v2-nano.icc";

    /// <summary>The Adobe-compatible ICC profile fixture.</summary>
    private const string AdobeProfile = "AdobeCompat-v2.icc";

    /// <summary>An RGB PNG header with a placeholder CRC and no image payload.</summary>
    private const string IncompleteRgbPng = "89504E470D0A1A0A0000000D494844520000000100000001080200000000000000";

    /// <summary>Decodes an untagged PNG through the unmanaged-color host capability.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EncodedPngUsesUnmanagedPixels()
    {
        const int Dpi = 96;
        const int Channels = 4;
        const int Quality = 100;
        const byte Blue = 191;
        const byte Green = 64;
        const byte Red = 128;
        using var sourceBitmap = new SKBitmap(new(1, 1, SKColorType.Bgra8888, SKAlphaType.Unpremul));
        sourceBitmap.SetPixel(0, 0, new(Red, Green, Blue));
        using var image = SKImage.FromBitmap(sourceBitmap);
        using var png = image.Encode(SKEncodedImageFormat.Png, Quality);
        var decoder = new SkiaImageDecoder();
        ImageServices.Decoder = decoder;
        var encoded = decoder.Decode(png.ToArray());
        byte[] pixels = [Blue, Green, Red, byte.MaxValue];
        var raw = BitmapSource.Create(1, 1, Dpi, Dpi, PixelFormats.Bgra32, null, pixels, Channels);
        var srgb = new ColorContext(new Uri(Path.Combine(AppContext.BaseDirectory, SrgbProfile)));
        var adobe = new ColorContext(new Uri(Path.Combine(AppContext.BaseDirectory, AdobeProfile)));
        var encodedResult = new ColorConvertedBitmap(encoded, srgb, adobe, PixelFormats.Bgra32);
        var rawResult = new ColorConvertedBitmap(raw, srgb, adobe, PixelFormats.Bgra32);
        byte[] encodedPixels = new byte[Channels];
        byte[] rawPixels = new byte[Channels];
        encodedResult.CopyPixels(encodedPixels, Channels, 0);
        rawResult.CopyPixels(rawPixels, Channels, 0);
        await Assert.That(encodedPixels.SequenceEqual(rawPixels)).IsTrue();
    }

    /// <summary>Converts translucent RGBA PNG pixels identically to equivalent raw BGRA pixels.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EncodedRgbaPngConvertsLikeRawPixels()
    {
        const int Dpi = 96;
        const int Channels = 4;
        const int Quality = 100;
        const int ColorTypeOffset = 25;
        const byte Blue = 191;
        const byte Green = 64;
        const byte Red = 128;
        const byte Alpha = 128;
        const byte RgbaColorType = 6;
        using var bitmap = new SKBitmap(new(1, 1, SKColorType.Bgra8888, SKAlphaType.Unpremul));
        bitmap.SetPixel(0, 0, new(Red, Green, Blue, Alpha));
        using var image = SKImage.FromBitmap(bitmap);
        using var png = image.Encode(SKEncodedImageFormat.Png, Quality);
        byte[] bytes = png.ToArray();
        await Assert.That(bytes[ColorTypeOffset]).IsEqualTo(RgbaColorType);
        var decoder = new SkiaImageDecoder();
        ImageServices.Decoder = decoder;
        var encoded = decoder.Decode(bytes);
        byte[] pixels = [Blue, Green, Red, Alpha];
        var raw = BitmapSource.Create(1, 1, Dpi, Dpi, PixelFormats.Bgra32, null, pixels, Channels);
        var srgb = new ColorContext(new Uri(Path.Combine(AppContext.BaseDirectory, SrgbProfile)));
        var adobe = new ColorContext(new Uri(Path.Combine(AppContext.BaseDirectory, AdobeProfile)));
        var encodedResult = new ColorConvertedBitmap(encoded, srgb, adobe, PixelFormats.Bgra32);
        var rawResult = new ColorConvertedBitmap(raw, srgb, adobe, PixelFormats.Bgra32);
        byte[] encodedPixels = new byte[Channels];
        byte[] rawPixels = new byte[Channels];
        encodedResult.CopyPixels(encodedPixels, Channels, 0);
        rawResult.CopyPixels(rawPixels, Channels, 0);
        await Assert.That(encodedPixels.SequenceEqual(rawPixels)).IsTrue();
    }

    /// <summary>Rejects a grayscale PNG whose format cannot yet be validated.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EncodedGrayscalePngRejectsRgbProfile()
    {
        const int Quality = 100;
        const int ColorTypeOffset = 25;
        using var bitmap = new SKBitmap(new(1, 1, SKColorType.Gray8, SKAlphaType.Opaque));
        const byte Gray = 128;
        bitmap.SetPixel(0, 0, new(Gray, Gray, Gray));
        using var image = SKImage.FromBitmap(bitmap);
        using var png = image.Encode(SKEncodedImageFormat.Png, Quality);
        byte[] bytes = png.ToArray();
        await Assert.That(bytes[ColorTypeOffset]).IsEqualTo((byte)0);
        var decoder = new SkiaImageDecoder();
        ImageServices.Decoder = decoder;
        var encoded = decoder.Decode(bytes);
        var srgb = new ColorContext(new Uri(Path.Combine(AppContext.BaseDirectory, SrgbProfile)));
        await Assert.That(() => new ColorConvertedBitmap(encoded, srgb, srgb, PixelFormats.Bgra32)).ThrowsExactly<NotSupportedException>();
    }

    /// <summary>Rejects a CMYK source or destination profile on encoded RGB pixels.</summary>
    /// <param name="cmykSource">Whether the CMYK profile is the source profile.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task EncodedRgbPngRejectsCmykProfile(bool cmykSource)
    {
        const int Quality = 100;
        const int ColorTypeOffset = 25;
        const byte RgbColorType = 2;
        using var bitmap = new SKBitmap(new(1, 1, SKColorType.Bgra8888, SKAlphaType.Opaque));
        const byte Red = 128;
        const byte Green = 64;
        const byte Blue = 191;
        bitmap.SetPixel(0, 0, new(Red, Green, Blue));
        using var image = SKImage.FromBitmap(bitmap);
        using var png = image.Encode(SKEncodedImageFormat.Png, Quality);
        byte[] bytes = png.ToArray();
        await Assert.That(bytes[ColorTypeOffset]).IsEqualTo(RgbColorType);
        var decoder = new SkiaImageDecoder();
        ImageServices.Decoder = decoder;
        var encoded = decoder.Decode(bytes);
        var cmyk = new ColorContext(new Uri(Path.Combine(AppContext.BaseDirectory, "CGATS001Compat-synthetic-bidirectional.icc")));
        var srgb = new ColorContext(new Uri(Path.Combine(AppContext.BaseDirectory, SrgbProfile)));
        await Assert.That(() => new ColorConvertedBitmap(encoded, cmykSource ? cmyk : srgb, cmykSource ? srgb : cmyk, PixelFormats.Bgra32)).ThrowsExactly<FileFormatException>();
    }

    /// <summary>Rejects unrecognized PNG headers before attempting to decode them.</summary>
    /// <param name="headerKind">The malformed or unsupported header variation.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("truncated")]
    [Arguments("signature")]
    [Arguments("chunk")]
    [Arguments("rgb16")]
    public async Task UnrecognizedEncodedPngHeaderIsRejected(string headerKind)
    {
        const int BitDepthOffset = 24;
        const int ChunkLengthOffset = 11;
        const byte InvalidChunkLength = 12;
        const byte SixteenBits = 16;
        byte[] header = Convert.FromHexString(IncompleteRgbPng);
        if (headerKind == "truncated")
        {
            header = header[..^1];
        }

        if (headerKind == "signature")
        {
            header[0] = 0;
        }

        if (headerKind == "chunk")
        {
            header[ChunkLengthOffset] = InvalidChunkLength;
        }

        if (headerKind == "rgb16")
        {
            header[BitDepthOffset] = SixteenBits;
        }

        ImageServices.Decoder = new SkiaImageDecoder();
        var encoded = RPF.Presentation.BitmapSourceHost.CreateEncoded(header, 1, 1);
        var srgb = new ColorContext(new Uri(Path.Combine(AppContext.BaseDirectory, SrgbProfile)));
        await Assert.That(() => new ColorConvertedBitmap(encoded, srgb, srgb, PixelFormats.Bgra32)).ThrowsExactly<NotSupportedException>();
    }

    /// <summary>Rejects a recognized RGB header when the decoder finds incomplete PNG data.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RecognizedRgbHeaderWithIncompletePngIsRejectedByDecoder()
    {
        ImageServices.Decoder = new SkiaImageDecoder();
        var encoded = RPF.Presentation.BitmapSourceHost.CreateEncoded(Convert.FromHexString(IncompleteRgbPng), 1, 1);
        var srgb = new ColorContext(new Uri(Path.Combine(AppContext.BaseDirectory, SrgbProfile)));
        await Assert.That(() => new ColorConvertedBitmap(encoded, srgb, srgb, PixelFormats.Bgra32)).ThrowsExactly<FormatException>();
    }

    /// <summary>Renders converted premultiplied pixels through the image and brush paths.</summary>
    /// <param name="brush">Whether to render an image brush.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ConvertedPixelsRender(bool brush)
    {
        const int Dpi = 96;
        const int Channels = 4;
        byte[] input = [191, 64, 128, 128];
        var raw = BitmapSource.Create(1, 1, Dpi, Dpi, PixelFormats.Bgra32, null, input, Channels);
        var srgb = new ColorContext(new Uri(Path.Combine(AppContext.BaseDirectory, SrgbProfile)));
        var adobe = new ColorContext(new Uri(Path.Combine(AppContext.BaseDirectory, AdobeProfile)));
        var source = new ColorConvertedBitmap(raw, srgb, adobe, PixelFormats.Pbgra32);
        byte[] expected = new byte[Channels];
        source.CopyPixels(expected, Channels, 0);
        var visual = new DrawingVisual();
        using (var context = visual.RenderOpen())
        {
            if (brush)
            {
                context.DrawRectangle(new ImageBrush(source), null, new(0, 0, 1, 1));
            }
            else
            {
                context.DrawImage(source, new(0, 0, 1, 1));
            }
        }

        using var target = new SKBitmap(new(1, 1, SKColorType.Bgra8888, SKAlphaType.Premul));
        using var canvas = new SKCanvas(target);
        canvas.Clear(SKColors.Transparent);
        new SkiaVisualRenderer().Render(visual, canvas);
        await Assert.That(target.GetPixelSpan().SequenceEqual(expected)).IsTrue();
    }
}

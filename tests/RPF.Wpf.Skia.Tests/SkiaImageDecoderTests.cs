// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;
using System.Windows.Media.Imaging;

namespace RPF.Wpf.Skia.Tests;

/// <summary>Verifies bounded image decoding and rich image export.</summary>
[NotInParallel]
public sealed class SkiaImageDecoderTests
{
    /// <summary>The HTML clipboard format.</summary>
    private const string HtmlFormat = "HTML Format";

    /// <summary>The packaged XAML clipboard format.</summary>
    private const string PackageFormat = "XamlPackage";

    /// <summary>The rich text clipboard format.</summary>
    private const string RtfFormat = "Rich Text Format";

    /// <summary>The embedded visual width.</summary>
    private const double DisplayWidth = 12;

    /// <summary>The embedded visual height.</summary>
    private const double DisplayHeight = 9;

    /// <summary>The minimum red component after JPEG decoding.</summary>
    private const byte MinimumRed = 240;

    /// <summary>The maximum blue component after JPEG decoding.</summary>
    private const byte MaximumBlue = 10;

    /// <summary>The fixture encoder quality.</summary>
    private const int EncoderQuality = 100;

    /// <summary>The fixture pixel width.</summary>
    private const int PixelWidth = 2;

    /// <summary>A two-pixel red BMP fixture.</summary>
    private const string BmpFixture = "Qk0+AAAAAAAAADYAAAAoAAAAAgAAAAEAAAABABgAAAAAAAgAAADEDgAAxA4AAAAAAAAAAAAAAAD/AAD/AAA=";

    /// <summary>A two-frame GIF with a red first frame and blue second frame.</summary>
    private const string GifFixture = "R0lGODlhAgABAIEAAP8AAAAAAAAAAAAAACH/C05FVFNDQVBFMi4wAwEAAAAh+QQACgAAACwAAAAAAgABAAAIBQABAAgIACH5BAEKAAEALAAAAAACAAEAgQAA/wAAAAAAAAAAAAgFAAEACAgAOw==";

    /// <summary>Exports supported sources through HTML, XAML package, and PNG-compatible RTF formats.</summary>
    /// <param name="imageFormat">The source image format.</param>
    /// <param name="richFormat">The rich serialization format.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("bmp", HtmlFormat)]
    [Arguments("jpeg", HtmlFormat)]
    [Arguments("gif", HtmlFormat)]
    [Arguments("png", HtmlFormat)]
    [Arguments("bmp", PackageFormat)]
    [Arguments("jpeg", PackageFormat)]
    [Arguments("gif", PackageFormat)]
    [Arguments("png", PackageFormat)]
    [Arguments("bmp", RtfFormat)]
    [Arguments("gif", RtfFormat)]
    [Arguments("png", RtfFormat)]
    public async Task RichExportConvertsImageToPng(string imageFormat, string richFormat)
    {
        var decoder = new SkiaImageDecoder();
        var bytes = CreateFixture(imageFormat);
        var previous = ImageServices.PngEncoder;
        try
        {
            ImageServices.PngEncoder = decoder;
            var image = new Controls.Image { Source = decoder.Decode(bytes), Width = DisplayWidth, Height = DisplayHeight };
            var document = new Documents.FlowDocument(new Documents.Paragraph(new Documents.InlineUIContainer(image)));
            await using var stream = new MemoryStream();
            new Documents.TextRange(document.ContentStart, document.ContentEnd).Save(stream, richFormat);
            stream.Position = 0;
            var restored = new Documents.FlowDocument();
            new Documents.TextRange(restored.ContentStart, restored.ContentEnd).Load(stream, richFormat);
            var paragraph = await Assert.That(restored.Blocks[0]).IsTypeOf<Documents.Paragraph>();
            ArgumentNullException.ThrowIfNull(paragraph);
            var inline = await Assert.That(paragraph.Inlines[0]).IsTypeOf<Documents.InlineUIContainer>();
            ArgumentNullException.ThrowIfNull(inline);
            var restoredImage = await Assert.That(inline.Child).IsTypeOf<Controls.Image>();
            ArgumentNullException.ThrowIfNull(restoredImage);
            var bitmap = await Assert.That(restoredImage.Source).IsTypeOf<BitmapSource>();
            ArgumentNullException.ThrowIfNull(bitmap);
            var png = bitmap.GetEncodedBytes();
            await Assert.That(png.AsSpan().StartsWith(Convert.FromHexString("89504E470D0A1A0A"))).IsTrue();
            await Assert.That(bitmap.PixelWidth).IsEqualTo(PixelWidth);
            await Assert.That(bitmap.PixelHeight).IsEqualTo(1);
            await Assert.That(restoredImage.Width).IsEqualTo(DisplayWidth);
            await Assert.That(restoredImage.Height).IsEqualTo(DisplayHeight);
            using var pixels = SKBitmap.Decode(png);
            await Assert.That(pixels.GetPixel(0, 0).Red).IsGreaterThan(MinimumRed);
            await Assert.That(pixels.GetPixel(0, 0).Blue).IsLessThan(MaximumBlue);
            if (imageFormat == "png")
            {
                await Assert.That(png.SequenceEqual(bytes)).IsTrue();
            }
        }
        finally
        {
            ImageServices.PngEncoder = previous;
        }
    }

    /// <summary>Rejects encoded payloads above the shared clipboard limit.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OversizedPayloadIsRejected()
    {
        const int TooManyBytes = (32 * 1024 * 1024) + 1;
        var bytes = new byte[TooManyBytes];
        var decoder = new SkiaImageDecoder();
        await Assert.That(() => decoder.Decode(bytes)).Throws<FormatException>();
        await Assert.That(() => decoder.EncodePng(bytes)).Throws<FormatException>();
    }

    /// <summary>Rejects excessive dimensions before decoding the fixture pixels.</summary>
    /// <param name="width">The header width.</param>
    /// <param name="height">The header height.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(32_769, 1)]
    [Arguments(1, 32_769)]
    [Arguments(8193, 8193)]
    public async Task OversizedDimensionsAreRejected(int width, int height)
    {
        const int WidthOffset = 18;
        const int HeightOffset = 22;
        var bytes = Convert.FromBase64String(BmpFixture);
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(WidthOffset), width);
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(HeightOffset), height);
        var decoder = new SkiaImageDecoder();
        await Assert.That(() => decoder.Decode(bytes)).Throws<FormatException>();
        await Assert.That(() => decoder.EncodePng(bytes)).Throws<FormatException>();
    }

    /// <summary>Creates genuine encoded source fixtures with red pixels.</summary>
    /// <param name="format">The source image format.</param>
    /// <returns>The encoded image payload.</returns>
    private static byte[] CreateFixture(string format)
    {
        if (format == "bmp")
        {
            return Convert.FromBase64String(BmpFixture);
        }

        if (format == "gif")
        {
            return Convert.FromBase64String(GifFixture);
        }

        using var bitmap = new SKBitmap(PixelWidth, 1);
        bitmap.Erase(SKColors.Red);
        using var image = SKImage.FromBitmap(bitmap);
        using var encoded = image.Encode(format == "jpeg" ? SKEncodedImageFormat.Jpeg : SKEncodedImageFormat.Png, EncoderQuality);
        return encoded.ToArray();
    }
}

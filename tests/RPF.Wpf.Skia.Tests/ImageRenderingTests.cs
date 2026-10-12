// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Wpf.Skia.Tests;

/// <summary>Verifies bitmap loading, immutable snapshots, and aspect preserving rendering.</summary>
public sealed class ImageRenderingTests
{
    /// <summary>The source width.</summary>
    private const int SourceWidth = 4;

    /// <summary>The source height.</summary>
    private const int SourceHeight = 2;

    /// <summary>The destination size.</summary>
    private const int DestinationSize = 20;

    /// <summary>The interior coordinate.</summary>
    private const int InteriorCoordinate = 10;

    /// <summary>The JPEG encoding quality.</summary>
    private const int EncodingQuality = 100;

    /// <summary>Verifies PNG and JPEG decoding.</summary>
    /// <param name="format">The encoded format.</param>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    [Arguments(SKEncodedImageFormat.Png)]
    [Arguments(SKEncodedImageFormat.Jpeg)]
    public async Task DecodePngAndJpegPreservesDimensions(SKEncodedImageFormat format)
    {
        var bytes = EncodeImage(format);
        var source = new SkiaImageDecoder().Decode(bytes);
        await Assert.That(source.PixelWidth).IsEqualTo(SourceWidth);
        await Assert.That(source.PixelHeight).IsEqualTo(SourceHeight);
        var copy = source.GetEncodedBytes();
        copy[0] = 0;
        await Assert.That(source.GetEncodedBytes()[0]).IsEqualTo(bytes[0]);
    }

    /// <summary>Verifies GIF first-frame and BMP decoding.</summary>
    /// <param name="encoded">The encoded sample.</param>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    [Arguments("R0lGODlhAQABAIAAAAAAAP///yH5BAEAAAAALAAAAAABAAEAAAIBRAA7")]
    [Arguments("Qk06AAAAAAAAADYAAAAoAAAAAQAAAAEAAAABABgAAAAAAAQAAAAAAAAAAAAAAAAAAAAAAAAAAAD/AA==")]
    public async Task DecodeGifAndBmpPreservesFirstFrameDimensions(string encoded)
    {
        var source = new SkiaImageDecoder().Decode(Convert.FromBase64String(encoded));
        await Assert.That(source.PixelWidth).IsEqualTo(1);
        await Assert.That(source.PixelHeight).IsEqualTo(1);
    }

    /// <summary>Verifies stream ownership and snapshot loading.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task BitmapImageSnapshotsCallerOwnedStream()
    {
        ImageServices.Decoder = new SkiaImageDecoder();
        await using var stream = new MemoryStream(EncodeImage(SKEncodedImageFormat.Png));
        var source = new System.Windows.Media.Imaging.BitmapImage();
        source.BeginInit();
        source.CacheOption = System.Windows.Media.Imaging.BitmapCacheOption.OnLoad;
        source.StreamSource = stream;
        source.EndInit();
        await Assert.That(stream.CanRead).IsTrue();
        await Assert.That(source.PixelWidth).IsEqualTo(SourceWidth);
        await Assert.That(() => source.BeginInit()).Throws<InvalidOperationException>();
    }

    /// <summary>Verifies centered rendering preserves the image aspect ratio.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task UniformImageRendersCenteredAndPreservesAspectRatio()
    {
        var image = new System.Windows.Controls.Image { Source = new SkiaImageDecoder().Decode(EncodeImage(SKEncodedImageFormat.Png)) };
        image.Measure(new(DestinationSize, DestinationSize));
        await Assert.That(image.DesiredSize.Width).IsEqualTo((double)DestinationSize);
        await Assert.That(image.DesiredSize.Height).IsEqualTo((double)InteriorCoordinate);
        image.Arrange(new(0, 0, DestinationSize, DestinationSize));
        using var bitmap = new SKBitmap(DestinationSize, DestinationSize);
        using var canvas = new SKCanvas(bitmap);
        canvas.Clear(SKColors.White);
        new SkiaVisualRenderer().Render(image, canvas);
        new SkiaVisualRenderer().Render(image, canvas);
        await Assert.That(bitmap.GetPixel(InteriorCoordinate, 0)).IsEqualTo(SKColors.White);
        await Assert.That(bitmap.GetPixel(InteriorCoordinate, InteriorCoordinate)).IsEqualTo(SKColors.Red);
    }

    /// <summary>Verifies invalid image data reports a decoding failure.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task InvalidBitmapReportsDecodeFailure()
    {
        await Assert.That(static () => new SkiaImageDecoder().Decode([0])).Throws<FormatException>();
    }

    /// <summary>Encodes a solid red sample image.</summary>
    /// <param name="format">The target format.</param>
    /// <returns>The encoded bytes.</returns>
    private static byte[] EncodeImage(SKEncodedImageFormat format)
    {
        using var bitmap = new SKBitmap(SourceWidth, SourceHeight);
        bitmap.Erase(SKColors.Red);
        using var image = SKImage.FromBitmap(bitmap);
        using var data = image.Encode(format, EncodingQuality);
        return data.ToArray();
    }
}

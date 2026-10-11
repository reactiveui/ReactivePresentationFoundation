// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Wpf.Skia.Tests;

/// <summary>Verifies encoded bitmap image brushes through production drawing playback.</summary>
public sealed class ImageBrushBitmapTests
{
    /// <summary>The encoded raster width.</summary>
    private const int SourceWidth = 8;

    /// <summary>The encoded raster height.</summary>
    private const int SourceHeight = 4;

    /// <summary>The boundary between source colors.</summary>
    private const int SourceMidpoint = SourceWidth / 2;

    /// <summary>The square destination extent.</summary>
    private const int OutputSize = 16;

    /// <summary>The interior left sample.</summary>
    private const int LeftSample = 2;

    /// <summary>The interior right sample.</summary>
    private const int RightSample = 13;

    /// <summary>The destination center scanline.</summary>
    private const int CenterSample = OutputSize / 2;

    /// <summary>The PNG encoding quality.</summary>
    private const int EncodingQuality = 100;

    /// <summary>The horizontal and vertical source resolution.</summary>
    private const double SourceDpi = 192;

    /// <summary>The right half source origin in device independent pixels.</summary>
    private const double ViewboxOrigin = 2;

    /// <summary>The right half source extent in device independent pixels.</summary>
    private const double ViewboxExtent = 2;

    /// <summary>A stream initialized BitmapImage supplies real PNG bytes to the brush decoder.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EncodedBitmapImageRendersBothSourceColors()
    {
        ImageServices.Decoder = new SkiaImageDecoder();
        await using var stream = new MemoryStream(EncodeSource());
        System.Windows.Media.Imaging.BitmapImage source = new();
        source.BeginInit();
        source.CacheOption = System.Windows.Media.Imaging.BitmapCacheOption.OnLoad;
        source.StreamSource = stream;
        source.EndInit();
        using var bitmap = Render(new(source));

        await Assert.That(source.PixelWidth).IsEqualTo(SourceWidth);
        await Assert.That(source.PixelHeight).IsEqualTo(SourceHeight);
        await Assert.That(bitmap.GetPixel(LeftSample, CenterSample)).IsEqualTo(SKColors.Red);
        await Assert.That(bitmap.GetPixel(RightSample, CenterSample)).IsEqualTo(SKColors.Blue);
    }

    /// <summary>An absolute viewbox selects the blue half using DIPs rather than raw pixels.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AbsoluteViewboxUsesBitmapDpi()
    {
        System.Windows.Media.Imaging.BitmapSource source = RPF.Presentation.BitmapSourceHost.CreateEncoded(EncodeSource(), SourceWidth, SourceHeight, SourceDpi, SourceDpi);
        ImageBrush brush = new(source)
        {
            ViewboxUnits = BrushMappingMode.Absolute,
            Viewbox = new(ViewboxOrigin, 0, ViewboxExtent, ViewboxExtent),
        };
        using var bitmap = Render(brush);

        await Assert.That(source.Width).IsEqualTo(ViewboxOrigin + ViewboxExtent);
        await Assert.That(source.Height).IsEqualTo(ViewboxExtent);
        await Assert.That(bitmap.GetPixel(LeftSample, CenterSample)).IsEqualTo(SKColors.Blue);
        await Assert.That(bitmap.GetPixel(RightSample, CenterSample)).IsEqualTo(SKColors.Blue);
    }

    /// <summary>Missing images and empty viewboxes leave the destination transparent.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NullSourceAndEmptyViewboxRenderTransparent()
    {
        using var missing = Render(new());
        System.Windows.Media.Imaging.BitmapSource source = RPF.Presentation.BitmapSourceHost.CreateEncoded(EncodeSource(), SourceWidth, SourceHeight);
        using var empty = Render(new(source) { Viewbox = Rect.Empty });

        await Assert.That(missing.GetPixel(CenterSample, CenterSample).Alpha).IsEqualTo((byte)0);
        await Assert.That(empty.GetPixel(CenterSample, CenterSample).Alpha).IsEqualTo((byte)0);
    }

    /// <summary>An empty vector image supplies transparent content.</summary>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    public async Task EmptyDrawingImageSourceRendersTransparent()
    {
        using var bitmap = Render(new(new DrawingImage()));
        await Assert.That(bitmap.GetPixel(CenterSample, CenterSample).Alpha).IsEqualTo((byte)0);
    }

    /// <summary>Encodes a raster with broad red and blue regions for interior sampling.</summary>
    /// <returns>The encoded PNG bytes.</returns>
    private static byte[] EncodeSource()
    {
        using var bitmap = new SKBitmap(SourceWidth, SourceHeight);
        bitmap.Erase(SKColors.Red);
        using var canvas = new SKCanvas(bitmap);
        using SKPaint paint = new() { Color = SKColors.Blue };
        canvas.DrawRect(SourceMidpoint, 0, SourceMidpoint, SourceHeight, paint);
        using var image = SKImage.FromBitmap(bitmap);
        using var data = image.Encode(SKEncodedImageFormat.Png, EncodingQuality);
        return data.ToArray();
    }

    /// <summary>Renders an image brush through the production visual renderer.</summary>
    /// <param name="brush">The image brush.</param>
    /// <returns>The owned destination bitmap.</returns>
    private static SKBitmap Render(ImageBrush brush)
    {
        DrawingVisual visual = new();
        using (var context = visual.RenderOpen())
        {
            context.DrawRectangle(brush, null, new(0, 0, OutputSize, OutputSize));
        }

        SKBitmap bitmap = new(OutputSize, OutputSize);
        using SKCanvas canvas = new(bitmap);
        canvas.Clear(SKColors.Transparent);
        new SkiaVisualRenderer().Render(visual, canvas);
        return bitmap;
    }
}

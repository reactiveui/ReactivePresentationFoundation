// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Windows.Media.Imaging;

namespace RPF.Wpf.Skia.Tests;

/// <summary>Exercises the internal raw bitmap representation through both Skia render paths.</summary>
[NotInParallel]
public sealed class BgraBitmapRenderingTests
{
    /// <summary>The width of the two-color fixture.</summary>
    private const int Width = 2;

    /// <summary>Opaque color channel.</summary>
    private const byte Full = byte.MaxValue;

    /// <summary>Half alpha.</summary>
    private const byte Half = 128;

    /// <summary>Tests direct image drawing, snapshot ownership, clone and nonstandard DPI.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ImageDrawsClonedRawSnapshot()
    {
        const int DpiX = 120;
        const int DpiY = 144;
        byte[] pixels = [0, 0, Full, Full, Full, 0, 0, Full];
        var source = CreateSource(pixels, Width, 1, DpiX, DpiY);
        pixels[2] = 0;
        var clone = (BitmapSource)source.Clone();
        clone.Freeze();
        var image = new Controls.Image { Width = Width, Height = 1, Source = clone, Stretch = Stretch.Fill };
        image.Measure(new(Width, 1));
        image.Arrange(new(0, 0, Width, 1));
        using var result = new SKBitmap(Width, 1);
        using var canvas = new SKCanvas(result);
        new SkiaVisualRenderer().Render(image, canvas);
        await Assert.That(result.GetPixel(0, 0)).IsEqualTo(SKColors.Red);
        await Assert.That(result.GetPixel(1, 0)).IsEqualTo(SKColors.Blue);
        await Assert.That(clone.DpiX).IsEqualTo(DpiX);
        await Assert.That(clone.DpiY).IsEqualTo(DpiY);
    }

    /// <summary>Tests image brush channel order and unpremultiplied alpha.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ImageBrushDrawsStraightAlphaBgra()
    {
        const int Dpi = 96;
        var source = CreateSource([0, 0, Full, Half], 1, 1, Dpi, Dpi);
        var visual = new DrawingVisual();
        using (var context = visual.RenderOpen())
        {
            context.DrawRectangle(new ImageBrush(source), null, new(0, 0, 1, 1));
        }

        using var result = new SKBitmap(1, 1);
        using var canvas = new SKCanvas(result);
        canvas.Clear(SKColors.Transparent);
        new SkiaVisualRenderer().Render(visual, canvas);
        var pixel = result.GetPixel(0, 0);
        await Assert.That(pixel.Red).IsEqualTo(Full);
        await Assert.That(pixel.Blue).IsEqualTo((byte)0);
        await Assert.That(pixel.Alpha).IsEqualTo(Half);
    }

    /// <summary>Raw snapshots encode as PNG without changing channel order or straight alpha.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EncodedSnapshotRoundTripsStraightAlphaAndDpi()
    {
        const int Height = 2;
        const int DpiX = 120;
        const int DpiY = 144;
        const double DensityTolerance = 0.02;
        byte[] pixels = [0, 0, Full, Full, Full, 0, 0, Half, 7, 11, 17, 0, 30, 40, 50, Full];
        var source = CreateSource(pixels, Width, Height, DpiX, DpiY);
        byte[] png = source.GetEncodedBytes();
        var decoder = new SkiaImageDecoder();
        var restored = decoder.DecodeBgra32(png, out int width, out int height);
        var metadata = decoder.Decode(png);
        await Assert.That(restored.SequenceEqual(pixels)).IsTrue();
        await Assert.That(width).IsEqualTo(Width);
        await Assert.That(height).IsEqualTo(Height);
        await Assert.That(Math.Abs(metadata.DpiX - DpiX)).IsLessThan(DensityTolerance);
        await Assert.That(Math.Abs(metadata.DpiY - DpiY)).IsLessThan(DensityTolerance);
    }

    /// <summary>Raw bitmap images survive each rich-text export format.</summary>
    /// <param name="format">The rich-text serialization format.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("HTML Format")]
    [Arguments("XamlPackage")]
    [Arguments("Rich Text Format")]
    public async Task RawBitmapSurvivesRichExport(string format)
    {
        const int Dpi = 96;
        byte[] pixels = [0, 0, Full, Full, Full, 0, 0, Full];
        var source = CreateSource(pixels, Width, 1, Dpi, Dpi);
        var image = new Controls.Image { Source = source, Width = Width, Height = 1 };
        var document = new Documents.FlowDocument(new Documents.Paragraph(new Documents.InlineUIContainer(image)));
        await using var stream = new MemoryStream();
        new Documents.TextRange(document.ContentStart, document.ContentEnd).Save(stream, format);
        stream.Position = 0;
        var restored = new Documents.FlowDocument();
        new Documents.TextRange(restored.ContentStart, restored.ContentEnd).Load(stream, format);
        var paragraph = await Assert.That(restored.Blocks[0]).IsTypeOf<Documents.Paragraph>();
        ArgumentNullException.ThrowIfNull(paragraph);
        var inline = await Assert.That(paragraph.Inlines[0]).IsTypeOf<Documents.InlineUIContainer>();
        ArgumentNullException.ThrowIfNull(inline);
        var restoredImage = await Assert.That(inline.Child).IsTypeOf<Controls.Image>();
        ArgumentNullException.ThrowIfNull(restoredImage);
        var restoredBitmap = await Assert.That(restoredImage.Source).IsTypeOf<BitmapSource>();
        ArgumentNullException.ThrowIfNull(restoredBitmap);
        var actual = new SkiaImageDecoder().DecodeBgra32(restoredBitmap.GetEncodedBytes(), out int width, out int height);
        await Assert.That(width).IsEqualTo(Width);
        await Assert.That(height).IsEqualTo(1);
        await Assert.That(actual.SequenceEqual(pixels)).IsTrue();
    }

    /// <summary>Publishes a PNG byte payload for a raw clipboard image.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ClipboardPublishesRawSnapshotAsPng()
    {
        const int Dpi = 96;
        byte[] pixels = [0, 0, Full, Full, Full, 0, 0, Half];
        var bitmap = CreateSource(pixels, Width, 1, Dpi, Dpi);
        var field = typeof(Clipboard).GetField("_backend", BindingFlags.NonPublic | BindingFlags.Static)!;
        var original = field.GetValue(null);
        var backend = new CapturingClipboard();
        Clipboard.Backend = backend;
        try
        {
            Clipboard.SetImage(bitmap);
        }
        finally
        {
            field.SetValue(null, original);
        }

        var bytes = await Assert.That(backend.Data.GetData(DataFormats.Bitmap)).IsTypeOf<byte[]>();
        ArgumentNullException.ThrowIfNull(bytes);
        var result = new SkiaImageDecoder().DecodeBgra32(bytes, out int width, out int height);
        await Assert.That(width).IsEqualTo(Width);
        await Assert.That(height).IsEqualTo(1);
        await Assert.That(result.SequenceEqual(pixels)).IsTrue();
    }

    /// <summary>Calls the internal factory before the WPF raw-pixel factory is implemented.</summary>
    /// <param name="pixels">The straight-alpha pixels.</param>
    /// <param name="width">The pixel width.</param>
    /// <param name="height">The pixel height.</param>
    /// <param name="dpiX">The horizontal resolution.</param>
    /// <param name="dpiY">The vertical resolution.</param>
    /// <returns>The test snapshot.</returns>
    private static BitmapSource CreateSource(byte[] pixels, int width, int height, double dpiX, double dpiY)
    {
        var factory = typeof(BitmapSource).GetMethod("CreateBgra32", BindingFlags.Static | BindingFlags.NonPublic)
            ?? throw new InvalidOperationException("The bitmap snapshot factory is unavailable.");
        return (BitmapSource)factory.Invoke(null, [pixels, width, height, dpiX, dpiY])!;
    }

    /// <summary>Captures the clipboard data sent to an operating-system transport.</summary>
    private sealed class CapturingClipboard : IClipboardBackend
    {
        /// <summary>Gets the captured clipboard object.</summary>
        public IDataObject Data { get; private set; } = new DataObject();

        /// <inheritdoc/>
        public IDataObject GetDataObject() => Data;

        /// <inheritdoc/>
        public void SetDataObject(IDataObject data, bool copy) => Data = data;

        /// <inheritdoc/>
        public void Clear() => Data = new DataObject();
    }
}

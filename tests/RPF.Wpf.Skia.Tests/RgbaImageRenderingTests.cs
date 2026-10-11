// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Wpf.Skia.Tests;

/// <summary>Verifies raw RGBA bitmap snapshots and direct Skia rendering.</summary>
public sealed class RgbaImageRenderingTests
{
    /// <summary>The number of bytes in one RGBA pixel.</summary>
    private const int BytesPerPixel = 4;

    /// <summary>The two-pixel fixture width.</summary>
    private const int FixtureWidth = 2;

    /// <summary>The opaque color channel value.</summary>
    private const byte FullChannel = byte.MaxValue;

    /// <summary>The half-opacity channel value.</summary>
    private const byte HalfAlpha = 128;

    /// <summary>The white background contribution under half opacity.</summary>
    private const byte BackgroundChannel = 127;

    /// <summary>The marker after a copied pixel buffer.</summary>
    private const byte TailMarker = 99;

    /// <summary>The second marker after a copied pixel buffer.</summary>
    private const byte SecondTailMarker = 98;

    /// <summary>Verifies invalid dimensions are rejected.</summary>
    /// <param name="width">The pixel width.</param>
    /// <param name="height">The pixel height.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(0, 1)]
    [Arguments(1, 0)]
    [Arguments(-1, 1)]
    [Arguments(1, -1)]
    public async Task ConstructorInvalidDimensionsThrows(int width, int height)
    {
        await Assert.That(() => new RPF.Presentation.RgbaBitmapSource(width, height, new byte[BytesPerPixel]))
            .Throws<ArgumentOutOfRangeException>();
    }

    /// <summary>Verifies pixel storage size overflow is rejected.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ConstructorStorageSizeOverflowsThrows()
    {
        await Assert.That(static () => new RPF.Presentation.RgbaBitmapSource(int.MaxValue, FixtureWidth, ReadOnlySpan<byte>.Empty))
            .Throws<OverflowException>();
    }

    /// <summary>Verifies pixel storage must have the exact RGBA byte count.</summary>
    /// <param name="pixels">The supplied bytes.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(new byte[] { 1, 2, 3 })]
    [Arguments(new byte[] { 1, 2, 3, 4, 5 })]
    public async Task ConstructorIncorrectByteLengthThrows(byte[] pixels)
    {
        await Assert.That(() => new RPF.Presentation.RgbaBitmapSource(1, 1, pixels))
            .Throws<ArgumentException>();
    }

    /// <summary>Verifies dimensions and row storage are reported in pixels and bytes.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ConstructorValidPixelsReportsDimensionsAndStorage()
    {
        var source = new RPF.Presentation.RgbaBitmapSource(FixtureWidth, 1, [FullChannel, 0, 0, FullChannel, 0, 0, FullChannel, FullChannel]);

        await Assert.That(source.PixelWidth).IsEqualTo(FixtureWidth);
        await Assert.That(source.PixelHeight).IsEqualTo(1);
        await Assert.That(source.RowBytes).IsEqualTo(FixtureWidth * BytesPerPixel);
        await Assert.That(source.ByteLength).IsEqualTo(FixtureWidth * BytesPerPixel);
        await Assert.That(source.Width).IsEqualTo((double)FixtureWidth);
        await Assert.That(source.Height).IsEqualTo(1D);
    }

    /// <summary>Verifies constructor input and copied output cannot mutate the pixel snapshot.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ConstructorAndCopyPixelsPreserveSnapshotOwnership()
    {
        byte[] input = [FullChannel, 0, 0, FullChannel, 0, 0, FullChannel, FullChannel];
        var source = new RPF.Presentation.RgbaBitmapSource(FixtureWidth, 1, input);
        Array.Clear(input);
        byte[] destination = new byte[source.ByteLength];
        source.CopyPixels(destination);
        Array.Clear(destination);
        byte[] secondCopy = new byte[source.ByteLength];
        source.CopyPixels(secondCopy);

        await Assert.That(secondCopy.AsSpan().SequenceEqual((ReadOnlySpan<byte>)[FullChannel, 0, 0, FullChannel, 0, 0, FullChannel, FullChannel])).IsTrue();
    }

    /// <summary>Verifies a larger destination receives only the image bytes.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CopyPixelsLargerDestinationPreservesTrailingBytes()
    {
        var source = new RPF.Presentation.RgbaBitmapSource(1, 1, [FullChannel, 0, 0, FullChannel]);
        byte[] destination = [0, 0, 0, 0, TailMarker, SecondTailMarker];
        source.CopyPixels(destination);

        await Assert.That(destination.AsSpan().SequenceEqual((ReadOnlySpan<byte>)[FullChannel, 0, 0, FullChannel, TailMarker, SecondTailMarker])).IsTrue();
    }

    /// <summary>Verifies a destination shorter than the bitmap is rejected.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CopyPixelsShortDestinationThrows()
    {
        var source = new RPF.Presentation.RgbaBitmapSource(1, 1, [FullChannel, 0, 0, FullChannel]);

        await Assert.That(() => source.CopyPixels(new byte[BytesPerPixel - 1])).Throws<ArgumentException>();
    }

    /// <summary>Verifies raw RGBA pixels draw in red and blue channel order.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ImageRawRgbaSourceRendersRedAndBluePixels()
    {
        const int ImageWidth = 2;
        const int ImageHeight = 1;
        var image = new Controls.Image
        {
            Width = ImageWidth,
            Height = ImageHeight,
            Source = new RPF.Presentation.RgbaBitmapSource(ImageWidth, ImageHeight, [FullChannel, 0, 0, FullChannel, 0, 0, FullChannel, FullChannel]),
        };
        image.Measure(new(ImageWidth, ImageHeight));
        image.Arrange(new(0, 0, ImageWidth, ImageHeight));
        using var bitmap = new SKBitmap(ImageWidth, ImageHeight);
        using var canvas = new SKCanvas(bitmap);
        canvas.Clear(SKColors.White);
        new SkiaVisualRenderer().Render(image, canvas);

        await Assert.That(bitmap.GetPixel(0, 0)).IsEqualTo(SKColors.Red);
        await Assert.That(bitmap.GetPixel(1, 0)).IsEqualTo(SKColors.Blue);
    }

    /// <summary>Verifies unpremultiplied alpha blends raw pixels over the canvas.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ImageRawRgbaSourceBlendAlphaOverWhite()
    {
        const int ImageExtent = 1;
        var image = new Controls.Image
        {
            Width = ImageExtent,
            Height = ImageExtent,
            Source = new RPF.Presentation.RgbaBitmapSource(ImageExtent, ImageExtent, [FullChannel, 0, 0, HalfAlpha]),
        };
        image.Measure(new(ImageExtent, ImageExtent));
        image.Arrange(new(0, 0, ImageExtent, ImageExtent));
        using var bitmap = new SKBitmap(ImageExtent, ImageExtent);
        using var canvas = new SKCanvas(bitmap);
        canvas.Clear(SKColors.White);
        new SkiaVisualRenderer().Render(image, canvas);

        await Assert.That(bitmap.GetPixel(0, 0)).IsEqualTo(new(FullChannel, BackgroundChannel, BackgroundChannel, FullChannel));
    }

    /// <summary>Verifies a clipped parent clips raw image pixels at its layout bounds.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ImageRawRgbaSourceRespectsParentClip()
    {
        const int ParentExtent = 1;
        const int ImageExtent = 2;
        var parent = new Controls.Canvas { Width = ParentExtent, Height = ParentExtent, ClipToBounds = true };
        var image = new Controls.Image
        {
            Width = ImageExtent,
            Height = ParentExtent,
            Source = new RPF.Presentation.RgbaBitmapSource(ImageExtent, ParentExtent, [FullChannel, 0, 0, FullChannel, 0, 0, FullChannel, FullChannel]),
        };
        _ = parent.Children.Add(image);
        parent.Measure(new(ParentExtent, ParentExtent));
        parent.Arrange(new(0, 0, ParentExtent, ParentExtent));
        using var bitmap = new SKBitmap(ImageExtent, ParentExtent);
        using var canvas = new SKCanvas(bitmap);
        canvas.Clear(SKColors.White);
        new SkiaVisualRenderer().Render(parent, canvas);

        await Assert.That(bitmap.GetPixel(0, 0)).IsEqualTo(SKColors.Red);
        await Assert.That(bitmap.GetPixel(1, 0)).IsEqualTo(SKColors.White);
    }
}

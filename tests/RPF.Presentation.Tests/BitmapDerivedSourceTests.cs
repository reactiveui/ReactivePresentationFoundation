// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.InteropServices;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace RPF.Presentation.Tests;

/// <summary>Verifies cropped, transformed, writeable and render-target bitmaps.</summary>
public sealed class BitmapDerivedSourceTests
{
    /// <summary>The bytes per Bgra32 pixel.</summary>
    private const int Bpp = 4;

    /// <summary>The source width.</summary>
    private const int Width = 3;

    /// <summary>The source height.</summary>
    private const int Height = 2;

    /// <summary>The resolution used by the tests.</summary>
    private const double Dpi = 96;

    /// <summary>A quarter turn in degrees.</summary>
    private const double QuarterTurn = 90;

    /// <summary>The source row size.</summary>
    private const int Stride = Width * Bpp;

    /// <summary>A recognizable marker value.</summary>
    private const byte Marker = 9;

    /// <summary>The marker pixel used by writes.</summary>
    private static readonly byte[] MarkerPixel = [Marker, 0, 0, 0];

    /// <summary>A cropped bitmap exposes only the requested pixels.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CroppedBitmapCopiesTheRequestedRegion()
    {
        Int32Rect region = new(1, 0, Height, 1);
        var cropped = new CroppedBitmap(CreateSource(), region);
        var pixels = new byte[Height * Bpp];
        cropped.CopyPixels(pixels, Height * Bpp, 0);
        await Assert.That(cropped.PixelWidth).IsEqualTo(Height);
        await Assert.That(cropped.PixelHeight).IsEqualTo(1);
        await Assert.That(pixels[0]).IsEqualTo((byte)1);
        await Assert.That(pixels[Bpp]).IsEqualTo((byte)Height);
    }

    /// <summary>An out-of-range crop rectangle is rejected.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CroppedBitmapRejectsOutOfRangeRectangles()
    {
        Int32Rect region = new(Height, 0, Height, 1);
        var source = CreateSource();
        await Assert.That(() => new CroppedBitmap(source, region)).Throws<ArgumentException>();
    }

    /// <summary>A quarter turn swaps the dimensions and moves the pixels.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TransformedBitmapRotatesNinetyDegrees()
    {
        var transformed = new TransformedBitmap(CreateSource(), new RotateTransform(QuarterTurn));
        var pixels = new byte[Height * Bpp * Width];
        transformed.CopyPixels(pixels, Height * Bpp, 0);
        await Assert.That(transformed.PixelWidth).IsEqualTo(Height);
        await Assert.That(transformed.PixelHeight).IsEqualTo(Width);
        await Assert.That(pixels[0]).IsEqualTo((byte)Width);
        await Assert.That(pixels[Bpp]).IsEqualTo((byte)0);
    }

    /// <summary>A horizontal flip reverses each row.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TransformedBitmapFlipsHorizontally()
    {
        var transformed = new TransformedBitmap(CreateSource(), new ScaleTransform(-1, 1));
        var pixels = new byte[Stride * Height];
        transformed.CopyPixels(pixels, Stride, 0);
        await Assert.That(pixels[0]).IsEqualTo((byte)Height);
        await Assert.That(pixels[Height * Bpp]).IsEqualTo((byte)0);
    }

    /// <summary>Written pixels are visible through the bitmap source.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task WriteableBitmapReflectsWrittenPixels()
    {
        var bitmap = new WriteableBitmap(Width, Height, Dpi, Dpi, PixelFormats.Bgra32, null);
        Int32Rect region = new(1, 1, 1, 1);
        bitmap.WritePixels(region, MarkerPixel, Bpp, 0);
        var pixels = new byte[Stride * Height];
        bitmap.CopyPixels(pixels, Stride, 0);
        await Assert.That(pixels[Stride + Bpp]).IsEqualTo(Marker);
        await Assert.That(pixels[0]).IsEqualTo((byte)0);
        await Assert.That(bitmap.BackBufferStride).IsEqualTo(Stride);
    }

    /// <summary>Direct back buffer writes require a lock and are published on unlock.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task WriteableBitmapPublishesBackBufferWrites()
    {
        var bitmap = new WriteableBitmap(Width, Height, Dpi, Dpi, PixelFormats.Bgra32, null);
        Int32Rect dirty = new(0, 0, 1, 1);
        await Assert.That(() => bitmap.AddDirtyRect(dirty)).Throws<InvalidOperationException>();
        bitmap.Lock();
        Marshal.WriteByte(bitmap.BackBuffer, Marker);
        bitmap.AddDirtyRect(dirty);
        bitmap.Unlock();
        var pixels = new byte[Stride * Height];
        bitmap.CopyPixels(pixels, Stride, 0);
        await Assert.That(pixels[0]).IsEqualTo(Marker);
        await Assert.That(() => bitmap.Unlock()).Throws<InvalidOperationException>();
    }

    /// <summary>A clone owns an independent copy of the pixels.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task WriteableBitmapCloneIsIndependent()
    {
        var bitmap = new WriteableBitmap(CreateSource());
        var clone = bitmap.Clone();
        Int32Rect region = new(0, 0, 1, 1);
        clone.WritePixels(region, MarkerPixel, Bpp, 0);
        var original = new byte[Bpp];
        bitmap.CopyPixels(region, original, Bpp, 0);
        await Assert.That(clone.PixelWidth).IsEqualTo(Width);
        await Assert.That(original[0]).IsEqualTo((byte)0);
    }

    /// <summary>A new render target is transparent and unsupported formats are rejected.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RenderTargetBitmapStartsTransparent()
    {
        var target = new RenderTargetBitmap(Height, Height, Dpi, Dpi, PixelFormats.Pbgra32);
        var pixels = new byte[Height * Bpp * Height];
        target.Clear();
        target.CopyPixels(pixels, Height * Bpp, 0);
        await Assert.That(pixels[Width]).IsEqualTo((byte)0);
        await Assert.That(target.Format).IsEqualTo(PixelFormats.Pbgra32);
        await Assert.That(static () => new RenderTargetBitmap(1, 1, Dpi, Dpi, PixelFormats.Gray8)).Throws<NotSupportedException>();
    }

    /// <summary>Creates a 3x2 Bgra32 source whose first byte of each pixel is its index.</summary>
    /// <returns>The bitmap.</returns>
    private static BitmapSource CreateSource()
    {
        var pixels = new byte[Width * Height * Bpp];
        for (var i = 0; i < Width * Height; i++)
        {
            pixels[i * Bpp] = (byte)i;
            pixels[(i * Bpp) + Width] = byte.MaxValue;
        }

        return BitmapSource.Create(Width, Height, Dpi, Dpi, PixelFormats.Bgra32, null, pixels, Stride);
    }
}

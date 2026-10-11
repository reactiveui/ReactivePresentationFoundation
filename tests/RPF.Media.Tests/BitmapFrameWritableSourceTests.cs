// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace RPF.Media.Tests;

/// <summary>Checks BitmapFrame.Create over writable sources (BitmapFrame.Create(BitmapSource), BitmapFrameEncode).</summary>
public sealed class BitmapFrameWritableSourceTests
{
    /// <summary>The resolution of the test bitmaps.</summary>
    private const int Dpi = 96;

    /// <summary>The number of bytes of a BGRA pixel.</summary>
    private const int PixelBytes = 4;

    /// <summary>The blue channel that is written.</summary>
    private const byte Blue = 9;

    /// <summary>The green channel that is written.</summary>
    private const byte Green = 8;

    /// <summary>The red channel that is written.</summary>
    private const byte Red = 7;

    /// <summary>The size of the render target.</summary>
    private const int TargetSize = 2;

    /// <summary>The pixel that is written.</summary>
    private static readonly byte[] WrittenPixel = [Blue, Green, Red, byte.MaxValue];

    /// <summary>A frame follows changes of a WriteableBitmap after its creation, and has no decoder, thumbnail, metadata or color contexts.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FrameFollowsWriteableBitmap()
    {
        var source = new WriteableBitmap(1, 1, Dpi, Dpi, PixelFormats.Bgra32, null);
        var frame = BitmapFrame.Create(source);
        source.WritePixels(new(0, 0, 1, 1), WrittenPixel, PixelBytes, 0);
        var pixel = new byte[PixelBytes];
        frame.CopyPixels(pixel, PixelBytes, 0);

        await Assert.That(pixel[0]).IsEqualTo(Blue);
        await Assert.That(pixel[2]).IsEqualTo(Red);
        await Assert.That(frame.Decoder).IsNull();
        await Assert.That(frame.Thumbnail).IsNull();
        await Assert.That(frame.Metadata).IsNull();
        await Assert.That(frame.ColorContexts).IsNull();
        await Assert.That(frame.IsDownloading).IsFalse();
        await Assert.That(frame.CreateInPlaceBitmapMetadataWriter()).IsNull();
    }

    /// <summary>The thumbnail and color contexts given to Create are the ones the frame reports.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FrameReportsGivenThumbnailAndColorContexts()
    {
        var source = new WriteableBitmap(1, 1, Dpi, Dpi, PixelFormats.Bgra32, null);
        var thumbnail = new WriteableBitmap(1, 1, Dpi, Dpi, PixelFormats.Bgra32, null);
        var frame = BitmapFrame.Create(source, thumbnail);

        await Assert.That(ReferenceEquals(frame.Thumbnail, thumbnail)).IsTrue();
        await Assert.That(frame.ColorContexts).IsNull();
    }

    /// <summary>A frame over a RenderTargetBitmap reports its size and format.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FrameOverRenderTargetBitmapKeepsFormat()
    {
        var source = new RenderTargetBitmap(TargetSize, TargetSize, Dpi, Dpi, PixelFormats.Pbgra32);
        var frame = BitmapFrame.Create(source);

        await Assert.That(frame.PixelWidth).IsEqualTo(TargetSize);
        await Assert.That(frame.Format == PixelFormats.Pbgra32).IsTrue();
        await Assert.That(frame.Metadata).IsNull();
        await Assert.That(frame.Decoder).IsNull();
    }

    /// <summary>A frame over a CachedBitmap reports the format of the cache and no metadata.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FrameOverCachedBitmapKeepsFormat()
    {
        var source = new CachedBitmap(new WriteableBitmap(1, 1, Dpi, Dpi, PixelFormats.Bgra32, null), BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
        var frame = BitmapFrame.Create(source);

        await Assert.That(frame.Format == source.Format).IsTrue();
        await Assert.That(frame.Metadata).IsNull();
        await Assert.That(frame.Decoder).IsNull();
    }

    /// <summary>A frame created from a color-corrected frame is color-corrected too (BitmapFrameEncode copies the flag of the source).</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FrameFromFrameCopiesColorCorrection()
    {
        var first = BitmapFrame.Create(new WriteableBitmap(1, 1, Dpi, Dpi, PixelFormats.Bgra32, null));
        first.IsColorCorrected = true;
        var second = BitmapFrame.Create(first);

        await Assert.That(second.IsColorCorrected).IsTrue();
    }
}

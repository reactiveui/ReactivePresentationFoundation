// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace RPF.Media.Tests;

/// <summary>
/// Regression checks for the pixel copies of bitmap snapshots: the pixel arrays of a snapshot never change once stored, so a frame, a cache or a
/// clone shares them instead of copying them, and the encoder and the JPEG XR decoder do not copy pixels they already own.
/// </summary>
[NotInParallel]
public sealed class BitmapPixelCopyAllocationTests
{
    /// <summary>The size of the square test image.</summary>
    private const int Size = 512;

    /// <summary>The bytes of a BGR24 pixel.</summary>
    private const int Bgr24Bytes = 3;

    /// <summary>The bytes of a BGRA32 pixel.</summary>
    private const int BgraBytes = 4;

    /// <summary>The resolution of the test image.</summary>
    private const double Dpi = 96;

    /// <summary>The allowance for the objects that are not pixel arrays.</summary>
    private const long ObjectAllowance = 64 * 1024;

    /// <summary>The number of BGR24 pixel bytes of the test image.</summary>
    private const long NativeBytes = (long)Size * Size * Bgr24Bytes;

    /// <summary>The number of BGRA32 pixel bytes of the test image.</summary>
    private const long BgraBytesTotal = (long)Size * Size * BgraBytes;

    /// <summary>BitmapFrame.Create of a frozen bitmap shares its pixels: the frame and its snapshot copy no pixel array.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FrameCreateSharesTheSourcePixels()
    {
        var source = Source();
        _ = BitmapFrame.Create(source);
        var before = GC.GetAllocatedBytesForCurrentThread();
        var frame = BitmapFrame.Create(source);
        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        await Assert.That(frame.PixelWidth).IsEqualTo(Size);
        await Assert.That(allocated).IsLessThan(ObjectAllowance);
    }

    /// <summary>BitmapSource.Create copies the caller's pixels once and converts them to BGRA once, and stores both without a further copy.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CreateCopiesTheCallerPixelsOnce()
    {
        var pixels = new byte[NativeBytes];
        _ = BitmapSource.Create(Size, Size, Dpi, Dpi, PixelFormats.Bgr24, null, pixels, Size * Bgr24Bytes);
        var before = GC.GetAllocatedBytesForCurrentThread();
        _ = BitmapSource.Create(Size, Size, Dpi, Dpi, PixelFormats.Bgr24, null, pixels, Size * Bgr24Bytes);
        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        await Assert.That(allocated).IsLessThan(NativeBytes + BgraBytesTotal + ObjectAllowance);
    }

    /// <summary>A clone shares the pixels of the bitmap it was cloned from.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CloneSharesThePixels()
    {
        var source = Source();
        _ = source.Clone();
        var before = GC.GetAllocatedBytesForCurrentThread();
        var clone = source.Clone();
        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        await Assert.That(clone.PixelWidth).IsEqualTo(Size);
        await Assert.That(allocated).IsLessThan(ObjectAllowance);
    }

    /// <summary>The encoder reads the stored pixels of a frame that already has the format it stores, without copying them.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EncoderFrameReadsStoredPixelsWithoutCopying()
    {
        var frame = BitmapFrame.Create(Source());
        _ = EncoderFrame.FromNative(frame, PixelFormats.Bgr24);
        var before = GC.GetAllocatedBytesForCurrentThread();
        var extracted = EncoderFrame.FromNative(frame, PixelFormats.Bgr24);
        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;
        var copied = new byte[NativeBytes];
        frame.CopyPixels(copied, Size * Bgr24Bytes, 0);

        await Assert.That(allocated).IsLessThan(ObjectAllowance);
        await Assert.That(extracted.NativeStride).IsEqualTo(Size * Bgr24Bytes);
        await Assert.That(extracted.NativePixels!.AsSpan(0, (int)NativeBytes).SequenceEqual(copied)).IsTrue();
    }

    /// <summary>The JPEG XR decoder hands its decoded pixels to the bitmap without a further copy: the bitmap costs the pixels and their BGRA form.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task JpegXrDecoderHandsItsPixelsToTheBitmap()
    {
        var file = JpegXrContainerTests.Encode(Size, Size, 0);
        var decoder = new JpegXrDecoder(file);
        var buffer = new byte[NativeBytes];
        decoder.DecodeNative(buffer, 0, decoder.NativeStride);
        var before = GC.GetAllocatedBytesForCurrentThread();
        decoder.DecodeNative(buffer, 0, decoder.NativeStride);
        var decodeOnly = GC.GetAllocatedBytesForCurrentThread() - before;
        _ = decoder.ToBitmapSource();
        before = GC.GetAllocatedBytesForCurrentThread();
        var bitmap = decoder.ToBitmapSource();
        var withBitmap = GC.GetAllocatedBytesForCurrentThread() - before;

        await Assert.That(bitmap.PixelWidth).IsEqualTo(Size);
        await Assert.That(withBitmap - decodeOnly).IsLessThan(NativeBytes + BgraBytesTotal + ObjectAllowance);
    }

    /// <summary>Creates a frozen BGR24 test bitmap.</summary>
    /// <returns>The bitmap.</returns>
    private static BitmapSource Source()
    {
        var pixels = new byte[NativeBytes];
        for (var i = 0; i < pixels.Length; i++)
        {
            pixels[i] = (byte)i;
        }

        var source = BitmapSource.Create(Size, Size, Dpi, Dpi, PixelFormats.Bgr24, null, pixels, Size * Bgr24Bytes);
        source.Freeze();
        return source;
    }
}

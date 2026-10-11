// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media;
using System.Windows.Media.Imaging;
using RPF.Presentation;

namespace RPF.Media.Tests;

/// <summary>
/// Checks that a bitmap snapshot keeps only the pixels it needs: the BGRA pixels a renderer reads are converted on first use, and the JPEG XR
/// decoder reads caller memory and its macroblock rows from pooled buffers. The allocation counts are warmed-up regression checks.
/// </summary>
[NotInParallel]
public sealed class BitmapSnapshotAllocationTests
{
    /// <summary>The width of the large image.</summary>
    private const int Width = 1024;

    /// <summary>The height of the large image.</summary>
    private const int Height = 768;

    /// <summary>The width of the small image.</summary>
    private const int SmallWidth = 37;

    /// <summary>The height of the small image.</summary>
    private const int SmallHeight = 23;

    /// <summary>The bytes per BGR24 pixel.</summary>
    private const int Bgr24Bytes = 3;

    /// <summary>The bytes per BGRA32 pixel.</summary>
    private const int BgraBytes = 4;

    /// <summary>The resolution.</summary>
    private const double Dpi = 96;

    /// <summary>The allowance for the objects of a bitmap and the per-image decoder state, which do not grow with the pixels.</summary>
    private const long Overhead = 128 * 1024;

    /// <summary>The number of warm-up calls.</summary>
    private const int Warmups = 3;

    /// <summary>The pattern seed of the small image.</summary>
    private const int SmallSeed = 2;

    /// <summary>The pattern seed of the image decoded between the two decodes of the small image.</summary>
    private const int OtherSeed = 3;

    /// <summary>The number of trailing bytes after the file in the caller buffer.</summary>
    private const int Trailing = 4096;

    /// <summary>Creating a BGR24 bitmap keeps one copy of the caller pixels and no BGRA conversion until the BGRA pixels are read.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CreateDefersTheBgraConversion()
    {
        const int Stride = Width * Bgr24Bytes;
        var pixels = Pattern(Stride * Height);
        var allocated = Measure(() => BitmapSource.Create(Width, Height, Dpi, Dpi, PixelFormats.Bgr24, null, pixels, Stride));

        await Assert.That(allocated).IsLessThan(pixels.Length + Overhead);
    }

    /// <summary>The deferred BGRA pixels are the converted caller pixels, and a clone that shares the snapshot gives the same pixels.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DeferredBgraPixelsAreTheConvertedPixels()
    {
        const int Small = 3;
        byte[] pixels = [1, 2, 3, 4, 5, 6, 7, 8, 9];
        var bitmap = BitmapSource.Create(Small, 1, Dpi, Dpi, PixelFormats.Rgb24, null, pixels, Small * Bgr24Bytes);
        bitmap.Freeze();
        var clone = bitmap.Clone();
        var fromBitmap = new byte[Small * BgraBytes];
        var fromClone = new byte[Small * BgraBytes];
        ((IBgraBitmapPixels)clone).CopyBgra32Pixels(fromClone);
        ((IBgraBitmapPixels)bitmap).CopyBgra32Pixels(fromBitmap);

        byte[] expected = [3, 2, 1, 255, 6, 5, 4, 255, 9, 8, 7, 255];
        await Assert.That(fromBitmap).IsEquivalentTo(expected);
        await Assert.That(fromClone).IsEquivalentTo(expected);
        await Assert.That(bitmap.Format).IsEqualTo(PixelFormats.Rgb24);
    }

    /// <summary>BitmapSource.Decode of a JPEG XR file allocates the decoded pixels and no copy of the file, BGRA pixels or macroblock rows.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task JpegXrDecodeAllocatesOnlyThePixels()
    {
        var encoded = JpegXrContainerTests.Encode(Width, Height, 1);
        var allocated = Measure(() => BitmapSource.Decode(encoded.AsSpan()));

        await Assert.That(allocated).IsLessThan((Width * Height * Bgr24Bytes) + Overhead);
    }

    /// <summary>A file in a larger caller buffer, decoded after other files reused the pooled buffers, gives the pixels of the file alone.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task JpegXrDecodeOfASliceAfterOtherImagesGivesTheSamePixels()
    {
        var small = JpegXrContainerTests.Encode(SmallWidth, SmallHeight, SmallSeed);
        var expected = Pixels(BitmapSource.Decode(small.AsSpan()));
        _ = BitmapSource.Decode(JpegXrContainerTests.Encode(Width, Height, OtherSeed).AsSpan());
        var buffer = new byte[small.Length + Trailing];
        small.CopyTo(buffer, 0);
        buffer.AsSpan(small.Length).Fill(byte.MaxValue);

        var decoded = BitmapSource.Decode(buffer.AsSpan(0, small.Length));

        await Assert.That(decoded.PixelWidth).IsEqualTo(SmallWidth);
        await Assert.That(Pixels(decoded)).IsEquivalentTo(expected);
    }

    /// <summary>Measures the bytes allocated on this thread by a warmed-up call.</summary>
    /// <param name="action">The call.</param>
    /// <returns>The bytes allocated by the last call.</returns>
    private static long Measure(Func<BitmapSource> action)
    {
        for (var i = 0; i < Warmups; i++)
        {
            _ = action();
        }

        var before = GC.GetAllocatedBytesForCurrentThread();
        var result = action();
        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;
        GC.KeepAlive(result);
        return allocated;
    }

    /// <summary>Copies the pixels of a bitmap.</summary>
    /// <param name="bitmap">The bitmap.</param>
    /// <returns>The tightly packed pixels.</returns>
    private static byte[] Pixels(BitmapSource bitmap)
    {
        var stride = bitmap.PixelWidth * Bgr24Bytes;
        var pixels = new byte[stride * bitmap.PixelHeight];
        bitmap.CopyPixels(pixels, stride, 0);
        return pixels;
    }

    /// <summary>Creates a synthetic pixel pattern.</summary>
    /// <param name="length">The number of bytes.</param>
    /// <returns>The pattern.</returns>
    private static byte[] Pattern(int length)
    {
        const int Step = 7;
        var pixels = new byte[length];
        for (var i = 0; i < pixels.Length; i++)
        {
            pixels[i] = (byte)(i * Step);
        }

        return pixels;
    }
}

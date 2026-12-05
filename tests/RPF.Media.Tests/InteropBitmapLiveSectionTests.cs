// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using RPF.Presentation;
using RPF.Presentation.Native;

namespace RPF.Media.Tests;

/// <summary>An interop bitmap made from a memory section answers CopyPixels from the live section and draws the section as it was at the last invalidation.</summary>
[NotInParallel(nameof(InteropNative))]
public sealed class InteropBitmapLiveSectionTests
{
    /// <summary>The bytes in one 32 bit pixel.</summary>
    private const int Pixel = 4;

    /// <summary>The side of the test bitmaps in pixels.</summary>
    private const int Side = 2;

    /// <summary>The bytes in a row of two 32 bit pixels.</summary>
    private const int RowBytes = 8;

    /// <summary>The byte that a test writes into the section.</summary>
    private const byte Changed = 77;

    /// <summary>The index of the blue byte of the second pixel of the second row.</summary>
    private const int LastPixel = RowBytes + Pixel;

    /// <summary>The bytes in one 24 bit pixel.</summary>
    private const int Bgr24Pixel = 3;

    /// <summary>The bytes in a row of two 24 bit pixels.</summary>
    private const int Bgr24Row = 6;

    /// <summary>The first byte of the four bit test row.</summary>
    private const byte FirstByte = 0x12;

    /// <summary>The second byte of the four bit test row.</summary>
    private const byte SecondByte = 0x34;

    /// <summary>The handle of the section.</summary>
    private static readonly IntPtr SectionHandle = new(0x700);

    /// <summary>CopyPixels sees a change of the section at once, whole or by region, and no Invalidate is needed.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CopyPixelsReadsTheLiveSection()
    {
        using var fake = Install(out var memory);
        var source = Create(PixelFormats.Bgra32, Side, Side, RowBytes);
        memory[0] = Changed;
        memory[LastPixel] = Changed;
        var whole = new byte[RowBytes * Side];
        var region = new byte[Pixel];
        source.CopyPixels(whole, RowBytes, 0);
        source.CopyPixels(new(1, 1, 1, 1), region, Pixel, 0);

        await Assert.That(whole[0]).IsEqualTo(Changed);
        await Assert.That(whole[LastPixel]).IsEqualTo(Changed);
        await Assert.That(region[0]).IsEqualTo(Changed);
        await Assert.That(region[1]).IsEqualTo((byte)0);
    }

    /// <summary>The drawn pixels stay as they were until Invalidate, and a format that WPF renders from the bitmap copies only the invalidated rectangle.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DrawnPixelsFollowTheInvalidatedRectangle()
    {
        using var fake = Install(out var memory);
        var source = Create(PixelFormats.Bgra32, Side, Side, RowBytes);
        var first = Drawn(source);
        memory[0] = Changed;
        memory[LastPixel] = Changed;
        var beforeInvalidate = Drawn(source);
        source.Invalidate(new Int32Rect(0, 0, 1, 1));
        var partial = Drawn(source);
        source.Invalidate();
        var whole = Drawn(source);

        await Assert.That(first[0]).IsEqualTo((byte)0);
        await Assert.That(beforeInvalidate[0]).IsEqualTo((byte)0);
        await Assert.That(partial[0]).IsEqualTo(Changed);
        await Assert.That(partial[LastPixel]).IsEqualTo((byte)0);
        await Assert.That(whole[LastPixel]).IsEqualTo(Changed);
    }

    /// <summary>A format that WPF does not render from the bitmap is cached again as a whole, so the rectangle does not limit the copy.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OtherFormatsAreCachedAgainAsAWhole()
    {
        using var fake = Install(out var memory);
        var source = Create(PixelFormats.Bgr24, Side, Side, Bgr24Row);
        memory[0] = Changed;
        memory[Bgr24Row + Bgr24Pixel] = Changed;
        source.Invalidate(new Int32Rect(0, 0, 1, 1));
        var drawn = Drawn(source);

        await Assert.That(drawn[0]).IsEqualTo(Changed);
        await Assert.That(drawn[LastPixel]).IsEqualTo(Changed);
    }

    /// <summary>A format of four bits reads a region that starts inside a byte and leaves the unused bits of the destination alone.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SubByteRegionsAreRepackedFromTheLiveSection()
    {
        const byte Unused = 0x0F;
        const byte Middle = 0x23;
        const byte Single = 0x2F;
        using var fake = Install(out var memory);
        var source = Create(PixelFormats.Indexed4, Pixel, 1, Side);
        memory[0] = FirstByte;
        memory[1] = SecondByte;
        var two = new byte[1];
        var one = new byte[] { Unused };
        source.CopyPixels(new(1, 0, Side, 1), two, 1, 0);
        source.CopyPixels(new(1, 0, 1, 1), one, 1, 0);

        await Assert.That(two[0]).IsEqualTo(Middle);
        await Assert.That(one[0]).IsEqualTo(Single);
    }

    /// <summary>A clone holds the pixels of the moment it was made; Invalidate on it only raises Changed.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CloneIsAFixedCopyThatStillRaisesChanged()
    {
        using var fake = Install(out var memory);
        var source = Create(PixelFormats.Bgra32, Side, Side, RowBytes);
        memory[0] = Changed;
        var clone = (InteropBitmap)source.Clone();
        var changed = 0;
        clone.Changed += (_, _) => changed++;
        memory[0] = 1;
        clone.Invalidate();
        var cloned = new byte[RowBytes * Side];
        clone.CopyPixels(cloned, RowBytes, 0);

        await Assert.That(cloned[0]).IsEqualTo(Changed);
        await Assert.That(Drawn(clone)[0]).IsEqualTo(Changed);
        await Assert.That(changed).IsEqualTo(1);
    }

    /// <summary>Installs a fake with a zeroed section and returns the section memory.</summary>
    /// <param name="memory">The section memory.</param>
    /// <returns>The fake, which restores the system services when disposed.</returns>
    private static SectionScope Install(out byte[] memory)
    {
        var fake = new InteropNativeFake();
        memory = new byte[RowBytes * Side * Side];
        _ = fake.AddSection(SectionHandle, memory);
        InteropNative.Current = fake;
        return new(fake);
    }

    /// <summary>Creates the interop bitmap of the test section.</summary>
    /// <param name="format">The pixel format.</param>
    /// <param name="width">The width in pixels.</param>
    /// <param name="height">The height in pixels.</param>
    /// <param name="stride">The row stride in bytes.</param>
    /// <returns>The bitmap.</returns>
    private static InteropBitmap Create(PixelFormat format, int width, int height, int stride) =>
        (InteropBitmap)Imaging.CreateBitmapSourceFromMemorySection(SectionHandle, width, height, format, stride, 0);

    /// <summary>Reads the pixels that the bitmap draws, as straight BGRA.</summary>
    /// <param name="source">The bitmap.</param>
    /// <returns>The pixels.</returns>
    private static byte[] Drawn(BitmapSource source)
    {
        var pixels = new byte[source.PixelWidth * source.PixelHeight * Pixel];
        ((IBgraBitmapPixels)source).CopyBgra32Pixels(pixels);
        return pixels;
    }

    /// <summary>Puts the system services back when it is disposed.</summary>
    /// <param name="fake">The installed fake.</param>
    private sealed class SectionScope(InteropNativeFake fake) : IDisposable
    {
        /// <inheritdoc />
        public void Dispose()
        {
            InteropNative.Current = null!;
            fake.Dispose();
        }
    }
}

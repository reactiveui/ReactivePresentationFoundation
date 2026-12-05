// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using RPF.Presentation.Native;

namespace RPF.Media.Tests;

/// <summary>Tests that native bitmaps, icons and memory sections become bitmap sources, with the native calls replaced by a fake.</summary>
[NotInParallel(nameof(InteropNative))]
public sealed class InteropImagingTests
{
    /// <summary>The bytes in one pixel.</summary>
    private const int Pixel = 4;

    /// <summary>The side of the test images in pixels.</summary>
    private const int Side = 2;

    /// <summary>The bits of a pixel that has alpha.</summary>
    private const int Bits32 = 32;

    /// <summary>The bits of a pixel that has no alpha.</summary>
    private const int Bits24 = 24;

    /// <summary>The height of the monochrome bitmap of an icon that is two pixels high.</summary>
    private const int MonochromeHeight = 4;

    /// <summary>The value of a fully opaque alpha byte.</summary>
    private const byte Opaque = 255;

    /// <summary>The index of the alpha byte in a pixel.</summary>
    private const int AlphaIndex = 3;

    /// <summary>The offset of the first row in the test section.</summary>
    private const int SectionOffset = 4;

    /// <summary>The distance in bytes between the rows of the test section.</summary>
    private const int SectionStride = 12;

    /// <summary>The bytes in a row of two pixels.</summary>
    private const int RowBytes = 8;

    /// <summary>The offset in the pixels of the bottom right pixel of a bitmap of two by two pixels.</summary>
    private const int LastPixel = 3 * Pixel;

    /// <summary>The value that the first pixel is changed to.</summary>
    private const byte FirstChange = 99;

    /// <summary>The value that the last pixel is changed to.</summary>
    private const byte LastChange = 98;

    /// <summary>The average that a scale to one pixel gives.</summary>
    private const byte Average = 100;

    /// <summary>The byte that the clone test writes.</summary>
    private const byte CloneMarker = 42;

    /// <summary>The byte that the file test writes.</summary>
    private const byte FileChange = 90;

    /// <summary>The width that the scale test asks for.</summary>
    private const int ScaledWidth = 4;

    /// <summary>The resolution of a bitmap that comes from a native object.</summary>
    private const double DefaultDpi = 96.0;

    /// <summary>The handle of the first bitmap.</summary>
    private static readonly IntPtr BitmapHandle = new(0x100);

    /// <summary>The handle of the mask bitmap.</summary>
    private static readonly IntPtr MaskHandle = new(0x200);

    /// <summary>The handle of the icon.</summary>
    private static readonly IntPtr IconHandle = new(0x300);

    /// <summary>The handle of the section.</summary>
    private static readonly IntPtr SectionHandle = new(0x400);

    /// <summary>The handle of a palette.</summary>
    private static readonly IntPtr PaletteHandle = new(0x500);

    /// <summary>A handle that no fake knows.</summary>
    private static readonly IntPtr UnknownHandle = new(0x999);

    /// <summary>A two by two image of four different pixels, with alpha 0x80 in the first.</summary>
    private static readonly byte[] TwoByTwo =
    [
        10, 20, 30, 128, 40, 50, 60, 255,
        70, 80, 90, 255, 100, 110, 120, 255,
    ];

    /// <summary>A bitmap that reports 32 bits keeps its alpha channel and is premultiplied BGRA.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task HBitmapOf32BitsKeepsAlpha()
    {
        using var fake = Install();
        fake.AddBitmap(BitmapHandle, Side, Side, Bits32, TwoByTwo);

        var source = Imaging.CreateBitmapSourceFromHBitmap(BitmapHandle, PaletteHandle, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());

        await Assert.That(source).IsTypeOf<InteropBitmap>();
        await Assert.That(source.Format).IsEqualTo(PixelFormats.Pbgra32);
        await Assert.That(source.PixelWidth).IsEqualTo(Side);
        await Assert.That(source.PixelHeight).IsEqualTo(Side);
        await Assert.That(source.DpiX).IsEqualTo(DefaultDpi);
        await Assert.That(fake.LastPalette).IsEqualTo(PaletteHandle);
        await Assert.That(PixelsOf(source).SequenceEqual(TwoByTwo)).IsTrue();
    }

    /// <summary>A bitmap of 24 bits has no alpha, so every pixel is opaque and the format is BGR32.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task HBitmapOf24BitsIsOpaque()
    {
        using var fake = Install();
        var noAlpha = (byte[])TwoByTwo.Clone();
        noAlpha[AlphaIndex] = 0;
        fake.AddBitmap(BitmapHandle, Side, Side, Bits24, noAlpha);

        var source = Imaging.CreateBitmapSourceFromHBitmap(BitmapHandle, IntPtr.Zero, Int32Rect.Empty, null!);
        var pixels = PixelsOf(source);

        await Assert.That(source.Format).IsEqualTo(PixelFormats.Bgr32);
        await Assert.That(pixels[AlphaIndex]).IsEqualTo(Opaque);
        await Assert.That(pixels[0]).IsEqualTo(TwoByTwo[0]);
    }

    /// <summary>The source rectangle cuts the bitmap before the size options apply.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task HBitmapAppliesTheSourceRectangle()
    {
        using var fake = Install();
        fake.AddBitmap(BitmapHandle, Side, Side, Bits32, TwoByTwo);
        byte[] expected = [40, 50, 60, 255, 100, 110, 120, 255];

        var column = new Int32Rect(1, 0, 1, Side);

        var source = Imaging.CreateBitmapSourceFromHBitmap(BitmapHandle, IntPtr.Zero, column, BitmapSizeOptions.FromEmptyOptions());

        await Assert.That(source.PixelWidth).IsEqualTo(1);
        await Assert.That(source.PixelHeight).IsEqualTo(Side);
        await Assert.That(PixelsOf(source).SequenceEqual(expected)).IsTrue();
    }

    /// <summary>A rectangle outside the bitmap is rejected.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task HBitmapRejectsARectangleOutsideTheBitmap()
    {
        using var fake = Install();
        fake.AddBitmap(BitmapHandle, Side, Side, Bits32, TwoByTwo);
        var outside = new Int32Rect(1, 1, Side, Side);

        await Assert.That(() => Imaging.CreateBitmapSourceFromHBitmap(BitmapHandle, IntPtr.Zero, outside, null!)).Throws<ArgumentException>();
    }

    /// <summary>A size option with width and height resamples the bitmap by averaging the pixels that each result pixel covers.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task HBitmapScalesToTheRequestedSize()
    {
        using var fake = Install();
        byte[] pixels = [0, 0, 0, 0, 100, 100, 100, 0, 100, 100, 100, 0, 200, 200, 200, 0];
        fake.AddBitmap(BitmapHandle, Side, Side, Bits24, pixels);

        var source = Imaging.CreateBitmapSourceFromHBitmap(BitmapHandle, IntPtr.Zero, Int32Rect.Empty, BitmapSizeOptions.FromWidthAndHeight(1, 1));

        await Assert.That(source.PixelWidth).IsEqualTo(1);
        await Assert.That(source.PixelHeight).IsEqualTo(1);
        await Assert.That(PixelsOf(source)[0]).IsEqualTo(Average);
    }

    /// <summary>A width option keeps the aspect ratio, and a larger size repeats the pixels.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task HBitmapScaleByWidthKeepsTheAspectRatio()
    {
        using var fake = Install();
        byte[] pixels = [1, 2, 3, 255, 9, 8, 7, 255];
        fake.AddBitmap(BitmapHandle, Side, 1, Bits32, pixels);

        var source = Imaging.CreateBitmapSourceFromHBitmap(BitmapHandle, IntPtr.Zero, Int32Rect.Empty, BitmapSizeOptions.FromWidth(ScaledWidth));
        var scaled = PixelsOf(source);

        await Assert.That(source.PixelWidth).IsEqualTo(ScaledWidth);
        await Assert.That(source.PixelHeight).IsEqualTo(Side);
        await Assert.That(scaled[0]).IsEqualTo(pixels[0]);
        await Assert.That(scaled[Pixel]).IsEqualTo(pixels[0]);
        await Assert.That(scaled[Side * Pixel]).IsEqualTo(pixels[Pixel]);
    }

    /// <summary>A rotation option turns the bitmap clockwise by quarter turns.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task HBitmapRotatesClockwise()
    {
        using var fake = Install();
        byte[] pixels = [1, 1, 1, 255, 2, 2, 2, 255];
        fake.AddBitmap(BitmapHandle, Side, 1, Bits32, pixels);

        var source = Imaging.CreateBitmapSourceFromHBitmap(BitmapHandle, IntPtr.Zero, Int32Rect.Empty, BitmapSizeOptions.FromRotation(Rotation.Rotate90));
        var rotated = PixelsOf(source);

        await Assert.That(source.PixelWidth).IsEqualTo(1);
        await Assert.That(source.PixelHeight).IsEqualTo(Side);
        await Assert.That(rotated[0]).IsEqualTo(pixels[0]);
        await Assert.That(rotated[Pixel]).IsEqualTo(pixels[Pixel]);
    }

    /// <summary>A zero handle and a handle that is no bitmap are rejected.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task HBitmapRejectsBadHandles()
    {
        using var fake = Install();

        await Assert.That(static () => Imaging.CreateBitmapSourceFromHBitmap(IntPtr.Zero, IntPtr.Zero, Int32Rect.Empty, null!)).Throws<ArgumentNullException>();
        await Assert.That(static () => Imaging.CreateBitmapSourceFromHBitmap(BitmapHandle, IntPtr.Zero, Int32Rect.Empty, null!)).Throws<ArgumentException>();
    }

    /// <summary>An icon whose colour bitmap has no alpha takes its alpha from the mask, and both bitmaps are released.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task HIconUsesTheMaskWhenTheColorHasNoAlpha()
    {
        using var fake = Install();
        byte[] color = [10, 20, 30, 0, 40, 50, 60, 0];
        byte[] mask = [0, 0, 0, 0, 255, 255, 255, 0];
        byte[] expected = [10, 20, 30, 255, 40, 50, 60, 0];
        fake.AddBitmap(BitmapHandle, Side, 1, Bits32, color);
        fake.AddBitmap(MaskHandle, Side, 1, 1, mask);
        fake.AddIcon(IconHandle, new(BitmapHandle, MaskHandle, true, 0, 0));

        var source = Imaging.CreateBitmapSourceFromHIcon(IconHandle, Int32Rect.Empty, null!);

        await Assert.That(source.Format).IsEqualTo(PixelFormats.Bgra32);
        await Assert.That(PixelsOf(source).SequenceEqual(expected)).IsTrue();
        await Assert.That(fake.Deleted.Contains(BitmapHandle)).IsTrue();
        await Assert.That(fake.Deleted.Contains(MaskHandle)).IsTrue();
    }

    /// <summary>An icon whose colour bitmap carries alpha keeps that alpha and ignores the mask.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task HIconKeepsTheAlphaOfTheColorBitmap()
    {
        using var fake = Install();
        byte[] color = [10, 20, 30, 77, 40, 50, 60, 0];
        byte[] mask = [255, 255, 255, 0, 255, 255, 255, 0];
        fake.AddBitmap(BitmapHandle, Side, 1, Bits32, color);
        fake.AddBitmap(MaskHandle, Side, 1, 1, mask);
        fake.AddIcon(IconHandle, new(BitmapHandle, MaskHandle, true, 0, 0));

        var source = Imaging.CreateBitmapSourceFromHIcon(IconHandle, Int32Rect.Empty, null!);

        await Assert.That(PixelsOf(source).SequenceEqual(color)).IsTrue();
    }

    /// <summary>An icon that has only a monochrome bitmap is drawn from the mask above the image.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task HIconReadsAMonochromeIcon()
    {
        using var fake = Install();

        // One pixel wide, two icon rows: the first pixel is shown white, the second is hidden.
        byte[] mask = [0, 0, 0, 0, 255, 255, 255, 0, 255, 255, 255, 0, 0, 0, 0, 0];
        byte[] expected = [255, 255, 255, 255, 0, 0, 0, 0];
        fake.AddBitmap(MaskHandle, 1, MonochromeHeight, 1, mask);
        fake.AddIcon(IconHandle, new(IntPtr.Zero, MaskHandle, true, 0, 0));

        var source = Imaging.CreateBitmapSourceFromHIcon(IconHandle, Int32Rect.Empty, null!);

        await Assert.That(source.PixelHeight).IsEqualTo(Side);
        await Assert.That(PixelsOf(source).SequenceEqual(expected)).IsTrue();
    }

    /// <summary>A zero icon handle is rejected and an unknown one is not an icon.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task HIconRejectsBadHandles()
    {
        using var fake = Install();

        await Assert.That(static () => Imaging.CreateBitmapSourceFromHIcon(IntPtr.Zero, Int32Rect.Empty, null!)).Throws<ArgumentNullException>();
        await Assert.That(static () => Imaging.CreateBitmapSourceFromHIcon(IconHandle, Int32Rect.Empty, null!)).Throws<ArgumentException>();
    }

    /// <summary>A memory section is read at its offset and stride, CopyPixels reads it live, and every Invalidate raises Changed.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MemorySectionIsReadLiveAtItsOffsetAndStride()
    {
        using var fake = Install();
        var memory = new byte[SectionOffset + (Side * SectionStride)];
        _ = fake.AddSection(SectionHandle, memory);
        for (var index = 0; index < Side * Pixel; index++)
        {
            memory[SectionOffset + (index / Pixel * SectionStride) + (index % Pixel)] = (byte)(index + 1);
        }

        var source = (InteropBitmap)Imaging.CreateBitmapSourceFromMemorySection(SectionHandle, Side, Side, PixelFormats.Bgra32, SectionStride, SectionOffset);
        var changed = 0;
        source.Changed += (_, _) => changed++;
        var first = PixelsOf(source);
        memory[SectionOffset] = FirstChange;
        memory[SectionOffset + SectionStride + Pixel] = LastChange;
        source.Invalidate(new Int32Rect(0, 0, 1, 1));
        var partial = PixelsOf(source);
        source.Invalidate();
        var whole = PixelsOf(source);

        await Assert.That(first[0]).IsEqualTo((byte)1);
        await Assert.That(first[1]).IsEqualTo((byte)Side);
        await Assert.That(partial[0]).IsEqualTo(FirstChange);
        await Assert.That(partial[LastPixel]).IsEqualTo(LastChange);
        await Assert.That(whole[LastPixel]).IsEqualTo(LastChange);
        await Assert.That(changed).IsEqualTo(Side);
        await Assert.That(source.Format).IsEqualTo(PixelFormats.Bgra32);
    }

    /// <summary>Invalidate rejects a rectangle outside the bitmap and ignores one without area.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task InvalidateValidatesTheRectangle()
    {
        using var fake = Install();
        _ = fake.AddSection(SectionHandle, new byte[Side * RowBytes]);
        var source = (InteropBitmap)Imaging.CreateBitmapSourceFromMemorySection(SectionHandle, Side, Side, PixelFormats.Bgra32, RowBytes, 0);
        var changed = 0;
        source.Changed += (_, _) => changed++;
        var tooWide = new Int32Rect(1, 1, Side, 1);
        var negative = new Int32Rect(-1, 0, 1, 1);

        source.Invalidate(new Int32Rect(0, 0, 0, 0));

        await Assert.That(() => source.Invalidate(tooWide)).Throws<ArgumentOutOfRangeException>();
        await Assert.That(() => source.Invalidate(negative)).Throws<ArgumentOutOfRangeException>();
        await Assert.That(changed).IsEqualTo(0);
    }

    /// <summary>The section handle, size and stride are validated.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MemorySectionRejectsBadArguments()
    {
        using var fake = Install();
        _ = fake.AddSection(SectionHandle, new byte[RowBytes * RowBytes]);
        var format = PixelFormats.Bgra32;

        await Assert.That(() => Imaging.CreateBitmapSourceFromMemorySection(IntPtr.Zero, 1, 1, format, Pixel, 0)).Throws<ArgumentNullException>();
        await Assert.That(() => Imaging.CreateBitmapSourceFromMemorySection(SectionHandle, 0, 1, format, Pixel, 0)).Throws<ArgumentOutOfRangeException>();
        await Assert.That(() => Imaging.CreateBitmapSourceFromMemorySection(SectionHandle, Side, 1, format, Pixel, 0)).Throws<ArgumentOutOfRangeException>();
        await Assert.That(() => Imaging.CreateBitmapSourceFromMemorySection(UnknownHandle, 1, 1, format, Pixel, 0)).Throws<ArgumentException>();
    }

    /// <summary>A clone of an interop bitmap holds the pixels of the moment it was made, as the cached copy of WPF does.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CloneKeepsThePixelsOfTheMomentOfTheCopy()
    {
        using var fake = Install();
        var memory = new byte[RowBytes];
        _ = fake.AddSection(SectionHandle, memory);
        var source = (InteropBitmap)Imaging.CreateBitmapSourceFromMemorySection(SectionHandle, Side, 1, PixelFormats.Bgra32, RowBytes, 0);
        var clone = (InteropBitmap)source.Clone();
        memory[0] = CloneMarker;
        clone.Invalidate();

        await Assert.That(PixelsOf(clone)[0]).IsEqualTo((byte)0);
        await Assert.That(PixelsOf(source)[0]).IsEqualTo(CloneMarker);
        await Assert.That(clone.PixelWidth).IsEqualTo(Side);
    }

    /// <summary>On Linux the system services map a real shared file: the handle is a file descriptor and a write to the file shows after Invalidate.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MemorySectionMapsAFileDescriptorOnLinux()
    {
        if (!OperatingSystem.IsLinux())
        {
            return;
        }

        InteropNative.Current = null!;
        byte[] content = [1, 2, 3, 4, 5, 6, 7, 8];
        byte[] change = [FileChange];
        var path = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
        try
        {
            await using var stream = new FileStream(path, FileMode.Create, FileAccess.ReadWrite, FileShare.ReadWrite);
            stream.Write(content);
            stream.Flush();
            var descriptor = DescriptorOf(path);

            var source = (InteropBitmap)Imaging.CreateBitmapSourceFromMemorySection(descriptor, Side, 1, PixelFormats.Bgra32, RowBytes, 0);
            var first = PixelsOf(source);
            stream.Position = 0;
            stream.Write(change);
            stream.Flush();
            source.Invalidate();
            var second = PixelsOf(source);

            await Assert.That(first.SequenceEqual(content)).IsTrue();
            await Assert.That(second[0]).IsEqualTo(FileChange);
            await Assert.That(second[RowBytes - 1]).IsEqualTo(content[RowBytes - 1]);
        }
        finally
        {
            File.Delete(path);
        }
    }

    /// <summary>A file that is shorter than the pixels is not mapped, so the section is rejected instead of faulting.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MemorySectionRejectsAShortFileOnLinux()
    {
        if (!OperatingSystem.IsLinux())
        {
            return;
        }

        InteropNative.Current = null!;
        var path = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
        try
        {
            await File.WriteAllBytesAsync(path, new byte[Pixel]);
            using var handle = File.OpenHandle(path);
            await Assert.That(handle.IsInvalid).IsFalse();
            var descriptor = DescriptorOf(path);

            await Assert.That(() => Imaging.CreateBitmapSourceFromMemorySection(descriptor, Side, 1, PixelFormats.Bgra32, RowBytes, 0)).Throws<ArgumentException>();
        }
        finally
        {
            File.Delete(path);
        }
    }

    /// <summary>On Linux the bitmap and icon handles are GDI objects: they are not supported and the message names Windows.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NativeBitmapsAndIconsNeedWindows()
    {
        if (!OperatingSystem.IsLinux())
        {
            return;
        }

        InteropNative.Current = null!;
        var handle = new IntPtr(1);
        var bitmap = Assert.Throws<PlatformNotSupportedException>(() => Imaging.CreateBitmapSourceFromHBitmap(handle, IntPtr.Zero, Int32Rect.Empty, null!));
        var icon = Assert.Throws<PlatformNotSupportedException>(() => Imaging.CreateBitmapSourceFromHIcon(handle, Int32Rect.Empty, null!));

        await Assert.That(bitmap.Message.Contains("Windows", StringComparison.Ordinal)).IsTrue();
        await Assert.That(icon.Message.Contains("Windows", StringComparison.Ordinal)).IsTrue();
    }

    /// <summary>The icon composition rules: a missing mask makes an icon without alpha opaque.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ComposerMakesAnIconWithoutMaskOpaque()
    {
        byte[] color = [1, 2, 3, 0];
        byte[] expected = [1, 2, 3, 255];

        var composed = NativeBitmapComposer.ComposeIcon(color, null);

        await Assert.That(composed.SequenceEqual(expected)).IsTrue();
    }

    /// <summary>Installs a fake as the native services.</summary>
    /// <returns>The fake, which restores the system services when disposed.</returns>
    private static RestoringFake Install()
    {
        RestoringFake fake = new();
        InteropNative.Current = fake;
        return fake;
    }

    /// <summary>Finds the number of the file descriptor that this process holds for a file, because a section handle is a descriptor on Linux.</summary>
    /// <param name="path">The path of the open file.</param>
    /// <returns>The descriptor, or zero when no descriptor refers to the file.</returns>
    private static IntPtr DescriptorOf(string path)
    {
        var name = Path.GetFileName(path);
        foreach (var entry in Directory.EnumerateFileSystemEntries("/proc/self/fd"))
        {
            var target = new FileInfo(entry).LinkTarget;
            if (target is not null && target.EndsWith(name, StringComparison.Ordinal))
            {
                return new(int.Parse(Path.GetFileName(entry), CultureInfo.InvariantCulture));
            }
        }

        return IntPtr.Zero;
    }

    /// <summary>Reads the pixels of a bitmap.</summary>
    /// <param name="source">The bitmap.</param>
    /// <returns>The packed pixels.</returns>
    private static byte[] PixelsOf(BitmapSource source)
    {
        var stride = source.PixelWidth * Pixel;
        var pixels = new byte[stride * source.PixelHeight];
        source.CopyPixels(pixels, stride, 0);
        return pixels;
    }

    /// <summary>A fake that puts the system services back when it is disposed.</summary>
    private sealed class RestoringFake : IInteropNative, IDisposable
    {
        /// <summary>The fake that answers.</summary>
        private readonly InteropNativeFake _inner = new();

        /// <summary>Gets the bitmaps that were released.</summary>
        internal List<IntPtr> Deleted => _inner.Deleted;

        /// <summary>Gets the palette handle of the last bitmap read.</summary>
        internal IntPtr LastPalette => _inner.LastPalette;

        /// <inheritdoc />
        public bool TryGetBitmapInfo(IntPtr bitmap, out NativeBitmapInfo info) => _inner.TryGetBitmapInfo(bitmap, out info);

        /// <inheritdoc />
        public bool TryReadBitmap(IntPtr bitmap, IntPtr palette, NativeBitmapInfo info, byte[] pixels) => _inner.TryReadBitmap(bitmap, palette, info, pixels);

        /// <inheritdoc />
        public bool TryGetIconBitmaps(IntPtr icon, out NativeIconBitmaps bitmaps) => _inner.TryGetIconBitmaps(icon, out bitmaps);

        /// <inheritdoc />
        public void DeleteBitmap(IntPtr bitmap) => _inner.DeleteBitmap(bitmap);

        /// <inheritdoc />
        public IntPtr MapSection(IntPtr section, long length) => _inner.MapSection(section, length);

        /// <inheritdoc />
        public void UnmapSection(IntPtr view, long length) => _inner.UnmapSection(view, length);

        /// <inheritdoc />
        public bool TryReadCursor(SafeHandle cursor, out NativeCursorImage image) => _inner.TryReadCursor(cursor, out image);

        /// <inheritdoc />
        public bool TryGetCursorBitmaps(SafeHandle cursor, out NativeIconBitmaps bitmaps) => _inner.TryGetCursorBitmaps(cursor, out bitmaps);

        /// <inheritdoc />
        public void Dispose()
        {
            InteropNative.Current = null!;
            _inner.Dispose();
        }

        /// <summary>Adds a bitmap.</summary>
        /// <param name="handle">The handle.</param>
        /// <param name="width">The width.</param>
        /// <param name="height">The height.</param>
        /// <param name="bits">The depth.</param>
        /// <param name="bgra">The pixels.</param>
        internal void AddBitmap(IntPtr handle, int width, int height, int bits, byte[] bgra) => _inner.AddBitmap(handle, width, height, bits, bgra);

        /// <summary>Adds an icon.</summary>
        /// <param name="handle">The handle.</param>
        /// <param name="bitmaps">The bitmaps.</param>
        internal void AddIcon(IntPtr handle, in NativeIconBitmaps bitmaps) => _inner.AddIcon(handle, in bitmaps);

        /// <summary>Adds a section.</summary>
        /// <param name="handle">The handle.</param>
        /// <param name="memory">The memory.</param>
        /// <returns>The address.</returns>
        internal IntPtr AddSection(IntPtr handle, byte[] memory) => _inner.AddSection(handle, memory);
    }
}

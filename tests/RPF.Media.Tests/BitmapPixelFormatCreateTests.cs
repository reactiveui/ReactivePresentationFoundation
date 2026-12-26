// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using RPF.Presentation;

namespace RPF.Media.Tests;

/// <summary>Tests that every WPF pixel format is stored, copied and exposed as straight BGRA by bitmap snapshots.</summary>
public sealed class BitmapPixelFormatCreateTests
{
    /// <summary>The width of the test bitmaps.</summary>
    private const int Width = 5;

    /// <summary>The height of the test bitmaps.</summary>
    private const int Height = 3;

    /// <summary>The extra bytes at the end of each source row.</summary>
    private const int Padding = 3;

    /// <summary>The resolution used by the tests.</summary>
    private const double Dpi = PixelFormatTestData.Dpi;

    /// <summary>The left edge of the copied rectangle.</summary>
    private const int Left = 2;

    /// <summary>The width of the copied rectangle.</summary>
    private const int RectWidth = 2;

    /// <summary>The width of a row of eight two-bit pixels.</summary>
    private const int Wide = 8;

    /// <summary>The destination column of the partial write.</summary>
    private const int Target = 3;

    /// <summary>The bytes of a row of eight two-bit pixels, all set.</summary>
    private const string FullRow = "255 255";

    /// <summary>Gets one argument set per format name.</summary>
    /// <returns>The names.</returns>
    public static IEnumerable<string> Names() => PixelFormatTestData.AllNames();

    /// <summary>Create keeps the bytes and the format of every pixel format and copies them back, honouring a padded source stride.</summary>
    /// <param name="name">The pixel format name.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [MethodDataSource(nameof(Names))]
    public async Task CreateKeepsFormatAndBytes(string name)
    {
        PixelFormat format = PixelFormatTestData.Format(name);
        int row = PixelFormatTestData.RowBytes(format, Width);
        byte[] packed = PixelFormatTestData.Pattern(row * Height, 1);
        byte[] padded = new byte[(row + Padding) * Height];
        for (int y = 0; y < Height; y++)
        {
            Array.Copy(packed, y * row, padded, y * (row + Padding), row);
        }

        var bitmap = BitmapSource.Create(Width, Height, Dpi, Dpi, format, PixelFormatTestData.PaletteFor(format), padded, row + Padding);
        await Assert.That(bitmap.Format == format).IsTrue();
        await Assert.That(bitmap.PixelWidth).IsEqualTo(Width);
        await Assert.That(bitmap.PixelHeight).IsEqualTo(Height);
        await Assert.That(PixelFormatTestData.Copy(bitmap).SequenceEqual(packed)).IsTrue();
    }

    /// <summary>A partial copy of a wide or sub-byte format returns exactly the requested pixels.</summary>
    /// <param name="name">The pixel format name.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [MethodDataSource(nameof(Names))]
    public async Task CopyPixelsCopiesARectangle(string name)
    {
        const int Seed = 2;
        PixelFormat format = PixelFormatTestData.Format(name);
        int row = PixelFormatTestData.RowBytes(format, Width);
        var bitmap = PixelFormatTestData.Create(format, (Width, Height), PixelFormatTestData.Pattern(row * Height, Seed));
        byte[] all = PixelFormatTestData.Copy(bitmap);
        Int32Rect rect = new(Left, 1, RectWidth, 1);
        int rectRow = PixelFormatTestData.RowBytes(format, rect.Width);
        byte[] part = new byte[rectRow];
        bitmap.CopyPixels(rect, part, rectRow, 0);
        var whole = PixelFormatTestData.Create(format, (Width, 1), all.AsSpan(row, row).ToArray());
        byte[] expected = new byte[rectRow];
        whole.CopyPixels(new(Left, 0, rect.Width, 1), expected, rectRow, 0);
        await Assert.That(part.SequenceEqual(expected)).IsTrue();
    }

    /// <summary>A stride smaller than a row and a buffer smaller than the bitmap are rejected for every format.</summary>
    /// <param name="name">The pixel format name.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [MethodDataSource(nameof(Names))]
    public async Task CreateValidatesStrideAndBuffer(string name)
    {
        PixelFormat format = PixelFormatTestData.Format(name);
        BitmapPalette? palette = PixelFormatTestData.PaletteFor(format);
        int row = PixelFormatTestData.RowBytes(format, Width);
        byte[] pixels = new byte[row * Height];
        await Assert.That(() => BitmapSource.Create(Width, Height, Dpi, Dpi, format, palette, pixels, row - 1)).Throws<ArgumentException>();
        await Assert.That(() => BitmapSource.Create(Width, Height, Dpi, Dpi, format, palette, pixels, 0)).Throws<ArgumentException>();
        await Assert.That(() => BitmapSource.Create(Width, Height + 1, Dpi, Dpi, format, palette, pixels, row)).Throws<ArgumentException>();
        await Assert.That(() => BitmapSource.Create(0, Height, Dpi, Dpi, format, palette, pixels, row)).Throws<ArgumentException>();
        await Assert.That(() => BitmapSource.Create(-1, Height, Dpi, Dpi, format, palette, pixels, row)).Throws<OverflowException>();
    }

    /// <summary>An indexed format needs a palette and the default format cannot hold pixels.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CreateRejectsMissingPaletteAndDefaultFormat()
    {
        byte[] pixels = new byte[Width];
        await Assert.That(() => BitmapSource.Create(1, 1, Dpi, Dpi, PixelFormats.Indexed8, null, pixels, Width)).Throws<InvalidOperationException>();
        await Assert.That(() => BitmapSource.Create(1, 1, Dpi, Dpi, PixelFormats.Default, null, pixels, Width)).Throws<ArgumentException>();
    }

    /// <summary>Wide and floating-point formats accept and return typed arrays.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TypedArraysCarryWideAndFloatSamples()
    {
        const float Quarter = 0.25F;
        const float Half = 0.5F;
        const ushort First = 0x1234;
        const ushort Second = 0xABCD;
        float[] floats = [Quarter, Half, 1F, Half];
        var linear = BitmapSource.Create(1, 1, Dpi, Dpi, PixelFormats.Prgba128Float, null, floats, floats.Length * sizeof(float));
        float[] copied = new float[floats.Length];
        linear.CopyPixels(copied, floats.Length * sizeof(float), 0);
        await Assert.That(copied.SequenceEqual(floats)).IsTrue();

        ushort[] words = [1, ushort.MaxValue, First, Second];
        var wide = BitmapSource.Create(1, 1, Dpi, Dpi, PixelFormats.Prgba64, null, words, words.Length * sizeof(ushort));
        ushort[] wordsBack = new ushort[words.Length];
        wide.CopyPixels(wordsBack, words.Length * sizeof(ushort), 0);
        await Assert.That(wordsBack.SequenceEqual(words)).IsTrue();
    }

    /// <summary>The straight BGRA view of each format that was not storable before follows the documented formula.</summary>
    /// <param name="name">The pixel format name.</param>
    /// <param name="hex">The pixel bytes in hexadecimal.</param>
    /// <param name="expected">The expected blue, green, red and alpha bytes.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("Bgr555", "10 7C", "132 0 255 255")]
    [Arguments("Bgr101010", "00 00 F8 3F", "0 128 255 255")]
    [Arguments("Cmyk32", "00 80 FF 33", "0 102 204 255")]
    [Arguments("Prgba64", "00 80 00 40 00 00 00 80", "0 128 255 128")]
    [Arguments("Gray32Float", "00 00 00 3F", "188 188 188 255")]
    [Arguments("Rgba128Float", "00 00 00 00 00 00 00 3F 00 00 80 3F 00 00 00 3F", "255 188 0 128")]
    [Arguments("Prgba128Float", "00 00 80 3E 00 00 80 3E 00 00 00 00 00 00 00 3F", "0 188 188 128")]
    [Arguments("Rgb128Float", "00 00 80 3F 00 00 00 00 00 00 00 00 00 00 00 00", "0 0 255 255")]
    public async Task StraightBgraViewFollowsTheFormulas(string name, string hex, string expected)
    {
        var bitmap = PixelFormatTestData.One(PixelFormatTestData.Format(name), PixelFormatTestData.Hex(hex));
        var view = (IBgraBitmapPixels)bitmap;
        if (OperatingSystem.IsWindows() && name == "Cmyk32")
        {
            // WPF converts this sample through WIC's CMYK profile on Windows.
            expected = "42 118 195 255";
        }

        byte[] bgra = new byte[PixelFormatTestData.Bytes(expected).Length];
        view.CopyBgra32Pixels(bgra);
        await Assert.That(PixelFormatTestData.Matches(bgra, expected)).IsTrue();
    }

    /// <summary>A cached snapshot keeps every format when asked to preserve it.</summary>
    /// <param name="name">The pixel format name.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [MethodDataSource(nameof(Names))]
    public async Task CachedBitmapPreservesFormat(string name)
    {
        const int Seed = 3;
        PixelFormat format = PixelFormatTestData.Format(name);
        int row = PixelFormatTestData.RowBytes(format, Width);
        byte[] packed = PixelFormatTestData.Pattern(row * Height, Seed);
        var source = PixelFormatTestData.Create(format, (Width, Height), packed);
        var cached = new CachedBitmap(source, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad);
        await Assert.That(cached.Format == format).IsTrue();
        await Assert.That(PixelFormatTestData.Copy(cached).SequenceEqual(packed)).IsTrue();
    }

    /// <summary>A writeable bitmap of every format is created, written and read back, including sub-byte formats.</summary>
    /// <param name="name">The pixel format name.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [MethodDataSource(nameof(Names))]
    public async Task WriteableBitmapHoldsEveryFormat(string name)
    {
        const int Seed = 4;
        PixelFormat format = PixelFormatTestData.Format(name);
        var bitmap = new WriteableBitmap(Width, Height, Dpi, Dpi, format, PixelFormatTestData.PaletteFor(format));
        int row = PixelFormatTestData.RowBytes(format, Width);
        await Assert.That(bitmap.BackBufferStride % sizeof(int)).IsEqualTo(0);
        await Assert.That(bitmap.BackBufferStride >= row).IsTrue();
        byte[] pixels = PixelFormatTestData.Pattern(row * Height, Seed);
        bitmap.WritePixels(new(0, 0, Width, Height), pixels, row, 0);
        await Assert.That(PixelFormatTestData.Copy(bitmap).SequenceEqual(PixelFormatTestData.ClearPadding(pixels, format, Width))).IsTrue();
        await Assert.That(bitmap.Format == format).IsTrue();
    }

    /// <summary>Writing into the middle of a row of a sub-byte format leaves the neighbouring pixels untouched.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task WritePixelsKeepsNeighbouringBits()
    {
        PixelFormat format = PixelFormats.Indexed2;
        var bitmap = new WriteableBitmap(Wide, 1, Dpi, Dpi, format, PixelFormatTestData.PaletteFor(format));
        bitmap.WritePixels(new(0, 0, Wide, 1), PixelFormatTestData.Bytes(FullRow), PixelFormatTestData.Bytes(FullRow).Length, 0);
        bitmap.WritePixels(new(0, 0, 1, 1), new byte[1], 1, Target, 0);
        await Assert.That(PixelFormatTestData.Matches(PixelFormatTestData.Copy(bitmap), "252 255")).IsTrue();
    }

    /// <summary>A writeable bitmap validates the palette and the size in WPF's order.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task WriteableBitmapValidatesConstruction()
    {
        await Assert.That(static () => new WriteableBitmap(1, 1, Dpi, Dpi, PixelFormats.Indexed4, null)).Throws<InvalidOperationException>();
        await Assert.That(static () => new WriteableBitmap(-1, 1, Dpi, Dpi, PixelFormats.Bgra32, null)).Throws<OverflowException>();
        await Assert.That(static () => new WriteableBitmap(1, 0, Dpi, Dpi, PixelFormats.Bgra32, null)).Throws<ArgumentException>();
    }
}

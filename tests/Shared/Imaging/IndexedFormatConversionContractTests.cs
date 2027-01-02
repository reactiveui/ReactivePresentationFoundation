// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace RPF.Media.Tests;

/// <summary>Compares indexed bitmap conversion with WPF.</summary>
#if WPF_ORACLE
[TUnit.Core.Executors.STAThreadExecutor]
#endif
public sealed class IndexedFormatConversionContractTests
{
    /// <summary>Checks black-and-white palette conversion at every indexed bit depth.</summary>
    /// <param name="bits">The output index size.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(1)]
    [Arguments(2)]
    [Arguments(4)]
    [Arguments(8)]
    public async Task TwoColorPaletteDiffusionMatchesWpf(int bits)
    {
        const int Width = 7;
        const int Height = 5;
        const int Dpi = 96;
        const int Channels = 4;
        const int RectY = 2;
        const int RectWidth = 5;
        const int RectHeight = 3;
        byte[] expected = Convert.FromHexString("0001000100010100000100010000000101000001000100010001000100000101000100");
        byte[] expectedRect = Convert.FromHexString("010100010000010000010001010001");
        var palette = new BitmapPalette([Colors.Black, Colors.White]);
        var source = BitmapSource.Create(Width, Height, Dpi, Dpi, PixelFormats.Bgra32, null, CreateOpaqueFixture(), Width * Channels);
        var bitmap = new FormatConvertedBitmap(source, Format(bits), palette, 0);
        int stride = RowBytes(Width, bits);
        byte[] actual = new byte[stride * Height];
        bitmap.CopyPixels(actual, stride, 0);
        await Assert.That(actual.SequenceEqual(Pack(expected, Width, Height, bits))).IsTrue();
        int rectStride = RowBytes(RectWidth, bits);
        byte[] actualRect = new byte[rectStride * RectHeight];
        bitmap.CopyPixels(new(1, RectY, RectWidth, RectHeight), actualRect, rectStride, 0);
        await Assert.That(actualRect.SequenceEqual(Pack(expectedRect, RectWidth, RectHeight, bits))).IsTrue();
    }

    /// <summary>Converts indexed source pixels through a different destination palette.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task IndexedSourceUsesDestinationPalette()
    {
        const int Width = 4;
        const int Dpi = 96;
        var sourcePalette = new BitmapPalette([Colors.Red, Colors.Blue]);
        var destinationPalette = new BitmapPalette([Colors.Blue, Colors.Black, Colors.Red, Colors.White]);
        var source = BitmapSource.Create(Width, 1, Dpi, Dpi, PixelFormats.Indexed1, sourcePalette, Convert.FromHexString("50"), 1);
        var bitmap = new FormatConvertedBitmap(source, PixelFormats.Indexed2, destinationPalette, 0);
        byte[] output = new byte[1];
        bitmap.CopyPixels(output, 1, 0);
        await Assert.That(output[0]).IsEqualTo((byte)0x88);
        await Assert.That(bitmap.Palette!.Colors.SequenceEqual(destinationPalette.Colors)).IsTrue();
    }

    /// <summary>Checks the full 256-color palette, including its final index.</summary>
    /// <param name="graySource">Whether the source uses Gray8 storage.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task FullPaletteRetainsLastIndex(bool graySource)
    {
        const int Width = 4;
        const int Dpi = 96;
        const int Channels = 4;
        const int Green = 1;
        const int Red = 2;
        const int Alpha = 3;
        Color[] colors = new Color[byte.MaxValue + 1];
        for (int i = 0; i < colors.Length; i++)
        {
            colors[i] = Color.FromArgb(byte.MaxValue, (byte)i, (byte)i, (byte)i);
        }

        byte[] samples = [0, 17, 238, 255];
        byte[] pixels = new byte[graySource ? Width : Width * Channels];
        for (int i = 0; i < Width; i++)
        {
            int offset = i * (graySource ? 1 : Channels);
            pixels[offset] = samples[i];
            if (!graySource)
            {
                pixels[offset + Green] = samples[i];
                pixels[offset + Red] = samples[i];
                pixels[offset + Alpha] = byte.MaxValue;
            }
        }

        var source = BitmapSource.Create(Width, 1, Dpi, Dpi, graySource ? PixelFormats.Gray8 : PixelFormats.Bgra32, null, pixels, pixels.Length);
        var bitmap = new FormatConvertedBitmap(source, PixelFormats.Indexed8, new BitmapPalette(colors), 0);
        byte[] output = new byte[Width];
        bitmap.CopyPixels(output, Width, 0);
        await Assert.That(output.SequenceEqual(samples)).IsTrue();
    }

    /// <summary>Checks WPF's palette truncation in the convenience constructor.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ConstructorTruncatesAnOversizedPalette()
    {
        const int Dpi = 96;
        const int Channels = 4;
        const int PaletteSize = 2;
        var palette = new BitmapPalette([Colors.Black, Colors.Red, Colors.White]);
        byte[] pixel = [0, 0, byte.MaxValue, byte.MaxValue];
        var source = BitmapSource.Create(1, 1, Dpi, Dpi, PixelFormats.Bgra32, null, pixel, Channels);
        var bitmap = new FormatConvertedBitmap(source, PixelFormats.Indexed1, palette, 0);
        await Assert.That(ReferenceEquals(bitmap.DestinationPalette, palette)).IsTrue();
        await Assert.That(bitmap.Palette!.Colors.Count).IsEqualTo(PaletteSize);
        await Assert.That(bitmap.Palette.Colors[0]).IsEqualTo(Colors.Black);
        await Assert.That(bitmap.Palette.Colors[1]).IsEqualTo(Colors.Red);
        byte[] output = new byte[1];
        bitmap.CopyPixels(output, 1, 0);
        await Assert.That(output[0]).IsEqualTo((byte)0x80);
        await Assert.That(() => bitmap.Clone()).Throws<InvalidOperationException>();
    }

    /// <summary>Checks palette diffusion for a color image and a rectangular copy.</summary>
    /// <param name="bits">The output index size.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(2)]
    [Arguments(4)]
    [Arguments(8)]
    public async Task ColorPaletteDiffusionMatchesWpf(int bits)
    {
        const int Width = 7;
        const int Height = 5;
        const int Dpi = 96;
        const int Channels = 4;
        const int RectY = 2;
        const int RectWidth = 5;
        const int RectHeight = 3;
        byte[] expected = Convert.FromHexString("0002000102030001000302030000010103020200010300000201030200020303010001");
        byte[] expectedRect = Convert.FromHexString("010302020000030200010200030103");
        var palette = new BitmapPalette([Colors.Red, Colors.Lime, Colors.Blue, Colors.White]);
        var source = BitmapSource.Create(Width, Height, Dpi, Dpi, PixelFormats.Bgra32, null, CreateOpaqueFixture(), Width * Channels);
        PixelFormat format = Format(bits);
        var bitmap = new FormatConvertedBitmap(source, format, palette, 0);
        int stride = RowBytes(Width, bits);
        byte[] actual = new byte[stride * Height];
        bitmap.CopyPixels(actual, stride, 0);
        await Assert.That(actual.SequenceEqual(Pack(expected, Width, Height, bits))).IsTrue();
        await Assert.That(bitmap.Palette!.Colors.SequenceEqual(palette.Colors)).IsTrue();
        await Assert.That(ReferenceEquals(bitmap.DestinationPalette, palette)).IsTrue();
        int rectStride = RowBytes(RectWidth, bits);
        byte[] actualRect = new byte[rectStride * RectHeight];
        bitmap.CopyPixels(new(1, RectY, RectWidth, RectHeight), actualRect, rectStride, 0);
        await Assert.That(actualRect.SequenceEqual(Pack(expectedRect, RectWidth, RectHeight, bits))).IsTrue();
        bitmap.Clone().CopyPixels(new(1, RectY, RectWidth, RectHeight), actualRect, rectStride, 0);
        await Assert.That(actualRect.SequenceEqual(Pack(expectedRect, RectWidth, RectHeight, bits))).IsTrue();
        var alternate = new BitmapPalette([Colors.White, Colors.Blue, Colors.Lime, Colors.Red]);
        var chained = new FormatConvertedBitmap(bitmap, format, alternate, 0);
        chained.CopyPixels(new(1, RectY, RectWidth, RectHeight), actualRect, rectStride, 0);
        await Assert.That(actualRect.SequenceEqual(Pack(expectedRect, RectWidth, RectHeight, bits))).IsTrue();
        await Assert.That(chained.Palette!.Colors.SequenceEqual(bitmap.Palette!.Colors)).IsTrue();
        await CheckPaddedRectangle(bitmap, expectedRect, bits);
    }

    /// <summary>Checks palette alpha and threshold behavior using independent single-pixel images.</summary>
    /// <param name="threshold">The requested alpha threshold.</param>
    /// <param name="expectedHex">The WPF palette indices.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(0.0, "02000101010002010302")]
    [Arguments(50.0, "03030301010002010302")]
    [Arguments(100.0, "03030303010002010302")]
    [Arguments(double.NaN, "02000101010002010302")]
    public async Task AlphaPaletteLookupMatchesWpf(double threshold, string expectedHex)
    {
        const int Dpi = 96;
        const int Channels = 4;
        const int GreenShift = 8;
        const int RedShift = 16;
        const int AlphaShift = 24;
        uint[] colors = [0x00000000, 0x00FFFFFF, 0x7F63E343, 0x8063E343, 0xFF63E343, 0xFFFFFFFF, 0xFF000000, 0xFFFF0000, 0xFF00FF00, 0xFF0000FF];
        var palette = new BitmapPalette([Color.FromArgb(0x45, 0xE7, 0xA1, 0x8F), Color.FromArgb(0x83, 0xF9, 0xF3, 0x34),
            Color.FromArgb(0x8E, 0x5E, 0x86, 0xC3), Color.FromArgb(0x30, 0x16, 0x97, 0x70)]);
        byte[] expected = Convert.FromHexString(expectedHex);
        for (int i = 0; i < colors.Length; i++)
        {
            uint color = colors[i];
            byte[] pixels = [(byte)color, (byte)(color >> GreenShift), (byte)(color >> RedShift), (byte)(color >> AlphaShift)];
            var source = BitmapSource.Create(1, 1, Dpi, Dpi, PixelFormats.Bgra32, null, pixels, Channels);
            var bitmap = new FormatConvertedBitmap(source, PixelFormats.Indexed8, palette, threshold);
            byte[] actual = new byte[1];
            bitmap.CopyPixels(actual, 1, 0);
            await Assert.That(actual[0]).IsEqualTo(expected[i]);
        }
    }

    /// <summary>Checks indexed alpha quantization at measured WPF threshold boundaries.</summary>
    /// <param name="threshold">The first threshold at the next alpha cutoff.</param>
    /// <param name="alpha">The source alpha immediately below the cutoff.</param>
    /// <param name="atBoundary">Whether to test the boundary or its predecessor.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(0.1960784271359444, 0, true)]
    [Arguments(0.1960784271359444, 0, false)]
    [Arguments(24.90196132659912, 63, true)]
    [Arguments(24.90196132659912, 63, false)]
    [Arguments(49.60784339904786, 126, true)]
    [Arguments(49.60784339904786, 126, false)]
    [Arguments(99.80392074584961, 254, true)]
    [Arguments(99.80392074584961, 254, false)]
    public async Task IndexedThresholdMatchesWpfBoundary(double threshold, int alpha, bool atBoundary)
    {
        const int Dpi = 96;
        const int Channels = 4;
        byte[] pixels = [0, 0, 0, (byte)alpha];
        var palette = new BitmapPalette([Color.FromArgb(0, 0, 0, 0), Colors.Black]);
        var source = BitmapSource.Create(1, 1, Dpi, Dpi, PixelFormats.Bgra32, null, pixels, Channels);
        var bitmap = new FormatConvertedBitmap(source, PixelFormats.Indexed8, palette, atBoundary ? threshold : Math.BitDecrement(threshold));
        byte[] output = new byte[1];
        bitmap.CopyPixels(output, 1, 0);
        await Assert.That(output[0]).IsEqualTo((byte)(atBoundary ? 0 : 1));
    }

    /// <summary>Checks transparent palette selection at every indexed bit depth.</summary>
    /// <param name="bits">The destination bits per pixel.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(1)]
    [Arguments(2)]
    [Arguments(4)]
    [Arguments(8)]
    public async Task TransparentPaletteSelectionMatchesWpf(int bits)
    {
        const int Dpi = 96;
        const int Channels = 4;
        const int Threshold = 50;
        const int BitsPerByte = 8;
        var palette = new BitmapPalette([Color.FromArgb(0, 0, 0, 0), Colors.White]);
        byte[] pixels = [byte.MaxValue, byte.MaxValue, byte.MaxValue, 0];
        var source = BitmapSource.Create(1, 1, Dpi, Dpi, PixelFormats.Bgra32, null, pixels, Channels);
        var masked = new FormatConvertedBitmap(source, Format(bits), palette, Threshold);
        var unmasked = new FormatConvertedBitmap(source, Format(bits), palette, 0);
        byte[] output = new byte[1];
        masked.CopyPixels(output, 1, 0);
        await Assert.That(output[0]).IsEqualTo((byte)0);
        unmasked.CopyPixels(output, 1, 0);
        await Assert.That(output[0]).IsEqualTo((byte)(1 << (BitsPerByte - bits)));
    }

    /// <summary>Checks alpha masking after color diffusion over multiple rows.</summary>
    /// <param name="premultiplied">Whether source pixels are premultiplied.</param>
    /// <param name="expectedRect">The WPF rectangle indices.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false, "0201030202020202")]
    [Arguments(true, "0201030102020202")]
    public async Task AlphaMaskDoesNotChangeDiffusion(bool premultiplied, string expectedRect)
    {
        const int Width = 8;
        const int Height = 3;
        const int Dpi = 96;
        const int Channels = 4;
        const int Threshold = 50;
        byte[] pixels = CreateAlphaFixture();
        var palette = new BitmapPalette([Color.FromArgb(0x0A, 0x79, 0xBB, 0x75), Color.FromArgb(0xB9, 0x81, 0x58, 0x64),
            Color.FromArgb(0xD2, 0x9B, 0xB3, 0x8A), Color.FromArgb(0x04, 0x83, 0x4B, 0x1E)]);
        var source = BitmapSource.Create(Width, Height, Dpi, Dpi, premultiplied ? PixelFormats.Pbgra32 : PixelFormats.Bgra32, null, pixels, Width * Channels);
        var bitmap = new FormatConvertedBitmap(source, PixelFormats.Indexed8, palette, Threshold);
        byte[] output = new byte[Width * Height];
        bitmap.CopyPixels(output, Width, 0);
        byte[] expected = [3, 1, 1, 2, 1, 2, 1, 2, 2, 3, 2, 1, 3, 2, 1, 2, 1, 2, 2, 2, 2, 2, 2, 2];
        await Assert.That(output.SequenceEqual(expected)).IsTrue();
        const int RectX = 2;
        const int RectWidth = 4;
        const int RectHeight = 2;
        byte[] rect = new byte[RectWidth * RectHeight];
        bitmap.CopyPixels(new(RectX, 1, RectWidth, RectHeight), rect, RectWidth, 0);
        await Assert.That(Convert.ToHexString(rect)).IsEqualTo(expectedRect);
    }

    /// <summary>Checks that partial bytes and destination padding are preserved.</summary>
    /// <param name="bitmap">The converted bitmap.</param>
    /// <param name="indices">The WPF rectangle indices.</param>
    /// <param name="bits">The destination bits per pixel.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task CheckPaddedRectangle(FormatConvertedBitmap bitmap, byte[] indices, int bits)
    {
        const int Width = 5;
        const int Height = 3;
        const int RectY = 2;
        const int Padding = 2;
        const int BitsPerByte = 8;
        const byte Fill = 0xA5;
        int rowBytes = RowBytes(Width, bits);
        int stride = rowBytes + Padding;
        byte[] output = new byte[stride * Height];
        Array.Fill(output, Fill);
        bitmap.CopyPixels(new(1, RectY, Width, Height), output, stride, 0);
        byte[] packed = Pack(indices, Width, Height, bits);
        int used = (Width * bits) % BitsPerByte;
        int mask = used == 0 ? 0 : (1 << (BitsPerByte - used)) - 1;
        for (int row = 0; row < Height; row++)
        {
            packed[(row * rowBytes) + rowBytes - 1] |= (byte)(Fill & mask);
            await Assert.That(output.AsSpan(row * stride, rowBytes).SequenceEqual(packed.AsSpan(row * rowBytes, rowBytes))).IsTrue();
            await Assert.That(output[(row * stride) + rowBytes]).IsEqualTo(Fill);
            await Assert.That(output[(row * stride) + rowBytes + 1]).IsEqualTo(Fill);
        }
    }

    /// <summary>Maps an index width to a WPF format.</summary>
    /// <param name="bits">Bits per pixel.</param>
    /// <returns>The indexed format.</returns>
    private static PixelFormat Format(int bits)
    {
        const int TwoBits = 2;
        const int FourBits = 4;
        return bits switch { 1 => PixelFormats.Indexed1, TwoBits => PixelFormats.Indexed2, FourBits => PixelFormats.Indexed4, _ => PixelFormats.Indexed8 };
    }

    /// <summary>Calculates a packed row length.</summary>
    /// <param name="width">The row width.</param>
    /// <param name="bits">Bits per pixel.</param>
    /// <returns>The row byte count.</returns>
    private static int RowBytes(int width, int bits)
    {
        const int BitsPerByte = 8;
        return ((width * bits) + BitsPerByte - 1) / BitsPerByte;
    }

    /// <summary>Packs palette indices into WPF's most-significant-bit-first rows.</summary>
    /// <param name="indices">The one-byte reference indices.</param>
    /// <param name="width">The image width.</param>
    /// <param name="height">The image height.</param>
    /// <param name="bits">The number of bits per index.</param>
    /// <returns>The packed bytes.</returns>
    private static byte[] Pack(byte[] indices, int width, int height, int bits)
    {
        const int BitsPerByte = 8;
        int stride = RowBytes(width, bits);
        byte[] packed = new byte[stride * height];
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                int bit = x * bits;
                packed[(y * stride) + (bit / BitsPerByte)] |= (byte)(indices[(y * width) + x] << (BitsPerByte - bits - (bit % BitsPerByte)));
            }
        }

        return packed;
    }

    /// <summary>Creates an opaque color fixture.</summary>
    /// <returns>The BGRA pixels.</returns>
    private static byte[] CreateOpaqueFixture()
    {
        const int Width = 7;
        const int Height = 5;
        const int Channels = 4;
        const int RedOffset = 2;
        const int AlphaOffset = 3;
        const int BlueX = 47;
        const int BlueY = 23;
        const int BlueBase = 19;
        const int GreenX = 31;
        const int GreenY = 67;
        const int GreenBase = 37;
        const int RedX = 73;
        const int RedY = 13;
        const int RedBase = 57;
        byte[] pixels = new byte[Width * Height * Channels];
        for (int y = 0; y < Height; y++)
        {
            for (int x = 0; x < Width; x++)
            {
                int offset = ((y * Width) + x) * Channels;
                pixels[offset] = unchecked((byte)((x * BlueX) + (y * BlueY) + BlueBase));
                pixels[offset + 1] = unchecked((byte)((x * GreenX) + (y * GreenY) + GreenBase));
                pixels[offset + RedOffset] = unchecked((byte)((x * RedX) + (y * RedY) + RedBase));
                pixels[offset + AlphaOffset] = byte.MaxValue;
            }
        }

        return pixels;
    }

    /// <summary>Creates the color and alpha diffusion fixture from WPF measurements.</summary>
    /// <returns>The BGRA pixels.</returns>
    private static byte[] CreateAlphaFixture()
    {
        uint[] colors = [0x00FFFFFF, 0xFF410285, 0xFF63356C, 0xFFE1D585, 0xFFAF175D, 0xFFDFF7E8, 0xFF687528, 0xFF60B46B,
            0xFFFAE039, 0x7F9BB61F, 0x807EF303, 0xFFDA0C1F, 0x003B3AAC, 0xFF15E030, 0xFF0016E8, 0xFF6D8DA8,
            0xFF1F321F, 0xFF60F3DB, 0xFFA07CB5, 0xFFB7E371, 0xFFD1F6AD, 0xFF1CEEF0, 0xFFE3CCE3, 0xFFC86CB5];
        const int Channels = 4;
        const int RedOffset = 2;
        const int AlphaOffset = 3;
        const int GreenShift = 8;
        const int RedShift = 16;
        const int AlphaShift = 24;
        byte[] pixels = new byte[colors.Length * Channels];
        for (int i = 0; i < colors.Length; i++)
        {
            int offset = i * Channels;
            pixels[offset] = (byte)colors[i];
            pixels[offset + 1] = (byte)(colors[i] >> GreenShift);
            pixels[offset + RedOffset] = (byte)(colors[i] >> RedShift);
            pixels[offset + AlphaOffset] = (byte)(colors[i] >> AlphaShift);
        }

        return pixels;
    }
}

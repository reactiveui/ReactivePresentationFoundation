// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;
using System.Windows.Media.Imaging;

namespace RPF.Wpf.Skia.Tests;

/// <summary>Checks that <see cref="TiffBitmapEncoder.Compression"/> selects the TIFF compression, with the bilevel-only schemes falling back for other formats.</summary>
[NotInParallel]
public sealed class TiffEncoderCompressionTests
{
    /// <summary>The width of the test images: wide enough for make-up codes and LZW code growth.</summary>
    private const int Width = 301;

    /// <summary>The height of the test images: tall enough for several strips.</summary>
    private const int Height = 157;

    /// <summary>The bytes of a BGRA pixel.</summary>
    private const int Bgra = 4;

    /// <summary>The bits of a byte.</summary>
    private const int ByteBits = 8;

    /// <summary>The size of a directory entry.</summary>
    private const int EntrySize = 12;

    /// <summary>The offset of an entry's value.</summary>
    private const int ValueOffset = 8;

    /// <summary>The compression tag.</summary>
    private const ushort CompressionTag = 259;

    /// <summary>The bits-per-sample tag.</summary>
    private const ushort BitsTag = 258;

    /// <summary>The resolution of the test images.</summary>
    private const double Dpi = 96;

    /// <summary>A <c>BlackWhite</c> frame is written with one bit per pixel and the requested scheme, and decodes to the same pixels.</summary>
    /// <param name="option">The requested compression.</param>
    /// <param name="expected">The TIFF compression value written.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(TiffCompressOption.Default, 1)]
    [Arguments(TiffCompressOption.None, 1)]
    [Arguments(TiffCompressOption.Rle, 2)]
    [Arguments(TiffCompressOption.Ccitt3, 3)]
    [Arguments(TiffCompressOption.Ccitt4, 4)]
    [Arguments(TiffCompressOption.Lzw, 5)]
    [Arguments(TiffCompressOption.Zip, 8)]
    public async Task BlackWhiteFrameUsesTheRequestedScheme(TiffCompressOption option, int expected)
    {
        const int RowBytes = (Width + ByteBits - 1) / ByteBits;
        byte[] bits = BilevelPixels(RowBytes);
        var source = BitmapSource.Create(Width, Height, Dpi, Dpi, PixelFormats.BlackWhite, null, bits, RowBytes);
        byte[] encoded = Encode(source, option);
        await Assert.That(ReadField(encoded, CompressionTag)).IsEqualTo((uint)expected);
        await Assert.That(ReadField(encoded, BitsTag)).IsEqualTo(1U);
        var frame = new SkiaImageDecoder().DecodeFrames(encoded, BitmapCreateOptions.None)[0];
        await Assert.That(frame.Format == PixelFormats.BlackWhite).IsTrue();
        var decoded = new byte[bits.Length];
        frame.CopyPixels(decoded, RowBytes, 0);
        await Assert.That(CountBitMismatches(bits, decoded, RowBytes)).IsEqualTo(0);
    }

    /// <summary>A color frame ignores the bilevel-only schemes (written uncompressed, as WIC's default for them) and honours LZW and Zip.</summary>
    /// <param name="option">The requested compression.</param>
    /// <param name="expected">The TIFF compression value written.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(TiffCompressOption.Default, 1)]
    [Arguments(TiffCompressOption.None, 1)]
    [Arguments(TiffCompressOption.Rle, 1)]
    [Arguments(TiffCompressOption.Ccitt3, 1)]
    [Arguments(TiffCompressOption.Ccitt4, 1)]
    [Arguments(TiffCompressOption.Lzw, 5)]
    [Arguments(TiffCompressOption.Zip, 8)]
    public async Task ColorFrameUsesTheRequestedScheme(TiffCompressOption option, int expected)
    {
        byte[] pixels = ColorPixels();
        var source = BitmapSource.Create(Width, Height, Dpi, Dpi, PixelFormats.Bgra32, null, pixels, Width * Bgra);
        byte[] encoded = Encode(source, option);
        await Assert.That(ReadField(encoded, CompressionTag)).IsEqualTo((uint)expected);
        byte[] decoded = new SkiaImageDecoder().DecodeBgra32(encoded, out int width, out int height);
        await Assert.That(width).IsEqualTo(Width);
        await Assert.That(height).IsEqualTo(Height);
        await Assert.That(decoded.AsSpan().SequenceEqual(pixels)).IsTrue();
    }

    /// <summary>Builds bilevel rows with long runs, short runs and whole-row runs.</summary>
    /// <param name="stride">The row length in bytes.</param>
    /// <returns>The packed rows.</returns>
    private static byte[] BilevelPixels(int stride)
    {
        const int Period = 7;
        const int Prime = 13;
        const int WhiteRow = 3;
        const int BlackRow = 4;
        var bits = new byte[stride * Height];
        for (int y = 0; y < Height; y++)
        {
            for (int x = 0; x < Width; x++)
            {
                bool white = y == WhiteRow || (y != BlackRow && ((x / (1 + (y % Period))) + y) % Prime > (y % Period));
                if (white)
                {
                    bits[(y * stride) + (x / ByteBits)] |= (byte)(0x80 >> (x % ByteBits));
                }
            }
        }

        return bits;
    }

    /// <summary>Builds BGRA pixels with varying alpha.</summary>
    /// <returns>The pixels.</returns>
    private static byte[] ColorPixels()
    {
        const int BlueStep = 3;
        const int GreenStep = 7;
        const int RedStep = 11;
        const int AlphaStep = 5;
        const int RedOffset = 2;
        const int AlphaOffset = 3;
        var pixels = new byte[Width * Height * Bgra];
        for (int y = 0; y < Height; y++)
        {
            for (int x = 0; x < Width; x++)
            {
                int offset = ((y * Width) + x) * Bgra;
                pixels[offset] = unchecked((byte)((x * BlueStep) + y));
                pixels[offset + 1] = unchecked((byte)(x ^ (y * GreenStep)));
                pixels[offset + RedOffset] = unchecked((byte)((x / RedStep) * RedStep));
                pixels[offset + AlphaOffset] = unchecked((byte)(byte.MaxValue - ((x + y) % AlphaStep)));
            }
        }

        return pixels;
    }

    /// <summary>Counts the pixels whose bit differs, ignoring row padding.</summary>
    /// <param name="expected">The expected rows.</param>
    /// <param name="actual">The decoded rows.</param>
    /// <param name="stride">The row length in bytes.</param>
    /// <returns>The number of differing pixels.</returns>
    private static int CountBitMismatches(byte[] expected, byte[] actual, int stride)
    {
        int mismatches = 0;
        for (int y = 0; y < Height; y++)
        {
            for (int x = 0; x < Width; x++)
            {
                int index = (y * stride) + (x / ByteBits);
                int mask = 0x80 >> (x % ByteBits);
                mismatches += (expected[index] & mask) == (actual[index] & mask) ? 0 : 1;
            }
        }

        return mismatches;
    }

    /// <summary>Encodes one frame.</summary>
    /// <param name="source">The frame.</param>
    /// <param name="option">The compression.</param>
    /// <returns>The file.</returns>
    private static byte[] Encode(BitmapSource source, TiffCompressOption option)
    {
        var encoder = new TiffBitmapEncoder { Compression = option };
        encoder.Frames.Add(BitmapFrame.Create(source));
        using var stream = new MemoryStream();
        encoder.Save(stream);
        return stream.ToArray();
    }

    /// <summary>Reads the first value of a SHORT or LONG field of the first directory of a little-endian file.</summary>
    /// <param name="file">The file.</param>
    /// <param name="tag">The tag.</param>
    /// <returns>The value.</returns>
    private static uint ReadField(byte[] file, ushort tag)
    {
        const int DirectoryLink = 4;
        const ushort ShortType = 3;
        const int ShortSize = 2;
        int directory = (int)BinaryPrimitives.ReadUInt32LittleEndian(file.AsSpan(DirectoryLink));
        int count = BinaryPrimitives.ReadUInt16LittleEndian(file.AsSpan(directory));
        for (int index = 0; index < count; index++)
        {
            int entry = directory + ShortSize + (index * EntrySize);
            if (BinaryPrimitives.ReadUInt16LittleEndian(file.AsSpan(entry)) != tag)
            {
                continue;
            }

            bool isShort = BinaryPrimitives.ReadUInt16LittleEndian(file.AsSpan(entry + ShortSize)) == ShortType;
            uint length = BinaryPrimitives.ReadUInt32LittleEndian(file.AsSpan(entry + DirectoryLink));
            int value = entry + ValueOffset;
            if (length * (isShort ? ShortSize : DirectoryLink) > DirectoryLink)
            {
                value = (int)BinaryPrimitives.ReadUInt32LittleEndian(file.AsSpan(value));
            }

            return isShort ? BinaryPrimitives.ReadUInt16LittleEndian(file.AsSpan(value)) : BinaryPrimitives.ReadUInt32LittleEndian(file.AsSpan(value));
        }

        throw new InvalidOperationException("The field was not found.");
    }
}

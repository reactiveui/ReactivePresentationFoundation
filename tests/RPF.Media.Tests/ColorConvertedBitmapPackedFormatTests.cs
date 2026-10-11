// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;
using System.Globalization;
using System.IO;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace RPF.Media.Tests;

/// <summary>Tests the packed RGB destinations (Bgr555, Bgr565, Bgr101010) that IWICColorTransform documents as supported.</summary>
public sealed class ColorConvertedBitmapPackedFormatTests
{
    /// <summary>The resolution of the test bitmaps.</summary>
    private const double Dpi = 96;

    /// <summary>The width of the multi-row bitmap.</summary>
    private const int Width = 3;

    /// <summary>The height of the multi-row bitmap.</summary>
    private const int Height = 2;

    /// <summary>The bytes of a straight BGRA pixel.</summary>
    private const int BgraBytes = 4;

    /// <summary>The offset of red in a BGRA pixel.</summary>
    private const int RedOffset = 2;

    /// <summary>The period of the alternating red and black pixels.</summary>
    private const int Alternate = 2;

    /// <summary>The bits in a byte.</summary>
    private const int BitsPerByte = 8;

    /// <summary>The bytes of a 32-bit packed pixel.</summary>
    private const int IntBytes = sizeof(uint);

    /// <summary>A pixel of blue 0, green 64, red 255 with full alpha.</summary>
    private const string Pixel = "0 64 255 255";

    /// <summary>A pixel converted under the same profile packs each channel as round(value / 255 * maximum).</summary>
    /// <param name="name">The destination format name.</param>
    /// <param name="expected">The expected packed pixel in hexadecimal.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("Bgr565", "FA00")]
    [Arguments("Bgr555", "7D00")]
    [Arguments("Bgr101010", "3FF40400")]
    public async Task PackedDestinationRoundsEachChannel(string name, string expected)
    {
        PixelFormat format = PixelFormatTestData.Format(name);
        var source = PixelFormatTestData.One(PixelFormats.Bgra32, PixelFormatTestData.Bytes(Pixel));
        ColorContext context = Context(IccSyntheticProfile.StandardMatrix());
        var converted = new ColorConvertedBitmap(source, context, context, format);
        await Assert.That(converted.Format == format).IsTrue();
        byte[] result = PixelFormatTestData.Copy(converted);
        await Assert.That(ReadPacked(result)).IsEqualTo(uint.Parse(expected, NumberStyles.HexNumber, CultureInfo.InvariantCulture));
    }

    /// <summary>Rows of the packed result are tightly packed and every pixel is converted.</summary>
    /// <param name="name">The destination format name.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("Bgr565")]
    [Arguments("Bgr555")]
    [Arguments("Bgr101010")]
    public async Task PackedDestinationKeepsEveryPixelOfEveryRow(string name)
    {
        PixelFormat format = PixelFormatTestData.Format(name);
        byte[] pixels = new byte[Width * Height * BgraBytes];
        for (int i = 0; i < Width * Height; i++)
        {
            pixels[(i * BgraBytes) + BgraBytes - 1] = byte.MaxValue;
            pixels[(i * BgraBytes) + RedOffset] = i % Alternate == 0 ? byte.MaxValue : (byte)0;
        }

        var source = PixelFormatTestData.Create(PixelFormats.Bgra32, (Width, Height), pixels);
        ColorContext context = Context(IccSyntheticProfile.StandardMatrix());
        var converted = new ColorConvertedBitmap(source, context, context, format);
        int rowBytes = PixelFormatTestData.RowBytes(format, Width);
        byte[] result = new byte[rowBytes * Height];
        converted.CopyPixels(result, rowBytes, 0);
        int pixelBytes = format.BitsPerPixel / BitsPerByte;
        await Assert.That(rowBytes).IsEqualTo(Width * pixelBytes);
        for (int i = 0; i < Width * Height; i++)
        {
            uint packed = ReadPackedAt(result, i * pixelBytes, pixelBytes);
            await Assert.That(packed != 0).IsEqualTo(i % Alternate == 0);
        }
    }

    /// <summary>A gray destination profile does not match a packed colour destination.</summary>
    /// <param name="name">The destination format name.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("Bgr565")]
    [Arguments("Bgr555")]
    [Arguments("Bgr101010")]
    public async Task GrayProfileDoesNotMatchPackedColour(string name)
    {
        PixelFormat format = PixelFormatTestData.Format(name);
        var source = PixelFormatTestData.One(PixelFormats.Bgra32, PixelFormatTestData.Bytes(Pixel));
        ColorContext rgb = Context(IccSyntheticProfile.StandardMatrix());
        ColorContext gray = Context(IccSyntheticProfile.StandardGray());
        await Assert.That(() => new ColorConvertedBitmap(source, rgb, gray, format)).Throws<FileFormatException>();
    }

    /// <summary>A lookup table profile converts to a packed destination through the profile, not as a copy.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PackedDestinationAppliesTheProfileTransform()
    {
        var source = PixelFormatTestData.One(PixelFormats.Bgra32, PixelFormatTestData.Bytes("191 64 128 255"));
        ColorContext lut = Context(IccSyntheticProfile.StandardLut());
        ColorContext matrix = Context(IccSyntheticProfile.StandardMatrix());
        byte[] eight = PixelFormatTestData.Copy(new ColorConvertedBitmap(source, lut, matrix, PixelFormats.Bgra32));
        byte[] packed = PixelFormatTestData.Copy(new ColorConvertedBitmap(source, lut, matrix, PixelFormats.Bgr565));
        int value = (int)ReadPacked(packed);
        const int FiveBits = 31;
        const int SixBits = 63;
        const int GreenShift = 5;
        const int RedShift = 11;
        await Assert.That(value & FiveBits).IsEqualTo((int)Math.Round(eight[0] / (double)byte.MaxValue * FiveBits)).Within(1);
        await Assert.That((value >> GreenShift) & SixBits).IsEqualTo((int)Math.Round(eight[1] / (double)byte.MaxValue * SixBits)).Within(1);
        await Assert.That(value >> RedShift).IsEqualTo((int)Math.Round(eight[2] / (double)byte.MaxValue * FiveBits)).Within(1);
    }

    /// <summary>Reads the first packed pixel of a row.</summary>
    /// <param name="bytes">The pixel bytes.</param>
    /// <returns>The packed value.</returns>
    private static uint ReadPacked(byte[] bytes) => ReadPackedAt(bytes, 0, bytes.Length);

    /// <summary>Reads a packed pixel.</summary>
    /// <param name="bytes">The pixel bytes.</param>
    /// <param name="offset">The offset of the pixel.</param>
    /// <param name="size">The bytes of the pixel.</param>
    /// <returns>The packed value.</returns>
    private static uint ReadPackedAt(byte[] bytes, int offset, int size) =>
        size == IntBytes ? BinaryPrimitives.ReadUInt32LittleEndian(bytes.AsSpan(offset)) : BinaryPrimitives.ReadUInt16LittleEndian(bytes.AsSpan(offset));

    /// <summary>Creates a colour context from profile bytes.</summary>
    /// <param name="profile">The profile bytes.</param>
    /// <returns>The colour context.</returns>
    private static ColorContext Context(byte[] profile)
    {
        string path = Path.Combine(Path.GetTempPath(), $"{Path.GetRandomFileName()}.icc");
        File.WriteAllBytes(path, profile);
        try
        {
            return new(new Uri(path));
        }
        finally
        {
            File.Delete(path);
        }
    }
}

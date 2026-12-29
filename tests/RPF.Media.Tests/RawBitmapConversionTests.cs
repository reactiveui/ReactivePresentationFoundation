// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace RPF.Media.Tests;

/// <summary>Tests byte-aligned raw pixel expansion without a renderer.</summary>
public sealed class RawBitmapConversionTests
{
    /// <summary>The two 24-bit source pixels.</summary>
    private static readonly byte[] ThreeChannel = [10, 20, 30, 40, 50, 60];

    /// <summary>The two 32-bit BGR pixels with unused bytes.</summary>
    private static readonly byte[] Bgr32 = [10, 20, 30, 77, 40, 50, 60, 99];

    /// <summary>The two grayscale samples.</summary>
    private static readonly byte[] Gray = [32, 128];

    /// <summary>Expected conversion for BGR storage.</summary>
    private static readonly byte[] ExpectedBgr = [10, 20, 30, 255, 40, 50, 60, 255];

    /// <summary>Expected conversion for RGB storage.</summary>
    private static readonly byte[] ExpectedRgb = [30, 20, 10, 255, 60, 50, 40, 255];

    /// <summary>Expected conversion for grayscale storage.</summary>
    private static readonly byte[] ExpectedGray = [32, 32, 32, 255, 128, 128, 128, 255];

    /// <summary>Indexed colors include a transparent color with nonzero RGB.</summary>
    private static readonly uint[] IndexedPalette = [0x000C2238, 0x800B1621];

    /// <summary>Expected straight-alpha indexed pixels.</summary>
    private static readonly byte[] ExpectedIndexed = [56, 34, 12, 0, 33, 22, 11, 128];

    /// <summary>Checks native WPF CMYK conversion colors and input ownership.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task WindowsCmykConversionMatchesWpf()
    {
        Skip.Unless(OperatingSystem.IsWindows(), "Requires the Windows WIC color converter.");

        byte[] source = [0, 0, 0, 0, 255, 0, 0, 0, 0, 255, 0, 0, 0, 0, 255, 0, 0, 0, 0, 255, 128, 128, 128, 128, 17, 63, 129, 191];
        byte[] original = (byte[])source.Clone();
        byte[] expected = Convert.FromHexString("FDFEFFFFD59E00FF8225E7FF10EFFFFF171718FF454D57FF374B58FF");
        const int Width = 7;
        byte[] result = RawBitmapConversion.ToBgra(source, PixelFormats.Cmyk32, Width);
        await Assert.That(result.SequenceEqual(expected)).IsTrue();
        await Assert.That(source.SequenceEqual(original)).IsTrue();
    }

    /// <summary>Checks WPF-derived conversion references and source ownership.</summary>
    /// <param name="name">The source format.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("Bgr24")]
    [Arguments("Rgb24")]
    [Arguments("Bgr32")]
    [Arguments("Bgra32")]
    [Arguments("Gray8")]
    public async Task ConversionPreservesSourceAndMatchesWpf(string name)
    {
        (PixelFormat format, byte[] source, byte[] expected) = name switch
        {
            "Bgr24" => (PixelFormats.Bgr24, ThreeChannel, ExpectedBgr),
            "Rgb24" => (PixelFormats.Rgb24, ThreeChannel, ExpectedRgb),
            "Bgr32" => (PixelFormats.Bgr32, Bgr32, ExpectedBgr),
            "Bgra32" => (PixelFormats.Bgra32, Bgr32, Bgr32),
            "Gray8" => (PixelFormats.Gray8, Gray, ExpectedGray),
            _ => throw new ArgumentOutOfRangeException(nameof(name)),
        };
        var copy = (byte[])source.Clone();
        const int Width = 2;
        var converted = RawBitmapConversion.ToBgra(copy, format, Width);
        await Assert.That(converted.SequenceEqual(expected)).IsTrue();
        await Assert.That(copy.SequenceEqual(source)).IsTrue();
    }

    /// <summary>Expands packed indexed colors without losing transparent RGB.</summary>
    /// <param name="bits">The index bit width.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(1)]
    [Arguments(2)]
    [Arguments(4)]
    [Arguments(8)]
    public async Task IndexedConversionUsesPalette(int bits)
    {
        const int Width = 2;
        const int BitsPerByte = 8;
        int length = ((Width * bits) + BitsPerByte - 1) / BitsPerByte;
        byte[] packed = new byte[length];
        int secondBit = bits;
        packed[secondBit / BitsPerByte] = (byte)(1 << (BitsPerByte - bits - (secondBit % BitsPerByte)));
        var converted = RawBitmapConversion.IndexedToBgra(packed, Width, 1, bits, IndexedPalette);
        await Assert.That(converted.SequenceEqual(ExpectedIndexed)).IsTrue();
    }

    /// <summary>Indices outside the palette become opaque black.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MissingPaletteIndexBecomesOpaqueBlack()
    {
        const int Bits = 8;
        const byte Missing = 2;
        byte[] packed = [Missing];
        byte[] expected = [0, 0, 0, byte.MaxValue];
        var converted = RawBitmapConversion.IndexedToBgra(packed, 1, 1, Bits, IndexedPalette);
        await Assert.That(converted.SequenceEqual(expected)).IsTrue();
    }

    /// <summary>Each packed row starts at its own byte boundary.</summary>
    /// <param name="bits">The index bit width.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(1)]
    [Arguments(2)]
    [Arguments(4)]
    [Arguments(8)]
    public async Task IndexedRowsHonorPackedStride(int bits)
    {
        const int Width = 3;
        const int Height = 2;
        const int BitsPerByte = 8;
        const int PixelBytes = 4;
        int stride = ((Width * bits) + BitsPerByte - 1) / BitsPerByte;
        byte[] packed = new byte[stride * Height];
        packed[stride] = (byte)(1 << (BitsPerByte - bits));
        var converted = RawBitmapConversion.IndexedToBgra(packed, Width, Height, bits, IndexedPalette);
        byte[] expected = new byte[Width * Height * PixelBytes];
        for (int index = 0; index < Width * Height; index++)
        {
            int paletteOffset = index == Width ? PixelBytes : 0;
            Array.Copy(ExpectedIndexed, paletteOffset, expected, index * PixelBytes, PixelBytes);
        }

        await Assert.That(converted.SequenceEqual(expected)).IsTrue();
    }
}

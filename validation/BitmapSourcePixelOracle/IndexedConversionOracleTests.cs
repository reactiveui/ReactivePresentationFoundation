// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace BitmapSourcePixelOracle;

/// <summary>Checks WPF indexed palette conversion, including missing entries.</summary>
public sealed class IndexedConversionOracleTests
{
    /// <summary>The expected straight-alpha output.</summary>
    private static readonly byte[] Expected = [56, 34, 12, 0, 0, 0, 0, 255];

    /// <summary>Transparent palette colors retain RGB; a missing index becomes opaque black.</summary>
    /// <param name="bits">Bits per palette index.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(1)]
    [Arguments(2)]
    [Arguments(4)]
    [Arguments(8)]
    public async Task ConvertIndexedColors(int bits)
    {
        const int Width = 2;
        const int Dpi = 96;
        const int BitsPerByte = 8;
        const int OutputSize = 8;
        const byte Red = 12;
        const byte Green = 34;
        const byte Blue = 56;
        int length = ((Width * bits) + BitsPerByte - 1) / BitsPerByte;
        byte[] data = new byte[length];
        data[bits / BitsPerByte] = (byte)(1 << (BitsPerByte - bits - (bits % BitsPerByte)));
        var palette = new BitmapPalette([Color.FromArgb(0, Red, Green, Blue)]);
        var source = BitmapSource.Create(Width, 1, Dpi, Dpi, Format(bits), palette, data, length);
        var converter = new FormatConvertedBitmap(source, PixelFormats.Bgra32, null, 0);
        byte[] output = new byte[OutputSize];
        converter.CopyPixels(output, OutputSize, 0);
        await Assert.That(output.SequenceEqual(Expected)).IsTrue();
    }

    /// <summary>Maps bits per index to the corresponding WPF format.</summary>
    /// <param name="bits">Bits per index.</param>
    /// <returns>The WPF format.</returns>
    private static PixelFormat Format(int bits)
    {
        const int Two = 2;
        const int Four = 4;
        const int Eight = 8;
        return bits switch
        {
            1 => PixelFormats.Indexed1,
            Two => PixelFormats.Indexed2,
            Four => PixelFormats.Indexed4,
            Eight => PixelFormats.Indexed8,
            _ => throw new ArgumentOutOfRangeException(nameof(bits)),
        };
    }
}

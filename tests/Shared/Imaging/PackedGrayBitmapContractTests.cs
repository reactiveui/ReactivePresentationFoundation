// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace RPF.Media.Tests;

/// <summary>Checks packed grayscale snapshots and their conversion against WPF.</summary>
public sealed class PackedGrayBitmapContractTests
{
    /// <summary>Checks every sample value, padded rows, cropping and opaque conversion.</summary>
    /// <param name="bits">The sample bit width.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(1)]
    [Arguments(2)]
    [Arguments(4)]
    public async Task PackedSamplesMatchWpf(int bits)
    {
        const int Width = 17;
        const int Height = 2;
        const int Dpi = 96;
        const int BitsPerByte = 8;
        const int Channels = 4;
        const int RedOffset = 2;
        const int AlphaOffset = 3;
        const int TwoBits = 2;
        int rowBytes = ((Width * bits) + BitsPerByte - 1) / BitsPerByte;
        int stride = rowBytes + 1;
        int mask = (1 << bits) - 1;
        byte[] input = new byte[stride + rowBytes];
        byte[] expected = new byte[Width * Height * Channels];
        for (int y = 0; y < Height; y++)
        {
            for (int x = 0; x < Width; x++)
            {
                int sample = (x + y) & mask;
                int bit = x * bits;
                input[(y * stride) + (bit / BitsPerByte)] |= (byte)(sample << (BitsPerByte - bits - (bit % BitsPerByte)));
                byte intensity = (byte)((sample * byte.MaxValue) / mask);
                int destination = ((y * Width) + x) * Channels;
                expected[destination] = intensity;
                expected[destination + 1] = intensity;
                expected[destination + RedOffset] = intensity;
                expected[destination + AlphaOffset] = byte.MaxValue;
            }
        }

        var format = bits switch { 1 => PixelFormats.BlackWhite, TwoBits => PixelFormats.Gray2, _ => PixelFormats.Gray4 };
        var bitmap = BitmapSource.Create(Width, Height, Dpi, Dpi, format, null, input, stride);
        await Assert.That(bitmap.Format).IsEqualTo(format);
        await Assert.That(bitmap.Palette).IsNull();
        byte[] copied = new byte[rowBytes * Height];
        bitmap.Clone().CopyPixels(copied, rowBytes, 0);
        await Assert.That(copied.AsSpan(0, rowBytes).SequenceEqual(input.AsSpan(0, rowBytes))).IsTrue();
        await Assert.That(copied.AsSpan(rowBytes, rowBytes).SequenceEqual(input.AsSpan(stride, rowBytes))).IsTrue();
        byte[] crop = new byte[1];
        bitmap.CopyPixels(new(1, 0, 1, 1), crop, 1, 0);
        await Assert.That(crop[0] >> (BitsPerByte - bits)).IsEqualTo(1 & mask);
#if WPF_ORACLE
        var converted = new FormatConvertedBitmap(bitmap, PixelFormats.Bgra32, null, 0);
        byte[] actual = new byte[expected.Length];
        converted.CopyPixels(actual, Width * Channels, 0);
#else
        byte[] actual = new byte[expected.Length];
        ((RPF.Presentation.IBgraBitmapPixels)bitmap).CopyBgra32Pixels(actual);
#endif
        await Assert.That(actual.SequenceEqual(expected)).IsTrue();
    }
}

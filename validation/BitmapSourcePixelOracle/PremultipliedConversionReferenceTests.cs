// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace RPF.Media.Tests;

/// <summary>Compares every channel and alpha value with WPF's premultiplied conversion.</summary>
public sealed class PremultipliedConversionReferenceTests
{
    /// <summary>WPF 10.0.13 output for mixed binary and partial-alpha blocks.</summary>
    private const string ExpectedMixedBlocks = "07030100070301FF07030100070301000703010007030100070301000703" +
        "01000D050180000000000000000000000000000000000000000000000000";

    /// <summary>WPF 10.0.13 output with a binary-alpha four-pixel tail block.</summary>
    private const string ExpectedFourPixelBlock = "000000000000000000000000000000000D05018000000000" +
        "000000000000000007030100070301FF0703010007030100";

    /// <summary>Exhaustively validates byte pairs using distinct channel values.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EveryChannelAndAlphaMatchesWpf()
    {
        const int Extent = 256;
        const int Channels = 4;
        const int RedOffset = 2;
        const int AlphaOffset = 3;
        const int RedMultiplier = 17;
        const int FractionBits = 16;
        const int Dpi = 96;
        byte[] input = new byte[Extent * Extent * Channels];
        byte[] expected = new byte[input.Length];
        for (int alpha = 0; alpha < Extent; alpha++)
        {
            long factor = alpha == 0 ? 0 : ((long)byte.MaxValue << FractionBits) / alpha;
            for (int channel = 0; channel < Extent; channel++)
            {
                int offset = ((alpha * Extent) + channel) * Channels;
                input[offset] = (byte)channel;
                input[offset + 1] = (byte)(byte.MaxValue - channel);
                input[offset + RedOffset] = unchecked((byte)(channel * RedMultiplier));
                input[offset + AlphaOffset] = (byte)alpha;
                for (int component = 0; component < AlphaOffset; component++)
                {
                    byte value = input[offset + component];
                    expected[offset + component] = alpha == 0 ? value : (byte)Math.Min(byte.MaxValue, (value * factor) >> FractionBits);
                }

                expected[offset + AlphaOffset] = (byte)alpha;
            }
        }

#if WPF_ORACLE
        var source = BitmapSource.Create(Extent, Extent, Dpi, Dpi, PixelFormats.Pbgra32, null, input, Extent * Channels);
        var converted = new FormatConvertedBitmap(source, PixelFormats.Bgra32, null, 0);
        byte[] actual = new byte[input.Length];
        converted.CopyPixels(actual, Extent * Channels, 0);
#else
        _ = Dpi;
        var actual = RawBitmapConversion.ToBgra(input, PixelFormats.Pbgra32, Extent);
#endif
        await Assert.That(actual.SequenceEqual(expected)).IsTrue();
    }

    /// <summary>Checks binary-alpha block fast paths and a trailing scalar region.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MixedAlphaBlocksMatchWpf()
    {
        const int Width = 15;
        const int Channels = 4;
        const int RedOffset = 2;
        const int AlphaOffset = 3;
        const byte Blue = 7;
        const byte Green = 3;
        const byte Red = 1;
        const byte Partial = 128;
        const int PartialColumn = 8;
        const int Dpi = 96;
        byte[] input = new byte[Width * Channels];
        for (int x = 0; x < Width; x++)
        {
            int offset = x * Channels;
            input[offset] = Blue;
            input[offset + 1] = Green;
            input[offset + RedOffset] = Red;
        }

        input[Channels + AlphaOffset] = byte.MaxValue;
        input[(PartialColumn * Channels) + AlphaOffset] = Partial;
#if WPF_ORACLE
        var source = BitmapSource.Create(Width, 1, Dpi, Dpi, PixelFormats.Pbgra32, null, input, Width * Channels);
        var converted = new FormatConvertedBitmap(source, PixelFormats.Bgra32, null, 0);
        byte[] actual = new byte[input.Length];
        converted.CopyPixels(actual, Width * Channels, 0);
#else
        _ = Dpi;
        var actual = RawBitmapConversion.ToBgra(input, PixelFormats.Pbgra32, Width);
#endif
        await Assert.That(Convert.ToHexString(actual)).IsEqualTo(ExpectedMixedBlocks);
    }

    /// <summary>Checks the binary-alpha fast path for the optional four-pixel block.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BinaryAlphaFourPixelBlockMatchesWpf()
    {
        const int Width = 12;
        const int Channels = 4;
        const int RedOffset = 2;
        const int AlphaOffset = 3;
        const byte Blue = 7;
        const byte Green = 3;
        const byte Red = 1;
        const byte Partial = 128;
        const int PartialColumn = 4;
        const int OpaqueColumn = 9;
        const int Dpi = 96;
        byte[] input = new byte[Width * Channels];
        for (int x = 0; x < Width; x++)
        {
            int offset = x * Channels;
            input[offset] = Blue;
            input[offset + 1] = Green;
            input[offset + RedOffset] = Red;
        }

        input[(PartialColumn * Channels) + AlphaOffset] = Partial;
        input[(OpaqueColumn * Channels) + AlphaOffset] = byte.MaxValue;
#if WPF_ORACLE
        var source = BitmapSource.Create(Width, 1, Dpi, Dpi, PixelFormats.Pbgra32, null, input, Width * Channels);
        var converted = new FormatConvertedBitmap(source, PixelFormats.Bgra32, null, 0);
        byte[] actual = new byte[input.Length];
        converted.CopyPixels(actual, Width * Channels, 0);
#else
        _ = Dpi;
        var actual = RawBitmapConversion.ToBgra(input, PixelFormats.Pbgra32, Width);
#endif
        await Assert.That(Convert.ToHexString(actual)).IsEqualTo(ExpectedFourPixelBlock);
    }

    /// <summary>Checks scalar tails following binary-alpha vector blocks.</summary>
    /// <param name="width">The source width.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(5)]
    [Arguments(7)]
    [Arguments(9)]
    [Arguments(15)]
    [Arguments(17)]
    public async Task TransparentScalarTailsMatchWpf(int width)
    {
        const int Channels = 4;
        const int RedOffset = 2;
        const byte Blue = 44;
        const byte Green = 55;
        const byte Red = 66;
        const int Dpi = 96;
        byte[] input = new byte[width * Channels];
        byte[] expected = new byte[input.Length];
        for (int x = 0; x < width; x++)
        {
            int offset = x * Channels;
            input[offset] = Blue;
            input[offset + 1] = Green;
            input[offset + RedOffset] = Red;
            if (x < width - (width % Channels))
            {
                expected[offset] = Blue;
                expected[offset + 1] = Green;
                expected[offset + RedOffset] = Red;
            }
        }

#if WPF_ORACLE
        var source = BitmapSource.Create(width, 1, Dpi, Dpi, PixelFormats.Pbgra32, null, input, width * Channels);
        var converted = new FormatConvertedBitmap(source, PixelFormats.Bgra32, null, 0);
        byte[] actual = new byte[input.Length];
        converted.CopyPixels(actual, width * Channels, 0);
#else
        _ = Dpi;
        var actual = RawBitmapConversion.ToBgra(input, PixelFormats.Pbgra32, width);
#endif
        await Assert.That(actual.SequenceEqual(expected)).IsTrue();
    }
}

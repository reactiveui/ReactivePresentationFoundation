// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace RPF.Media.Tests;

/// <summary>Compares format conversion and initialization with WPF.</summary>
#if WPF_ORACLE
[TUnit.Core.Executors.STAThreadExecutor]
#endif
public sealed class FormatConvertedBitmapContractTests
{
    /// <summary>Checks conversion for common RGB layouts and cloned snapshots.</summary>
    /// <param name="name">The destination format name.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("Bgra32")]
    [Arguments("Pbgra32")]
    [Arguments("Bgr32")]
    [Arguments("Bgr24")]
    [Arguments("Rgb24")]
    public async Task ConvertsAndClones(string name)
    {
        const int Width = 4;
        const int Dpi = 96;
        const int Stride = 16;
        byte[] input = Convert.FromHexString("6496C8006496C8016496C8806496C8FF");
        PixelFormat format = name switch
        {
            "Pbgra32" => PixelFormats.Pbgra32,
            "Bgr32" => PixelFormats.Bgr32,
            "Bgr24" => PixelFormats.Bgr24,
            "Rgb24" => PixelFormats.Rgb24,
            _ => PixelFormats.Bgra32,
        };
        byte[] expected = name switch
        {
            "Pbgra32" => Convert.FromHexString("0000000000010101324B64806496C8FF"),
            "Bgr24" => Convert.FromHexString("6496C86496C86496C86496C8"),
            "Rgb24" => Convert.FromHexString("C89664C89664C89664C89664"),
            _ => input,
        };
        var source = BitmapSource.Create(Width, 1, Dpi, Dpi, PixelFormats.Bgra32, null, input, Stride);
        var bitmap = new FormatConvertedBitmap(source, format, null, 0);
        await Assert.That(bitmap.Format == format).IsTrue();
        await Assert.That(bitmap.PixelWidth).IsEqualTo(Width);
        byte[] output = new byte[expected.Length];
        bitmap.CopyPixels(output, expected.Length, 0);
        await Assert.That(output.SequenceEqual(expected)).IsTrue();
        var clone = bitmap.Clone();
        clone.CopyPixels(output, expected.Length, 0);
        await Assert.That(output.SequenceEqual(expected)).IsTrue();
    }

    /// <summary>Checks all channel and alpha combinations against WPF rounding.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PremultiplicationMatchesWpfRounding()
    {
        const int Size = 256;
        const int Channels = 4;
        const int RedOffset = 2;
        const int AlphaOffset = 3;
        const int HalfByteRange = 127;
        const int Dpi = 96;
        byte[] input = new byte[Size * Size * Channels];
        byte[] expected = new byte[input.Length];
        for (int alpha = 0; alpha < Size; alpha++)
        {
            for (int channel = 0; channel < Size; channel++)
            {
                int offset = ((alpha * Size) + channel) * Channels;
                byte converted = (byte)(((channel * alpha) + HalfByteRange) / byte.MaxValue);
                input[offset] = (byte)channel;
                input[offset + 1] = (byte)channel;
                input[offset + RedOffset] = (byte)channel;
                expected[offset] = converted;
                expected[offset + 1] = converted;
                expected[offset + RedOffset] = converted;
                input[offset + AlphaOffset] = (byte)alpha;
                expected[offset + AlphaOffset] = (byte)alpha;
            }
        }

        var source = BitmapSource.Create(Size, Size, Dpi, Dpi, PixelFormats.Bgra32, null, input, Size * Channels);
        var bitmap = new FormatConvertedBitmap(source, PixelFormats.Pbgra32, null, 0);
        byte[] actual = new byte[input.Length];
        bitmap.CopyPixels(actual, Size * Channels, 0);
        await Assert.That(actual.SequenceEqual(expected)).IsTrue();
    }

    /// <summary>Preserves even noncanonical pixels when the format does not change.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SamePremultipliedFormatPreservesBytes()
    {
        const int Width = 2;
        const int Dpi = 96;
        const int Stride = 8;
        byte[] pixels = Convert.FromHexString("6496C8000A141E01");
        var source = BitmapSource.Create(Width, 1, Dpi, Dpi, PixelFormats.Pbgra32, null, pixels, Stride);
        var bitmap = new FormatConvertedBitmap(source, PixelFormats.Pbgra32, null, 0);
        byte[] output = new byte[Stride];
        bitmap.CopyPixels(output, Stride, 0);
        await Assert.That(output.SequenceEqual(pixels)).IsTrue();
    }

    /// <summary>Checks initialization validation and default-format coercion.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task InitializationAndDefaultFormat()
    {
        const int Dpi = 96;
        const int Stride = 4;
        var source = BitmapSource.Create(1, 1, Dpi, Dpi, PixelFormats.Bgra32, null, Convert.FromHexString("010203FF"), Stride);
        var bitmap = new FormatConvertedBitmap();
        await Assert.That(bitmap.DestinationFormat == PixelFormats.Pbgra32).IsTrue();
        bitmap.BeginInit();
        bitmap.Source = source;
        bitmap.DestinationFormat = PixelFormats.Default;
        bitmap.EndInit();
        await Assert.That(bitmap.DestinationFormat == PixelFormats.Bgra32).IsTrue();
        bitmap.DestinationFormat = PixelFormats.Bgr24;
        await Assert.That(bitmap.DestinationFormat == PixelFormats.Bgra32).IsTrue();
        await Assert.That(() => bitmap.BeginInit()).Throws<InvalidOperationException>();
        await Assert.That(() => new FormatConvertedBitmap(source, PixelFormats.Bgra32, null, -1)).Throws<ArgumentException>();
        var invalid = new FormatConvertedBitmap();
        invalid.BeginInit();
        await Assert.That(() => invalid.EndInit()).Throws<InvalidOperationException>();
    }
}

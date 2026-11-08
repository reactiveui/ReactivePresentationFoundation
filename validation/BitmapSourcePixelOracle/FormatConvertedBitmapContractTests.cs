// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Security.Cryptography;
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

    /// <summary>Checks color-to-gray output, including transparent and premultiplied pixels.</summary>
    /// <param name="premultiplied">Whether input channels are premultiplied.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task Gray8ConversionMatchesWpf(bool premultiplied)
    {
        const int Width = 5;
        const int Height = 3;
        const int Dpi = 96;
        const int SourceStride = Width * 4;
        const string Fixture = "000000000000FFFF00FF00C8FF000080FFFFFF00285078FF2850788028507800010101FF7F7F7FFF808080FFFEFEFEFF0AC8640F6E2832DCDCB45A63";
        byte[] expected = Convert.FromHexString(premultiplied ? "007FDC4C0058B100017F80FEFA3BFA" : "007FDC4CFF585858017F80FEB133AA");
        var source = BitmapSource.Create(Width, Height, Dpi, Dpi, premultiplied ? PixelFormats.Pbgra32 : PixelFormats.Bgra32, null, Convert.FromHexString(Fixture), SourceStride);
        var converted = new FormatConvertedBitmap(source, PixelFormats.Gray8, null, 0);
        byte[] output = new byte[expected.Length];
        converted.CopyPixels(output, Width, 0);
        await Assert.That(output.SequenceEqual(expected)).IsTrue();
        converted.Clone().CopyPixels(output, Width, 0);
        await Assert.That(output.SequenceEqual(expected)).IsTrue();
        const int CropWidth = 3;
        const int CropHeight = 2;
        byte[] crop = new byte[CropWidth * CropHeight];
        converted.CopyPixels(new(1, 1, CropWidth, CropHeight), crop, CropWidth, 0);
        byte[] expectedCrop = Convert.FromHexString(premultiplied ? "B10001FEFA3B" : "585801FEB133");
        await Assert.That(crop.SequenceEqual(expectedCrop)).IsTrue();
    }

    /// <summary>Expands packed grayscale source samples to Gray8.</summary>
    /// <param name="name">The source pixel format.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("BlackWhite")]
    [Arguments("Gray2")]
    [Arguments("Gray4")]
    public async Task PackedGrayscaleExpandsToGray8(string name)
    {
        const int Width = 4;
        const int Dpi = 96;
        PixelFormat format = name switch
        {
            "BlackWhite" => PixelFormats.BlackWhite,
            "Gray2" => PixelFormats.Gray2,
            _ => PixelFormats.Gray4,
        };
        byte[] input = Convert.FromHexString(name switch { "BlackWhite" => "50", "Gray2" => "1B", _ => "05AF" });
        byte[] expected = Convert.FromHexString(name switch { "BlackWhite" => "00FF00FF", "Gray2" => "0055AAFF", _ => "0055AAFF" });
        var source = BitmapSource.Create(Width, 1, Dpi, Dpi, format, null, input, input.Length);
        var converted = new FormatConvertedBitmap(source, PixelFormats.Gray8, null, 0);
        byte[] output = new byte[Width];
        converted.CopyPixels(output, Width, 0);
        await Assert.That(output.SequenceEqual(expected)).IsTrue();
    }

    /// <summary>Checks premultiplied channel and alpha combinations across row shapes.</summary>
    /// <param name="width">The source width.</param>
    /// <param name="expectedHash">The WPF reference hash.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(1, "AF97DA0383AC41C9DF427D8B9912D7A096A9C1A26ADEC8CD52DC6464A8F966B8")]
    [Arguments(4, "B5518521F96373E57E35773118EDF02298BDF846C9FB3A9F5F52B2A0FF396E6D")]
    [Arguments(7, "2057424AA4A06CE644C35281036BDB2F55B5168BB6E38871B8F32C96E7734D44")]
    [Arguments(257, "B9A0D9A9DBDD370A96E3D2AE850BC85161F5BB59DB2F5200EE5C58439F420BE1")]
    public async Task Gray8PremultipliedGridMatchesWpf(int width, string expectedHash)
    {
        const int Values = 256;
        const int Channels = 4;
        const int RedOffset = 2;
        const int AlphaOffset = 3;
        const int GreenMultiplier = 73;
        const int RedMultiplier = 139;
        const int Dpi = 96;
        int height = ((Values * Values) + width - 1) / width;
        int length = width * height;
        byte[] pixels = new byte[length * Channels];
        for (int i = 0; i < length; i++)
        {
            int channel = i & byte.MaxValue;
            int offset = i * Channels;
            pixels[offset] = (byte)channel;
            pixels[offset + 1] = (byte)(channel * GreenMultiplier);
            pixels[offset + RedOffset] = (byte)(channel * RedMultiplier);
            pixels[offset + AlphaOffset] = (byte)((i / Values) & byte.MaxValue);
        }

        var source = BitmapSource.Create(width, height, Dpi, Dpi, PixelFormats.Pbgra32, null, pixels, width * Channels);
        var converted = new FormatConvertedBitmap(source, PixelFormats.Gray8, null, 0);
        byte[] output = new byte[length];
        converted.CopyPixels(output, width, 0);
        await Assert.That(Convert.ToHexString(SHA256.HashData(output))).IsEqualTo(expectedHash);
    }

    /// <summary>Checks every opaque RGB color against the WPF 10.0.13 x86/x64 reference.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task Gray8RgbCubeMatchesWpf()
    {
        Skip.Unless(Environment.GetEnvironmentVariable("RPF_WPF_GRAY8_GRID_REFERENCE") == "1", "The exhaustive WPF reference is opt-in.");
        const int Width = 4096;
        const int Height = 4096;
        const int Channels = 4;
        const int RedOffset = 2;
        const int AlphaOffset = 3;
        const int ChannelBits = 8;
        const int RedShift = ChannelBits * 2;
        const int Dpi = 96;
        const string ExpectedHash = "41F729169CECB1A2BBFCCF7E72770C30CA442A24B5ACE0862604D1A7869C843A";
        byte[] pixels = new byte[Width * Height * Channels];
        for (int i = 0; i < Width * Height; i++)
        {
            int offset = i * Channels;
            pixels[offset] = (byte)i;
            pixels[offset + 1] = (byte)(i >> ChannelBits);
            pixels[offset + RedOffset] = (byte)(i >> RedShift);
            pixels[offset + AlphaOffset] = byte.MaxValue;
        }

        var source = BitmapSource.Create(Width, Height, Dpi, Dpi, PixelFormats.Bgra32, null, pixels, Width * Channels);
        var converted = new FormatConvertedBitmap(source, PixelFormats.Gray8, null, 0);
        byte[] output = new byte[Width * Height];
        converted.CopyPixels(output, Width, 0);
        await Assert.That(Convert.ToHexString(SHA256.HashData(output))).IsEqualTo(ExpectedHash);
    }

    /// <summary>Preserves native grayscale bytes, including trailing bits and row boundaries.</summary>
    /// <param name="name">The grayscale pixel format.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("BlackWhite")]
    [Arguments("Gray2")]
    [Arguments("Gray4")]
    [Arguments("Gray8")]
    public async Task SameGrayFormatPreservesNativeRows(string name)
    {
        const int Width = 5;
        const int Height = 2;
        const int Dpi = 96;
        const int BitsPerByte = 8;
        PixelFormat format = name switch
        {
            "BlackWhite" => PixelFormats.BlackWhite,
            "Gray2" => PixelFormats.Gray2,
            "Gray4" => PixelFormats.Gray4,
            _ => PixelFormats.Gray8,
        };
        int stride = ((Width * format.BitsPerPixel) + BitsPerByte - 1) / BitsPerByte;
        byte[] pixels = Convert.FromHexString("A5D3468F7219C753E4B2")[..(stride * Height)];
        var source = BitmapSource.Create(Width, Height, Dpi, Dpi, format, null, pixels, stride);
        var converted = new FormatConvertedBitmap(source, format, null, 0);
        var output = new byte[pixels.Length];
        converted.CopyPixels(output, stride, 0);
        await Assert.That(output.SequenceEqual(pixels)).IsTrue();
        converted.Clone().CopyPixels(output, stride, 0);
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

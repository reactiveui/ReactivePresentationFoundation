// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Windows;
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

    /// <summary>Compares full-image packed grayscale conversion with WPF.</summary>
    /// <param name="name">The destination format name.</param>
    /// <param name="premultiplied">Whether the source channels are premultiplied.</param>
    /// <param name="expectedHex">The WPF reference bytes.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("BlackWhite", false, "2848E8")]
    [Arguments("Gray2", false, "1DC05440B980")]
    [Arguments("Gray4", false, "07D4F05550808FB3A0")]
    [Arguments("BlackWhite", true, "2048E8")]
    [Arguments("Gray2", true, "1D006040BDC0")]
    [Arguments("Gray4", true, "07D4005B00807FF3F0")]
    public async Task PackedGrayConversionMatchesWpf(string name, bool premultiplied, string expectedHex)
    {
        const int Width = 5;
        const int Height = 3;
        const int Dpi = 96;
        const int Channels = 4;
        const int BitsPerByte = 8;
        const string Fixture = "000000000000FFFF00FF00C8FF000080FFFFFF00285078FF2850788028507800010101FF7F7F7FFF808080FFFEFEFEFF0AC8640F6E2832DCDCB45A63";
        PixelFormat format = name switch
        {
            "BlackWhite" => PixelFormats.BlackWhite,
            "Gray2" => PixelFormats.Gray2,
            _ => PixelFormats.Gray4,
        };
        int stride = ((Width * format.BitsPerPixel) + BitsPerByte - 1) / BitsPerByte;
        var source = BitmapSource.Create(Width, Height, Dpi, Dpi, premultiplied ? PixelFormats.Pbgra32 : PixelFormats.Bgra32, null, Convert.FromHexString(Fixture), Width * Channels);
        var bitmap = new FormatConvertedBitmap(source, format, null, 0);
        var output = new byte[stride * Height];
        bitmap.CopyPixels(output, stride, 0);
        await Assert.That(Convert.ToHexString(output)).IsEqualTo(expectedHex);
        bitmap.Clone().CopyPixels(output, stride, 0);
        await Assert.That(Convert.ToHexString(output)).IsEqualTo(expectedHex);
    }

    /// <summary>Checks rectangle-dependent diffusion, alpha, offsets and destination padding.</summary>
    /// <param name="name">The packed destination format.</param>
    /// <param name="premultiplied">Whether the source is premultiplied.</param>
    /// <param name="expectedHex">The WPF result, including row padding.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("BlackWhite", false, "5DA5A5FDA5A5C5A5A5")]
    [Arguments("Gray2", false, "AAA5A5A5BBE5A5A5F025A5A5")]
    [Arguments("Gray4", false, "9A9AB5A5A5BCCCD5A5A5DF3005A5A5")]
    [Arguments("BlackWhite", true, "FDA5A5FDA5A5C5A5A5")]
    [Arguments("Gray2", true, "FFA5A5A5FBE5A5A5F025A5A5")]
    [Arguments("Gray4", true, "FFDDD5A5A5FFDDD5A5A5EF3005A5A5")]
    public async Task PackedGrayRectangleMatchesWpf(string name, bool premultiplied, string expectedHex)
    {
        const int SourceWidth = 7;
        const int SourceHeight = 5;
        const int Channels = 4;
        const int Dpi = 96;
        const int Prefix = 3;
        const int RectWidth = 5;
        const int RectHeight = 3;
        const int Padding = 2;
        const int BitsPerByte = 8;
        const int Threshold = 20;
        const int RectY = 2;
        const byte Fill = 0xA5;
        byte[] pixels = CreateDitherFixture();
        PixelFormat format = name switch { "BlackWhite" => PixelFormats.BlackWhite, "Gray2" => PixelFormats.Gray2, _ => PixelFormats.Gray4 };
        int stride = (((RectWidth * format.BitsPerPixel) + BitsPerByte - 1) / BitsPerByte) + Padding;
        var source = BitmapSource.Create(SourceWidth, SourceHeight, Dpi, Dpi, premultiplied ? PixelFormats.Pbgra32 : PixelFormats.Bgra32, null, pixels, SourceWidth * Channels);
        var bitmap = new FormatConvertedBitmap(source, format, null, Threshold);
        var rect = new Int32Rect(1, RectY, RectWidth, RectHeight);
        byte[] output = new byte[Prefix + (stride * RectHeight)];
        Array.Fill(output, Fill);
        bitmap.CopyPixels(rect, output, stride, Prefix);
        await Assert.That(Convert.ToHexString(output.AsSpan(Prefix))).IsEqualTo(expectedHex);
        await Assert.That(Convert.ToHexString(output.AsSpan(0, Prefix))).IsEqualTo("A5A5A5");

        Array.Fill(output, Fill);
        bitmap.Clone().CopyPixels(rect, output, stride, Prefix);
        await Assert.That(Convert.ToHexString(output.AsSpan(Prefix))).IsEqualTo(expectedHex);
        Array.Fill(output, Fill);
        var frozen = (FormatConvertedBitmap)bitmap.GetAsFrozen();
        frozen.CopyPixels(rect, output, stride, Prefix);
        await Assert.That(Convert.ToHexString(output.AsSpan(Prefix))).IsEqualTo(expectedHex);

        Array.Fill(output, Fill);
        nint pointer = Marshal.AllocHGlobal(output.Length);
        try
        {
            Marshal.Copy(output, 0, pointer, output.Length);
            bitmap.CopyPixels(rect, IntPtr.Add(pointer, Prefix), output.Length - Prefix, stride);
            Marshal.Copy(pointer, output, 0, output.Length);
            await Assert.That(Convert.ToHexString(output.AsSpan(Prefix))).IsEqualTo(expectedHex);
            await Assert.That(Convert.ToHexString(output.AsSpan(0, Prefix))).IsEqualTo("A5A5A5");
        }
        finally
        {
            Marshal.FreeHGlobal(pointer);
        }

        Array.Fill(output, Fill);
        bitmap.ClearValue(FormatConvertedBitmap.SourceProperty);
        bitmap.CopyPixels(rect, output, stride, Prefix);
        await Assert.That(Convert.ToHexString(output.AsSpan(Prefix))).IsEqualTo(expectedHex);
    }

    /// <summary>Preserves region-dependent diffusion through a same-format converter.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ChainedPackedGrayRetainsRectangleDiffusion()
    {
        const int Width = 7;
        const int Height = 5;
        const int Channels = 4;
        const int Dpi = 96;
        const int Threshold = 20;
        const int RectY = 2;
        const int RectWidth = 5;
        const int RectHeight = 3;
        const int Stride = 3;
        var source = BitmapSource.Create(Width, Height, Dpi, Dpi, PixelFormats.Bgra32, null, CreateDitherFixture(), Width * Channels);
        var first = new FormatConvertedBitmap(source, PixelFormats.Gray4, null, Threshold);
        var chained = new FormatConvertedBitmap(first, PixelFormats.Gray4, null, 0);
        byte[] output = new byte[Stride * RectHeight];
        chained.CopyPixels(new(1, RectY, RectWidth, RectHeight), output, Stride, 0);
        await Assert.That(Convert.ToHexString(output)).IsEqualTo("9A9AB0BCCCD0DF3000");
    }

    /// <summary>Checks rectangles beginning on an odd row with a full alpha threshold.</summary>
    /// <param name="name">The destination format.</param>
    /// <param name="premultiplied">Whether source pixels are premultiplied.</param>
    /// <param name="expectedHex">The WPF result with row padding.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("BlackWhite", false, "05A5A505A5A515A5A5")]
    [Arguments("Gray2", false, "00A5A500A5A503A5A5")]
    [Arguments("Gray4", false, "0000A5A50000A5A5000DA5A5")]
    [Arguments("BlackWhite", true, "05A5A505A5A515A5A5")]
    [Arguments("Gray2", true, "00A5A500A5A502A5A5")]
    [Arguments("Gray4", true, "0000A5A50000A5A5000DA5A5")]
    public async Task PackedGrayOddRectangleMatchesWpf(string name, bool premultiplied, string expectedHex)
    {
        const int SourceWidth = 7;
        const int SourceHeight = 5;
        const int Channels = 4;
        const int Dpi = 96;
        const int RectX = 2;
        const int RectWidth = 4;
        const int RectHeight = 3;
        const int Padding = 2;
        const int BitsPerByte = 8;
        const int Threshold = 100;
        const byte Fill = 0xA5;
        PixelFormat format = name switch { "BlackWhite" => PixelFormats.BlackWhite, "Gray2" => PixelFormats.Gray2, _ => PixelFormats.Gray4 };
        int stride = (((RectWidth * format.BitsPerPixel) + BitsPerByte - 1) / BitsPerByte) + Padding;
        var source = BitmapSource.Create(SourceWidth, SourceHeight, Dpi, Dpi, premultiplied ? PixelFormats.Pbgra32 : PixelFormats.Bgra32, null, CreateDitherFixture(), SourceWidth * Channels);
        var bitmap = new FormatConvertedBitmap(source, format, null, Threshold);
        byte[] output = new byte[stride * RectHeight];
        Array.Fill(output, Fill);
        bitmap.CopyPixels(new(RectX, 1, RectWidth, RectHeight), output, stride, 0);
        await Assert.That(Convert.ToHexString(output)).IsEqualTo(expectedHex);
    }

    /// <summary>Checks alpha threshold rounding at measured WPF transition boundaries.</summary>
    /// <param name="threshold">The first threshold producing the next alpha cutoff.</param>
    /// <param name="cutoff">The resulting alpha byte cutoff.</param>
    /// <param name="atBoundary">Whether to test the boundary or its predecessor.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(0.1960784271359444, 1, true)]
    [Arguments(0.1960784271359444, 1, false)]
    [Arguments(24.90196132659912, 64, true)]
    [Arguments(24.90196132659912, 64, false)]
    [Arguments(49.60784339904786, 127, true)]
    [Arguments(49.60784339904786, 127, false)]
    [Arguments(99.80392074584961, 255, true)]
    [Arguments(99.80392074584961, 255, false)]
    public async Task PackedGrayAlphaThresholdMatchesWpf(double threshold, int cutoff, bool atBoundary)
    {
        const int Width = 256;
        const int Dpi = 96;
        const int Channels = 4;
        const int AlphaOffset = 3;
        const int RedOffset = 2;
        const int BitsPerByte = 8;
        byte[] pixels = new byte[Width * Channels];
        for (int alpha = 0; alpha < Width; alpha++)
        {
            int offset = alpha * Channels;
            pixels[offset] = byte.MaxValue;
            pixels[offset + 1] = byte.MaxValue;
            pixels[offset + RedOffset] = byte.MaxValue;
            pixels[offset + AlphaOffset] = (byte)alpha;
        }

        var source = BitmapSource.Create(Width, 1, Dpi, Dpi, PixelFormats.Bgra32, null, pixels, Width * Channels);
        var bitmap = new FormatConvertedBitmap(source, PixelFormats.BlackWhite, null, atBoundary ? threshold : Math.BitDecrement(threshold));
        byte[] output = new byte[Width / BitsPerByte];
        bitmap.CopyPixels(output, output.Length, 0);
        byte[] expected = new byte[output.Length];
        int first = atBoundary ? cutoff : cutoff - 1;
        for (int alpha = first; alpha < Width; alpha++)
        {
            expected[alpha / BitsPerByte] |= (byte)(1 << (BitsPerByte - 1 - (alpha % BitsPerByte)));
        }

        await Assert.That(output.SequenceEqual(expected)).IsTrue();
    }

    /// <summary>Checks common and NaN thresholds across all alpha values.</summary>
    /// <param name="threshold">The threshold percentage.</param>
    /// <param name="cutoff">The first alpha value retained by WPF.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(0.0, 0)]
    [Arguments(0.01, 0)]
    [Arguments(25.0, 64)]
    [Arguments(50.0, 128)]
    [Arguments(100.0, 255)]
    [Arguments(double.NaN, 0)]
    public async Task PackedGrayAlphaThresholdCommonCases(double threshold, int cutoff)
    {
        const int Width = 256;
        const int Dpi = 96;
        const int Channels = 4;
        const int RedOffset = 2;
        const int AlphaOffset = 3;
        const int BitsPerByte = 8;
        byte[] pixels = new byte[Width * Channels];
        for (int alpha = 0; alpha < Width; alpha++)
        {
            int offset = alpha * Channels;
            pixels[offset] = byte.MaxValue;
            pixels[offset + 1] = byte.MaxValue;
            pixels[offset + RedOffset] = byte.MaxValue;
            pixels[offset + AlphaOffset] = (byte)alpha;
        }

        var source = BitmapSource.Create(Width, 1, Dpi, Dpi, PixelFormats.Bgra32, null, pixels, Width * Channels);
        var bitmap = new FormatConvertedBitmap(source, PixelFormats.BlackWhite, null, threshold);
        byte[] actual = new byte[Width / BitsPerByte];
        bitmap.CopyPixels(actual, actual.Length, 0);
        byte[] expected = new byte[actual.Length];
        for (int alpha = cutoff; alpha < Width; alpha++)
        {
            expected[alpha / BitsPerByte] |= (byte)(1 << (BitsPerByte - 1 - (alpha % BitsPerByte)));
        }

        await Assert.That(actual.SequenceEqual(expected)).IsTrue();
    }

    /// <summary>Checks diffusion across many rows against WPF reference hashes.</summary>
    /// <param name="name">The destination pixel format.</param>
    /// <param name="expectedHash">The WPF output hash.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("BlackWhite", "5A4098999C9582C291EA4B8F284DF85012685CF7335866416B6F0038D82C318E")]
    [Arguments("Gray2", "F647DB0807A1F019092216029165E5FE54E6C276D384FCAFF106CEF882D9D5ED")]
    [Arguments("Gray4", "03193177DC97C8503F2B3832BC194D38BDB56E8F99A6AD8A14878238ECE1BCA1")]
    public async Task PackedGrayDiffusionMatchesWpf(string name, string expectedHash)
    {
        const int Width = 53;
        const int Height = 47;
        const int Dpi = 96;
        const int BitsPerByte = 8;
        const int XWeight = 37;
        const int YWeight = 71;
        const int CrossWeight = 3;
        const int Bias = 19;
        byte[] input = new byte[Width * Height];
        for (int y = 0; y < Height; y++)
        {
            for (int x = 0; x < Width; x++)
            {
                input[(y * Width) + x] = unchecked((byte)((x * XWeight) + (y * YWeight) + (x * y * CrossWeight) + Bias));
            }
        }

        PixelFormat format = name switch
        {
            "BlackWhite" => PixelFormats.BlackWhite,
            "Gray2" => PixelFormats.Gray2,
            _ => PixelFormats.Gray4,
        };
        int stride = ((Width * format.BitsPerPixel) + BitsPerByte - 1) / BitsPerByte;
        var source = BitmapSource.Create(Width, Height, Dpi, Dpi, PixelFormats.Gray8, null, input, Width);
        var converted = new FormatConvertedBitmap(source, format, null, 0);
        byte[] output = new byte[stride * Height];
        converted.CopyPixels(output, stride, 0);
        await Assert.That(Convert.ToHexString(SHA256.HashData(output))).IsEqualTo(expectedHash);
    }

    /// <summary>Checks colored diffusion and alpha masking against WPF references.</summary>
    /// <param name="name">The destination format.</param>
    /// <param name="threshold">The alpha threshold.</param>
    /// <param name="expectedHash">The WPF output hash.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("BlackWhite", 0, "3EE83064EC555BAF2DAAE7CD1761595172C2BB407F810CC440451E76D01F5C11")]
    [Arguments("Gray2", 0, "7C96051E7B815FAB2AD5D12F5E8C1F155B233DBF5A501B2A0DA33E3AE6456469")]
    [Arguments("Gray4", 0, "5FC57744A0E4DB0F69DABB80363A31B8382277EF3E749C7BFAFD057E02600E6F")]
    [Arguments("BlackWhite", 50, "2282938BBEACE3C25B5B0E7AF57D4B0E0C452B358C58E2E42030EC4A7769C66D")]
    [Arguments("Gray2", 50, "C15F12F88BF7CD7A93FB74E494724F5D7009344A36BF19FE96BF9E5CAE3A850C")]
    [Arguments("Gray4", 50, "6E3AE31DE90B96D7C1EBEB2A45ACBD23CA971766C97B9B32C5027639B64882B6")]
    public async Task PackedGrayColorDiffusionMatchesWpf(string name, int threshold, string expectedHash)
    {
        const int Width = 53;
        const int Height = 47;
        const int Channels = 4;
        const int Dpi = 96;
        const int BitsPerByte = 8;
        PixelFormat format = name switch { "BlackWhite" => PixelFormats.BlackWhite, "Gray2" => PixelFormats.Gray2, _ => PixelFormats.Gray4 };
        int stride = ((Width * format.BitsPerPixel) + BitsPerByte - 1) / BitsPerByte;
        var source = BitmapSource.Create(Width, Height, Dpi, Dpi, PixelFormats.Bgra32, null, CreateColorDiffusionFixture(), Width * Channels);
        var bitmap = new FormatConvertedBitmap(source, format, null, threshold);
        byte[] output = new byte[stride * Height];
        bitmap.CopyPixels(output, stride, 0);
        await Assert.That(Convert.ToHexString(SHA256.HashData(output))).IsEqualTo(expectedHash);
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

    /// <summary>Preserves same-format indexed pixels and their source palette.</summary>
    /// <param name="bits">The indexed bits per pixel.</param>
    /// <param name="paletteKind">The requested destination palette case.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(1, "null")]
    [Arguments(1, "reversed")]
    [Arguments(1, "single")]
    [Arguments(1, "oversized")]
    [Arguments(2, "reversed")]
    [Arguments(4, "reversed")]
    [Arguments(8, "reversed")]
    public async Task SameIndexedFormatPreservesSourcePalette(int bits, string paletteKind)
    {
        const int Width = 5;
        const int Dpi = 96;
        const int TwoBits = 2;
        const int FourBits = 4;
        byte[] pixels = Convert.FromHexString(bits switch { 1 => "58", TwoBits => "1140", FourBits => "010110", _ => "0001000101" });
        PixelFormat format = bits switch { 1 => PixelFormats.Indexed1, TwoBits => PixelFormats.Indexed2, FourBits => PixelFormats.Indexed4, _ => PixelFormats.Indexed8 };
        var original = new BitmapPalette([Colors.Black, Colors.White]);
        BitmapPalette? destination = paletteKind switch
        {
            "null" => null,
            "single" => new([Colors.Red]),
            "oversized" => new([Colors.Red, Colors.Green, Colors.Blue]),
            _ => new([Colors.White, Colors.Black]),
        };
        var source = BitmapSource.Create(Width, 1, Dpi, Dpi, format, original, pixels, pixels.Length);
        var bitmap = new FormatConvertedBitmap(source, format, destination!, 0);
        await Assert.That(ReferenceEquals(bitmap.DestinationPalette, destination)).IsTrue();
        await Assert.That(bitmap.Palette!.Colors.SequenceEqual(source.Palette!.Colors)).IsTrue();
        await Assert.That(ReferenceEquals(bitmap.Palette, source.Palette)).IsFalse();
        byte[] output = new byte[pixels.Length];
        bitmap.CopyPixels(output, output.Length, 0);
        await Assert.That(output.SequenceEqual(pixels)).IsTrue();
        if (paletteKind is "null" or "oversized")
        {
            await Assert.That(() => bitmap.Clone()).Throws<InvalidOperationException>();
            await Assert.That(() => bitmap.CloneCurrentValue()).Throws<InvalidOperationException>();
        }
        else
        {
            var clone = bitmap.Clone();
            clone.CopyPixels(output, output.Length, 0);
            await Assert.That(output.SequenceEqual(pixels)).IsTrue();
            await Assert.That(ReferenceEquals(clone.DestinationPalette, destination)).IsTrue();
        }
    }

    /// <summary>EndInit validates indexed palettes even when the source format matches.</summary>
    /// <param name="missing">Whether the destination palette is absent.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task IndexedEndInitValidatesDestinationPalette(bool missing)
    {
        const int Dpi = 96;
        var sourcePalette = new BitmapPalette([Colors.Black, Colors.White]);
        var source = BitmapSource.Create(1, 1, Dpi, Dpi, PixelFormats.Indexed1, sourcePalette, new byte[1], 1);
        var bitmap = new FormatConvertedBitmap();
        bitmap.BeginInit();
        bitmap.Source = source;
        bitmap.DestinationFormat = PixelFormats.Indexed1;
        bitmap.DestinationPalette = missing ? null! : new([Colors.Red, Colors.Green, Colors.Blue]);
        await Assert.That(() => bitmap.EndInit()).Throws<InvalidOperationException>();
        await Assert.That(() => bitmap.BeginInit()).Throws<InvalidOperationException>();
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

    /// <summary>Creates the color and alpha diffusion grid.</summary>
    /// <returns>The tightly packed BGRA pixels.</returns>
    private static byte[] CreateColorDiffusionFixture()
    {
        const int Width = 53;
        const int Height = 47;
        const int Channels = 4;
        const int RedOffset = 2;
        const int AlphaOffset = 3;
        const int BlueX = 37;
        const int BlueY = 71;
        const int BlueCross = 3;
        const int BlueBias = 19;
        const int GreenX = 13;
        const int GreenY = 29;
        const int GreenCross = 7;
        const int GreenBias = 101;
        const int RedX = 97;
        const int RedY = 11;
        const int RedCross = 9;
        const int RedBias = 43;
        const int AlphaX = 61;
        const int AlphaY = 17;
        const int AlphaCross = 5;
        const int AlphaBias = 23;
        byte[] pixels = new byte[Width * Height * Channels];
        for (int y = 0; y < Height; y++)
        {
            for (int x = 0; x < Width; x++)
            {
                int offset = ((y * Width) + x) * Channels;
                pixels[offset] = unchecked((byte)((x * BlueX) + (y * BlueY) + (x * y * BlueCross) + BlueBias));
                pixels[offset + 1] = unchecked((byte)((x * GreenX) + (y * GreenY) + (x * y * GreenCross) + GreenBias));
                pixels[offset + RedOffset] = unchecked((byte)((x * RedX) + (y * RedY) + (x * y * RedCross) + RedBias));
                pixels[offset + AlphaOffset] = unchecked((byte)((x * AlphaX) + (y * AlphaY) + (x * y * AlphaCross) + AlphaBias));
            }
        }

        return pixels;
    }

    /// <summary>Creates the fixed color and alpha rectangle fixture.</summary>
    /// <returns>The tightly packed BGRA pixels.</returns>
    private static byte[] CreateDitherFixture()
    {
        const int Width = 7;
        const int Height = 5;
        const int Channels = 4;
        const int RedOffset = 2;
        const int AlphaOffset = 3;
        const int BlueBase = 17;
        const int BlueX = 31;
        const int BlueY = 19;
        const int GreenBase = 51;
        const int GreenX = 13;
        const int GreenY = 43;
        const int RedBase = 97;
        const int RedX = 47;
        const int RedY = 11;
        const int AlphaBase = 29;
        const int AlphaX = 23;
        const int AlphaY = 37;
        byte[] pixels = new byte[Width * Height * Channels];
        for (int y = 0; y < Height; y++)
        {
            for (int x = 0; x < Width; x++)
            {
                int offset = ((y * Width) + x) * Channels;
                pixels[offset] = unchecked((byte)(BlueBase + (x * BlueX) + (y * BlueY)));
                pixels[offset + 1] = unchecked((byte)(GreenBase + (x * GreenX) + (y * GreenY)));
                pixels[offset + RedOffset] = unchecked((byte)(RedBase + (x * RedX) + (y * RedY)));
                pixels[offset + AlphaOffset] = unchecked((byte)(AlphaBase + (x * AlphaX) + (y * AlphaY)));
            }
        }

        return pixels;
    }
}

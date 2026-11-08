// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace RPF.Media.Tests;

/// <summary>Checks byte-aligned raw bitmap formats against WPF.</summary>
public sealed class BitmapSourceRawFormatsTests
{
    /// <summary>Checks every Gray16 sample against the WPF grayscale projection.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task Gray16ProjectionMatchesWpfForEverySample()
    {
        const int SampleCount = 65_536;
        const int Dpi = 96;
        const int PixelSize = 4;
        const int RedOffset = 2;
        const int AlphaOffset = 3;
        byte[] samples = new byte[SampleCount * sizeof(ushort)];
        for (int value = 0; value < SampleCount; value++)
        {
            samples[value * sizeof(ushort)] = (byte)value;
            samples[(value * sizeof(ushort)) + 1] = (byte)(value >> 8);
        }

        var source = BitmapSource.Create(SampleCount, 1, Dpi, Dpi, PixelFormats.Gray16, null, samples, samples.Length);
        var converted = new FormatConvertedBitmap(source, PixelFormats.Bgra32, null, 0);
        byte[] bgra = new byte[SampleCount * PixelSize];
        converted.CopyPixels(bgra, bgra.Length, 0);
        byte[] gray = new byte[SampleCount];
        bool channelsMatch = true;
        for (int i = 0; i < SampleCount; i++)
        {
            gray[i] = bgra[i * PixelSize];
            channelsMatch &= bgra[(i * PixelSize) + 1] == gray[i] && bgra[(i * PixelSize) + RedOffset] == gray[i] && bgra[(i * PixelSize) + AlphaOffset] == byte.MaxValue;
        }

        await Assert.That(channelsMatch).IsTrue();
        await Assert.That(Convert.ToHexString(SHA256.HashData(gray))).IsEqualTo("E2400B8B6D926F549603249E02CE2DA08A60CF5AB69C1134E0A068AAB19C9A23");
        var grayBitmap = new FormatConvertedBitmap(source, PixelFormats.Gray8, null, 0);
        byte[] convertedGray = new byte[SampleCount];
        grayBitmap.CopyPixels(convertedGray, SampleCount, 0);
        await Assert.That(convertedGray.SequenceEqual(gray)).IsTrue();
    }

    /// <summary>Checks automatic palette generation from opaque Gray16 samples.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task Gray16AutomaticPaletteMatchesWpf()
    {
        const int Dpi = 96;
        const int Width = 2;
        byte[] samples = [0, 0, byte.MaxValue, byte.MaxValue];
        var source = BitmapSource.Create(Width, 1, Dpi, Dpi, PixelFormats.Gray16, null, samples, samples.Length);
        var indexed = new FormatConvertedBitmap(source, PixelFormats.Indexed4, null!, 0);
        byte[] pixels = new byte[1];
        indexed.CopyPixels(pixels, 1, 0);
        await Assert.That(indexed.Palette!.Colors.SequenceEqual(new[] { Colors.Black, Colors.White })).IsTrue();
        await Assert.That(pixels[0]).IsEqualTo((byte)1);
    }

    /// <summary>Copies wide formats without changing native samples or retaining an unused palette.</summary>
    /// <param name="name">The source and destination format.</param>
    /// <param name="withPalette">Whether an unused destination palette is supplied.</param>
    /// <param name="threshold">The alpha threshold.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("Gray16", false, 0.0)]
    [Arguments("Gray16", true, 100.0)]
    [Arguments("Rgb48", false, 50.0)]
    [Arguments("Rgb48", true, 100.0)]
    [Arguments("Rgba64", false, 0.0)]
    [Arguments("Rgba64", true, 50.0)]
    public async Task WideIdentityRetainsNativePixels(string name, bool withPalette, double threshold)
    {
        const int Width = 2;
        const int Dpi = 96;
        const int BitsPerByte = 8;
        const int SampleStep = 17;
        PixelFormat format = Parse(name);
        byte[] pixels = new byte[Width * (format.BitsPerPixel / BitsPerByte)];
        for (int i = 0; i < pixels.Length; i++)
        {
            pixels[i] = (byte)((i * SampleStep) + 1);
        }

        var source = BitmapSource.Create(Width, 1, Dpi, Dpi, format, null, pixels, pixels.Length);
        BitmapPalette? palette = withPalette ? new BitmapPalette([Colors.Red, Colors.Blue]) : null;
        var bitmap = new FormatConvertedBitmap(source, format, palette, threshold);
        byte[] actual = new byte[pixels.Length];
        bitmap.CopyPixels(actual, actual.Length, 0);
        await Assert.That(bitmap.Format).IsEqualTo(format);
        await Assert.That(bitmap.Palette).IsNull();
        await Assert.That(actual.SequenceEqual(pixels)).IsTrue();
    }

    /// <summary>Checks that native bytes survive padded creation, cropping and cloning.</summary>
    /// <param name="name">The WPF format name.</param>
    /// <param name="pixelBytes">The number of bytes per pixel.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("Bgr24", 3)]
    [Arguments("Rgb24", 3)]
    [Arguments("Bgr32", 4)]
    [Arguments("Pbgra32", 4)]
    [Arguments("Gray8", 1)]
    [Arguments("Gray16", 2)]
    [Arguments("Rgb48", 6)]
    [Arguments("Rgba64", 8)]
    public async Task NativePixelsPreserveFormatAndBytes(string name, int pixelBytes)
    {
        const int Width = 2;
        const int Height = 2;
        const int Dpi = 96;
        const byte Marker = 0xA5;
        int rowBytes = Width * pixelBytes;
        int stride = rowBytes + 1;
        byte[] input = new byte[stride + rowBytes];
        for (int index = 0; index < input.Length; index++)
        {
            input[index] = (byte)(index + 1);
        }

        var original = (byte[])input.Clone();
        var format = Parse(name);
        var bitmap = BitmapSource.Create(Width, Height, Dpi, Dpi, format, null, input, stride);
        input[0] = 0;
        var clone = bitmap.Clone();
        byte[] output = new byte[(pixelBytes * Height) + 1];
        Array.Fill(output, Marker);
        clone.CopyPixels(new(1, 0, 1, Height), output, pixelBytes, 1);
        byte[] expected = new byte[output.Length];
        expected[0] = Marker;
        Array.Copy(original, pixelBytes, expected, 1, pixelBytes);
        Array.Copy(original, stride + pixelBytes, expected, 1 + pixelBytes, pixelBytes);
        await Assert.That(clone.Format).IsEqualTo(format);
        await Assert.That(clone.Palette).IsNull();
        await Assert.That(output.SequenceEqual(expected)).IsTrue();
    }

    /// <summary>Checks the unmanaged creation and copy overloads for each format.</summary>
    /// <param name="name">The WPF format name.</param>
    /// <param name="pixelBytes">The number of bytes per pixel.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("Bgr24", 3)]
    [Arguments("Rgb24", 3)]
    [Arguments("Bgr32", 4)]
    [Arguments("Pbgra32", 4)]
    [Arguments("Gray8", 1)]
    [Arguments("Gray16", 2)]
    [Arguments("Rgb48", 6)]
    [Arguments("Rgba64", 8)]
    public async Task UnmanagedBuffersPreserveNativeBytes(string name, int pixelBytes)
    {
        const int Dpi = 96;
        const byte Sample = 37;
        byte[] input = new byte[pixelBytes];
        Array.Fill(input, Sample);
        IntPtr buffer = Marshal.AllocHGlobal(pixelBytes);
        try
        {
            Marshal.Copy(input, 0, buffer, pixelBytes);
            var bitmap = BitmapSource.Create(1, 1, Dpi, Dpi, Parse(name), null, buffer, pixelBytes, pixelBytes);
            Marshal.WriteByte(buffer, 0);
            bitmap.CopyPixels(System.Windows.Int32Rect.Empty, buffer, pixelBytes, pixelBytes);
            byte[] output = new byte[pixelBytes];
            Marshal.Copy(buffer, output, 0, pixelBytes);
            await Assert.That(output.SequenceEqual(input)).IsTrue();
        }
        finally
        {
            Marshal.FreeHGlobal(buffer);
        }
    }

    /// <summary>Checks WPF's sixteen-bit RGB projection and automatic indexed palettes.</summary>
    /// <param name="alpha">Whether the source includes sixteen-bit alpha.</param>
    /// <param name="threshold">The alpha threshold.</param>
    /// <param name="expectedPixels">The expected indexed byte.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false, 0.0, "01")]
    [Arguments(false, 50.0, "01")]
    [Arguments(true, 0.0, "01")]
    [Arguments(true, 50.0, "02")]
    public async Task SixteenBitRgbProjectionMatchesWpf(bool alpha, double threshold, string expectedPixels)
    {
        const int Width = 2;
        const int Dpi = 96;
        const int BgraStride = 8;
        const byte Red = 0x12;
        const byte Green = 0x56;
        const byte Blue = 0x9A;
        const byte Blue2 = 0x80;
        byte[] pixels = Convert.FromHexString(alpha ? "34127856BC9A0180FFFF000000800000" : "34127856BC9AFFFF00000080");
        var source = BitmapSource.Create(Width, 1, Dpi, Dpi, alpha ? PixelFormats.Rgba64 : PixelFormats.Rgb48, null, pixels, pixels.Length);
        var bgra = new FormatConvertedBitmap(source, PixelFormats.Bgra32, null!, 0);
        byte[] actual = new byte[BgraStride];
        bgra.CopyPixels(actual, BgraStride, 0);
        await Assert.That(Convert.ToHexString(actual)).IsEqualTo(alpha ? "9A5612808000FF00" : "9A5612FF8000FFFF");
        var indexed = new FormatConvertedBitmap(source, PixelFormats.Indexed4, null!, threshold);
        Color first = Color.FromRgb(Red, Green, Blue);
        Color second = Color.FromRgb(byte.MaxValue, 0, Blue2);
        Color[] expected = alpha && threshold > 0 ? [first, second, Color.FromArgb(0, 0, 0, 0)] : [first, second];
        await Assert.That(indexed.Palette!.Colors.SequenceEqual(expected)).IsTrue();
        byte[] packed = new byte[1];
        indexed.CopyPixels(packed, 1, 0);
        await Assert.That(Convert.ToHexString(packed)).IsEqualTo(expectedPixels);
    }

    /// <summary>Maps fixture names to WPF pixel formats.</summary>
    /// <param name="name">The format name.</param>
    /// <returns>The WPF format.</returns>
    private static PixelFormat Parse(string name) => name switch
    {
        "Bgr24" => PixelFormats.Bgr24,
        "Rgb24" => PixelFormats.Rgb24,
        "Bgr32" => PixelFormats.Bgr32,
        "Pbgra32" => PixelFormats.Pbgra32,
        "Gray8" => PixelFormats.Gray8,
        "Gray16" => PixelFormats.Gray16,
        "Rgb48" => PixelFormats.Rgb48,
        "Rgba64" => PixelFormats.Rgba64,
        _ => throw new ArgumentOutOfRangeException(nameof(name)),
    };
}

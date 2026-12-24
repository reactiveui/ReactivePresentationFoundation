// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;
using System.Globalization;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace RPF.Media.Tests;

/// <summary>Tests conversion between every pair of pixel formats against values computed from the documented formulas.</summary>
public sealed class FormatConvertedBitmapMatrixTests
{
    /// <summary>The width of the matrix bitmaps.</summary>
    private const int Width = 4;

    /// <summary>The height of the matrix bitmaps.</summary>
    private const int Height = 2;

    /// <summary>The width of the two pixel images.</summary>
    private const int Pair = 2;

    /// <summary>The offset of red in a BGRA pixel.</summary>
    private const int RedOffset = 2;

    /// <summary>The offset of alpha in a BGRA pixel.</summary>
    private const int AlphaOffset = 3;

    /// <summary>The number of grays in a ramp image.</summary>
    private const int RampLength = 256;

    /// <summary>The linear segment slope of the sRGB transfer function.</summary>
    private const double Slope = 12.92;

    /// <summary>The offset of the sRGB transfer function.</summary>
    private const double Offset = 0.055;

    /// <summary>The scale of the sRGB transfer function.</summary>
    private const double Scale = 1.055;

    /// <summary>The exponent of the sRGB transfer function.</summary>
    private const double Exponent = 2.4;

    /// <summary>The sRGB decode threshold.</summary>
    private const double DecodeThreshold = 0.04045;

    /// <summary>The sRGB encode threshold.</summary>
    private const double EncodeThreshold = 0.0031308;

    /// <summary>The largest 8-bit sample.</summary>
    private const double ByteMax = 255;

    /// <summary>The largest 16-bit sample.</summary>
    private const double WordMax = 65_535;

    /// <summary>The tolerance of float comparisons.</summary>
    private const float FloatTolerance = 1e-5F;

    /// <summary>The bytes of the base image, four BGRA pixels per row.</summary>
    private const string BasePixels = "0 0 0 255 255 255 255 255 30 20 10 255 200 100 50 255 0 0 255 128 0 255 0 255 255 0 0 255 90 90 90 255";

    /// <summary>The bytes per float.</summary>
    private const int FloatBytes = sizeof(float);

    /// <summary>The bits that remain after a two-bit index.</summary>
    private const int IndexShift = 6;

    /// <summary>Gets one argument set per format name.</summary>
    /// <returns>The names.</returns>
    public static IEnumerable<string> Names() => PixelFormatTestData.AllNames();

    /// <summary>Converts between every pair of formats; the result has the destination format and the source size.</summary>
    /// <param name="sourceName">The source format name.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [MethodDataSource(nameof(Names))]
    public async Task EverySourceConvertsToEveryDestination(string sourceName)
    {
        PixelFormat sourceFormat = PixelFormatTestData.Format(sourceName);
        BitmapSource source = PixelFormatTestData.Convert(CreateBase(), sourceFormat);
        await Assert.That(source.Format == sourceFormat).IsTrue();
        foreach (string destinationName in PixelFormatTestData.AllNames())
        {
            PixelFormat destination = PixelFormatTestData.Format(destinationName);
            var converted = PixelFormatTestData.Convert(source, destination);
            await Assert.That(converted.Format == destination).IsTrue();
            await Assert.That(converted.PixelWidth).IsEqualTo(Width);
            await Assert.That(converted.PixelHeight).IsEqualTo(Height);
            await Assert.That(PixelFormatTestData.Copy(converted).Length).IsEqualTo(PixelFormatTestData.RowBytes(destination, Width) * Height);
        }
    }

    /// <summary>A Bgra32 to Rgba128Float conversion applies the sRGB transfer function to colour and not to alpha.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EightBitToFloatDecodesSrgb()
    {
        const string Pixel = "30 20 10 128";
        byte[] bgra = PixelFormatTestData.Bytes(Pixel);
        byte[] bytes = PixelFormatTestData.ConvertBytes(PixelFormatTestData.One(PixelFormats.Bgra32, bgra), PixelFormats.Rgba128Float);
        await Assert.That(ReadFloat(bytes, 0)).IsEqualTo((float)ToLinear(bgra[2])).Within(FloatTolerance);
        await Assert.That(ReadFloat(bytes, 1)).IsEqualTo((float)ToLinear(bgra[1])).Within(FloatTolerance);
        await Assert.That(ReadFloat(bytes, RedOffset)).IsEqualTo((float)ToLinear(bgra[0])).Within(FloatTolerance);
        await Assert.That(ReadFloat(bytes, AlphaOffset)).IsEqualTo((float)(bgra[AlphaOffset] / ByteMax)).Within(FloatTolerance);
    }

    /// <summary>The premultiplied float format stores linear colour multiplied by alpha.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PremultipliedFloatScalesLinearColourByAlpha()
    {
        byte[] bgra = PixelFormatTestData.Bytes("200 200 200 128");
        byte[] bytes = PixelFormatTestData.ConvertBytes(PixelFormatTestData.One(PixelFormats.Bgra32, bgra), PixelFormats.Prgba128Float);
        await Assert.That(ReadFloat(bytes, 0)).IsEqualTo((float)(ToLinear(bgra[0]) * bgra[AlphaOffset] / ByteMax)).Within(FloatTolerance);
        await Assert.That(ReadFloat(bytes, AlphaOffset)).IsEqualTo((float)(bgra[AlphaOffset] / ByteMax)).Within(FloatTolerance);
    }

    /// <summary>Gray32Float holds linear luminance and returns to the same gray after encoding.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task GrayFloatIsLinearLuminance()
    {
        const string Gray = "128 128 128 255";
        BitmapSource source = PixelFormatTestData.One(PixelFormats.Bgra32, PixelFormatTestData.Bytes(Gray));
        var gray = PixelFormatTestData.Convert(source, PixelFormats.Gray32Float);
        await Assert.That(ReadFloat(PixelFormatTestData.Copy(gray), 0)).IsEqualTo((float)ToLinear(PixelFormatTestData.Bytes(Gray)[0])).Within(FloatTolerance);
        await Assert.That(PixelFormatTestData.Matches(PixelFormatTestData.ConvertBytes(gray, PixelFormats.Bgra32), Gray)).IsTrue();
    }

    /// <summary>Every 8-bit gray survives conversion to the float intermediate and back, and to each wide format and back.</summary>
    /// <param name="wideName">The intermediate format name.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("Rgba128Float")]
    [Arguments("Rgb128Float")]
    [Arguments("Prgba128Float")]
    [Arguments("Rgba64")]
    [Arguments("Rgb48")]
    [Arguments("Prgba64")]
    [Arguments("Gray32Float")]
    [Arguments("Gray16")]
    public async Task EightBitRampRoundTripsThroughWideFormats(string wideName)
    {
        byte[] ramp = new byte[RampLength * sizeof(int)];
        for (int i = 0; i < RampLength; i++)
        {
            ramp[i * sizeof(int)] = (byte)i;
            ramp[(i * sizeof(int)) + 1] = (byte)i;
            ramp[(i * sizeof(int)) + RedOffset] = (byte)i;
            ramp[(i * sizeof(int)) + AlphaOffset] = byte.MaxValue;
        }

        var source = PixelFormatTestData.Create(PixelFormats.Bgra32, (RampLength, 1), ramp);
        var wide = PixelFormatTestData.Convert(source, PixelFormatTestData.Format(wideName));
        byte[] back = PixelFormatTestData.ConvertBytes(wide, PixelFormats.Bgra32);
        await Assert.That(back.SequenceEqual(ramp)).IsTrue();
    }

    /// <summary>Translucent pixels return from premultiplied wide formats within one level.</summary>
    /// <param name="wideName">The premultiplied format name.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("Prgba64")]
    [Arguments("Prgba128Float")]
    public async Task PremultipliedWideFormatsKeepTranslucentColour(string wideName)
    {
        byte[] pixels = PixelFormatTestData.Bytes("10 120 250 64 200 150 100 200");
        var source = PixelFormatTestData.Create(PixelFormats.Bgra32, (Pair, 1), pixels);
        var wide = PixelFormatTestData.Convert(source, PixelFormatTestData.Format(wideName));
        byte[] back = PixelFormatTestData.ConvertBytes(wide, PixelFormats.Bgra32);
        for (int i = 0; i < pixels.Length; i++)
        {
            await Assert.That((int)back[i]).IsEqualTo(pixels[i]).Within(1);
        }
    }

    /// <summary>WIC retains high bits for 15 and 16 bit colour and rounds the 30 bit destination.</summary>
    /// <param name="name">The destination format name.</param>
    /// <param name="expected">The expected destination bytes.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("Bgr565", "38 203")]
    [Arguments("Bgr555", "134 101")]
    [Arguments("Bgr101010", "201 68 38 50")]
    public async Task PackedDestinationsUseFormatQuantization(string name, string expected)
    {
        BitmapSource source = PixelFormatTestData.One(PixelFormats.Bgra32, PixelFormatTestData.Bytes("50 100 200 255"));
        await Assert.That(PixelFormatTestData.Matches(PixelFormatTestData.ConvertBytes(source, PixelFormatTestData.Format(name)), expected)).IsTrue();
    }

    /// <summary>CMYK conversion uses WIC on Windows and the portable formula elsewhere.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CmykMatchesPlatformConversion()
    {
        var rgb = PixelFormatTestData.One(PixelFormats.Bgra32, PixelFormatTestData.Bytes("0 51 204 255"));
        await Assert.That(PixelFormatTestData.Matches(PixelFormatTestData.ConvertBytes(rgb, PixelFormats.Cmyk32), OperatingSystem.IsWindows() ? "14 243 249 12" : "0 191 255 51")).IsTrue();
        var source = PixelFormatTestData.One(PixelFormats.Cmyk32, PixelFormatTestData.Bytes("0 191 255 51"));
        await Assert.That(PixelFormatTestData.Matches(PixelFormatTestData.ConvertBytes(source, PixelFormats.Bgra32), OperatingSystem.IsWindows() ? "41 84 188 255" : "0 51 204 255")).IsTrue();
    }

    /// <summary>Gray16 holds the encoded gray level and white is full scale.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task Gray16HoldsEncodedLuminance()
    {
        const int Gray = 128;
        var source = PixelFormatTestData.Create(PixelFormats.Bgra32, (Pair, 1), PixelFormatTestData.Bytes("128 128 128 255 255 255 255 255"));
        byte[] bytes = PixelFormatTestData.ConvertBytes(source, PixelFormats.Gray16);
        await Assert.That((int)BinaryPrimitives.ReadUInt16LittleEndian(bytes)).IsEqualTo((int)Math.Round(Gray / ByteMax * WordMax)).Within(1);
        await Assert.That((int)BinaryPrimitives.ReadUInt16LittleEndian(bytes.AsSpan(sizeof(ushort)))).IsEqualTo(ushort.MaxValue);
    }

    /// <summary>Rec. 709 luminance of linear colour converts colour to gray.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ColourToGrayUsesLinearLuminance()
    {
        const double RedWeight = 0.2126;
        const double GreenWeight = 0.7152;
        const double BlueWeight = 0.0722;
        byte[] bgra = PixelFormatTestData.Bytes("50 100 200 255");
        var source = PixelFormatTestData.One(PixelFormats.Bgra32, bgra);
        double luminance = (RedWeight * ToLinear(bgra[2])) + (GreenWeight * ToLinear(bgra[1])) + (BlueWeight * ToLinear(bgra[0]));
        byte[] bytes = PixelFormatTestData.ConvertBytes(source, PixelFormats.Gray16);
        await Assert.That((int)BinaryPrimitives.ReadUInt16LittleEndian(bytes)).IsEqualTo((int)Math.Round(Encode(luminance) * WordMax)).Within(1);
        byte[] linear = PixelFormatTestData.ConvertBytes(source, PixelFormats.Gray32Float);
        await Assert.That(ReadFloat(linear, 0)).IsEqualTo((float)luminance).Within(FloatTolerance);
    }

    /// <summary>A float source keeps its precision when it becomes 16-bit RGB.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FloatToWideRgbEncodesWithoutLosingPrecision()
    {
        const double Value = 0.25;
        var source = PixelFormatTestData.One(PixelFormats.Rgba128Float, Floats("0.25 1 0 1"));
        byte[] bytes = PixelFormatTestData.ConvertBytes(source, PixelFormats.Rgba64);
        await Assert.That((int)BinaryPrimitives.ReadUInt16LittleEndian(bytes)).IsEqualTo((int)Math.Round(Encode(Value) * WordMax)).Within(1);
        await Assert.That((int)BinaryPrimitives.ReadUInt16LittleEndian(bytes.AsSpan(sizeof(ushort)))).IsEqualTo(ushort.MaxValue);
        await Assert.That((int)BinaryPrimitives.ReadUInt16LittleEndian(bytes.AsSpan(sizeof(ushort) * Pair))).IsEqualTo(0);
    }

    /// <summary>A wide source maps to the nearest entry of a fixed palette.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FloatSourceMapsToTheNearestFixedPaletteEntry()
    {
        const int Blue = 3;
        BitmapPalette palette = new([Colors.Black, Colors.Red, Colors.Lime, Colors.Blue]);
        var source = PixelFormatTestData.One(PixelFormats.Rgba128Float, Floats("0 0 1 1"));
        var indexed = new FormatConvertedBitmap(source, PixelFormats.Indexed2, palette, 0);
        await Assert.That(PixelFormatTestData.Copy(indexed)[0] >> IndexShift).IsEqualTo(Blue);
        await Assert.That(indexed.Palette!.Colors.Count).IsEqualTo(palette.Colors.Count);
    }

    /// <summary>A transparent pixel selects the transparent palette entry when the alpha threshold asks for it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TransparentWideSourceUsesTheTransparentEntry()
    {
        const double Threshold = 50;
        var source = PixelFormatTestData.One(PixelFormats.Prgba64, new byte[sizeof(ushort) * Width]);
        var indexed = new FormatConvertedBitmap(source, PixelFormats.Indexed8, BitmapPalettes.Halftone27Transparent, Threshold);
        int transparent = 0;
        while (indexed.Palette!.Colors[transparent].A != 0)
        {
            transparent++;
        }

        await Assert.That((int)PixelFormatTestData.Copy(indexed)[0]).IsEqualTo(transparent);
    }

    /// <summary>An invalid alpha threshold is rejected.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task InvalidDestinationsAreRejected()
    {
        BitmapSource source = CreateBase();
        await Assert.That(() => new FormatConvertedBitmap(source, PixelFormats.Bgr565, null, -1)).Throws<ArgumentException>();
    }

    /// <summary>Converts a stored 8-bit value to linear light with the sRGB transfer function.</summary>
    /// <param name="value">The 8-bit value.</param>
    /// <returns>The linear value.</returns>
    private static double ToLinear(double value)
    {
        double v = value / ByteMax;
        return v <= DecodeThreshold ? v / Slope : Math.Pow((v + Offset) / Scale, Exponent);
    }

    /// <summary>Converts linear light to the sRGB-encoded value from zero to one.</summary>
    /// <param name="linear">The linear value.</param>
    /// <returns>The encoded value.</returns>
    private static double Encode(double linear) => linear <= EncodeThreshold ? linear * Slope : (Scale * Math.Pow(linear, 1 / Exponent)) - Offset;

    /// <summary>Creates the bitmap of BGRA pixels used as the source of the matrix.</summary>
    /// <returns>The bitmap.</returns>
    private static BitmapSource CreateBase() => PixelFormatTestData.Create(PixelFormats.Bgra32, (Width, Height), PixelFormatTestData.Bytes(BasePixels));

    /// <summary>Builds the bytes of floats from space separated values.</summary>
    /// <param name="values">The values.</param>
    /// <returns>The bytes.</returns>
    private static byte[] Floats(string values)
    {
        string[] parts = values.Split(' ');
        byte[] bytes = new byte[parts.Length * FloatBytes];
        for (int i = 0; i < parts.Length; i++)
        {
            BinaryPrimitives.WriteSingleLittleEndian(bytes.AsSpan(i * FloatBytes), float.Parse(parts[i], CultureInfo.InvariantCulture));
        }

        return bytes;
    }

    /// <summary>Reads a little-endian float from a copied pixel buffer.</summary>
    /// <param name="bytes">The buffer.</param>
    /// <param name="index">The float index.</param>
    /// <returns>The value.</returns>
    private static float ReadFloat(byte[] bytes, int index) => BinaryPrimitives.ReadSingleLittleEndian(bytes.AsSpan(index * FloatBytes));
}

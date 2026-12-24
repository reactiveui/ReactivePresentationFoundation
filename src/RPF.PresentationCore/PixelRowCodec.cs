// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;

namespace System.Windows.Media.Imaging;

/// <summary>Converts rows of any pixel format through a straight-alpha RGBA float intermediate.</summary>
/// <remarks>
/// Integer formats are carried in the sRGB-encoded domain and floating-point formats in the linear scRGB domain.
/// A float32 lane holds every 8-bit and 16-bit sample exactly, so the intermediate is lossless for all integer formats.
/// </remarks>
internal static partial class PixelRowCodec
{
    /// <summary>The number of float lanes per pixel in the intermediate.</summary>
    internal const int Lanes = 4;

    /// <summary>The number of bits in a byte.</summary>
    private const int BitsPerByte = 8;

    /// <summary>The number of table entries, one per built-in format identifier.</summary>
    private const int FormatCount = 29;

    /// <summary>The largest value of an 8-bit sample.</summary>
    private const float ByteMax = 255F;

    /// <summary>The largest value of a 16-bit sample.</summary>
    private const float WordMax = 65_535F;

    /// <summary>Half, used to round to nearest.</summary>
    private const float Half = 0.5F;

    /// <summary>The sRGB linear segment slope.</summary>
    private const float SrgbSlope = 12.92F;

    /// <summary>The sRGB decode threshold.</summary>
    private const float SrgbDecodeThreshold = 0.04045F;

    /// <summary>The sRGB encode threshold.</summary>
    private const float SrgbEncodeThreshold = 0.0031308F;

    /// <summary>The sRGB offset.</summary>
    private const float SrgbOffset = 0.055F;

    /// <summary>The sRGB scale.</summary>
    private const float SrgbScale = 1.055F;

    /// <summary>The sRGB exponent.</summary>
    private const float SrgbExponent = 2.4F;

    /// <summary>The Rec. 709 red luminance weight.</summary>
    private const float RedWeight = 0.2126F;

    /// <summary>The Rec. 709 green luminance weight.</summary>
    private const float GreenWeight = 0.7152F;

    /// <summary>The Rec. 709 blue luminance weight.</summary>
    private const float BlueWeight = 0.0722F;

    /// <summary>The reader for each built-in format identifier.</summary>
    private static readonly RowReader?[] s_readers = CreateReaders();

    /// <summary>The writer for each built-in format identifier.</summary>
    private static readonly RowWriter?[] s_writers = CreateWriters();

    /// <summary>Reads one row into straight-alpha RGBA lanes in the format's own domain.</summary>
    /// <param name="row">The packed source row.</param>
    /// <param name="rgba">The destination lanes, four per pixel.</param>
    /// <param name="palette">The ARGB palette for indexed rows, otherwise null.</param>
    private delegate void RowReader(ReadOnlySpan<byte> row, Span<float> rgba, uint[]? palette);

    /// <summary>Writes straight-alpha RGBA lanes in the format's own domain into one row.</summary>
    /// <param name="rgba">The source lanes, four per pixel.</param>
    /// <param name="row">The packed destination row.</param>
    private delegate void RowWriter(ReadOnlySpan<float> rgba, Span<byte> row);

    /// <summary>Gets whether the codec can read rows of the format.</summary>
    /// <param name="format">The pixel format.</param>
    /// <returns>True when rows can be read.</returns>
    internal static bool CanRead(PixelFormat format) => (int)format.Id < FormatCount && s_readers[(int)format.Id] is not null;

    /// <summary>Gets whether the codec can write rows of the format.</summary>
    /// <param name="format">The pixel format.</param>
    /// <returns>True when rows can be written.</returns>
    internal static bool CanWrite(PixelFormat format) => (int)format.Id < FormatCount && s_writers[(int)format.Id] is not null;

    /// <summary>Gets whether samples of the format are linear scRGB floating point values.</summary>
    /// <param name="format">The pixel format.</param>
    /// <returns>True for the floating-point formats.</returns>
    internal static bool IsLinear(PixelFormat format) =>
        format.Id is PixelFormatId.Gray32Float or PixelFormatId.Rgb128Float or PixelFormatId.Rgba128Float or PixelFormatId.Prgba128Float;

    /// <summary>Gets whether the format carries an alpha channel.</summary>
    /// <param name="format">The pixel format.</param>
    /// <returns>True when the format has alpha.</returns>
    internal static bool HasAlpha(PixelFormat format) =>
        format.Id is PixelFormatId.Bgra32 or PixelFormatId.Pbgra32 or PixelFormatId.Rgba64 or PixelFormatId.Prgba64 or PixelFormatId.Rgba128Float or PixelFormatId.Prgba128Float;

    /// <summary>Gets the packed byte length of one row.</summary>
    /// <param name="width">The width in pixels.</param>
    /// <param name="format">The pixel format.</param>
    /// <returns>The row length in bytes.</returns>
    internal static int RowBytes(int width, PixelFormat format) => checked((int)((((long)width * format.BitsPerPixel) + BitsPerByte - 1) / BitsPerByte));

    /// <summary>Reads one row.</summary>
    /// <param name="format">The row format.</param>
    /// <param name="row">The packed source row.</param>
    /// <param name="rgba">The destination lanes.</param>
    /// <param name="palette">The ARGB palette for indexed formats.</param>
    internal static void Read(PixelFormat format, ReadOnlySpan<byte> row, Span<float> rgba, uint[]? palette) =>
        (s_readers[(int)format.Id] ?? throw new NotSupportedException("Pixel format not supported.")).Invoke(row, rgba, palette);

    /// <summary>Writes one row.</summary>
    /// <param name="format">The row format.</param>
    /// <param name="rgba">The source lanes.</param>
    /// <param name="row">The packed destination row.</param>
    internal static void Write(PixelFormat format, ReadOnlySpan<float> rgba, Span<byte> row) =>
        (s_writers[(int)format.Id] ?? throw new NotSupportedException("Pixel format not supported.")).Invoke(rgba, row);

    /// <summary>Converts tightly packed rows from one format to another.</summary>
    /// <param name="source">The packed source pixels.</param>
    /// <param name="from">The source format.</param>
    /// <param name="to">The destination format.</param>
    /// <param name="size">The width and height in pixels.</param>
    /// <param name="palette">The ARGB palette for an indexed source.</param>
    /// <returns>The packed destination pixels.</returns>
    internal static byte[] Convert(byte[] source, PixelFormat from, PixelFormat to, (int Width, int Height) size, uint[]? palette)
    {
        if (TryConvertBgra32Packed16(source, from, to, size, out byte[] packed))
        {
            return packed;
        }

        if (from == PixelFormats.Bgra32 && to == PixelFormats.Gray16)
        {
            return GrayBitmapConversion.ToGray16(source, checked(size.Width * size.Height));
        }

        int sourceRow = RowBytes(size.Width, from);
        int destinationRow = RowBytes(size.Width, to);
        byte[] result = new byte[checked(destinationRow * size.Height)];
        float[] lanes = new float[checked(size.Width * Lanes)];
        bool decode = IsLinear(from) && !IsLinear(to);
        bool encode = !IsLinear(from) && IsLinear(to);
        for (int y = 0; y < size.Height; y++)
        {
            Read(from, source.AsSpan(y * sourceRow, sourceRow), lanes, palette);
            if (decode)
            {
                ToEncoded(lanes);
            }
            else if (encode)
            {
                ToLinear(lanes);
            }

            Write(to, lanes, result.AsSpan(y * destinationRow, destinationRow));
        }

        return result;
    }

    /// <summary>Applies the sRGB transfer function to the colour lanes in place.</summary>
    /// <param name="rgba">The lanes to convert from encoded to linear.</param>
    internal static void ToLinear(Span<float> rgba)
    {
        for (int index = 0; index < rgba.Length; index += Lanes)
        {
            rgba[index] = Decode(rgba[index]);
            rgba[index + SecondOffset] = Decode(rgba[index + SecondOffset]);
            rgba[index + ThirdOffset] = Decode(rgba[index + ThirdOffset]);
        }
    }

    /// <summary>Applies the inverse sRGB transfer function to the colour lanes in place.</summary>
    /// <param name="rgba">The lanes to convert from linear to encoded.</param>
    internal static void ToEncoded(Span<float> rgba)
    {
        for (int index = 0; index < rgba.Length; index += Lanes)
        {
            rgba[index] = Encode(rgba[index]);
            rgba[index + SecondOffset] = Encode(rgba[index + SecondOffset]);
            rgba[index + ThirdOffset] = Encode(rgba[index + ThirdOffset]);
        }
    }

    /// <summary>Converts an sRGB-encoded value to linear light.</summary>
    /// <param name="value">The encoded value.</param>
    /// <returns>The linear value, clamped to zero to one.</returns>
    internal static float Decode(float value)
    {
        float v = Clamp01(value);
        return v <= SrgbDecodeThreshold ? v / SrgbSlope : MathF.Pow((v + SrgbOffset) / SrgbScale, SrgbExponent);
    }

    /// <summary>Converts a linear light value to the sRGB-encoded value.</summary>
    /// <param name="value">The linear value.</param>
    /// <returns>The encoded value, clamped to zero to one.</returns>
    internal static float Encode(float value)
    {
        float v = Clamp01(value);
        return v <= SrgbEncodeThreshold ? v * SrgbSlope : (SrgbScale * MathF.Pow(v, 1F / SrgbExponent)) - SrgbOffset;
    }

    /// <summary>Clamps to zero to one, mapping NaN to zero.</summary>
    /// <param name="value">The value.</param>
    /// <returns>The clamped value.</returns>
    internal static float Clamp01(float value) => value > 0F ? Math.Min(value, 1F) : 0F;

    /// <summary>Gets the reciprocal of a positive alpha, or zero for a transparent pixel.</summary>
    /// <param name="alpha">The alpha.</param>
    /// <returns>One over alpha, or zero.</returns>
    private static float Reciprocal(float alpha) => alpha > 0F ? 1F / alpha : 0F;

    /// <summary>Quantizes a zero-to-one value to an integer sample.</summary>
    /// <param name="value">The value.</param>
    /// <param name="maximum">The largest sample.</param>
    /// <returns>The nearest integer sample.</returns>
    private static int Quantize(float value, float maximum) => (int)((Clamp01(value) * maximum) + Half);

    /// <summary>Computes the Rec. 709 luminance of linear light colour.</summary>
    /// <param name="red">The linear red.</param>
    /// <param name="green">The linear green.</param>
    /// <param name="blue">The linear blue.</param>
    /// <returns>The linear luminance.</returns>
    private static float Luminance(float red, float green, float blue) => (RedWeight * red) + (GreenWeight * green) + (BlueWeight * blue);

    /// <summary>Reads a little-endian 16-bit sample as a zero-to-one value.</summary>
    /// <param name="row">The row.</param>
    /// <param name="offset">The byte offset.</param>
    /// <returns>The normalized sample.</returns>
    private static float ReadWord(ReadOnlySpan<byte> row, int offset) => BinaryPrimitives.ReadUInt16LittleEndian(row[offset..]) / WordMax;

    /// <summary>Writes a normalized value as a little-endian 16-bit sample.</summary>
    /// <param name="row">The row.</param>
    /// <param name="offset">The byte offset.</param>
    /// <param name="value">The normalized value.</param>
    private static void WriteWord(Span<byte> row, int offset, float value) => BinaryPrimitives.WriteUInt16LittleEndian(row[offset..], (ushort)Quantize(value, WordMax));
}

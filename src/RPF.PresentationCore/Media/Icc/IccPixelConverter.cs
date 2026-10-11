// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;
using System.Windows.Media.Imaging;

namespace System.Windows.Media;

/// <summary>Moves gray and RGB pixels between packed pixel formats and the normalized rows of an <see cref="IccTransform"/>.</summary>
internal static class IccPixelConverter
{
    /// <summary>The largest 8-bit value.</summary>
    private const float ByteMax = 255F;

    /// <summary>The largest 16-bit value.</summary>
    private const float WordMax = 65_535F;

    /// <summary>The rounding offset of a quantized value.</summary>
    private const float Half = 0.5F;

    /// <summary>The number of colour channels of RGB.</summary>
    private const int Rgb = 3;

    /// <summary>The offset of the second channel.</summary>
    private const int Second = 1;

    /// <summary>The offset of the third channel.</summary>
    private const int Third = 2;

    /// <summary>Converts a tightly packed bitmap.</summary>
    /// <param name="transform">The colour transform.</param>
    /// <param name="source">The source pixels with no row padding.</param>
    /// <param name="from">The layout of the source.</param>
    /// <param name="to">The layout of the result.</param>
    /// <param name="width">The width in pixels.</param>
    /// <param name="height">The height in pixels.</param>
    /// <returns>The converted pixels with no row padding.</returns>
    internal static byte[] Convert(IccTransform transform, byte[] source, IccPixelLayout from, IccPixelLayout to, int width, int height)
    {
        int sourceRow = checked(width * from.BytesPerPixel);
        int destinationRow = checked(width * to.BytesPerPixel);
        byte[] result = new byte[checked(destinationRow * height)];
        float[] inColor = new float[width * from.ColorChannels];
        float[] outColor = new float[width * to.ColorChannels];
        float[] alpha = new float[width];
        for (int y = 0; y < height; y++)
        {
            ReadRow(source.AsSpan(y * sourceRow, sourceRow), from, inColor, alpha);
            transform.Convert(inColor, outColor, width);
            WriteRow(outColor, alpha, to, result.AsSpan(y * destinationRow, destinationRow));
        }

        return result;
    }

    /// <summary>Repacks straight 8-bit BGRA pixels into another 8-bit RGB format without changing any value.</summary>
    /// <param name="bgra">The straight BGRA pixels.</param>
    /// <param name="to">The layout of the result.</param>
    /// <returns>The repacked pixels.</returns>
    internal static byte[] Repack(byte[] bgra, IccPixelLayout to)
    {
        const int Source = 4;
        int pixels = bgra.Length / Source;
        byte[] result = new byte[pixels * to.BytesPerPixel];
        int red = to.RedFirst ? 0 : Third;
        for (int i = 0; i < pixels; i++)
        {
            int target = i * to.BytesPerPixel;
            result[target + red] = bgra[(i * Source) + Third];
            result[target + Second] = bgra[(i * Source) + Second];
            result[target + Third - red] = bgra[i * Source];
            if (to.BytesPerPixel == Source)
            {
                result[target + Rgb] = bgra[(i * Source) + Rgb];
            }
        }

        return result;
    }

    /// <summary>Reads one row as normalized straight channels in the encoded domain the profiles expect.</summary>
    /// <param name="row">The row bytes.</param>
    /// <param name="layout">The layout.</param>
    /// <param name="color">Receives the colour channels of every pixel.</param>
    /// <param name="alpha">Receives the alpha of every pixel.</param>
    private static void ReadRow(ReadOnlySpan<byte> row, IccPixelLayout layout, Span<float> color, Span<float> alpha)
    {
        int bytes = layout.ChannelBytes;
        int channels = layout.ColorChannels;
        for (int x = 0; x < alpha.Length; x++)
        {
            ReadOnlySpan<byte> pixel = row.Slice(x * layout.BytesPerPixel, layout.BytesPerPixel);
            alpha[x] = layout.HasAlpha ? ReadChannel(pixel, Rgb * bytes, layout) : 1F;
            float scale = layout.Premultiplied && alpha[x] > 0 ? 1 / alpha[x] : 1F;
            for (int channel = 0; channel < channels; channel++)
            {
                float value = ReadChannel(pixel, SourceChannel(layout, channel) * bytes, layout) * (channels == Rgb ? scale : 1F);
                color[(x * channels) + channel] = layout.Float ? PixelRowCodec.Encode(value) : Math.Min(1F, value);
            }
        }
    }

    /// <summary>Writes one row from normalized straight channels in the encoded domain the profiles produce.</summary>
    /// <param name="color">The colour channels of every pixel.</param>
    /// <param name="alpha">The alpha of every pixel.</param>
    /// <param name="layout">The layout.</param>
    /// <param name="row">Receives the row bytes.</param>
    private static void WriteRow(ReadOnlySpan<float> color, ReadOnlySpan<float> alpha, IccPixelLayout layout, Span<byte> row)
    {
        int bytes = layout.ChannelBytes;
        int channels = layout.ColorChannels;
        float maximum = bytes == Third ? WordMax : ByteMax;
        for (int x = 0; x < alpha.Length; x++)
        {
            Span<byte> pixel = row.Slice(x * layout.BytesPerPixel, layout.BytesPerPixel);
            int alphaValue = Quantize(alpha[x], maximum);
            float alphaFloat = Math.Clamp(alpha[x], 0F, 1F);
            for (int channel = 0; channel < channels; channel++)
            {
                float value = color[(x * channels) + channel];
                WriteColor(pixel, SourceChannel(layout, channel) * bytes, (value, alphaValue, alphaFloat), layout);
            }

            if (channels == Rgb && layout.BytesPerPixel > Rgb * bytes)
            {
                WriteAlpha(pixel, Rgb * bytes, alphaValue, alphaFloat, layout);
            }
        }
    }

    /// <summary>Writes one colour sample.</summary>
    /// <param name="pixel">The pixel bytes.</param>
    /// <param name="offset">The byte offset of the sample.</param>
    /// <param name="sample">The encoded value, the quantized alpha and the alpha as a float.</param>
    /// <param name="layout">The layout.</param>
    private static void WriteColor(Span<byte> pixel, int offset, (float Value, int Alpha, float AlphaFloat) sample, IccPixelLayout layout)
    {
        if (layout.Float)
        {
            float linear = PixelRowCodec.Decode(sample.Value);
            BinaryPrimitives.WriteSingleLittleEndian(pixel[offset..], layout.Premultiplied ? linear * sample.AlphaFloat : linear);
            return;
        }

        float maximum = layout.ChannelBytes == Third ? WordMax : ByteMax;
        WriteChannel(pixel, offset, layout.ChannelBytes, Associate(Quantize(sample.Value, maximum), sample.Alpha, layout, maximum));
    }

    /// <summary>Writes the alpha sample, or the unused fourth sample of an opaque four-sample format.</summary>
    /// <param name="pixel">The pixel bytes.</param>
    /// <param name="offset">The byte offset of the sample.</param>
    /// <param name="alpha">The quantized alpha.</param>
    /// <param name="alphaFloat">The alpha as a float.</param>
    /// <param name="layout">The layout.</param>
    private static void WriteAlpha(Span<byte> pixel, int offset, int alpha, float alphaFloat, IccPixelLayout layout)
    {
        if (layout.Float)
        {
            BinaryPrimitives.WriteSingleLittleEndian(pixel[offset..], alphaFloat);
            return;
        }

        WriteChannel(pixel, offset, layout.ChannelBytes, alpha);
    }

    /// <summary>Gets the sample index in memory of a colour channel in profile order.</summary>
    /// <param name="layout">The layout.</param>
    /// <param name="channel">The channel in profile order: red, green, blue for RGB.</param>
    /// <returns>The sample index.</returns>
    private static int SourceChannel(IccPixelLayout layout, int channel)
    {
        if (layout.ColorChannels != Rgb || channel == Second)
        {
            return channel;
        }

        return layout.RedFirst ? channel : Third - channel;
    }

    /// <summary>Associates a quantized value with alpha for premultiplied integer formats.</summary>
    /// <param name="value">The quantized straight value.</param>
    /// <param name="alpha">The quantized alpha.</param>
    /// <param name="layout">The layout.</param>
    /// <param name="maximum">The largest sample.</param>
    /// <returns>The value to store.</returns>
    private static int Associate(int value, int alpha, IccPixelLayout layout, float maximum)
    {
        int max = (int)maximum;
        return layout.Premultiplied ? ((value * alpha) + (max / Third)) / max : value;
    }

    /// <summary>Quantizes a normalized value to the nearest sample.</summary>
    /// <param name="value">The normalized value.</param>
    /// <param name="maximum">The largest sample.</param>
    /// <returns>The sample.</returns>
    private static int Quantize(float value, float maximum)
    {
        float scaled = (Math.Clamp(value, 0F, 1F) * maximum) + Half;
        return (int)scaled;
    }

    /// <summary>Reads a sample as a normalized value; floating-point samples are returned as stored.</summary>
    /// <param name="pixel">The pixel bytes.</param>
    /// <param name="offset">The byte offset of the sample.</param>
    /// <param name="layout">The layout.</param>
    /// <returns>The value.</returns>
    private static float ReadChannel(ReadOnlySpan<byte> pixel, int offset, IccPixelLayout layout)
    {
        if (layout.Float)
        {
            return BinaryPrimitives.ReadSingleLittleEndian(pixel[offset..]);
        }

        return layout.ChannelBytes == Third ? BinaryPrimitives.ReadUInt16LittleEndian(pixel[offset..]) / WordMax : pixel[offset] / ByteMax;
    }

    /// <summary>Writes an integer sample.</summary>
    /// <param name="pixel">The pixel bytes.</param>
    /// <param name="offset">The byte offset.</param>
    /// <param name="bytes">The bytes of the sample.</param>
    /// <param name="value">The sample.</param>
    private static void WriteChannel(Span<byte> pixel, int offset, int bytes, int value)
    {
        if (bytes == Third)
        {
            BinaryPrimitives.WriteUInt16LittleEndian(pixel[offset..], (ushort)value);
            return;
        }

        pixel[offset] = (byte)value;
    }
}

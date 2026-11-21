// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;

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

    /// <summary>Reads one row as normalized straight channels.</summary>
    /// <param name="row">The row bytes.</param>
    /// <param name="layout">The layout.</param>
    /// <param name="color">Receives the colour channels of every pixel.</param>
    /// <param name="alpha">Receives the alpha of every pixel.</param>
    private static void ReadRow(ReadOnlySpan<byte> row, IccPixelLayout layout, Span<float> color, Span<float> alpha)
    {
        int bytes = layout.ChannelBytes;
        for (int x = 0; x < alpha.Length; x++)
        {
            ReadOnlySpan<byte> pixel = row.Slice(x * layout.BytesPerPixel, layout.BytesPerPixel);
            alpha[x] = layout.HasAlpha ? ReadChannel(pixel, Rgb * bytes, bytes) : 1F;
            if (layout.ColorChannels == 1)
            {
                color[x] = ReadChannel(pixel, 0, bytes);
                continue;
            }

            int red = layout.RedFirst ? 0 : Third * bytes;
            int blue = layout.RedFirst ? Third * bytes : 0;
            float scale = layout.Premultiplied && alpha[x] > 0 ? 1 / alpha[x] : 1F;
            color[x * Rgb] = Math.Min(1F, ReadChannel(pixel, red, bytes) * scale);
            color[(x * Rgb) + Second] = Math.Min(1F, ReadChannel(pixel, bytes, bytes) * scale);
            color[(x * Rgb) + Third] = Math.Min(1F, ReadChannel(pixel, blue, bytes) * scale);
        }
    }

    /// <summary>Writes one row, rounding to the nearest value and premultiplying when the format requires it.</summary>
    /// <param name="color">The colour channels of every pixel.</param>
    /// <param name="alpha">The alpha of every pixel.</param>
    /// <param name="layout">The layout.</param>
    /// <param name="row">The row bytes.</param>
    private static void WriteRow(ReadOnlySpan<float> color, ReadOnlySpan<float> alpha, IccPixelLayout layout, Span<byte> row)
    {
        int bytes = layout.ChannelBytes;
        float maximum = bytes == Third ? WordMax : ByteMax;
        int alphaValue;
        for (int x = 0; x < alpha.Length; x++)
        {
            Span<byte> pixel = row.Slice(x * layout.BytesPerPixel, layout.BytesPerPixel);
            alphaValue = Quantize(alpha[x], maximum);
            if (layout.ColorChannels == 1)
            {
                WriteChannel(pixel, 0, bytes, Quantize(color[x], maximum));
                continue;
            }

            int red = layout.RedFirst ? 0 : Third * bytes;
            int blue = layout.RedFirst ? Third * bytes : 0;
            WriteChannel(pixel, red, bytes, Associate(Quantize(color[x * Rgb], maximum), alphaValue, layout, maximum));
            WriteChannel(pixel, bytes, bytes, Associate(Quantize(color[(x * Rgb) + Second], maximum), alphaValue, layout, maximum));
            WriteChannel(pixel, blue, bytes, Associate(Quantize(color[(x * Rgb) + Third], maximum), alphaValue, layout, maximum));
            if (layout.BytesPerPixel > Rgb * bytes)
            {
                WriteChannel(pixel, Rgb * bytes, bytes, alphaValue);
            }
        }
    }

    /// <summary>Premultiplies a quantized channel when the layout requires it.</summary>
    /// <param name="value">The quantized channel.</param>
    /// <param name="alpha">The quantized alpha.</param>
    /// <param name="layout">The layout.</param>
    /// <param name="maximum">The largest channel value.</param>
    /// <returns>The channel to store.</returns>
    private static int Associate(int value, int alpha, IccPixelLayout layout, float maximum)
    {
        int max = (int)maximum;
        return layout.Premultiplied ? ((value * alpha) + (max / Third)) / max : value;
    }

    /// <summary>Rounds a normalized channel to an integer in 0..maximum.</summary>
    /// <param name="value">The channel.</param>
    /// <param name="maximum">The largest integer value.</param>
    /// <returns>The quantized channel.</returns>
    private static int Quantize(float value, float maximum)
    {
        float scaled = (Math.Clamp(value, 0F, 1F) * maximum) + Half;
        return (int)scaled;
    }

    /// <summary>Reads a normalized channel.</summary>
    /// <param name="pixel">The pixel bytes.</param>
    /// <param name="offset">The byte offset.</param>
    /// <param name="bytes">The bytes of the channel.</param>
    /// <returns>The value in 0..1.</returns>
    private static float ReadChannel(ReadOnlySpan<byte> pixel, int offset, int bytes) =>
        bytes == Third ? BinaryPrimitives.ReadUInt16LittleEndian(pixel[offset..]) / WordMax : pixel[offset] / ByteMax;

    /// <summary>Stores a quantized channel.</summary>
    /// <param name="pixel">The pixel bytes.</param>
    /// <param name="offset">The byte offset.</param>
    /// <param name="bytes">The bytes of the channel.</param>
    /// <param name="value">The value.</param>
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

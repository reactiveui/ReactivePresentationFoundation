// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;

namespace System.Windows.Media.Imaging;

/// <summary>Builds the data of the fixed-layout PNG chunks from their metadata blocks, as the reader exposes them.</summary>
internal static class PngFixedChunks
{
    /// <summary>The palette color type.</summary>
    private const int PaletteType = 3;

    /// <summary>The truecolor type.</summary>
    private const int RgbType = 2;

    /// <summary>The truecolor with alpha type.</summary>
    private const int RgbaType = 6;

    /// <summary>The number of channels of a truecolor background.</summary>
    private const int RgbChannels = 3;

    /// <summary>The size of a 16-bit sample.</summary>
    private const int Sample = 2;

    /// <summary>The number of bytes in a time chunk after the year.</summary>
    private const int TimeFields = 5;

    /// <summary>The size of the physical pixel dimensions chunk.</summary>
    private const int PhysicalSize = 9;

    /// <summary>The name of the background color field.</summary>
    private const string BackgroundName = "BackgroundColor";

    /// <summary>The names of the chromaticity fields in chunk order.</summary>
    private static readonly string[] ChromaticityFields = ["WhitePointX", "WhitePointY", "RedX", "RedY", "GreenX", "GreenY", "BlueX", "BlueY"];

    /// <summary>The names of the time fields after the year.</summary>
    private static readonly string[] TimeNames = ["Month", "Day", "Hour", "Minute", "Second"];

    /// <summary>Determines whether a chunk type is built by this class.</summary>
    /// <param name="type">The chunk type.</param>
    /// <returns>Whether the type is a fixed-layout chunk.</returns>
    internal static bool IsFixed(string type) => type is "gAMA" or "cHRM" or "sRGB" or "tIME" or "bKGD" or "hIST" or "pHYs";

    /// <summary>Builds the data of a chunk.</summary>
    /// <param name="type">The chunk type.</param>
    /// <param name="block">The metadata block of the chunk.</param>
    /// <param name="colorType">The color type of the image, or -1.</param>
    /// <returns>The chunk data, or null when the block does not hold the values of the chunk.</returns>
    internal static byte[]? Build(string type, MetadataNode block, int colorType) => type switch
    {
        "gAMA" => block.Values.GetValueOrDefault("ImageGamma") is uint gamma ? BigEndian(gamma) : null,
        "sRGB" => block.Values.GetValueOrDefault("RenderingIntent") is byte intent ? [intent] : null,
        "cHRM" => Chromaticities(block),
        "tIME" => Time(block),
        "pHYs" => Physical(block),
        "bKGD" => Background(block, colorType),
        "hIST" => block.Values.GetValueOrDefault("Frequencies") is ushort[] frequencies ? Histogram(frequencies) : null,
        _ => null,
    };

    /// <summary>Encodes a big-endian 32-bit value.</summary>
    /// <param name="value">The value.</param>
    /// <returns>The four bytes.</returns>
    private static byte[] BigEndian(uint value)
    {
        var bytes = new byte[sizeof(uint)];
        BinaryPrimitives.WriteUInt32BigEndian(bytes, value);
        return bytes;
    }

    /// <summary>Builds the chromaticity data.</summary>
    /// <param name="block">The block.</param>
    /// <returns>The data, or null when a value is missing.</returns>
    private static byte[]? Chromaticities(MetadataNode block)
    {
        var data = new byte[ChromaticityFields.Length * sizeof(uint)];
        for (var i = 0; i < ChromaticityFields.Length; i++)
        {
            if (block.Values.GetValueOrDefault(ChromaticityFields[i]) is not uint value)
            {
                return null;
            }

            BinaryPrimitives.WriteUInt32BigEndian(data.AsSpan(i * sizeof(uint)), value);
        }

        return data;
    }

    /// <summary>Builds the physical pixel dimensions data.</summary>
    /// <param name="block">The block.</param>
    /// <returns>The data, or null when a value is missing.</returns>
    private static byte[]? Physical(MetadataNode block)
    {
        if (block.Values.GetValueOrDefault("PixelsPerUnitX") is not uint x || block.Values.GetValueOrDefault("PixelsPerUnitY") is not uint y
            || block.Values.GetValueOrDefault("UnitSpecifier") is not byte unit)
        {
            return null;
        }

        var data = new byte[PhysicalSize];
        BinaryPrimitives.WriteUInt32BigEndian(data, x);
        BinaryPrimitives.WriteUInt32BigEndian(data.AsSpan(sizeof(uint)), y);
        data[PhysicalSize - 1] = unit;
        return data;
    }

    /// <summary>Builds the time data.</summary>
    /// <param name="block">The block.</param>
    /// <returns>The data, or null when a value is missing.</returns>
    private static byte[]? Time(MetadataNode block)
    {
        if (block.Values.GetValueOrDefault("Year") is not ushort year)
        {
            return null;
        }

        var data = new byte[sizeof(ushort) + TimeFields];
        BinaryPrimitives.WriteUInt16BigEndian(data, year);
        for (var i = 0; i < TimeNames.Length; i++)
        {
            if (block.Values.GetValueOrDefault(TimeNames[i]) is not byte part)
            {
                return null;
            }

            data[sizeof(ushort) + i] = part;
        }

        return data;
    }

    /// <summary>Builds the background color data for the color type of the image.</summary>
    /// <param name="block">The block.</param>
    /// <param name="colorType">The color type, or -1.</param>
    /// <returns>The data, or null when the value does not match the color type.</returns>
    private static byte[]? Background(MetadataNode block, int colorType)
    {
        var value = block.Values.GetValueOrDefault(BackgroundName);
        if (colorType == PaletteType)
        {
            return value is byte index ? [index] : null;
        }

        if (colorType is RgbType or RgbaType)
        {
            return value is ushort[] { Length: RgbChannels } channels ? Histogram(channels) : null;
        }

        if (value is not ushort gray)
        {
            return null;
        }

        var data = new byte[Sample];
        BinaryPrimitives.WriteUInt16BigEndian(data, gray);
        return data;
    }

    /// <summary>Builds the histogram data.</summary>
    /// <param name="frequencies">The frequencies.</param>
    /// <returns>The data.</returns>
    private static byte[] Histogram(ushort[] frequencies)
    {
        var data = new byte[frequencies.Length * sizeof(ushort)];
        for (var i = 0; i < frequencies.Length; i++)
        {
            BinaryPrimitives.WriteUInt16BigEndian(data.AsSpan(i * sizeof(ushort)), frequencies[i]);
        }

        return data;
    }
}

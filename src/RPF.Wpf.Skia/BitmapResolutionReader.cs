// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;

namespace RPF.Wpf.Skia;

/// <summary>Reads bitmap density metadata using the observed WPF decoder conversions.</summary>
internal static class BitmapResolutionReader
{
    /// <summary>The default resolution in dots per inch.</summary>
    private const double DefaultDpi = 96;

    /// <summary>The number of meters in one inch.</summary>
    private const double InchesPerMeter = 0.0254;

    /// <summary>Reads resolution metadata from a decoded container.</summary>
    /// <param name="bytes">The encoded image.</param>
    /// <param name="format">The decoded container format.</param>
    /// <returns>The horizontal and vertical DPI.</returns>
    internal static (double X, double Y) Read(ReadOnlySpan<byte> bytes, SKEncodedImageFormat format) => format switch
    {
        SKEncodedImageFormat.Bmp => ReadBmp(bytes),
        SKEncodedImageFormat.Gif => ReadGif(bytes),
        SKEncodedImageFormat.Png => ReadPng(bytes),
        SKEncodedImageFormat.Jpeg => JpegResolutionReader.Read(bytes),
        _ => (DefaultDpi, DefaultDpi),
    };

    /// <summary>Reads BMP pixels-per-meter fields.</summary>
    /// <param name="bytes">The encoded bitmap.</param>
    /// <returns>The bitmap resolution.</returns>
    private static (double X, double Y) ReadBmp(ReadOnlySpan<byte> bytes)
    {
        const int HeaderSizeOffset = 14;
        const int MinimumInfoHeaderSize = 40;
        const int HorizontalOffset = 38;
        const int VerticalOffset = 42;
        const int RequiredBytes = VerticalOffset + sizeof(int);
        if (bytes.Length < RequiredBytes || BinaryPrimitives.ReadUInt32LittleEndian(bytes[HeaderSizeOffset..]) < MinimumInfoHeaderSize)
        {
            return (DefaultDpi, DefaultDpi);
        }

        int x = BinaryPrimitives.ReadInt32LittleEndian(bytes[HorizontalOffset..]);
        int y = BinaryPrimitives.ReadInt32LittleEndian(bytes[VerticalOffset..]);
        return x > 0 && y > 0 ? (ToDpi(x), ToDpi(y)) : (DefaultDpi, DefaultDpi);
    }

    /// <summary>Reads the GIF pixel aspect ratio.</summary>
    /// <param name="bytes">The encoded GIF.</param>
    /// <returns>The image resolution.</returns>
    private static (double X, double Y) ReadGif(ReadOnlySpan<byte> bytes)
    {
        const int AspectOffset = 12;
        const int AspectBias = 15;
        const float AspectScale = 64;
        return bytes.Length > AspectOffset && bytes[AspectOffset] != 0
            ? ((float)DefaultDpi * AspectScale / (bytes[AspectOffset] + AspectBias), DefaultDpi)
            : (DefaultDpi, DefaultDpi);
    }

    /// <summary>Reads the last complete physical-density chunk before PNG image data.</summary>
    /// <param name="bytes">The encoded PNG.</param>
    /// <returns>The image resolution.</returns>
    private static (double X, double Y) ReadPng(ReadOnlySpan<byte> bytes)
    {
        const int SignatureLength = 8;
        const int ChunkOverhead = 12;
        const int ChunkTypeOffset = 4;
        const int ChunkDataOffset = 8;
        const int DensitySize = 9;
        const int UnitOffset = 8;
        const byte Meters = 1;
        var result = (X: DefaultDpi, Y: DefaultDpi);
        uint size = 0;
        for (int offset = SignatureLength; offset <= bytes.Length - ChunkOverhead; offset += (int)size + ChunkOverhead)
        {
            size = BinaryPrimitives.ReadUInt32BigEndian(bytes[offset..]);
            if (size > (uint)(bytes.Length - offset - ChunkOverhead))
            {
                break;
            }

            var kind = bytes.Slice(offset + ChunkTypeOffset, sizeof(uint));
            if (kind.SequenceEqual("IDAT"u8))
            {
                break;
            }

            if (size == DensitySize && kind.SequenceEqual("pHYs"u8))
            {
                var data = bytes.Slice(offset + ChunkDataOffset, DensitySize);
                result = data[UnitOffset] == Meters
                    ? (ToDpi(BinaryPrimitives.ReadUInt32BigEndian(data)), ToDpi(BinaryPrimitives.ReadUInt32BigEndian(data[sizeof(uint)..])))
                    : (DefaultDpi, DefaultDpi);
            }
        }

        return result;
    }

    /// <summary>Converts pixels per meter through WPF's single-precision DPI representation.</summary>
    /// <param name="pixelsPerMeter">The density in pixels per meter.</param>
    /// <returns>The DPI value.</returns>
    private static double ToDpi(double pixelsPerMeter) => (float)(pixelsPerMeter * InchesPerMeter);
}

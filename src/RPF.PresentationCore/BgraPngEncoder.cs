// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;
using System.IO;
using System.IO.Compression;

namespace System.Windows.Media.Imaging;

/// <summary>Encodes straight-alpha BGRA snapshots as portable RGBA PNG images.</summary>
internal static class BgraPngEncoder
{
    /// <summary>The bytes per pixel.</summary>
    private const int BytesPerPixel = 4;

    /// <summary>The IEEE CRC-32 polynomial in reflected form.</summary>
    private const uint CrcPolynomial = 0xEDB88320;

    /// <summary>The length of a PNG IHDR payload.</summary>
    private const int HeaderLength = 13;

    /// <summary>The length of a PNG physical density payload.</summary>
    private const int DensityLength = 9;

    /// <summary>The number of meters in an inch.</summary>
    private const double MetersPerInch = 0.0254;

    /// <summary>The standard PNG file signature.</summary>
    private static readonly byte[] Signature = [137, 80, 78, 71, 13, 10, 26, 10];

    /// <summary>Encodes an independently owned PNG payload.</summary>
    /// <param name="pixels">The tightly packed BGRA pixels.</param>
    /// <param name="width">The width in pixels.</param>
    /// <param name="height">The height in pixels.</param>
    /// <param name="dpiX">The horizontal resolution.</param>
    /// <param name="dpiY">The vertical resolution.</param>
    /// <returns>The PNG image bytes.</returns>
    internal static byte[] Encode(byte[] pixels, int width, int height, double dpiX, double dpiY)
    {
        const byte BitDepth = 8;
        const byte RgbaColorType = 6;
        const int RedOffset = 2;
        const int AlphaOffset = 3;
        using var output = new MemoryStream();
        WriteHeader(output, width, height, BitDepth, RgbaColorType);
        WriteDensity(output, dpiX, dpiY);
        using var compressed = new MemoryStream();
        using (var zlib = new ZLibStream(compressed, CompressionLevel.Optimal, leaveOpen: true))
        {
            byte[] row = new byte[checked((width * BytesPerPixel) + 1)];
            for (int y = 0; y < height; y++)
            {
                int offset = y * width * BytesPerPixel;
                for (int x = 0; x < width; x++)
                {
                    int source = offset + (x * BytesPerPixel);
                    int destination = 1 + (x * BytesPerPixel);
                    row[destination] = pixels[source + RedOffset];
                    row[destination + 1] = pixels[source + 1];
                    row[destination + RedOffset] = pixels[source];
                    row[destination + AlphaOffset] = pixels[source + AlphaOffset];
                }

                zlib.Write(row);
            }
        }

        WriteChunk(output, "IDAT"u8, compressed.GetBuffer().AsSpan(0, checked((int)compressed.Length)));
        WriteChunk(output, "IEND"u8, ReadOnlySpan<byte>.Empty);
        return output.ToArray();
    }

    /// <summary>Writes the PNG signature and the header chunk of a non-interlaced image.</summary>
    /// <param name="output">The destination stream.</param>
    /// <param name="width">The width in pixels.</param>
    /// <param name="height">The height in pixels.</param>
    /// <param name="bitDepth">The bits of one sample.</param>
    /// <param name="colorType">The PNG color type.</param>
    internal static void WriteHeader(Stream output, int width, int height, byte bitDepth, byte colorType)
    {
        const int BitDepthOffset = 8;
        const int ColorTypeOffset = 9;
        output.Write(Signature);
        Span<byte> header = stackalloc byte[HeaderLength];
        header.Clear();
        BinaryPrimitives.WriteUInt32BigEndian(header, (uint)width);
        BinaryPrimitives.WriteUInt32BigEndian(header[sizeof(uint)..], (uint)height);
        header[BitDepthOffset] = bitDepth;
        header[ColorTypeOffset] = colorType;
        WriteChunk(output, "IHDR"u8, header);
    }

    /// <summary>Writes one length-prefixed PNG chunk with a CRC over its type and data.</summary>
    /// <param name="output">The destination stream.</param>
    /// <param name="type">The four-byte chunk type.</param>
    /// <param name="data">The chunk data.</param>
    internal static void WriteChunk(Stream output, ReadOnlySpan<byte> type, ReadOnlySpan<byte> data)
    {
        Span<byte> word = stackalloc byte[sizeof(uint)];
        BinaryPrimitives.WriteUInt32BigEndian(word, (uint)data.Length);
        output.Write(word);
        output.Write(type);
        output.Write(data);
        uint crc = UpdateCrc(uint.MaxValue, type);
        crc = UpdateCrc(crc, data) ^ uint.MaxValue;
        BinaryPrimitives.WriteUInt32BigEndian(word, crc);
        output.Write(word);
    }

    /// <summary>Writes resolution if both values fit PNG's unsigned meter units.</summary>
    /// <param name="output">The PNG stream.</param>
    /// <param name="dpiX">The horizontal DPI.</param>
    /// <param name="dpiY">The vertical DPI.</param>
    internal static void WriteDensity(Stream output, double dpiX, double dpiY)
    {
        double x = Math.Round(dpiX / MetersPerInch, MidpointRounding.AwayFromZero);
        double y = Math.Round(dpiY / MetersPerInch, MidpointRounding.AwayFromZero);
        if (!double.IsFinite(x) || !double.IsFinite(y) || x < 0 || y < 0 || x > uint.MaxValue || y > uint.MaxValue)
        {
            return;
        }

        Span<byte> density = stackalloc byte[DensityLength];
        BinaryPrimitives.WriteUInt32BigEndian(density, (uint)x);
        BinaryPrimitives.WriteUInt32BigEndian(density[sizeof(uint)..], (uint)y);
        density[8] = 1;
        WriteChunk(output, "pHYs"u8, density);
    }

    /// <summary>Updates an IEEE CRC-32 using PNG's reflected bit ordering.</summary>
    /// <param name="crc">The current CRC state.</param>
    /// <param name="bytes">The chunk bytes.</param>
    /// <returns>The updated CRC state.</returns>
    private static uint UpdateCrc(uint crc, ReadOnlySpan<byte> bytes)
    {
        const int BitsPerByte = 8;
        foreach (byte value in bytes)
        {
            crc ^= value;
            for (int bit = 0; bit < BitsPerByte; bit++)
            {
                crc = (crc >> 1) ^ ((crc & 1) == 0 ? 0 : CrcPolynomial);
            }
        }

        return crc;
    }
}

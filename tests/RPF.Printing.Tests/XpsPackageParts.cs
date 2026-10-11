// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;
using System.IO.Compression;
using System.IO.Packaging;

namespace RPF.Printing.Tests;

/// <summary>Reads image parts and their pixels back from saved XPS packages.</summary>
internal static class XpsPackageParts
{
    /// <summary>The length of the signature of a PNG file.</summary>
    private const int SignatureLength = 8;

    /// <summary>The number of bytes in a chunk header: the length and the type.</summary>
    private const int ChunkHeaderLength = 8;

    /// <summary>The number of bytes of a chunk that follow its data: the checksum.</summary>
    private const int ChunkTrailerLength = 4;

    /// <summary>The number of bytes of a pixel in an eight-bit image with an alpha channel.</summary>
    private const int BytesPerPixel = 4;

    /// <summary>The offset of the height in the header chunk.</summary>
    private const int HeightOffset = 4;

    /// <summary>Reads the data of a part.</summary>
    /// <param name="stream">The package data.</param>
    /// <param name="partName">The name of the part.</param>
    /// <returns>The content type and the bytes of the part.</returns>
    internal static (string ContentType, byte[] Data) ReadPart(MemoryStream stream, string partName)
    {
        using var package = Package.Open(stream, FileMode.Open, FileAccess.Read);
        var part = package.GetPart(new(partName, UriKind.Relative));
        using var data = new MemoryStream();
        using (var source = part.GetStream(FileMode.Open, FileAccess.Read))
        {
            source.CopyTo(data);
        }

        return (part.ContentType, data.ToArray());
    }

    /// <summary>Reads the names of all image parts of a package.</summary>
    /// <param name="stream">The package data.</param>
    /// <returns>The part names of the parts with an image content type.</returns>
    internal static List<string> ReadImageParts(MemoryStream stream)
    {
        using var package = Package.Open(stream, FileMode.Open, FileAccess.Read);
        var names = new List<string>();
        foreach (var part in package.GetParts())
        {
            if (part.ContentType.StartsWith("image/", StringComparison.Ordinal))
            {
                names.Add(part.Uri.OriginalString);
            }
        }

        return names;
    }

    /// <summary>Decodes a PNG image of eight bits for each channel with an alpha channel and no row filtering.</summary>
    /// <param name="png">The image data.</param>
    /// <returns>The size and the pixels as red, green, blue and alpha bytes.</returns>
    internal static (int Width, int Height, byte[] Rgba) DecodePng(byte[] png)
    {
        var width = 0;
        var height = 0;
        using var compressed = new MemoryStream();
        var position = SignatureLength;
        while (position + ChunkHeaderLength <= png.Length)
        {
            var length = (int)BinaryPrimitives.ReadUInt32BigEndian(png.AsSpan(position));
            var type = System.Text.Encoding.ASCII.GetString(png, position + sizeof(uint), sizeof(uint));
            var data = position + ChunkHeaderLength;
            if (type == "IHDR")
            {
                width = (int)BinaryPrimitives.ReadUInt32BigEndian(png.AsSpan(data));
                height = (int)BinaryPrimitives.ReadUInt32BigEndian(png.AsSpan(data + HeightOffset));
            }
            else if (type == "IDAT")
            {
                compressed.Write(png, data, length);
            }

            position = data + length + ChunkTrailerLength;
        }

        compressed.Position = 0;
        using var inflated = new ZLibStream(compressed, CompressionMode.Decompress);
        var stride = (width * BytesPerPixel) + 1;
        var rows = new byte[stride * height];
        inflated.ReadExactly(rows);
        var pixels = new byte[width * height * BytesPerPixel];
        for (var y = 0; y < height; y++)
        {
            Array.Copy(rows, (y * stride) + 1, pixels, y * width * BytesPerPixel, width * BytesPerPixel);
        }

        return (width, height, pixels);
    }
}

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;
using System.Text;

namespace System.Windows.Media.Imaging;

/// <summary>Rewrites the metadata chunks of a PNG file in place without changing its length.</summary>
internal static class InPlacePngUpdater
{
    /// <summary>The size of the PNG signature.</summary>
    private const int SignatureSize = 8;

    /// <summary>The size of a chunk header: length and type.</summary>
    private const int ChunkHeader = 8;

    /// <summary>The size of a chunk trailer: the CRC.</summary>
    private const int ChunkTrailer = 4;

    /// <summary>The size of a chunk around its data.</summary>
    private const int ChunkOverhead = ChunkHeader + ChunkTrailer;

    /// <summary>The offset of the color type in the IHDR data.</summary>
    private const int ColorTypeOffset = 9;

    /// <summary>The maximum number of chunks inspected.</summary>
    private const int MaxChunks = 100_000;

    /// <summary>Writes new metadata into the existing chunks of the PNG file in a stream.</summary>
    /// <param name="stream">The writable, seekable stream that holds the file.</param>
    /// <param name="start">The position of the file within the stream.</param>
    /// <param name="edited">The new metadata root block.</param>
    /// <returns>Whether the new metadata fits the existing chunks; the stream is unchanged when it does not.</returns>
    internal static bool TrySave(Stream stream, long start, MetadataNode edited)
    {
        var file = InPlaceStreamFile.Read(stream, start);
        if (PngMetadataReader.Read(file) is not { } original)
        {
            return false;
        }

        var patched = Patch(file, original, edited);
        if (patched is null || PngMetadataReader.Read(patched) is not { } reread || !MetadataEquality.NodesEqual(reread, edited))
        {
            return false;
        }

        InPlaceStreamFile.Write(stream, start, patched);
        return true;
    }

    /// <summary>Builds the edited file by replacing the chunks whose metadata changed.</summary>
    /// <param name="file">The original file.</param>
    /// <param name="original">The metadata read from the original file.</param>
    /// <param name="edited">The new metadata.</param>
    /// <returns>The edited file, or null when a change does not fit.</returns>
    private static byte[]? Patch(byte[] file, MetadataNode original, MetadataNode edited)
    {
        var plan = new PngInPlacePlan(original, edited);
        var result = (byte[])file.Clone();
        var position = SignatureSize;
        var colorType = -1;
        for (var count = 0; count < MaxChunks && position <= file.Length - ChunkOverhead; count++)
        {
            var length = BinaryPrimitives.ReadUInt32BigEndian(file.AsSpan(position));
            if (length > file.Length - position - ChunkOverhead)
            {
                break;
            }

            var type = Encoding.ASCII.GetString(file, position + sizeof(uint), sizeof(uint));
            if (type == "IEND")
            {
                break;
            }

            var data = file.AsSpan(position + ChunkHeader, (int)length);
            if (type == "IHDR" && data.Length > ColorTypeOffset)
            {
                colorType = data[ColorTypeOffset];
            }

            var replacement = plan.Replace(type, data, ChunkOverhead + (int)length, colorType);
            if (plan.Failed)
            {
                return null;
            }

            replacement?.CopyTo(result, position);
            position += ChunkOverhead + (int)length;
        }

        return result;
    }
}

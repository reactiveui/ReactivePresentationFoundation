// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;
using System.Text;

namespace System.Windows.Media.Imaging;

/// <summary>Embeds ancillary chunks for a PNG metadata root block into an encoded PNG file.</summary>
internal static class PngMetadataWriter
{
    /// <summary>The size of the PNG signature.</summary>
    private const int SignatureSize = 8;

    /// <summary>The size of a chunk header and trailer around its data.</summary>
    private const int ChunkOverhead = 12;

    /// <summary>The size of the IHDR payload.</summary>
    private const int HeaderPayload = 13;

    /// <summary>The offset after the signature and the IHDR chunk.</summary>
    private const int AfterHeader = SignatureSize + HeaderPayload + ChunkOverhead;

    /// <summary>The size of a chunk header: length and type.</summary>
    private const int ChunkHeaderSize = 8;

    /// <summary>The offset of the color type in the data of the header chunk.</summary>
    private const int HeaderColorTypeOffset = 9;

    /// <summary>The offset of the color type in the file.</summary>
    private const int ColorTypeOffset = SignatureSize + ChunkHeaderSize + HeaderColorTypeOffset;

    /// <summary>The color type of palette images.</summary>
    private const int PaletteType = 3;

    /// <summary>The bytes of an entry of the palette chunk.</summary>
    private const int PaletteEntrySize = 3;

    /// <summary>The largest code point of a Latin-1 character.</summary>
    private const char LatinMax = 'ÿ';

    /// <summary>The block of Latin-1 text chunks.</summary>
    private const string TextBlock = "tEXt";

    /// <summary>The block of UTF-8 text chunks.</summary>
    private const string InternationalBlock = "iTXt";

    /// <summary>The block of compressed Latin-1 text chunks.</summary>
    private const string CompressedBlock = "zTXt";

    /// <summary>The block of suggested palette chunks.</summary>
    private const string PaletteBlock = "sPLT";

    /// <summary>The prefix of a string item key.</summary>
    private const string StringKeyPrefix = "{str=";

    /// <summary>The keyword of the XMP iTXt chunk.</summary>
    private const string XmpKeyword = "XML:com.adobe.xmp";

    /// <summary>The names of the chromaticity fields in chunk order.</summary>
    private static readonly string[] ChromaticityFields = ["WhitePointX", "WhitePointY", "RedX", "RedY", "GreenX", "GreenY", "BlueX", "BlueY"];

    /// <summary>Inserts ancillary chunks after the IHDR chunk.</summary>
    /// <param name="png">The encoded file.</param>
    /// <param name="parts">The blocks to embed.</param>
    /// <returns>The file with metadata; the original when there is nothing to embed.</returns>
    internal static byte[] Embed(byte[] png, FrameMetadataParts parts)
    {
        if (png.Length < AfterHeader)
        {
            return png;
        }

        if (parts.Root is { } physical && PhysicalData(physical) is not null)
        {
            png = WithoutChunk(png, "pHYs"u8);
        }

        using var chunks = new MemoryStream();
        using var late = new MemoryStream();
        if (parts.Root is { } root)
        {
            WriteNumericChunks(chunks, root);
            WritePhysical(chunks, root);
            WriteExtraChunks(chunks, root);
            WriteProfile(chunks, root);
            WriteTextChunks(chunks, root);
            WriteInternationalChunks(chunks, root);
            WriteLateChunks(late, root, png[ColorTypeOffset], PaletteEntries(png));
        }

        if (parts.Xmp is { Values.Count: > 0 } xmp)
        {
            BgraPngEncoder.WriteChunk(chunks, "iTXt"u8, InternationalPayload(XmpKeyword, XmpMetadataWriter.Write(xmp)));
        }

        if (chunks.Length == 0 && late.Length == 0)
        {
            return png;
        }

        var lateOffset = late.Length == 0 ? AfterHeader : FindImageData(png);
        var result = new byte[png.Length + (int)chunks.Length + (int)late.Length];
        png.AsSpan(0, AfterHeader).CopyTo(result);
        chunks.ToArray().CopyTo(result, AfterHeader);
        png.AsSpan(AfterHeader, lateOffset - AfterHeader).CopyTo(result.AsSpan(AfterHeader + (int)chunks.Length));
        late.ToArray().CopyTo(result, lateOffset + (int)chunks.Length);
        png.AsSpan(lateOffset).CopyTo(result.AsSpan(lateOffset + (int)chunks.Length + (int)late.Length));
        return result;
    }

    /// <summary>Builds the data of the physical pixel dimensions chunk from the root block.</summary>
    /// <param name="root">The PNG root block.</param>
    /// <returns>The chunk data, or null when the block is absent or incomplete.</returns>
    private static byte[]? PhysicalData(MetadataNode root) => GetBlock(root, "pHYs") is { } block ? PngFixedChunks.Build("pHYs", block, -1) : null;

    /// <summary>Removes the first chunk of a type that precedes the image data.</summary>
    /// <param name="png">The encoded file.</param>
    /// <param name="type">The chunk type.</param>
    /// <returns>The file without the chunk, or the original when it has none.</returns>
    private static byte[] WithoutChunk(byte[] png, ReadOnlySpan<byte> type)
    {
        for (var position = AfterHeader; position <= png.Length - ChunkOverhead; position += ChunkSize(png, position))
        {
            var name = png.AsSpan(position + sizeof(uint), sizeof(uint));
            if (name.SequenceEqual("IDAT"u8))
            {
                break;
            }

            if (name.SequenceEqual(type))
            {
                var size = ChunkSize(png, position);
                return size > png.Length - position ? png : [.. png.AsSpan(0, position), .. png.AsSpan(position + size)];
            }
        }

        return png;
    }

    /// <summary>Writes the physical pixel dimensions chunk.</summary>
    /// <param name="chunks">The destination.</param>
    /// <param name="root">The PNG root block.</param>
    private static void WritePhysical(Stream chunks, MetadataNode root)
    {
        if (PhysicalData(root) is { } data)
        {
            BgraPngEncoder.WriteChunk(chunks, "pHYs"u8, data);
        }
    }

    /// <summary>Writes the compressed text and suggested palette blocks, one chunk each.</summary>
    /// <param name="chunks">The destination.</param>
    /// <param name="root">The PNG root block.</param>
    private static void WriteExtraChunks(Stream chunks, MetadataNode root)
    {
        foreach (var (key, value) in root.Values)
        {
            if (value is not MetadataNode block)
            {
                continue;
            }

            if (key.StartsWith(CompressedBlock, StringComparison.OrdinalIgnoreCase))
            {
                WriteCompressedText(chunks, block);
            }
            else if (key.StartsWith(PaletteBlock, StringComparison.OrdinalIgnoreCase) && PngExtraChunks.BuildSuggestedPalette(block) is { } palette)
            {
                BgraPngEncoder.WriteChunk(chunks, "sPLT"u8, palette);
            }
        }
    }

    /// <summary>Writes a compressed text block as a zTXt chunk, or as a compressed iTXt chunk when the text does not fit Latin-1.</summary>
    /// <param name="chunks">The destination.</param>
    /// <param name="block">The block with the keyword and the text.</param>
    private static void WriteCompressedText(Stream chunks, MetadataNode block)
    {
        if (PngExtraChunks.BuildCompressedText(block) is { } latin)
        {
            BgraPngEncoder.WriteChunk(chunks, "zTXt"u8, latin);
            return;
        }

        var international = new MetadataNode();
        international.Values[PngTextChunks.KeywordField] = block.Values.GetValueOrDefault(PngExtraChunks.KeywordField) ?? string.Empty;
        international.Values[PngTextChunks.TextField] = block.Values.GetValueOrDefault(PngExtraChunks.TextField) ?? string.Empty;
        international.Values[PngTextChunks.CompressionField] = (byte)1;
        if (PngTextChunks.BuildInternational(international) is { } data)
        {
            BgraPngEncoder.WriteChunk(chunks, "iTXt"u8, data);
        }
    }

    /// <summary>Finds the position of the first image data chunk, where chunks that must follow the palette are inserted.</summary>
    /// <param name="png">The encoded file.</param>
    /// <returns>The position of the first IDAT chunk, or the position after the header chunk when there is none.</returns>
    private static int FindImageData(byte[] png)
    {
        for (var position = AfterHeader; position <= png.Length - ChunkOverhead; position += ChunkSize(png, position))
        {
            if (png.AsSpan(position + sizeof(uint), sizeof(uint)).SequenceEqual("IDAT"u8))
            {
                return position;
            }
        }

        return AfterHeader;
    }

    /// <summary>Gets the size of the chunk at a position.</summary>
    /// <param name="png">The encoded file.</param>
    /// <param name="position">The position of the chunk.</param>
    /// <returns>The size of the whole chunk, or the size of the file when the chunk does not fit.</returns>
    private static int ChunkSize(byte[] png, int position)
    {
        var length = BinaryPrimitives.ReadUInt32BigEndian(png.AsSpan(position));
        return length > png.Length - position - ChunkOverhead ? png.Length : ChunkOverhead + (int)length;
    }

    /// <summary>Writes the embedded profile chunk.</summary>
    /// <param name="chunks">The destination.</param>
    /// <param name="root">The PNG root block.</param>
    private static void WriteProfile(Stream chunks, MetadataNode root)
    {
        if (GetBlock(root, "iCCP") is not { } block || PngTextChunks.BuildProfile(block) is not { } data)
        {
            return;
        }

        BgraPngEncoder.WriteChunk(chunks, "iCCP"u8, data);
    }

    /// <summary>Writes the chunks that must follow the palette: the background color and the histogram.</summary>
    /// <param name="chunks">The destination.</param>
    /// <param name="root">The PNG root block.</param>
    /// <param name="colorType">The color type of the image.</param>
    /// <param name="paletteEntries">The number of entries of the palette of the image.</param>
    private static void WriteLateChunks(Stream chunks, MetadataNode root, int colorType, int paletteEntries)
    {
        WriteFixedChunk(chunks, root, "bKGD", colorType);
        if (colorType != PaletteType || GetBlock(root, "hIST") is not { } block || block.Values.GetValueOrDefault("Frequencies") is not ushort[] frequencies
            || frequencies.Length != paletteEntries)
        {
            return;
        }

        WriteFixedChunk(chunks, root, "hIST", colorType);
    }

    /// <summary>Counts the entries of the palette chunk of an encoded file.</summary>
    /// <param name="png">The encoded file.</param>
    /// <returns>The number of palette entries, or zero when the file has no palette chunk before its image data.</returns>
    private static int PaletteEntries(byte[] png)
    {
        for (var position = AfterHeader; position <= png.Length - ChunkOverhead; position += ChunkSize(png, position))
        {
            var name = png.AsSpan(position + sizeof(uint), sizeof(uint));
            if (name.SequenceEqual("PLTE"u8))
            {
                return (int)BinaryPrimitives.ReadUInt32BigEndian(png.AsSpan(position)) / PaletteEntrySize;
            }

            if (name.SequenceEqual("IDAT"u8))
            {
                break;
            }
        }

        return 0;
    }

    /// <summary>Writes a fixed-layout chunk from its block when the block holds the values of the chunk.</summary>
    /// <param name="chunks">The destination.</param>
    /// <param name="root">The PNG root block.</param>
    /// <param name="type">The chunk type.</param>
    /// <param name="colorType">The color type of the image.</param>
    private static void WriteFixedChunk(Stream chunks, MetadataNode root, string type, int colorType)
    {
        if (GetBlock(root, type) is not { } block || PngFixedChunks.Build(type, block, colorType) is not { } data)
        {
            return;
        }

        BgraPngEncoder.WriteChunk(chunks, Encoding.ASCII.GetBytes(type), data);
    }

    /// <summary>Writes the international text blocks, one chunk each.</summary>
    /// <param name="chunks">The destination.</param>
    /// <param name="root">The PNG root block.</param>
    private static void WriteInternationalChunks(Stream chunks, MetadataNode root)
    {
        foreach (var (key, value) in root.Values)
        {
            if (value is not MetadataNode block || !key.StartsWith(InternationalBlock, StringComparison.OrdinalIgnoreCase) || PngTextChunks.BuildInternational(block) is not { } data)
            {
                continue;
            }

            BgraPngEncoder.WriteChunk(chunks, "iTXt"u8, data);
        }
    }

    /// <summary>Writes the gamma, chromaticity, rendering intent and time chunks.</summary>
    /// <param name="chunks">The destination.</param>
    /// <param name="root">The PNG root block.</param>
    private static void WriteNumericChunks(Stream chunks, MetadataNode root)
    {
        if (GetBlock(root, "gAMA") is { } gamma && gamma.Values.GetValueOrDefault("ImageGamma") is uint value)
        {
            BgraPngEncoder.WriteChunk(chunks, "gAMA"u8, BigEndian(value));
        }

        if (GetBlock(root, "sRGB") is { } intent && intent.Values.GetValueOrDefault("RenderingIntent") is byte rendering)
        {
            BgraPngEncoder.WriteChunk(chunks, "sRGB"u8, [rendering]);
        }

        WriteChromaticities(chunks, GetBlock(root, "cHRM"));
        WriteTime(chunks, GetBlock(root, "tIME"));
    }

    /// <summary>Writes the chromaticity chunk when all eight values are present.</summary>
    /// <param name="chunks">The destination.</param>
    /// <param name="block">The <c>cHRM</c> block, or null.</param>
    private static void WriteChromaticities(Stream chunks, MetadataNode? block)
    {
        if (block is null)
        {
            return;
        }

        var payload = new List<byte>();
        foreach (var field in ChromaticityFields)
        {
            if (block.Values.GetValueOrDefault(field) is not uint value)
            {
                return;
            }

            payload.AddRange(BigEndian(value));
        }

        BgraPngEncoder.WriteChunk(chunks, "cHRM"u8, [.. payload]);
    }

    /// <summary>Writes the time chunk when all six values are present.</summary>
    /// <param name="chunks">The destination.</param>
    /// <param name="block">The <c>tIME</c> block, or null.</param>
    private static void WriteTime(Stream chunks, MetadataNode? block)
    {
        if (block?.Values.GetValueOrDefault("Year") is not ushort year)
        {
            return;
        }

        byte[] rest = [0, 0, 0, 0, 0];
        string[] names = ["Month", "Day", "Hour", "Minute", "Second"];
        for (var i = 0; i < names.Length; i++)
        {
            if (block.Values.GetValueOrDefault(names[i]) is not byte part)
            {
                return;
            }

            rest[i] = part;
        }

        var payload = new byte[sizeof(ushort) + rest.Length];
        BinaryPrimitives.WriteUInt16BigEndian(payload, year);
        rest.CopyTo(payload, sizeof(ushort));
        BgraPngEncoder.WriteChunk(chunks, "tIME"u8, payload);
    }

    /// <summary>Writes the text chunks of a block.</summary>
    /// <param name="chunks">The destination.</param>
    /// <param name="root">The PNG root block.</param>
    private static void WriteTextChunks(Stream chunks, MetadataNode root)
    {
        if (GetBlock(root, TextBlock) is not { } block)
        {
            return;
        }

        foreach (var (key, value) in block.Values)
        {
            if (!key.StartsWith(StringKeyPrefix, StringComparison.Ordinal) || value is not string text)
            {
                continue;
            }

            var keyword = key[StringKeyPrefix.Length..^1];
            if (keyword.Length > 0 && IsLatin(keyword) && IsLatin(text))
            {
                BgraPngEncoder.WriteChunk(chunks, "tEXt"u8, [.. Encoding.Latin1.GetBytes(keyword), 0x00, .. Encoding.Latin1.GetBytes(text)]);
            }
            else if (keyword.Length > 0)
            {
                BgraPngEncoder.WriteChunk(chunks, "iTXt"u8, InternationalPayload(keyword, Encoding.UTF8.GetBytes(text)));
            }
        }
    }

    /// <summary>Builds the payload of an uncompressed iTXt chunk without language tags.</summary>
    /// <param name="keyword">The keyword.</param>
    /// <param name="text">The UTF-8 text.</param>
    /// <returns>The payload.</returns>
    private static byte[] InternationalPayload(string keyword, byte[] text) =>
        [.. Encoding.UTF8.GetBytes(keyword), 0x00, 0x00, 0x00, 0x00, 0x00, .. text];

    /// <summary>Determines whether a string can be stored as Latin-1 text.</summary>
    /// <param name="text">The text.</param>
    /// <returns>Whether every character is in Latin-1 and none is a NUL.</returns>
    private static bool IsLatin(string text)
    {
        foreach (var character in text)
        {
            if (character > LatinMax || character == '\0')
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Gets a nested block.</summary>
    /// <param name="root">The root block.</param>
    /// <param name="name">The block name.</param>
    /// <returns>The block, or null.</returns>
    private static MetadataNode? GetBlock(MetadataNode root, string name) => root.Values.GetValueOrDefault(name) as MetadataNode;

    /// <summary>Encodes a big-endian 32-bit value.</summary>
    /// <param name="value">The value.</param>
    /// <returns>The four bytes.</returns>
    private static byte[] BigEndian(uint value)
    {
        var bytes = new byte[sizeof(uint)];
        BinaryPrimitives.WriteUInt32BigEndian(bytes, value);
        return bytes;
    }
}

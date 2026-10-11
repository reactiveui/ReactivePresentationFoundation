// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;
using System.Globalization;
using System.Text;

namespace System.Windows.Media.Imaging;

/// <summary>Reads the ancillary chunks of a PNG file into metadata blocks without throwing on malformed data.</summary>
internal static class PngMetadataReader
{
    /// <summary>The size of the PNG signature.</summary>
    private const int SignatureSize = 8;

    /// <summary>The size of a chunk header: length and type.</summary>
    private const int ChunkHeader = 8;

    /// <summary>The size of a chunk trailer: the CRC.</summary>
    private const int ChunkTrailer = 4;

    /// <summary>The maximum number of chunks inspected.</summary>
    private const int MaxChunks = 100_000;

    /// <summary>The maximum number of text entries read.</summary>
    private const int MaxTextEntries = 1024;

    /// <summary>The size of the type field of a chunk.</summary>
    private const int TypeSize = 4;

    /// <summary>The number of color-type bytes before the color type in the IHDR chunk.</summary>
    private const int ColorTypeOffset = 9;

    /// <summary>The size of the physical pixel dimensions chunk.</summary>
    private const int PhysicalSize = 9;

    /// <summary>The name of the text block.</summary>
    private const string TextBlock = "tEXt";

    /// <summary>The name of the international text block.</summary>
    private const string InternationalBlock = "iTXt";

    /// <summary>The name of the compressed text block.</summary>
    private const string CompressedBlock = "zTXt";

    /// <summary>The name of the suggested palette block.</summary>
    private const string PaletteBlock = "sPLT";

    /// <summary>The name of the XMP block.</summary>
    private const string XmpBlock = "xmp";

    /// <summary>The name of the background color field.</summary>
    private const string BackgroundName = "BackgroundColor";

    /// <summary>The name of the embedded profile block.</summary>
    private const string ProfileBlock = "iCCP";

    /// <summary>The Latin-1 encoding of tEXt chunks.</summary>
    private static readonly Encoding Latin1 = Encoding.Latin1;

    /// <summary>Reads the metadata blocks of a PNG file.</summary>
    /// <param name="png">The encoded file.</param>
    /// <returns>The root block, or null when the data is not a PNG file.</returns>
    internal static MetadataNode? Read(ReadOnlySpan<byte> png)
    {
        if (png.Length < SignatureSize)
        {
            return null;
        }

        var root = new MetadataNode { Format = "png" };
        var position = SignatureSize;
        var colorType = -1;
        for (var count = 0; count < MaxChunks && position <= png.Length - ChunkHeader - ChunkTrailer; count++)
        {
            var length = BinaryPrimitives.ReadUInt32BigEndian(png[position..]);
            var type = png.Slice(position + sizeof(uint), TypeSize);
            var available = png.Length - position - ChunkHeader;
            if (length > available)
            {
                break;
            }

            var data = png.Slice(position + ChunkHeader, (int)length);
            if (type.SequenceEqual("IEND"u8))
            {
                break;
            }

            if (type.SequenceEqual("IHDR"u8) && data.Length > ColorTypeOffset)
            {
                colorType = data[ColorTypeOffset];
            }

            ReadChunk(root, Encoding.ASCII.GetString(type), data, colorType);
            position += ChunkHeader + (int)length + ChunkTrailer;
        }

        return root;
    }

    /// <summary>Adds the block of one chunk.</summary>
    /// <param name="root">The root block.</param>
    /// <param name="type">The chunk type.</param>
    /// <param name="data">The chunk data.</param>
    /// <param name="colorType">The color type of the image, or -1 when unknown.</param>
    private static void ReadChunk(MetadataNode root, string type, ReadOnlySpan<byte> data, int colorType)
    {
        if (type == TextBlock)
        {
            AddText(root, data);
        }
        else if (type == InternationalBlock)
        {
            AddInternationalText(root, data);
        }
        else if (type == CompressedBlock)
        {
            AddCompressedText(root, data);
        }
        else if (type == ProfileBlock)
        {
            AddProfile(root, data);
        }
        else if (type == PaletteBlock)
        {
            AddSuggestedPalette(root, data);
        }
        else
        {
            ReadNumericChunk(root, type, data, colorType);
        }
    }

    /// <summary>Adds the block of one fixed-layout chunk.</summary>
    /// <param name="root">The root block.</param>
    /// <param name="type">The chunk type.</param>
    /// <param name="data">The chunk data.</param>
    /// <param name="colorType">The color type of the image, or -1 when unknown.</param>
    private static void ReadNumericChunk(MetadataNode root, string type, ReadOnlySpan<byte> data, int colorType)
    {
        if (type == "gAMA")
        {
            AddGamma(root, data);
        }
        else if (type == "cHRM")
        {
            AddChromaticities(root, data);
        }
        else if (type == "sRGB")
        {
            AddSrgb(root, data);
        }
        else if (type == "tIME")
        {
            AddTime(root, data);
        }
        else if (type == "bKGD")
        {
            AddBackground(root, data, colorType);
        }
        else if (type == "hIST")
        {
            AddHistogram(root, data);
        }
        else if (type == "pHYs")
        {
            AddPhysical(root, data);
        }
    }

    /// <summary>Gets or creates the block for a repeated text chunk type.</summary>
    /// <param name="root">The root block.</param>
    /// <param name="name">The block name.</param>
    /// <returns>The block.</returns>
    private static MetadataNode GetBlock(MetadataNode root, string name)
    {
        if (root.Values.TryGetValue(name, out var existing) && existing is MetadataNode block)
        {
            return block;
        }

        var created = new MetadataNode { Format = name };
        root.AddBlock(name, created);
        return created;
    }

    /// <summary>Adds a Latin-1 text chunk as <c>{str=keyword}</c>.</summary>
    /// <param name="root">The root block.</param>
    /// <param name="data">The chunk data.</param>
    private static void AddText(MetadataNode root, ReadOnlySpan<byte> data)
    {
        var separator = data.IndexOf((byte)0);
        if (separator <= 0)
        {
            return;
        }

        var block = GetBlock(root, TextBlock);
        if (block.Values.Count >= MaxTextEntries)
        {
            return;
        }

        block.AddItem(MetadataNode.StringKey(Latin1.GetString(data[..separator])), Latin1.GetString(data[(separator + 1)..]));
    }

    /// <summary>Adds an international text chunk as a block of its own, or parses an XMP packet.</summary>
    /// <param name="root">The root block.</param>
    /// <param name="data">The chunk data.</param>
    private static void AddInternationalText(MetadataNode root, ReadOnlySpan<byte> data)
    {
        if (!PngTextChunks.TryReadInternational(data, out var block))
        {
            return;
        }

        if ((string)block.Values[PngTextChunks.KeywordField] == PngTextChunks.XmpKeyword)
        {
            AddXmpPacket(root, (string)block.Values[PngTextChunks.TextField]);
            return;
        }

        if (CountBlocks(root, InternationalBlock) >= MaxTextEntries)
        {
            return;
        }

        root.AddBlock(InternationalBlock, block);
    }

    /// <summary>Parses an XMP packet and adds it as the <c>xmp</c> block unless the file already has one.</summary>
    /// <param name="root">The root block.</param>
    /// <param name="text">The packet text.</param>
    private static void AddXmpPacket(MetadataNode root, string text)
    {
        if (root.Values.ContainsKey(XmpBlock) || XmpMetadataReader.Read(Encoding.UTF8.GetBytes(text)) is not { } xmp)
        {
            return;
        }

        root.AddBlock(XmpBlock, xmp);
    }

    /// <summary>Adds the embedded profile chunk.</summary>
    /// <param name="root">The root block.</param>
    /// <param name="data">The chunk data.</param>
    private static void AddProfile(MetadataNode root, ReadOnlySpan<byte> data)
    {
        if (root.Values.ContainsKey(ProfileBlock) || PngTextChunks.ReadProfile(data) is not { } block)
        {
            return;
        }

        root.AddBlock(ProfileBlock, block);
    }

    /// <summary>Counts the numbered blocks of one name.</summary>
    /// <param name="root">The root block.</param>
    /// <param name="name">The block name.</param>
    /// <returns>The number of blocks.</returns>
    private static int CountBlocks(MetadataNode root, string name)
    {
        var count = 0;
        while (root.Values.ContainsKey(count == 0 ? name : string.Create(CultureInfo.InvariantCulture, $"{name}[{count}]")))
        {
            count++;
        }

        return count;
    }

    /// <summary>Adds the gamma chunk.</summary>
    /// <param name="root">The root block.</param>
    /// <param name="data">The chunk data.</param>
    private static void AddGamma(MetadataNode root, ReadOnlySpan<byte> data)
    {
        if (data.Length < sizeof(uint))
        {
            return;
        }

        var block = new MetadataNode();
        block.AddItem("ImageGamma", BinaryPrimitives.ReadUInt32BigEndian(data));
        root.AddBlock("gAMA", block);
    }

    /// <summary>Adds the chromaticities chunk.</summary>
    /// <param name="root">The root block.</param>
    /// <param name="data">The chunk data.</param>
    private static void AddChromaticities(MetadataNode root, ReadOnlySpan<byte> data)
    {
        string[] names = ["WhitePointX", "WhitePointY", "RedX", "RedY", "GreenX", "GreenY", "BlueX", "BlueY"];
        if (data.Length < names.Length * sizeof(uint))
        {
            return;
        }

        var block = new MetadataNode();
        for (var i = 0; i < names.Length; i++)
        {
            block.AddItem(names[i], BinaryPrimitives.ReadUInt32BigEndian(data[(i * sizeof(uint))..]));
        }

        root.AddBlock("cHRM", block);
    }

    /// <summary>Adds the sRGB rendering intent chunk.</summary>
    /// <param name="root">The root block.</param>
    /// <param name="data">The chunk data.</param>
    private static void AddSrgb(MetadataNode root, ReadOnlySpan<byte> data)
    {
        if (data.IsEmpty)
        {
            return;
        }

        var block = new MetadataNode();
        block.AddItem("RenderingIntent", data[0]);
        root.AddBlock("sRGB", block);
    }

    /// <summary>Adds the last-modification time chunk.</summary>
    /// <param name="root">The root block.</param>
    /// <param name="data">The chunk data.</param>
    private static void AddTime(MetadataNode root, ReadOnlySpan<byte> data)
    {
        const int Size = 7;
        if (data.Length < Size)
        {
            return;
        }

        var block = new MetadataNode();
        block.AddItem("Year", BinaryPrimitives.ReadUInt16BigEndian(data));
        block.AddItem("Month", data[2]);
        block.AddItem("Day", data[3]);
        block.AddItem("Hour", data[4]);
        block.AddItem("Minute", data[5]);
        block.AddItem("Second", data[6]);
        root.AddBlock("tIME", block);
    }

    /// <summary>Adds the background color chunk: a palette index as a byte, a gray level as a ushort, or red, green and blue as a ushort array.</summary>
    /// <param name="root">The root block.</param>
    /// <param name="data">The chunk data.</param>
    /// <param name="colorType">The color type of the image.</param>
    private static void AddBackground(MetadataNode root, ReadOnlySpan<byte> data, int colorType)
    {
        const int PaletteType = 3;
        const int RgbType = 2;
        const int RgbaType = 6;
        const int RgbSize = 6;
        var block = new MetadataNode();
        if (colorType == PaletteType && !data.IsEmpty)
        {
            block.AddItem(BackgroundName, data[0]);
        }
        else if (colorType is RgbType or RgbaType && data.Length >= RgbSize)
        {
            var channels = new ushort[RgbSize / sizeof(ushort)];
            for (var i = 0; i < channels.Length; i++)
            {
                channels[i] = BinaryPrimitives.ReadUInt16BigEndian(data[(i * sizeof(ushort))..]);
            }

            block.AddItem(BackgroundName, channels);
        }
        else if (data.Length >= sizeof(ushort))
        {
            block.AddItem(BackgroundName, BinaryPrimitives.ReadUInt16BigEndian(data));
        }

        if (block.Values.Count == 0)
        {
            return;
        }

        root.AddBlock("bKGD", block);
    }

    /// <summary>Adds the physical pixel dimensions chunk.</summary>
    /// <param name="root">The root block.</param>
    /// <param name="data">The chunk data.</param>
    private static void AddPhysical(MetadataNode root, ReadOnlySpan<byte> data)
    {
        if (data.Length < PhysicalSize)
        {
            return;
        }

        var block = new MetadataNode();
        block.AddItem("PixelsPerUnitX", BinaryPrimitives.ReadUInt32BigEndian(data));
        block.AddItem("PixelsPerUnitY", BinaryPrimitives.ReadUInt32BigEndian(data[sizeof(uint)..]));
        block.AddItem("UnitSpecifier", data[PhysicalSize - 1]);
        root.AddBlock("pHYs", block);
    }

    /// <summary>Adds a compressed text chunk as a block of its own.</summary>
    /// <param name="root">The root block.</param>
    /// <param name="data">The chunk data.</param>
    private static void AddCompressedText(MetadataNode root, ReadOnlySpan<byte> data)
    {
        if (CountBlocks(root, CompressedBlock) >= MaxTextEntries || PngExtraChunks.ReadCompressedText(data) is not { } block)
        {
            return;
        }

        root.AddBlock(CompressedBlock, block);
    }

    /// <summary>Adds a suggested palette chunk as a block of its own.</summary>
    /// <param name="root">The root block.</param>
    /// <param name="data">The chunk data.</param>
    private static void AddSuggestedPalette(MetadataNode root, ReadOnlySpan<byte> data)
    {
        if (CountBlocks(root, PaletteBlock) >= MaxTextEntries || PngExtraChunks.ReadSuggestedPalette(data) is not { } block)
        {
            return;
        }

        root.AddBlock(PaletteBlock, block);
    }

    /// <summary>Adds the palette histogram chunk.</summary>
    /// <param name="root">The root block.</param>
    /// <param name="data">The chunk data.</param>
    private static void AddHistogram(MetadataNode root, ReadOnlySpan<byte> data)
    {
        var count = data.Length / sizeof(ushort);
        if (count == 0)
        {
            return;
        }

        var frequencies = new ushort[count];
        for (var i = 0; i < count; i++)
        {
            frequencies[i] = BinaryPrimitives.ReadUInt16BigEndian(data[(i * sizeof(ushort))..]);
        }

        var block = new MetadataNode();
        block.AddItem("Frequencies", frequencies);
        root.AddBlock("hIST", block);
    }
}

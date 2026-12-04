// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;
using System.Text;

namespace System.Windows.Media.Imaging;

/// <summary>Reads GIF89a logical screen, extension and image descriptor blocks without throwing on malformed data.</summary>
internal static class GifMetadataReader
{
    /// <summary>The size of the signature and version.</summary>
    private const int SignatureSize = 6;

    /// <summary>The size of the logical screen descriptor.</summary>
    private const int ScreenDescriptorSize = 7;

    /// <summary>The size of an image descriptor after the separator.</summary>
    private const int ImageDescriptorSize = 9;

    /// <summary>The size of a 16-bit field.</summary>
    private const int WordSize = 2;

    /// <summary>The name of the width item of a descriptor.</summary>
    private const string WidthName = "Width";

    /// <summary>The name of the height item of a descriptor.</summary>
    private const string HeightName = "Height";

    /// <summary>The size of a color table entry.</summary>
    private const int ColorSize = 3;

    /// <summary>The offset of the packed field of the logical screen descriptor.</summary>
    private const int PackedFieldOffset = 10;

    /// <summary>The extension introducer.</summary>
    private const byte ExtensionIntroducer = 0x21;

    /// <summary>The image separator.</summary>
    private const byte ImageSeparator = 0x2C;

    /// <summary>The graphic control extension label.</summary>
    private const byte GraphicControlLabel = 0xF9;

    /// <summary>The comment extension label.</summary>
    private const byte CommentLabel = 0xFE;

    /// <summary>The plain text extension label.</summary>
    private const byte PlainTextLabel = 0x01;

    /// <summary>The size of the fixed fields of a plain text extension.</summary>
    private const int PlainTextHeaderSize = 12;

    /// <summary>The application extension label.</summary>
    private const byte ApplicationLabel = 0xFF;

    /// <summary>The flag of a packed field that announces a color table.</summary>
    private const int TableFlag = 0x80;

    /// <summary>The mask of the color table size field.</summary>
    private const int SizeMask = 0x07;

    /// <summary>The maximum number of blocks inspected.</summary>
    private const int MaxBlocks = 100_000;

    /// <summary>The size of the payload of a graphic control extension.</summary>
    private const int GraphicControlSize = 4;

    /// <summary>The size of the application identifier and authentication code.</summary>
    private const int ApplicationHeaderSize = 11;

    /// <summary>The name of the graphics-control block.</summary>
    private const string GraphicsControlName = "grctlext";

    /// <summary>The name of the image-descriptor block.</summary>
    private const string ImageDescriptorName = "imgdesc";

    /// <summary>The name of the sort flag field shared by both descriptors.</summary>
    private const string SortFlagName = "SortFlag";

    /// <summary>Reads the container block and one block per frame.</summary>
    /// <param name="gif">The encoded file.</param>
    /// <param name="container">The container block with the logical screen, application and comment extensions.</param>
    /// <param name="frames">The frame blocks with the graphics control extension and image descriptor.</param>
    /// <returns>Whether the data is a GIF file with a readable logical screen descriptor.</returns>
    internal static bool TryRead(ReadOnlySpan<byte> gif, out MetadataNode container, out List<MetadataNode> frames)
    {
        container = new MetadataNode { Format = "gif" };
        frames = [];
        if (gif.Length < SignatureSize + ScreenDescriptorSize)
        {
            return false;
        }

        var position = SignatureSize + ScreenDescriptorSize;
        container.AddBlock("logscrdesc", ReadScreen(gif));
        position += TableBytes(gif[PackedFieldOffset]);
        MetadataNode? control = null;
        for (var count = 0; count < MaxBlocks && position < gif.Length; count++)
        {
            var introducer = gif[position];
            position++;
            if (introducer == ExtensionIntroducer)
            {
                position = ReadExtension(gif, position, container, ref control);
            }
            else if (introducer == ImageSeparator)
            {
                position = ReadImage(gif, position, control, frames);
                control = null;
            }
            else
            {
                break;
            }

            if (position < 0)
            {
                break;
            }
        }

        return true;
    }

    /// <summary>Gets the number of bytes of a color table described by a packed field.</summary>
    /// <param name="packed">The packed field.</param>
    /// <returns>The table size in bytes, or zero when there is no table.</returns>
    private static int TableBytes(byte packed) => (packed & TableFlag) == 0 ? 0 : (1 << ((packed & SizeMask) + 1)) * ColorSize;

    /// <summary>Reads the logical screen descriptor.</summary>
    /// <param name="gif">The encoded file.</param>
    /// <returns>The <c>logscrdesc</c> block.</returns>
    private static MetadataNode ReadScreen(ReadOnlySpan<byte> gif)
    {
        const int ResolutionShift = 4;
        const int ResolutionMask = 0x07;
        const int SortMask = 0x08;
        const int BackgroundOffset = 11;
        const int AspectOffset = 12;
        var packed = gif[PackedFieldOffset];
        var block = new MetadataNode();
        block.AddItem("Signature", gif[..SignatureSize].ToArray());
        block.AddItem(WidthName, BinaryPrimitives.ReadUInt16LittleEndian(gif[SignatureSize..]));
        block.AddItem(HeightName, BinaryPrimitives.ReadUInt16LittleEndian(gif[(SignatureSize + WordSize)..]));
        block.AddItem("GlobalColorTableFlag", (packed & TableFlag) != 0);
        block.AddItem("ColorResolution", (byte)((packed >> ResolutionShift) & ResolutionMask));
        block.AddItem(SortFlagName, (packed & SortMask) != 0);
        block.AddItem("GlobalColorTableSize", (byte)(packed & SizeMask));
        block.AddItem("BackgroundColorIndex", gif[BackgroundOffset]);
        block.AddItem("PixelAspectRatio", gif[AspectOffset]);
        return block;
    }

    /// <summary>Reads one extension block.</summary>
    /// <param name="gif">The encoded file.</param>
    /// <param name="position">The position after the introducer.</param>
    /// <param name="container">The container block.</param>
    /// <param name="control">The pending graphics control block, replaced when a new one is read.</param>
    /// <returns>The position after the extension, or -1 when it is truncated.</returns>
    private static int ReadExtension(ReadOnlySpan<byte> gif, int position, MetadataNode container, ref MetadataNode? control)
    {
        if (position >= gif.Length)
        {
            return -1;
        }

        var label = gif[position];
        position++;
        if (!TryReadSubBlocks(gif, ref position, out var data))
        {
            return -1;
        }

        if (label == GraphicControlLabel && data.Length >= GraphicControlSize)
        {
            control = ReadGraphicControl(data);
        }
        else if (label == CommentLabel)
        {
            AddComment(container, data);
        }
        else if (label == ApplicationLabel && data.Length >= ApplicationHeaderSize)
        {
            AddApplication(container, data);
        }
        else if (label == PlainTextLabel && data.Length >= PlainTextHeaderSize)
        {
            AddPlainText(container, data);
        }

        return position;
    }

    /// <summary>Concatenates the data sub-blocks that follow a label or image data.</summary>
    /// <param name="gif">The encoded file.</param>
    /// <param name="position">The position; advanced past the terminator.</param>
    /// <param name="data">The concatenated data.</param>
    /// <returns>Whether the sub-blocks are complete.</returns>
    private static bool TryReadSubBlocks(ReadOnlySpan<byte> gif, ref int position, out byte[] data)
    {
        var parts = new List<byte>();
        while (position < gif.Length)
        {
            var size = gif[position];
            position++;
            if (size == 0)
            {
                data = [.. parts];
                return true;
            }

            if (size > gif.Length - position)
            {
                break;
            }

            foreach (var item in gif.Slice(position, size))
            {
                parts.Add(item);
            }

            position += size;
        }

        data = [];
        return false;
    }

    /// <summary>Skips data sub-blocks up to and including the terminator.</summary>
    /// <param name="gif">The encoded file.</param>
    /// <param name="position">The position; advanced past the terminator.</param>
    /// <returns>Whether the sub-blocks are complete.</returns>
    private static bool SkipSubBlocks(ReadOnlySpan<byte> gif, ref int position)
    {
        while (position < gif.Length)
        {
            var size = gif[position];
            position++;
            if (size == 0)
            {
                return true;
            }

            if (size > gif.Length - position)
            {
                return false;
            }

            position += size;
        }

        return false;
    }

    /// <summary>Reads a graphic control extension payload.</summary>
    /// <param name="data">The payload.</param>
    /// <returns>The <c>grctlext</c> block.</returns>
    private static MetadataNode ReadGraphicControl(byte[] data)
    {
        const int DisposalShift = 2;
        const int DisposalMask = 0x07;
        const int InputFlag = 0x02;
        const int TransparencyFlag = 0x01;
        const int DelayOffset = 1;
        const int IndexOffset = 3;
        var block = new MetadataNode();
        block.AddItem("Disposal", (byte)((data[0] >> DisposalShift) & DisposalMask));
        block.AddItem("UserInputFlag", (data[0] & InputFlag) != 0);
        block.AddItem("TransparencyFlag", (data[0] & TransparencyFlag) != 0);
        block.AddItem("Delay", BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(DelayOffset)));
        block.AddItem("TransparentColorIndex", data[IndexOffset]);
        return block;
    }

    /// <summary>Adds a comment extension to the container.</summary>
    /// <param name="container">The container block.</param>
    /// <param name="data">The comment bytes.</param>
    private static void AddComment(MetadataNode container, byte[] data)
    {
        var block = new MetadataNode();
        block.AddItem("TextEntry", Encoding.Latin1.GetString(data));
        container.AddBlock("commentext", block);
    }

    /// <summary>Adds a plain text extension to the container: the grid position and size, the cell size, the color indexes and the text.</summary>
    /// <param name="container">The container block.</param>
    /// <param name="data">The 12 fixed bytes followed by the text.</param>
    private static void AddPlainText(MetadataNode container, byte[] data)
    {
        const int TopOffset = 2;
        const int WidthOffset = 4;
        const int HeightOffset = 6;
        const int CellWidthOffset = 8;
        const int CellHeightOffset = 9;
        const int ForegroundOffset = 10;
        const int BackgroundOffset = 11;
        var block = new MetadataNode();
        block.AddItem("Left", BinaryPrimitives.ReadUInt16LittleEndian(data));
        block.AddItem("Top", BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(TopOffset)));
        block.AddItem(WidthName, BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(WidthOffset)));
        block.AddItem(HeightName, BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(HeightOffset)));
        block.AddItem("CellWidth", data[CellWidthOffset]);
        block.AddItem("CellHeight", data[CellHeightOffset]);
        block.AddItem("ForegroundColorIndex", data[ForegroundOffset]);
        block.AddItem("BackgroundColorIndex", data[BackgroundOffset]);
        block.AddItem("TextEntry", Encoding.Latin1.GetString(data, PlainTextHeaderSize, data.Length - PlainTextHeaderSize));
        container.AddBlock("plaintext", block);
    }

    /// <summary>Adds an application extension to the container.</summary>
    /// <param name="container">The container block.</param>
    /// <param name="data">The application identifier, authentication code and data.</param>
    private static void AddApplication(MetadataNode container, byte[] data)
    {
        var block = new MetadataNode();
        block.AddItem("Application", data.AsSpan(0, ApplicationHeaderSize).ToArray());
        block.AddItem("Data", data.AsSpan(ApplicationHeaderSize).ToArray());
        container.AddBlock("appext", block);
    }

    /// <summary>Reads an image descriptor and skips its pixel data.</summary>
    /// <param name="gif">The encoded file.</param>
    /// <param name="position">The position after the separator.</param>
    /// <param name="control">The pending graphics control block, or null.</param>
    /// <param name="frames">The frame list receiving the frame block.</param>
    /// <returns>The position after the image data, or -1 when it is truncated.</returns>
    private static int ReadImage(ReadOnlySpan<byte> gif, int position, MetadataNode? control, List<MetadataNode> frames)
    {
        const int SortMask = 0x20;
        const int InterlaceMask = 0x40;
        const int TopOffset = 2;
        const int WidthOffset = 4;
        const int HeightOffset = 6;
        const int PackedOffset = 8;
        if (position > gif.Length - ImageDescriptorSize)
        {
            return -1;
        }

        var packed = gif[position + PackedOffset];
        var descriptor = new MetadataNode();
        descriptor.AddItem("Left", BinaryPrimitives.ReadUInt16LittleEndian(gif[position..]));
        descriptor.AddItem("Top", BinaryPrimitives.ReadUInt16LittleEndian(gif[(position + TopOffset)..]));
        descriptor.AddItem(WidthName, BinaryPrimitives.ReadUInt16LittleEndian(gif[(position + WidthOffset)..]));
        descriptor.AddItem(HeightName, BinaryPrimitives.ReadUInt16LittleEndian(gif[(position + HeightOffset)..]));
        descriptor.AddItem("LocalColorTableFlag", (packed & TableFlag) != 0);
        descriptor.AddItem("InterlaceFlag", (packed & InterlaceMask) != 0);
        descriptor.AddItem(SortFlagName, (packed & SortMask) != 0);
        descriptor.AddItem("LocalColorTableSize", (byte)(packed & SizeMask));
        var frame = new MetadataNode { Format = "gif" };
        if (control is not null)
        {
            frame.AddBlock(GraphicsControlName, control);
        }

        frame.AddBlock(ImageDescriptorName, descriptor);
        frames.Add(frame);
        position += ImageDescriptorSize + TableBytes(packed);
        if (position >= gif.Length)
        {
            return -1;
        }

        position++;
        return SkipSubBlocks(gif, ref position) ? position : -1;
    }
}

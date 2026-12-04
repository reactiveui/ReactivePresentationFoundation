// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;
using System.Text;

namespace System.Windows.Media.Imaging;

/// <summary>Writes GIF extension blocks described by a metadata tree.</summary>
internal static class GifMetadataWriter
{
    /// <summary>The extension introducer.</summary>
    private const byte ExtensionIntroducer = 0x21;

    /// <summary>The comment extension label.</summary>
    private const byte CommentLabel = 0xFE;

    /// <summary>The application extension label.</summary>
    private const byte ApplicationLabel = 0xFF;

    /// <summary>The plain text extension label.</summary>
    private const byte PlainTextLabel = 0x01;

    /// <summary>The size of the fixed fields of a plain text extension.</summary>
    private const int PlainTextHeaderSize = 12;

    /// <summary>The offset of the top position in a plain text extension.</summary>
    private const int PlainTextTopOffset = 2;

    /// <summary>The offset of the width in a plain text extension.</summary>
    private const int PlainTextWidthOffset = 4;

    /// <summary>The offset of the height in a plain text extension.</summary>
    private const int PlainTextHeightOffset = 6;

    /// <summary>The offset of the cell width in a plain text extension.</summary>
    private const int PlainTextCellWidthOffset = 8;

    /// <summary>The offset of the cell height in a plain text extension.</summary>
    private const int PlainTextCellHeightOffset = 9;

    /// <summary>The offset of the foreground color index in a plain text extension.</summary>
    private const int PlainTextForegroundOffset = 10;

    /// <summary>The offset of the background color index in a plain text extension.</summary>
    private const int PlainTextBackgroundOffset = 11;

    /// <summary>The largest data sub-block.</summary>
    private const int MaxSubBlock = 255;

    /// <summary>The size of the application identifier and authentication code.</summary>
    private const int ApplicationSize = 11;

    /// <summary>The number of bits the disposal method is shifted in the packed field.</summary>
    private const int DisposalShift = 2;

    /// <summary>The mask of the disposal method.</summary>
    private const int DisposalMask = 0x07;

    /// <summary>The user input flag of the packed field.</summary>
    private const int UserInputFlag = 0x02;

    /// <summary>The screen descriptor packed field with maximum color resolution and no global table.</summary>
    private const byte DefaultScreenPacked = 0x70;

    /// <summary>The mask of the color resolution before it is shifted.</summary>
    private const int ResolutionMask = 0x07;

    /// <summary>The number of bits the color resolution is shifted in the packed field.</summary>
    private const int ResolutionShift = 4;

    /// <summary>The sort flag of the packed field of the screen descriptor.</summary>
    private const int SortBit = 0x08;

    /// <summary>The identifier of the looping application extension.</summary>
    private const string NetscapeIdentifier = "NETSCAPE2.0";

    /// <summary>Determines whether the container block already holds the NETSCAPE looping extension.</summary>
    /// <param name="container">The container block, or null.</param>
    /// <returns>Whether a NETSCAPE application extension is present.</returns>
    internal static bool HasLoopExtension(MetadataNode? container)
    {
        if (container is null)
        {
            return false;
        }

        foreach (var (key, value) in container.Values)
        {
            if (key.StartsWith("appext", StringComparison.OrdinalIgnoreCase) && value is MetadataNode block && IsNetscape(block))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Writes the comment and application extensions of the container block.</summary>
    /// <param name="output">The destination.</param>
    /// <param name="container">The container block, or null.</param>
    internal static void WriteContainerBlocks(Stream output, MetadataNode? container)
    {
        if (container is null)
        {
            return;
        }

        foreach (var (key, value) in container.Values)
        {
            if (value is not MetadataNode block)
            {
                continue;
            }

            if (key.StartsWith("commentext", StringComparison.OrdinalIgnoreCase) && block.Values.GetValueOrDefault("TextEntry") is string text)
            {
                WriteExtension(output, CommentLabel, [], Encoding.Latin1.GetBytes(text));
            }
            else if (key.StartsWith("appext", StringComparison.OrdinalIgnoreCase))
            {
                WriteApplication(output, block);
            }
            else if (key.StartsWith("plaintext", StringComparison.OrdinalIgnoreCase))
            {
                WritePlainText(output, block);
            }
        }
    }

    /// <summary>Reads the graphics-control settings of a frame.</summary>
    /// <param name="frame">The frame.</param>
    /// <param name="animated">Whether the frame belongs to an animation.</param>
    /// <param name="defaultDelay">The delay used when the metadata has none.</param>
    /// <returns>The delay, and the disposal method and user input flag packed as in the extension.</returns>
    internal static (ushort Delay, byte Packed) GetControl(EncoderFrame frame, bool animated, ushort defaultDelay)
    {
        var delay = animated ? defaultDelay : (ushort)0;
        byte packed = 0;
        if (FrameMetadataParts.From(frame.Metadata)?.Root?.Values.GetValueOrDefault("grctlext") is not MetadataNode control)
        {
            return (delay, packed);
        }

        if (control.Values.GetValueOrDefault("Delay") is ushort configured)
        {
            delay = configured;
        }

        if (control.Values.GetValueOrDefault("Disposal") is byte disposal)
        {
            packed |= (byte)((disposal & DisposalMask) << DisposalShift);
        }

        if (control.Values.GetValueOrDefault("UserInputFlag") is true)
        {
            packed |= UserInputFlag;
        }

        return (delay, packed);
    }

    /// <summary>Reads the logical screen settings the metadata may override: the packed color resolution and sort flag, the background color index and the pixel aspect ratio.</summary>
    /// <param name="container">The container block, or null.</param>
    /// <returns>The packed field without a global color table, the background color index and the pixel aspect ratio.</returns>
    internal static (byte Packed, byte Background, byte Aspect) GetScreen(MetadataNode? container)
    {
        var packed = DefaultScreenPacked;
        if (container?.Values.GetValueOrDefault("logscrdesc") is not MetadataNode screen)
        {
            return (packed, 0, 0);
        }

        if (screen.Values.GetValueOrDefault("ColorResolution") is byte resolution)
        {
            packed = (byte)((packed & ~(ResolutionMask << ResolutionShift)) | ((resolution & ResolutionMask) << ResolutionShift));
        }

        if (screen.Values.GetValueOrDefault("SortFlag") is bool sorted)
        {
            packed = sorted ? (byte)(packed | SortBit) : (byte)(packed & ~SortBit);
        }

        var background = screen.Values.GetValueOrDefault("BackgroundColorIndex") is byte index ? index : (byte)0;
        var aspect = screen.Values.GetValueOrDefault("PixelAspectRatio") is byte ratio ? ratio : (byte)0;
        return (packed, background, aspect);
    }

    /// <summary>Determines whether an application block identifies the NETSCAPE looping extension.</summary>
    /// <param name="block">The <c>appext</c> block.</param>
    /// <returns>Whether the application identifier is NETSCAPE2.0.</returns>
    private static bool IsNetscape(MetadataNode block) =>
        block.Values.GetValueOrDefault("Application") is byte[] application && Encoding.ASCII.GetString(application) == NetscapeIdentifier;

    /// <summary>Writes a plain text extension from its block; a block without the grid fields is skipped.</summary>
    /// <param name="output">The destination.</param>
    /// <param name="block">The <c>plaintext</c> block.</param>
    private static void WritePlainText(Stream output, MetadataNode block)
    {
        if (block.Values.GetValueOrDefault("Left") is not ushort left || block.Values.GetValueOrDefault("Top") is not ushort top
            || block.Values.GetValueOrDefault("Width") is not ushort width || block.Values.GetValueOrDefault("Height") is not ushort height)
        {
            return;
        }

        var header = new byte[PlainTextHeaderSize];
        BinaryPrimitives.WriteUInt16LittleEndian(header, left);
        BinaryPrimitives.WriteUInt16LittleEndian(header.AsSpan(PlainTextTopOffset), top);
        BinaryPrimitives.WriteUInt16LittleEndian(header.AsSpan(PlainTextWidthOffset), width);
        BinaryPrimitives.WriteUInt16LittleEndian(header.AsSpan(PlainTextHeightOffset), height);
        header[PlainTextCellWidthOffset] = block.Values.GetValueOrDefault("CellWidth") is byte cellWidth ? cellWidth : (byte)0;
        header[PlainTextCellHeightOffset] = block.Values.GetValueOrDefault("CellHeight") is byte cellHeight ? cellHeight : (byte)0;
        header[PlainTextForegroundOffset] = block.Values.GetValueOrDefault("ForegroundColorIndex") is byte foreground ? foreground : (byte)0;
        header[PlainTextBackgroundOffset] = block.Values.GetValueOrDefault("BackgroundColorIndex") is byte background ? background : (byte)0;
        var text = block.Values.GetValueOrDefault("TextEntry") as string ?? string.Empty;
        WriteExtension(output, PlainTextLabel, header, Encoding.Latin1.GetBytes(text));
    }

    /// <summary>Writes an application extension.</summary>
    /// <param name="output">The destination.</param>
    /// <param name="block">The <c>appext</c> block.</param>
    private static void WriteApplication(Stream output, MetadataNode block)
    {
        if (block.Values.GetValueOrDefault("Application") is not byte[] application || application.Length != ApplicationSize)
        {
            return;
        }

        var data = block.Values.GetValueOrDefault("Data") as byte[] ?? [];
        WriteExtension(output, ApplicationLabel, application, data);
    }

    /// <summary>Writes an extension: introducer, label, an optional fixed header sub-block and the data sub-blocks.</summary>
    /// <param name="output">The destination.</param>
    /// <param name="label">The extension label.</param>
    /// <param name="header">The fixed header written as the first sub-block, or empty.</param>
    /// <param name="data">The data written as sub-blocks of at most 255 bytes.</param>
    private static void WriteExtension(Stream output, byte label, byte[] header, byte[] data)
    {
        output.WriteByte(ExtensionIntroducer);
        output.WriteByte(label);
        if (header.Length > 0)
        {
            output.WriteByte((byte)header.Length);
            output.Write(header);
        }

        for (var offset = 0; offset < data.Length; offset += MaxSubBlock)
        {
            var length = Math.Min(MaxSubBlock, data.Length - offset);
            output.WriteByte((byte)length);
            output.Write(data, offset, length);
        }

        output.WriteByte(0);
    }
}

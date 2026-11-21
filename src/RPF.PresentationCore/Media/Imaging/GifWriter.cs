// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;

namespace System.Windows.Media.Imaging;

/// <summary>Writes GIF89a files with one local color table per frame.</summary>
internal static class GifWriter
{
    /// <summary>The extension introducer.</summary>
    private const byte Extension = 0x21;

    /// <summary>The graphic control label.</summary>
    private const byte GraphicControl = 0xF9;

    /// <summary>The application extension label.</summary>
    private const byte Application = 0xFF;

    /// <summary>The image separator.</summary>
    private const byte ImageSeparator = 0x2C;

    /// <summary>The trailer byte.</summary>
    private const byte Trailer = 0x3B;

    /// <summary>The local color table present flag.</summary>
    private const int LocalTableFlag = 0x80;

    /// <summary>The transparent color flag of a graphic control block.</summary>
    private const byte TransparentFlag = 1;

    /// <summary>The size of the graphic control payload.</summary>
    private const byte GraphicControlSize = 4;

    /// <summary>The size of the NETSCAPE application identifier.</summary>
    private const byte NetscapeSize = 11;

    /// <summary>The size of the NETSCAPE loop sub-block.</summary>
    private const byte LoopBlockSize = 3;

    /// <summary>The delay between frames in hundredths of a second.</summary>
    private const ushort FrameDelay = 10;

    /// <summary>The smallest LZW code size GIF allows.</summary>
    private const int MinimumCodeSize = 2;

    /// <summary>The screen descriptor packed field with maximum color resolution and no global table.</summary>
    private const byte ScreenPacked = 0x70;

    /// <summary>Encodes frames as an animated GIF when more than one is given.</summary>
    /// <param name="frames">The frames.</param>
    /// <param name="container">The container metadata block with comment and application extensions, or null.</param>
    /// <returns>The GIF file bytes.</returns>
    internal static byte[] Encode(IReadOnlyList<EncoderFrame> frames, MetadataNode? container = null)
    {
        using MemoryStream output = new();
        var width = 0;
        var height = 0;
        foreach (var frame in frames)
        {
            width = Math.Max(width, frame.Width);
            height = Math.Max(height, frame.Height);
        }

        output.Write("GIF89a"u8);
        WriteUInt16(output, width);
        WriteUInt16(output, height);
        output.WriteByte(ScreenPacked);
        output.WriteByte(0);
        output.WriteByte(0);
        if (frames.Count > 1 && !GifMetadataWriter.HasLoopExtension(container))
        {
            WriteLoop(output);
        }

        GifMetadataWriter.WriteContainerBlocks(output, container);

        foreach (var frame in frames)
        {
            WriteFrame(output, frame, frames.Count > 1);
        }

        output.WriteByte(Trailer);
        return output.ToArray();
    }

    /// <summary>Writes a little-endian sixteen bit value.</summary>
    /// <param name="output">The destination.</param>
    /// <param name="value">The value.</param>
    private static void WriteUInt16(Stream output, int value)
    {
        Span<byte> bytes = stackalloc byte[sizeof(ushort)];
        BinaryPrimitives.WriteUInt16LittleEndian(bytes, (ushort)value);
        output.Write(bytes);
    }

    /// <summary>Writes the NETSCAPE looping extension.</summary>
    /// <param name="output">The destination.</param>
    private static void WriteLoop(Stream output)
    {
        output.WriteByte(Extension);
        output.WriteByte(Application);
        output.WriteByte(NetscapeSize);
        output.Write("NETSCAPE2.0"u8);
        output.WriteByte(LoopBlockSize);
        output.WriteByte(1);
        WriteUInt16(output, 0);
        output.WriteByte(0);
    }

    /// <summary>Writes one frame.</summary>
    /// <param name="output">The destination.</param>
    /// <param name="frame">The frame.</param>
    /// <param name="animated">Whether the frame belongs to an animation.</param>
    private static void WriteFrame(Stream output, EncoderFrame frame, bool animated)
    {
        GifPalette palette = new(frame);
        output.WriteByte(Extension);
        output.WriteByte(GraphicControl);
        output.WriteByte(GraphicControlSize);
        var (delay, packed) = GifMetadataWriter.GetControl(frame, animated, FrameDelay);
        output.WriteByte((byte)(packed | (palette.TransparentIndex >= 0 ? TransparentFlag : 0)));
        WriteUInt16(output, delay);
        output.WriteByte((byte)Math.Max(palette.TransparentIndex, 0));
        output.WriteByte(0);
        output.WriteByte(ImageSeparator);
        WriteUInt16(output, 0);
        WriteUInt16(output, 0);
        WriteUInt16(output, frame.Width);
        WriteUInt16(output, frame.Height);
        output.WriteByte((byte)(LocalTableFlag | (palette.TableBits - 1)));
        output.Write(palette.Table);
        GifLzw.Encode(palette.Indices, Math.Max(MinimumCodeSize, palette.TableBits), output);
    }
}

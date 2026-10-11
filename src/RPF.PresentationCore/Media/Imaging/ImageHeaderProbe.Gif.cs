// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;

namespace System.Windows.Media.Imaging;

/// <summary>Reads the header of GIF images.</summary>
internal static partial class ImageHeaderProbe
{
    /// <summary>The size of the signature, the logical screen descriptor and its packed fields, up to the first block.</summary>
    private const int GifHeaderLength = 13;

    /// <summary>The offset of the packed fields of the logical screen descriptor.</summary>
    private const int GifPackedOffset = 10;

    /// <summary>The offset of the pixel aspect ratio of the logical screen descriptor.</summary>
    private const int GifAspectOffset = 12;

    /// <summary>The flag of a color table in a packed fields byte.</summary>
    private const int GifColorTableFlag = 0x80;

    /// <summary>The mask of the color table size in a packed fields byte.</summary>
    private const int GifColorTableSizeMask = 7;

    /// <summary>The number of bytes of a color table entry.</summary>
    private const int GifColorBytes = 3;

    /// <summary>The first byte of an extension block.</summary>
    private const byte GifExtensionIntroducer = 0x21;

    /// <summary>The first byte of an image descriptor.</summary>
    private const byte GifImageSeparator = 0x2C;

    /// <summary>The label of the graphics control extension.</summary>
    private const byte GifGraphicControlLabel = 0xF9;

    /// <summary>The payload size of the graphics control extension.</summary>
    private const byte GifGraphicControlSize = 4;

    /// <summary>The size of the graphics control extension after its label: the payload size, the payload and the terminator.</summary>
    private const int GifGraphicControlLength = 6;

    /// <summary>The offset of the terminator after the label of a graphics control extension.</summary>
    private const int GifGraphicControlTerminator = 5;

    /// <summary>The size of an image descriptor after its separator.</summary>
    private const int GifDescriptorLength = 9;

    /// <summary>The offset of the width in an image descriptor.</summary>
    private const int GifDescriptorWidthOffset = 4;

    /// <summary>The offset of the height in an image descriptor.</summary>
    private const int GifDescriptorHeightOffset = 6;

    /// <summary>The scale of the pixel aspect ratio.</summary>
    private const float GifAspectScale = 64;

    /// <summary>The bias of the pixel aspect ratio.</summary>
    private const int GifAspectBias = 15;

    /// <summary>Reads the header of a GIF image up to its first image descriptor, whose rectangle is the size that the image host decodes.</summary>
    /// <param name="gif">The encoded image, or its first bytes.</param>
    /// <param name="header">The header.</param>
    /// <returns>The outcome.</returns>
    private static ImageHeaderStatus ReadGif(ReadOnlySpan<byte> gif, out ImageHeader? header)
    {
        header = null;
        if (gif.Length < GifHeaderLength)
        {
            return ImageHeaderStatus.NeedMore;
        }

        if (!gif.StartsWith("GIF87a"u8) && !gif.StartsWith("GIF89a"u8))
        {
            return ImageHeaderStatus.Unsupported;
        }

        long offset = GifHeaderLength + GifTableLength(gif[GifPackedOffset]);
        while (offset < gif.Length)
        {
            byte marker = gif[(int)offset];
            offset++;
            if (marker == GifImageSeparator)
            {
                return ReadGifDescriptor(gif, (int)offset, out header);
            }

            if (marker != GifExtensionIntroducer)
            {
                return ImageHeaderStatus.Unsupported;
            }

            var skipped = SkipGifExtension(gif, ref offset);
            if (skipped != ImageHeaderStatus.Ready)
            {
                return skipped;
            }
        }

        return ImageHeaderStatus.NeedMore;
    }

    /// <summary>Gets the size of the color table that a packed fields byte announces.</summary>
    /// <param name="packed">The packed fields.</param>
    /// <returns>The number of bytes of the table, or zero when there is none.</returns>
    private static int GifTableLength(byte packed) =>
        (packed & GifColorTableFlag) == 0 ? 0 : GifColorBytes << ((packed & GifColorTableSizeMask) + 1);

    /// <summary>Reads the size of the first image from its descriptor and the resolution from the pixel aspect ratio.</summary>
    /// <param name="gif">The encoded image, or its first bytes.</param>
    /// <param name="offset">The position after the image separator.</param>
    /// <param name="header">The header.</param>
    /// <returns>The outcome.</returns>
    private static ImageHeaderStatus ReadGifDescriptor(ReadOnlySpan<byte> gif, int offset, out ImageHeader? header)
    {
        header = null;
        if (gif.Length - offset < GifDescriptorLength)
        {
            return ImageHeaderStatus.NeedMore;
        }

        int width = BinaryPrimitives.ReadUInt16LittleEndian(gif[(offset + GifDescriptorWidthOffset)..]);
        int height = BinaryPrimitives.ReadUInt16LittleEndian(gif[(offset + GifDescriptorHeightOffset)..]);
        if (width == 0 || height == 0)
        {
            return ImageHeaderStatus.Unsupported;
        }

        byte aspect = gif[GifAspectOffset];
        double dpiX = aspect == 0 ? DefaultDpi : (float)DefaultDpi * GifAspectScale / (aspect + GifAspectBias);
        header = new(width, height, PixelFormats.Indexed8, null, dpiX, DefaultDpi, true);
        return ImageHeaderStatus.Ready;
    }

    /// <summary>Skips an extension block.</summary>
    /// <param name="gif">The encoded image, or its first bytes.</param>
    /// <param name="offset">The position after the extension introducer; the position after the block when the result is Ready.</param>
    /// <returns>Ready when the block was skipped; NeedMore when the bytes end inside it; Unsupported for a graphics control extension of an unknown layout.</returns>
    private static ImageHeaderStatus SkipGifExtension(ReadOnlySpan<byte> gif, ref long offset)
    {
        if (offset >= gif.Length)
        {
            return ImageHeaderStatus.NeedMore;
        }

        byte label = gif[(int)offset];
        offset++;
        if (label == GifGraphicControlLabel)
        {
            if (gif.Length - offset < GifGraphicControlLength)
            {
                return ImageHeaderStatus.NeedMore;
            }

            if (gif[(int)offset] != GifGraphicControlSize || gif[(int)offset + GifGraphicControlTerminator] != 0)
            {
                return ImageHeaderStatus.Unsupported;
            }

            offset += GifGraphicControlLength;
            return ImageHeaderStatus.Ready;
        }

        while (offset < gif.Length)
        {
            byte size = gif[(int)offset];
            offset++;
            if (size == 0)
            {
                return ImageHeaderStatus.Ready;
            }

            offset += size;
        }

        return ImageHeaderStatus.NeedMore;
    }
}

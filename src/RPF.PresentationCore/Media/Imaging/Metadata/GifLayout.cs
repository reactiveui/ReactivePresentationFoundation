// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media.Imaging;

/// <summary>Locates the extension blocks and images of a GIF file, following the same rules as the metadata reader.</summary>
internal sealed class GifLayout
{
    /// <summary>The size of the signature and version.</summary>
    private const int SignatureSize = 6;

    /// <summary>The size of the logical screen descriptor.</summary>
    private const int ScreenDescriptorSize = 7;

    /// <summary>The size of an image descriptor after the separator.</summary>
    private const int ImageDescriptorSize = 9;

    /// <summary>The offset of the packed field of the logical screen descriptor.</summary>
    private const int PackedFieldOffset = 10;

    /// <summary>The size of a color table entry.</summary>
    private const int ColorSize = 3;

    /// <summary>The flag of a packed field that announces a color table.</summary>
    private const int TableFlag = 0x80;

    /// <summary>The mask of the color table size field.</summary>
    private const int SizeMask = 0x07;

    /// <summary>The extension introducer.</summary>
    private const byte ExtensionIntroducer = 0x21;

    /// <summary>The image separator.</summary>
    private const byte ImageSeparator = 0x2C;

    /// <summary>The graphic control extension label.</summary>
    private const byte GraphicControlLabel = 0xF9;

    /// <summary>The maximum number of blocks inspected.</summary>
    private const int MaxBlocks = 100_000;

    /// <summary>Gets the extension blocks in file order.</summary>
    internal List<GifExtension> Extensions { get; } = [];

    /// <summary>Gets the images in file order, each with the graphic control extension that precedes it.</summary>
    internal List<GifImage> Images { get; } = [];

    /// <summary>Parses the block structure of a file.</summary>
    /// <param name="gif">The file.</param>
    /// <returns>The layout, or null when the file is not a GIF file with a logical screen descriptor.</returns>
    internal static GifLayout? Parse(byte[] gif)
    {
        if (gif.Length < SignatureSize + ScreenDescriptorSize)
        {
            return null;
        }

        var layout = new GifLayout();
        var position = SignatureSize + ScreenDescriptorSize + TableBytes(gif[PackedFieldOffset]);
        GifExtension? control = null;
        for (var count = 0; count < MaxBlocks && position >= 0 && position < gif.Length; count++)
        {
            var introducer = gif[position];
            if (introducer == ExtensionIntroducer)
            {
                position = layout.AddExtension(gif, position, ref control);
            }
            else if (introducer == ImageSeparator)
            {
                position = layout.AddImage(gif, position, ref control);
            }
            else
            {
                break;
            }
        }

        return layout;
    }

    /// <summary>Gets the number of bytes of a color table described by a packed field.</summary>
    /// <param name="packed">The packed field.</param>
    /// <returns>The size in bytes, or zero when there is no table.</returns>
    private static int TableBytes(byte packed) => (packed & TableFlag) == 0 ? 0 : (1 << ((packed & SizeMask) + 1)) * ColorSize;

    /// <summary>Skips data sub-blocks.</summary>
    /// <param name="gif">The file.</param>
    /// <param name="position">The position of the first sub-block; advanced past the terminator.</param>
    /// <param name="dataLength">The sum of the sub-block sizes.</param>
    /// <returns>Whether the sub-blocks are complete.</returns>
    private static bool SkipSubBlocks(byte[] gif, ref int position, out int dataLength)
    {
        dataLength = 0;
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
            dataLength += size;
        }

        return false;
    }

    /// <summary>Adds the extension at a position.</summary>
    /// <param name="gif">The file.</param>
    /// <param name="start">The position of the introducer.</param>
    /// <param name="control">The pending graphic control extension, replaced when this one is a graphic control extension.</param>
    /// <returns>The position after the extension, or -1 when it is truncated.</returns>
    private int AddExtension(byte[] gif, int start, ref GifExtension? control)
    {
        var position = start + 1;
        if (position >= gif.Length)
        {
            return -1;
        }

        var label = gif[position];
        position++;
        if (!SkipSubBlocks(gif, ref position, out var dataLength))
        {
            return -1;
        }

        var extension = new GifExtension(label, start, position, dataLength);
        Extensions.Add(extension);
        if (label == GraphicControlLabel)
        {
            control = extension;
        }

        return position;
    }

    /// <summary>Adds the image at a position.</summary>
    /// <param name="gif">The file.</param>
    /// <param name="start">The position of the separator.</param>
    /// <param name="control">The pending graphic control extension, cleared by the image.</param>
    /// <returns>The position after the image data, or -1 when it is truncated.</returns>
    private int AddImage(byte[] gif, int start, ref GifExtension? control)
    {
        const int PackedOffset = 8;
        var position = start + 1;
        if (position > gif.Length - ImageDescriptorSize)
        {
            return -1;
        }

        Images.Add(new(start, control));
        control = null;
        position += ImageDescriptorSize + TableBytes(gif[position + PackedOffset]);
        if (position >= gif.Length)
        {
            return -1;
        }

        position++;
        return SkipSubBlocks(gif, ref position, out _) ? position : -1;
    }
}

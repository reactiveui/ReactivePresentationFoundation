// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media.Imaging;

namespace RPF.Wpf.Skia;

/// <summary>Decodes the thumbnail directory that a TIFF frame points to.</summary>
internal static partial class TiffFrameDecoder
{
    /// <summary>The tag of the sub-directory offsets, which WIC names <c>/ifd/thumb</c> for the first of them.</summary>
    private const ushort SubDirectoriesTag = 330;

    /// <summary>Decodes the thumbnail directory (the first sub-directory of tag 330) of one frame.</summary>
    /// <param name="data">The complete encoded image.</param>
    /// <param name="frameIndex">The frame index in directory order.</param>
    /// <returns>The frozen thumbnail, or null when the frame has no thumbnail directory with a decodable image.</returns>
    internal static BitmapSource? DecodeThumbnail(ReadOnlySpan<byte> data, int frameIndex)
    {
        if (frameIndex < 0 || !IsTiff(data) || data.Length < HeaderSize)
        {
            return null;
        }

        try
        {
            return ReadThumbnail(data, frameIndex);
        }
        catch (Exception exception) when (exception is FormatException or NotSupportedException or ArgumentException or OverflowException)
        {
            // A malformed thumbnail directory leaves the frame without a thumbnail; the frame itself is validated by its own decode.
            return null;
        }
    }

    /// <summary>Walks the directory chain to a frame and decodes its thumbnail directory.</summary>
    /// <param name="data">The complete encoded image.</param>
    /// <param name="frameIndex">The frame index in directory order.</param>
    /// <returns>The frozen thumbnail, or null when the frame has none.</returns>
    private static BitmapSource? ReadThumbnail(ReadOnlySpan<byte> data, int frameIndex)
    {
        bool bigEndian = data[0] == (byte)'M';
        uint offset = ReadUInt32(data, LongSize, bigEndian);
        for (int index = 0; offset != 0 && index <= frameIndex && index < MaximumFrames; index++)
        {
            var directory = ReadDirectory(data, offset, bigEndian, out var next);
            if (index == frameIndex)
            {
                return DecodeThumbnailDirectory(data, directory, bigEndian);
            }

            offset = next;
        }

        return null;
    }

    /// <summary>Decodes the image of the first sub-directory of a frame directory.</summary>
    /// <param name="data">The complete encoded image.</param>
    /// <param name="directory">The frame directory.</param>
    /// <param name="bigEndian">Whether the values are big-endian.</param>
    /// <returns>The frozen thumbnail, or null when the directory has no sub-directory or the sub-directory holds no image.</returns>
    private static BitmapSource? DecodeThumbnailDirectory(ReadOnlySpan<byte> data, Dictionary<ushort, Entry> directory, bool bigEndian)
    {
        if (!directory.TryGetValue(SubDirectoriesTag, out var pointers))
        {
            return null;
        }

        var thumbnail = ReadDirectory(data, Values(data, pointers, bigEndian)[0], bigEndian, out _);
        if (!thumbnail.ContainsKey(StripOffsetsTag) || !thumbnail.ContainsKey(WidthTag))
        {
            return null;
        }

        long pixels = 0;
        var image = DecodeFrame(data, thumbnail, bigEndian, ref pixels, BitmapCreateOptions.None);
        image.Freeze();
        return image;
    }
}

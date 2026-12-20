// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Wpf.Skia;

/// <summary>Decodes JPEG-compressed TIFF strips and tiles (TIFF technical note 2) with the host's JPEG codec.</summary>
internal static partial class TiffFrameDecoder
{
    /// <summary>The size of a JPEG marker.</summary>
    private const int MarkerSize = 2;

    /// <summary>The JPEG marker prefix.</summary>
    private const byte MarkerPrefix = 0xFF;

    /// <summary>The start-of-image marker code.</summary>
    private const byte StartOfImage = 0xD8;

    /// <summary>The end-of-image marker code.</summary>
    private const byte EndOfImage = 0xD9;

    /// <summary>Decodes one JPEG segment to BGRA rows of the segment width, merging the shared JPEG tables in front of it.</summary>
    /// <param name="data">The encoded image, which holds the tables.</param>
    /// <param name="layout">The layout.</param>
    /// <param name="segment">The JPEG data of the segment.</param>
    /// <param name="rows">The rows of the segment.</param>
    /// <param name="scratch">The buffer of the decoded rows.</param>
    /// <param name="input">The buffer for the merged JPEG stream.</param>
    /// <returns>The BGRA rows.</returns>
    private static ReadOnlySpan<byte> DecodeJpeg(ReadOnlySpan<byte> data, TiffLayout layout, ReadOnlySpan<byte> segment, int rows, byte[] scratch, byte[] input)
    {
        ReadOnlySpan<byte> tables = data.Slice(layout.TablesOffset, layout.TablesLength);
        ReadOnlySpan<byte> stream = segment;
        if (IsMarked(tables, EndOfImage) && IsMarked(segment, StartOfImage))
        {
            // The tables are an abbreviated stream: SOI, the tables, EOI. Dropping its EOI and the segment's SOI joins them.
            int merged = tables.Length - MarkerSize + segment.Length - MarkerSize;
            tables[..^MarkerSize].CopyTo(input);
            segment[MarkerSize..].CopyTo(input.AsSpan(tables.Length - MarkerSize));
            stream = input.AsSpan(0, merged);
        }

        using var encoded = SKData.CreateCopy(stream);
        using var memory = new SKMemoryStream(encoded);
        using var codec = SKCodec.Create(memory, out var created);
        var size = codec.Info;
        if (created != SKCodecResult.Success || codec.EncodedFormat != SKEncodedImageFormat.Jpeg || size.Width != layout.SegmentWidth || size.Height < rows)
        {
            throw new FormatException(InvalidData);
        }

        int length = checked(layout.SegmentWidth * rows * BytesPerPixel);
        var info = new SKImageInfo(layout.SegmentWidth, size.Height, SKColorType.Bgra8888, SKAlphaType.Unpremul);
        if (size.Height == rows)
        {
            return codec.GetPixels(info, scratch) == SKCodecResult.Success ? scratch.AsSpan(0, length) : throw new FormatException(InvalidData);
        }

        byte[] taller = new byte[info.BytesSize];
        if (codec.GetPixels(info, taller) != SKCodecResult.Success)
        {
            throw new FormatException(InvalidData);
        }

        taller.AsSpan(0, length).CopyTo(scratch);
        return scratch.AsSpan(0, length);
    }

    /// <summary>Checks that a JPEG stream starts with SOI, or ends with EOI.</summary>
    /// <param name="stream">The stream.</param>
    /// <param name="marker">The SOI or EOI marker code.</param>
    /// <returns>Whether the stream carries the marker at that end.</returns>
    private static bool IsMarked(ReadOnlySpan<byte> stream, byte marker) =>
        stream.Length >= MarkerSize + MarkerSize && (marker == StartOfImage ? stream[0] == MarkerPrefix && stream[1] == StartOfImage : stream[^MarkerSize] == MarkerPrefix && stream[^1] == EndOfImage);
}

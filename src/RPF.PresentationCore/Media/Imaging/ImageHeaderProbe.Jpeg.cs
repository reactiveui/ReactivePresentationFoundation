// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;

namespace System.Windows.Media.Imaging;

/// <summary>Reads the header of JPEG images.</summary>
internal static partial class ImageHeaderProbe
{
    /// <summary>The first byte of every JPEG marker.</summary>
    private const byte MarkerPrefix = 0xFF;

    /// <summary>The start-of-scan marker, after which no frame header follows.</summary>
    private const byte StartOfScan = 0xDA;

    /// <summary>The end-of-image marker.</summary>
    private const byte EndOfImage = 0xD9;

    /// <summary>The marker of a baseline frame header.</summary>
    private const byte BaselineFrame = 0xC0;

    /// <summary>The marker of an extended sequential frame header.</summary>
    private const byte ExtendedFrame = 0xC1;

    /// <summary>The marker of a progressive frame header.</summary>
    private const byte ProgressiveFrame = 0xC2;

    /// <summary>The first marker code of the frame headers.</summary>
    private const byte FirstFrameMarker = 0xC0;

    /// <summary>The last marker code of the frame headers.</summary>
    private const byte LastFrameMarker = 0xCF;

    /// <summary>The marker of the Huffman tables, which lies inside the range of the frame markers.</summary>
    private const byte DefineHuffman = 0xC4;

    /// <summary>The reserved marker that lies inside the range of the frame markers.</summary>
    private const byte JpegExtension = 0xC8;

    /// <summary>The marker of the arithmetic coding conditioning, which lies inside the range of the frame markers.</summary>
    private const byte ArithmeticConditioning = 0xCC;

    /// <summary>The temporary marker, which has no length.</summary>
    private const byte Temporary = 0x01;

    /// <summary>The first restart marker, which has no length.</summary>
    private const byte FirstRestart = 0xD0;

    /// <summary>The start-of-image marker, which has no length.</summary>
    private const byte StartOfImage = 0xD8;

    /// <summary>The size of the start-of-image marker, and of a marker without a length.</summary>
    private const int MarkerSize = 2;

    /// <summary>The size of a segment header: the marker and the length.</summary>
    private const int JpegSegmentHeader = 4;

    /// <summary>The size of the frame header fields up to the component count.</summary>
    private const int FrameHeaderSize = 6;

    /// <summary>The offset of the height in a frame header.</summary>
    private const int FrameHeightOffset = 1;

    /// <summary>The offset of the width in a frame header.</summary>
    private const int FrameWidthOffset = 3;

    /// <summary>The offset of the component count in a frame header.</summary>
    private const int FrameComponentsOffset = 5;

    /// <summary>The sample precision that the host decodes.</summary>
    private const byte SamplePrecision = 8;

    /// <summary>The component count of a color image.</summary>
    private const int ColorComponents = 3;

    /// <summary>The component count of a CMYK image.</summary>
    private const int CmykComponents = 4;

    /// <summary>Reads the header of a JPEG image up to its frame header.</summary>
    /// <param name="jpeg">The encoded image, or its first bytes.</param>
    /// <param name="header">The header.</param>
    /// <returns>The outcome.</returns>
    private static ImageHeaderStatus ReadJpeg(ReadOnlySpan<byte> jpeg, out ImageHeader? header)
    {
        header = null;
        int position = MarkerSize;
        while (position <= jpeg.Length - JpegSegmentHeader)
        {
            byte marker = jpeg[position + 1];
            if (EndsBeforeFrame(jpeg[position], marker))
            {
                return ImageHeaderStatus.Invalid;
            }

            if (marker == MarkerPrefix)
            {
                position++;
                continue;
            }

            if (HasNoLength(marker))
            {
                position += MarkerSize;
                continue;
            }

            int length = BinaryPrimitives.ReadUInt16BigEndian(jpeg[(position + MarkerSize)..]);
            if (length < MarkerSize)
            {
                return ImageHeaderStatus.Invalid;
            }

            if (position + MarkerSize + length > jpeg.Length)
            {
                return ImageHeaderStatus.NeedMore;
            }

            if (IsFrameMarker(marker))
            {
                return ReadJpegFrameWithDensity(jpeg, marker, jpeg.Slice(position + JpegSegmentHeader, length - MarkerSize), out header);
            }

            position += MarkerSize + length;
        }

        return ImageHeaderStatus.NeedMore;
    }

    /// <summary>Reads the frame header of a JPEG image and the resolution that precedes the first scan.</summary>
    /// <param name="jpeg">The encoded image, or its first bytes.</param>
    /// <param name="marker">The start-of-frame marker.</param>
    /// <param name="frame">The payload of the frame header.</param>
    /// <param name="header">The header.</param>
    /// <returns>The outcome.</returns>
    private static ImageHeaderStatus ReadJpegFrameWithDensity(ReadOnlySpan<byte> jpeg, byte marker, ReadOnlySpan<byte> frame, out ImageHeader? header)
    {
        var status = ReadJpegFrame(marker, frame, out var withoutDpi);
        header = null;
        return status == ImageHeaderStatus.Ready ? ReadJpegDensity(jpeg, withoutDpi!, out header) : status;
    }

    /// <summary>Tells whether the segment at a position cannot lead to a frame header.</summary>
    /// <param name="prefix">The byte before the marker code.</param>
    /// <param name="marker">The marker code.</param>
    /// <returns>Whether the prefix is missing or the marker ends the headers.</returns>
    private static bool EndsBeforeFrame(byte prefix, byte marker) => prefix != MarkerPrefix || marker is StartOfScan or EndOfImage;

    /// <summary>Tells whether a marker stands alone, without a length and payload.</summary>
    /// <param name="marker">The marker code.</param>
    /// <returns>Whether the marker is the temporary marker, a restart marker or the start of image.</returns>
    private static bool HasNoLength(byte marker) => marker is Temporary or (>= FirstRestart and <= StartOfImage);

    /// <summary>Tells whether the host decodes a frame type and sample precision.</summary>
    /// <param name="marker">The start-of-frame marker.</param>
    /// <param name="precision">The sample precision in bits.</param>
    /// <returns>Whether the frame is sequential or progressive with eight bit samples.</returns>
    private static bool IsDecodableFrame(byte marker, byte precision) => marker is BaselineFrame or ExtendedFrame or ProgressiveFrame && precision == SamplePrecision;

    /// <summary>Tells whether a marker starts a frame header: a start-of-frame marker other than the table and arithmetic conditioning markers.</summary>
    /// <param name="marker">The marker code.</param>
    /// <returns>Whether the marker is a start-of-frame marker.</returns>
    private static bool IsFrameMarker(byte marker) => marker is >= FirstFrameMarker and <= LastFrameMarker && marker is not (DefineHuffman or JpegExtension or ArithmeticConditioning);

    /// <summary>Reads the frame header of a JPEG image.</summary>
    /// <param name="marker">The start-of-frame marker.</param>
    /// <param name="frame">The payload of the frame header.</param>
    /// <param name="header">The header.</param>
    /// <returns>Ready for a sequential or progressive frame of eight bit samples with one, three or four components.</returns>
    private static ImageHeaderStatus ReadJpegFrame(byte marker, ReadOnlySpan<byte> frame, out ImageHeader? header)
    {
        header = null;
        if (frame.Length < FrameHeaderSize)
        {
            return ImageHeaderStatus.Invalid;
        }

        int height = BinaryPrimitives.ReadUInt16BigEndian(frame[FrameHeightOffset..]);
        int width = BinaryPrimitives.ReadUInt16BigEndian(frame[FrameWidthOffset..]);
        var format = JpegFormat(frame[FrameComponentsOffset]);
        if (!IsDecodableFrame(marker, frame[0]) || height == 0 || width == 0 || format is null)
        {
            return ImageHeaderStatus.Unsupported;
        }

        header = WithoutDpi(width, height, format.Value);
        return ImageHeaderStatus.Ready;
    }

    /// <summary>Gets the pixel format that a Windows imaging codec reports for a JPEG image.</summary>
    /// <param name="components">The number of components of the frame.</param>
    /// <returns>Gray, true color or CMYK; null for any other count.</returns>
    private static PixelFormat? JpegFormat(int components) => components switch
    {
        1 => PixelFormats.Gray8,
        ColorComponents => PixelFormats.Bgr24,
        CmykComponents => PixelFormats.Cmyk32,
        _ => null,
    };
}

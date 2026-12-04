// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;

namespace System.Windows.Media.Imaging;

/// <summary>Recognizes encoded color images whose WIC decoder gives pixels without alpha, which WPF then converts to <c>Bgr32</c>.</summary>
internal static class OpaqueImageProbe
{
    /// <summary>The marker prefix of a JPEG segment.</summary>
    private const byte MarkerPrefix = 0xFF;

    /// <summary>The start-of-scan marker, after which no frame header follows.</summary>
    private const byte StartOfScan = 0xDA;

    /// <summary>The end-of-image marker.</summary>
    private const byte EndOfImage = 0xD9;

    /// <summary>The size of the start-of-image marker.</summary>
    private const int SoiSize = 2;

    /// <summary>The size of a segment header: the marker and the length.</summary>
    private const int SegmentHeader = 4;

    /// <summary>The offset of the component count in a frame header payload.</summary>
    private const int ComponentCountOffset = 5;

    /// <summary>The number of components of a gray image.</summary>
    private const int GrayComponents = 1;

    /// <summary>The size of the PNG signature.</summary>
    private const int PngSignatureSize = 8;

    /// <summary>The size of a PNG chunk header and its checksum.</summary>
    private const int ChunkOverhead = 12;

    /// <summary>The offset of the color type in a PNG file whose first chunk is the header.</summary>
    private const int PngColorTypeOffset = 25;

    /// <summary>The PNG color type of true color without alpha.</summary>
    private const byte PngTrueColor = 2;

    /// <summary>The maximum number of PNG chunks inspected.</summary>
    private const int MaxChunks = 64;

    /// <summary>The marker code range start of the frame headers.</summary>
    private const byte FirstFrameMarker = 0xC0;

    /// <summary>The marker code range end of the frame headers.</summary>
    private const byte LastFrameMarker = 0xCF;

    /// <summary>The marker of the Huffman tables, which lies inside the range of the frame markers.</summary>
    private const byte DefineHuffman = 0xC4;

    /// <summary>The reserved marker that lies inside the range of the frame markers.</summary>
    private const byte JpegExtension = 0xC8;

    /// <summary>The marker of the arithmetic coding conditioning, which lies inside the range of the frame markers.</summary>
    private const byte ArithmeticConditioning = 0xCC;

    /// <summary>Tells whether an encoded image decodes to true color pixels without alpha.</summary>
    /// <param name="bytes">The encoded image.</param>
    /// <returns>True for JPEG images of three or four components and PNG images of true color without a transparency chunk.</returns>
    internal static bool IsOpaqueColor(ReadOnlySpan<byte> bytes) => BitmapContainers.Detect(bytes) switch
    {
        BitmapContainerFormat.Jpeg => IsColorJpeg(bytes),
        BitmapContainerFormat.Png => IsOpaqueTrueColorPng(bytes),
        _ => false,
    };

    /// <summary>Tells whether a JPEG image has more than one component.</summary>
    /// <param name="jpeg">The encoded image.</param>
    /// <returns>Whether the frame header declares color components.</returns>
    private static bool IsColorJpeg(ReadOnlySpan<byte> jpeg)
    {
        for (var position = SoiSize; position <= jpeg.Length - SegmentHeader && jpeg[position] == MarkerPrefix;)
        {
            var marker = jpeg[position + 1];
            if (marker is StartOfScan or EndOfImage)
            {
                return false;
            }

            var length = BinaryPrimitives.ReadUInt16BigEndian(jpeg[(position + SoiSize)..]);
            if (length < SoiSize || position + SoiSize + length > jpeg.Length)
            {
                return false;
            }

            if (IsFrameMarker(marker))
            {
                var payload = jpeg.Slice(position + SegmentHeader, length - SoiSize);
                return payload.Length > ComponentCountOffset && payload[ComponentCountOffset] > GrayComponents;
            }

            position += SoiSize + length;
        }

        return false;
    }

    /// <summary>Tells whether a marker starts a frame header: a start-of-frame marker other than the table and arithmetic conditioning markers.</summary>
    /// <param name="marker">The marker code.</param>
    /// <returns>Whether the marker is a start-of-frame marker.</returns>
    private static bool IsFrameMarker(byte marker) => marker is >= FirstFrameMarker and <= LastFrameMarker && marker is not (DefineHuffman or JpegExtension or ArithmeticConditioning);

    /// <summary>Tells whether a PNG image is 8 or 16 bit true color without a transparency chunk.</summary>
    /// <param name="png">The encoded image.</param>
    /// <returns>Whether the color type is true color and no <c>tRNS</c> chunk precedes the image data.</returns>
    private static bool IsOpaqueTrueColorPng(ReadOnlySpan<byte> png)
    {
        if (png.Length <= PngColorTypeOffset || png[PngColorTypeOffset] != PngTrueColor)
        {
            return false;
        }

        var position = PngSignatureSize;
        for (var count = 0; count < MaxChunks && position <= png.Length - ChunkOverhead; count++)
        {
            var length = BinaryPrimitives.ReadUInt32BigEndian(png[position..]);
            if (length > png.Length - position - ChunkOverhead)
            {
                return false;
            }

            var type = png.Slice(position + sizeof(uint), sizeof(uint));
            if (type.SequenceEqual("IDAT"u8))
            {
                return true;
            }

            if (type.SequenceEqual("tRNS"u8))
            {
                return false;
            }

            position += ChunkOverhead + (int)length;
        }

        return false;
    }
}

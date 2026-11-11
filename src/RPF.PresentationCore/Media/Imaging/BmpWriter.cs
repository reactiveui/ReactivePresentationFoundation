// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;

namespace System.Windows.Media.Imaging;

/// <summary>Writes uncompressed Windows bitmap files.</summary>
internal static class BmpWriter
{
    /// <summary>The size of the file header.</summary>
    private const int FileHeaderSize = 14;

    /// <summary>The size of a core information header.</summary>
    private const int InfoHeaderSize = 40;

    /// <summary>The size of a version 4 information header.</summary>
    private const int V4HeaderSize = 108;

    /// <summary>The row alignment in bytes.</summary>
    private const int RowAlignment = 4;

    /// <summary>The row alignment in bits.</summary>
    private const int RowAlignmentBits = RowAlignment * 8;

    /// <summary>The offset of the width field.</summary>
    private const int WidthOffset = 4;

    /// <summary>The plane count of every bitmap.</summary>
    private const short SinglePlane = 1;

    /// <summary>The bytes in a 24-bit pixel.</summary>
    private const int BytesPerRgb = 3;

    /// <summary>The meters per inch used to convert resolution.</summary>
    private const double MetersPerInch = 0.0254;

    /// <summary>The bits in a 24-bit pixel.</summary>
    private const int Rgb24 = 24;

    /// <summary>The bits in a 32-bit pixel.</summary>
    private const int Argb32 = 32;

    /// <summary>The bit-field compression code.</summary>
    private const int BitFields = 3;

    /// <summary>The offset of the compression field.</summary>
    private const int CompressionOffset = 16;

    /// <summary>The offset of the horizontal resolution field.</summary>
    private const int ResolutionOffset = 24;

    /// <summary>The offset of the bit count field.</summary>
    private const int BitCountOffset = 14;

    /// <summary>The offset of the vertical resolution field.</summary>
    private const int VerticalResolutionOffset = 28;

    /// <summary>The offset of the red mask field.</summary>
    private const int MaskOffset = 40;

    /// <summary>The offset of the image size field.</summary>
    private const int ImageSizeOffset = 20;

    /// <summary>The offset of the height field.</summary>
    private const int HeightOffset = 8;

    /// <summary>The offset of the pixel data offset field.</summary>
    private const int DataOffsetField = 10;

    /// <summary>The offset of the file size field.</summary>
    private const int FileSizeField = 2;

    /// <summary>The offset of the plane count field.</summary>
    private const int PlanesOffset = 12;

    /// <summary>The offset of the color-space type field.</summary>
    private const int ColorSpaceOffset = 56;

    /// <summary>The sRGB color-space type, "sRGB" little endian.</summary>
    private const uint SrgbSpace = 0x73524742;

    /// <summary>The red channel mask.</summary>
    private const uint RedMask = 0x00FF0000;

    /// <summary>The green channel mask.</summary>
    private const uint GreenMask = 0x0000FF00;

    /// <summary>The blue channel mask.</summary>
    private const uint BlueMask = 0x000000FF;

    /// <summary>The alpha channel mask.</summary>
    private const uint AlphaMask = 0xFF000000;

    /// <summary>The channel masks of a 32-bit pixel.</summary>
    private static readonly uint[] Masks = [RedMask, GreenMask, BlueMask, AlphaMask];

    /// <summary>Encodes a frame as a bottom-up 24-bit or 32-bit bitmap.</summary>
    /// <param name="frame">The frame.</param>
    /// <returns>The BMP file bytes.</returns>
    internal static byte[] Encode(EncoderFrame frame)
    {
        var withAlpha = !frame.IsOpaque;
        var headerSize = withAlpha ? V4HeaderSize : InfoHeaderSize;
        var bits = withAlpha ? Argb32 : Rgb24;
        var stride = (((frame.Width * bits) + RowAlignmentBits - 1) / RowAlignmentBits) * RowAlignment;
        var dataOffset = FileHeaderSize + headerSize;
        var file = new byte[checked(dataOffset + (stride * frame.Height))];
        file[0] = (byte)'B';
        file[1] = (byte)'M';
        BinaryPrimitives.WriteInt32LittleEndian(file.AsSpan(FileSizeField), file.Length);
        BinaryPrimitives.WriteInt32LittleEndian(file.AsSpan(DataOffsetField), dataOffset);
        WriteInfoHeader(file.AsSpan(FileHeaderSize, headerSize), frame, bits, stride, withAlpha);
        WritePixels(file.AsSpan(dataOffset), frame, bits, stride);
        return file;
    }

    /// <summary>Converts dots per inch to pixels per meter.</summary>
    /// <param name="dpi">The resolution.</param>
    /// <returns>The pixels per meter.</returns>
    private static int PixelsPerMeter(double dpi) => (int)Math.Round(dpi / MetersPerInch);

    /// <summary>Writes the information header.</summary>
    /// <param name="header">The header span.</param>
    /// <param name="frame">The frame.</param>
    /// <param name="bits">The bits per pixel.</param>
    /// <param name="stride">The row stride.</param>
    /// <param name="withAlpha">Whether the version 4 header is used.</param>
    private static void WriteInfoHeader(Span<byte> header, EncoderFrame frame, int bits, int stride, bool withAlpha)
    {
        BinaryPrimitives.WriteInt32LittleEndian(header, header.Length);
        BinaryPrimitives.WriteInt32LittleEndian(header[WidthOffset..], frame.Width);
        BinaryPrimitives.WriteInt32LittleEndian(header[HeightOffset..], frame.Height);
        BinaryPrimitives.WriteInt16LittleEndian(header[PlanesOffset..], SinglePlane);
        BinaryPrimitives.WriteInt16LittleEndian(header[BitCountOffset..], (short)bits);
        BinaryPrimitives.WriteInt32LittleEndian(header[ImageSizeOffset..], stride * frame.Height);
        BinaryPrimitives.WriteInt32LittleEndian(header[ResolutionOffset..], PixelsPerMeter(frame.DpiX));
        BinaryPrimitives.WriteInt32LittleEndian(header[VerticalResolutionOffset..], PixelsPerMeter(frame.DpiY));
        if (!withAlpha)
        {
            return;
        }

        BinaryPrimitives.WriteInt32LittleEndian(header[CompressionOffset..], BitFields);
        for (var i = 0; i < Masks.Length; i++)
        {
            BinaryPrimitives.WriteUInt32LittleEndian(header[(MaskOffset + (i * sizeof(uint)))..], Masks[i]);
        }

        BinaryPrimitives.WriteUInt32LittleEndian(header[ColorSpaceOffset..], SrgbSpace);
    }

    /// <summary>Writes the bottom-up pixel rows.</summary>
    /// <param name="destination">The pixel destination.</param>
    /// <param name="frame">The frame.</param>
    /// <param name="bits">The bits per pixel.</param>
    /// <param name="stride">The destination row stride.</param>
    private static void WritePixels(Span<byte> destination, EncoderFrame frame, int bits, int stride)
    {
        var sourceStride = frame.Width * EncoderFrame.BytesPerPixel;
        for (var y = 0; y < frame.Height; y++)
        {
            var source = frame.Pixels.AsSpan((frame.Height - 1 - y) * sourceStride, sourceStride);
            var row = destination.Slice(y * stride, stride);
            if (bits == Argb32)
            {
                source.CopyTo(row);
                continue;
            }

            for (var x = 0; x < frame.Width; x++)
            {
                source.Slice(x * EncoderFrame.BytesPerPixel, BytesPerRgb).CopyTo(row[(x * BytesPerRgb)..]);
            }
        }
    }
}

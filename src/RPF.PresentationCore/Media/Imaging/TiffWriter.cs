// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media.Imaging;

/// <summary>Writes little-endian uncompressed TIFF files with one IFD per frame.</summary>
internal static class TiffWriter
{
    /// <summary>The number of resolution rationals per frame.</summary>
    private const int ResolutionCount = 2;

    /// <summary>The size of the file header.</summary>
    private const int HeaderSize = 8;

    /// <summary>The size of a directory entry.</summary>
    private const int EntrySize = 12;

    /// <summary>The size of a rational value.</summary>
    private const int RationalSize = 8;

    /// <summary>The size of the bits-per-sample array.</summary>
    private const int BitsArraySize = 8;

    /// <summary>The TIFF magic number.</summary>
    private const ushort Magic = 42;

    /// <summary>The short field type.</summary>
    private const ushort ShortType = 3;

    /// <summary>The long field type.</summary>
    private const ushort LongType = 4;

    /// <summary>The rational field type.</summary>
    private const ushort RationalType = 5;

    /// <summary>The photometric interpretation for RGB data.</summary>
    private const ushort PhotometricRgb = 2;

    /// <summary>The resolution unit for inches.</summary>
    private const ushort InchUnit = 2;

    /// <summary>The extra sample type for unassociated alpha.</summary>
    private const ushort UnassociatedAlpha = 2;

    /// <summary>The number of bits in each sample.</summary>
    private const ushort BitsPerSample = 8;

    /// <summary>The fixed denominator of resolution values.</summary>
    private const int ResolutionScale = 1000;

    /// <summary>The samples per pixel without alpha.</summary>
    private const int RgbSamples = 3;

    /// <summary>The number of directory entries without the extra samples tag.</summary>
    private const int BaseEntries = 11;

    /// <summary>The offset of the green channel in a BGRA pixel.</summary>
    private const int GreenOffset = 1;

    /// <summary>The offset of the red channel in a BGRA pixel.</summary>
    private const int RedOffset = 2;

    /// <summary>The offset of the alpha channel in a BGRA pixel.</summary>
    private const int AlphaOffset = 3;

    /// <summary>The size of the entry count field.</summary>
    private const int CountFieldSize = 2;

    /// <summary>The size of the next-directory offset field.</summary>
    private const int NextFieldSize = 4;

    /// <summary>Encodes frames as a multi-page TIFF.</summary>
    /// <param name="frames">The frames.</param>
    /// <returns>The TIFF file bytes.</returns>
    internal static byte[] Encode(IReadOnlyList<EncoderFrame> frames)
    {
        using MemoryStream output = new();
        using BinaryWriter writer = new(output);
        writer.Write((byte)'I');
        writer.Write((byte)'I');
        writer.Write(Magic);
        writer.Write(HeaderSize + PixelBytes(frames[0]) + BitsArraySize + (RationalSize * ResolutionCount));
        for (var i = 0; i < frames.Count; i++)
        {
            WriteFrame(writer, frames[i], i == frames.Count - 1);
        }

        writer.Flush();
        return output.ToArray();
    }

    /// <summary>Gets the byte count of a frame's samples, padded to a word boundary.</summary>
    /// <param name="frame">The frame.</param>
    /// <returns>The padded sample bytes.</returns>
    private static int PixelBytes(EncoderFrame frame)
    {
        var length = frame.Width * frame.Height * (frame.IsOpaque ? RgbSamples : EncoderFrame.BytesPerPixel);
        return length + (length & 1);
    }

    /// <summary>Writes an entry whose value is stored inline.</summary>
    /// <param name="writer">The destination.</param>
    /// <param name="tag">The tag number.</param>
    /// <param name="type">The field type.</param>
    /// <param name="count">The value count.</param>
    /// <param name="value">The inline value or offset.</param>
    private static void WriteEntry(BinaryWriter writer, TiffTag tag, ushort type, int count, int value)
    {
        writer.Write((ushort)tag);
        writer.Write(type);
        writer.Write(count);
        writer.Write(value);
    }

    /// <summary>Writes a one-element short entry.</summary>
    /// <param name="writer">The destination.</param>
    /// <param name="tag">The tag number.</param>
    /// <param name="value">The value.</param>
    private static void WriteShort(BinaryWriter writer, TiffTag tag, int value) => WriteEntry(writer, tag, ShortType, 1, value);

    /// <summary>Writes a one-element long entry.</summary>
    /// <param name="writer">The destination.</param>
    /// <param name="tag">The tag number.</param>
    /// <param name="value">The value.</param>
    private static void WriteLong(BinaryWriter writer, TiffTag tag, int value) => WriteEntry(writer, tag, LongType, 1, value);

    /// <summary>Writes the interleaved RGB or RGBA samples, padded to a word boundary.</summary>
    /// <param name="writer">The destination.</param>
    /// <param name="frame">The frame.</param>
    /// <param name="samples">The samples per pixel.</param>
    private static void WritePixels(BinaryWriter writer, EncoderFrame frame, int samples)
    {
        var data = new byte[PixelBytes(frame)];
        var pixelCount = frame.Width * frame.Height;
        for (var i = 0; i < pixelCount; i++)
        {
            var source = i * EncoderFrame.BytesPerPixel;
            var target = i * samples;
            data[target] = frame.Pixels[source + RedOffset];
            data[target + 1] = frame.Pixels[source + GreenOffset];
            data[target + RedOffset] = frame.Pixels[source];
            if (samples > RgbSamples)
            {
                data[target + AlphaOffset] = frame.Pixels[source + AlphaOffset];
            }
        }

        writer.Write(data);
    }

    /// <summary>Writes a resolution rational.</summary>
    /// <param name="writer">The destination.</param>
    /// <param name="dpi">The dots per inch.</param>
    private static void WriteResolution(BinaryWriter writer, double dpi)
    {
        writer.Write((int)Math.Round(dpi * ResolutionScale));
        writer.Write(ResolutionScale);
    }

    /// <summary>Writes a frame's pixels, auxiliary values and directory.</summary>
    /// <param name="writer">The destination.</param>
    /// <param name="frame">The frame.</param>
    /// <param name="last">Whether this is the last frame.</param>
    private static void WriteFrame(BinaryWriter writer, EncoderFrame frame, bool last)
    {
        var samples = frame.IsOpaque ? RgbSamples : EncoderFrame.BytesPerPixel;
        var start = (int)writer.BaseStream.Position;
        var pixelBytes = PixelBytes(frame);
        var bitsAt = start + pixelBytes;
        var horizontalResolution = bitsAt + BitsArraySize;
        var verticalResolution = horizontalResolution + RationalSize;
        var entries = samples > RgbSamples ? BaseEntries + 1 : BaseEntries;
        var directoryAt = verticalResolution + RationalSize;
        WritePixels(writer, frame, samples);
        for (var i = 0; i < EncoderFrame.BytesPerPixel; i++)
        {
            writer.Write(BitsPerSample);
        }

        WriteResolution(writer, frame.DpiX);
        WriteResolution(writer, frame.DpiY);
        writer.Write((ushort)entries);
        WriteLong(writer, TiffTag.ImageWidth, frame.Width);
        WriteLong(writer, TiffTag.ImageLength, frame.Height);
        WriteEntry(writer, TiffTag.BitsPerSampleTag, ShortType, samples, bitsAt);
        WriteShort(writer, TiffTag.Compression, 1);
        WriteShort(writer, TiffTag.Photometric, PhotometricRgb);
        WriteLong(writer, TiffTag.StripOffsets, start);
        WriteShort(writer, TiffTag.SamplesPerPixel, samples);
        WriteLong(writer, TiffTag.RowsPerStrip, frame.Height);
        WriteLong(writer, TiffTag.StripByteCounts, pixelBytes);
        WriteEntry(writer, TiffTag.XResolution, RationalType, 1, horizontalResolution);
        WriteEntry(writer, TiffTag.YResolution, RationalType, 1, verticalResolution);
        WriteShort(writer, TiffTag.ResolutionUnit, InchUnit);
        if (samples > RgbSamples)
        {
            WriteShort(writer, TiffTag.ExtraSamples, UnassociatedAlpha);
        }

        writer.Write(last ? 0 : directoryAt + CountFieldSize + (entries * EntrySize) + NextFieldSize);
    }
}

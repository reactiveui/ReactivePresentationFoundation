// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media.Imaging;

/// <summary>Writes little-endian TIFF files with one IFD per frame.</summary>
internal static partial class TiffWriter
{
    /// <summary>Twelve structural entries plus an alpha channel and a thumbnail pointer.</summary>
    private const int ImageDirectoryCapacity = 14;

    /// <summary>The tag of the sub-directories, whose first directory holds the thumbnail.</summary>
    private const ushort SubIfdsTag = 330;

    /// <summary>The name of the thumbnail directory block.</summary>
    private const string ThumbnailName = "{ushort=330}";

    /// <summary>The XMP packet tag.</summary>
    private const ushort XmpTag = 700;

    /// <summary>The IPTC-NAA records tag.</summary>
    private const ushort IptcTag = 33_723;

    /// <summary>The tag of the Photoshop image resources.</summary>
    private const ushort ResourcesTag = 34_377;

    /// <summary>The BYTE field type.</summary>
    private const ushort ByteType = 1;

    /// <summary>The UNDEFINED field type.</summary>
    private const ushort UndefinedType = 7;

    /// <summary>The size of the file header.</summary>
    private const int HeaderSize = 8;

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

    /// <summary>The offset of the green channel in a BGRA pixel.</summary>
    private const int GreenOffset = 1;

    /// <summary>The offset of the red channel in a BGRA pixel.</summary>
    private const int RedOffset = 2;

    /// <summary>The offset of the alpha channel in a BGRA pixel.</summary>
    private const int AlphaOffset = 3;

    /// <summary>The size of the next-directory offset field.</summary>
    private const int NextFieldSize = 4;

    /// <summary>Encodes frames as a multi-page TIFF.</summary>
    /// <param name="frames">The frames.</param>
    /// <param name="compression">The requested compression.</param>
    /// <returns>The TIFF file bytes.</returns>
    internal static byte[] Encode(IReadOnlyList<EncoderFrame> frames, TiffCompressOption compression)
    {
        using MemoryStream output = new();
        using BinaryWriter writer = new(output);
        writer.Write((byte)'I');
        writer.Write((byte)'I');
        writer.Write(Magic);
        writer.Write(0);
        var previousNext = HeaderSize - NextFieldSize;
        for (var i = 0; i < frames.Count; i++)
        {
            var (directory, nextField) = WriteFrame(writer, frames[i], compression);
            Patch(writer, previousNext, directory);
            previousNext = nextField;
        }

        writer.Flush();
        return output.ToArray();
    }

    /// <summary>Adds the XMP and IPTC packets and the Photoshop image resources as raw directory entries.</summary>
    /// <param name="entries">The entries.</param>
    /// <param name="output">The destination.</param>
    /// <param name="parts">The metadata blocks, or null.</param>
    internal static void AddPackets(List<TiffEntry> entries, Stream output, FrameMetadataParts? parts)
    {
        if (parts?.Xmp is { Values.Count: > 0 } xmp)
        {
            var packet = XmpMetadataWriter.Write(xmp);
            entries.Add(TiffIfdWriter.StoreValue(output, XmpTag, ByteType, (uint)packet.Length, packet));
        }

        if (parts?.Iptc is { } iptc && IptcMetadataWriter.Write(iptc) is { Length: > 0 } records)
        {
            entries.Add(TiffIfdWriter.StoreValue(output, IptcTag, UndefinedType, (uint)records.Length, records));
        }

        if (parts?.Resources is { } resources && PhotoshopResourceWriter.Build(resources) is { Length: > 0 } blocks)
        {
            entries.Add(TiffIfdWriter.StoreValue(output, ResourcesTag, ByteType, (uint)blocks.Length, blocks));
        }
    }

    /// <summary>Gets the byte count of a frame's samples, padded to a word boundary.</summary>
    /// <param name="frame">The frame.</param>
    /// <returns>The padded sample bytes.</returns>
    private static int PixelBytes(EncoderFrame frame)
    {
        var length = frame.Width * frame.Height * (frame.IsOpaque ? RgbSamples : EncoderFrame.BytesPerPixel);
        return length + (length & 1);
    }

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

    /// <summary>Overwrites a 32-bit offset that was written before its target was known.</summary>
    /// <param name="writer">The destination.</param>
    /// <param name="field">The position of the field.</param>
    /// <param name="value">The offset.</param>
    private static void Patch(BinaryWriter writer, int field, int value)
    {
        writer.Flush();
        var end = writer.BaseStream.Position;
        writer.BaseStream.Position = field;
        writer.Write(value);
        writer.Flush();
        writer.BaseStream.Position = end;
    }

    /// <summary>Builds the directory entries of the structural tags.</summary>
    /// <param name="frame">The frame.</param>
    /// <param name="start">The offset of the samples.</param>
    /// <param name="samples">The samples per pixel.</param>
    /// <param name="resolutions">The offsets of the two resolution rationals.</param>
    /// <returns>The entries.</returns>
    private static List<TiffEntry> StructuralEntries(EncoderFrame frame, int start, int samples, (int X, int Y) resolutions)
    {
        var bitsAt = start + PixelBytes(frame);
        List<TiffEntry> entries =
        [
            with(capacity: ImageDirectoryCapacity),
            new((ushort)TiffTag.ImageWidth, LongType, 1, (uint)frame.Width),
            new((ushort)TiffTag.ImageLength, LongType, 1, (uint)frame.Height),
            new((ushort)TiffTag.BitsPerSampleTag, ShortType, (uint)samples, (uint)bitsAt),
            new((ushort)TiffTag.Compression, ShortType, 1, 1),
            new((ushort)TiffTag.Photometric, ShortType, 1, PhotometricRgb),
            new((ushort)TiffTag.StripOffsets, LongType, 1, (uint)start),
            new((ushort)TiffTag.SamplesPerPixel, ShortType, 1, (uint)samples),
            new((ushort)TiffTag.RowsPerStrip, LongType, 1, (uint)frame.Height),
            new((ushort)TiffTag.StripByteCounts, LongType, 1, (uint)PixelBytes(frame)),
            new((ushort)TiffTag.XResolution, RationalType, 1, (uint)resolutions.X),
            new((ushort)TiffTag.YResolution, RationalType, 1, (uint)resolutions.Y),
            new((ushort)TiffTag.ResolutionUnit, ShortType, 1, InchUnit),
        ];
        if (samples > RgbSamples)
        {
            entries.Add(new((ushort)TiffTag.ExtraSamples, ShortType, 1, UnassociatedAlpha));
        }

        return entries;
    }

    /// <summary>Writes the pixels, the values that the structural tags point at and returns the structural entries of an image.</summary>
    /// <param name="writer">The destination.</param>
    /// <param name="image">The pixels of the frame or of its thumbnail.</param>
    /// <param name="compression">The requested compression.</param>
    /// <returns>The entries of the structural tags.</returns>
    private static List<TiffEntry> WriteImage(BinaryWriter writer, EncoderFrame image, TiffCompressOption compression)
    {
        var bilevel = image.NativePixels is not null && image.NativeFormat == PixelFormats.BlackWhite;
        var scheme = bilevel ? BilevelScheme(compression) : ColorScheme(compression);
        if (bilevel || scheme != NoCompression)
        {
            return WriteStrips(writer, image, scheme);
        }

        var samples = image.IsOpaque ? RgbSamples : EncoderFrame.BytesPerPixel;
        var start = (int)writer.BaseStream.Position;
        WritePixels(writer, image, samples);
        for (var i = 0; i < EncoderFrame.BytesPerPixel; i++)
        {
            writer.Write(BitsPerSample);
        }

        var horizontalResolution = (int)writer.BaseStream.Position;
        WriteResolution(writer, image.DpiX);
        var verticalResolution = (int)writer.BaseStream.Position;
        WriteResolution(writer, image.DpiY);
        return StructuralEntries(image, start, samples, (horizontalResolution, verticalResolution));
    }

    /// <summary>Finds the thumbnail directory block of the metadata of a frame.</summary>
    /// <param name="parts">The metadata blocks, or null.</param>
    /// <returns>The block, or null when the metadata has none.</returns>
    private static MetadataNode? FindThumbnailBlock(FrameMetadataParts? parts) =>
        parts?.Ifd is { } ifd && ifd.Values.TryGetValue(ThumbnailName, out var value) ? value as MetadataNode : null;

    /// <summary>Writes the thumbnail directory of a frame, when it has a thumbnail image or a thumbnail block, and adds its pointer.</summary>
    /// <param name="entries">The entries of the directory of the frame.</param>
    /// <param name="writer">The destination.</param>
    /// <param name="frame">The frame.</param>
    /// <param name="parts">The metadata blocks, or null.</param>
    private static void AddThumbnail(List<TiffEntry> entries, BinaryWriter writer, EncoderFrame frame, FrameMetadataParts? parts)
    {
        var block = FindThumbnailBlock(parts);
        if (frame.Thumbnail is null && block is null)
        {
            return;
        }

        List<TiffEntry> structural = frame.Thumbnail is null ? [] : WriteImage(writer, frame.Thumbnail, TiffCompressOption.Default);
        writer.Flush();
        var all = TiffIfdWriter.Prepare(block ?? new MetadataNode(), writer.BaseStream, structural);
        var directory = TiffIfdWriter.WriteDirectory(writer.BaseStream, all, 0, out _);
        entries.Add(new(SubIfdsTag, LongType, 1, (uint)directory));
    }

    /// <summary>Writes a frame's pixels, auxiliary values, metadata values, thumbnail and directory.</summary>
    /// <param name="writer">The destination.</param>
    /// <param name="frame">The frame.</param>
    /// <param name="compression">The requested compression.</param>
    /// <returns>The offset of the directory and of its next-directory field.</returns>
    private static (int Directory, int NextField) WriteFrame(BinaryWriter writer, EncoderFrame frame, TiffCompressOption compression)
    {
        var entries = WriteImage(writer, frame, compression);
        var parts = FrameMetadataParts.From(frame.Metadata);
        AddPackets(entries, writer.BaseStream, parts);
        AddThumbnail(entries, writer, frame, parts);
        writer.Flush();
        var all = TiffIfdWriter.Prepare(parts?.Ifd ?? new MetadataNode(), writer.BaseStream, entries);
        var directory = TiffIfdWriter.WriteDirectory(writer.BaseStream, all, 0, out var nextField, MetadataPadding.Of(parts?.Ifd));
        return (directory, nextField);
    }
}

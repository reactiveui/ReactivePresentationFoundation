// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;

namespace System.Windows.Media.Imaging;

/// <summary>Writes JPEG XR image directories carrying optional frame data.</summary>
internal static partial class JpegXrEncoder
{
    /// <summary>The embedded ICC profile tag.</summary>
    private const ushort ProfileTag = 0x8773;

    /// <summary>The TIFF undefined byte type.</summary>
    private const ushort UndefinedType = 7;

    /// <summary>The JPEG XR image placement tag.</summary>
    private const ushort ImagePlacement = 0xBCC0;

    /// <summary>The JPEG XR alpha placement tag.</summary>
    private const ushort AlphaPlacement = 0xBCC2;

    /// <summary>Builds the directories separately so that each codestream is copied to the final file just once.</summary>
    /// <param name="plan">The main encoding plan.</param>
    /// <param name="frame">The frame and optional auxiliary data.</param>
    /// <param name="image">The primary codestream.</param>
    /// <param name="alpha">The planar alpha codestream, if present.</param>
    /// <returns>The complete file.</returns>
    private static byte[] WriteFrameContainer(JpegXrEncoderPlan plan, EncoderFrame frame, ReadOnlySpan<byte> image, ReadOnlySpan<byte> alpha)
    {
        using var header = new MemoryStream();
        header.SetLength(IfdOffset);
        header.Position = IfdOffset;
        var entries = ImageEntries(frame, plan.Orientation, GuidOffset, image.Length, alpha.Length, false);
        AddFrameMetadata(header, entries, frame);
        int directory = TiffIfdWriter.WriteDirectory(header, entries, 0, out int link);
        var preview = frame.Thumbnail is { } thumbnail ? WritePreview(header, thumbnail, link) : [];
        int imageStart = checked((int)header.Length);
        int alphaStart = checked(imageStart + image.Length + (image.Length & 1));
        int end = alpha.IsEmpty ? imageStart + image.Length : checked(alphaStart + alpha.Length);
        int previewStart = preview.Length == 0 ? end : checked(end + (end & 1));
        var container = preview.Length == 0 ? null : JpegXrContainer.Read(preview);
        var file = new byte[checked(previewStart + (preview.Length - (container?.ImageOffset ?? 0)))];
        var span = file.AsSpan();
        header.GetBuffer().AsSpan(0, imageStart).CopyTo(span);
        "II"u8.CopyTo(span);
        BinaryPrimitives.WriteUInt16LittleEndian(span[Number2..], 0x01BC);
        BinaryPrimitives.WriteInt32LittleEndian(span[Number4..], directory);
        JpegXrPixelFormats.WriteGuid(plan.Format.FormatIndex, span[GuidOffset..]);
        SetPlacement(span[directory..], imageStart, alphaStart);
        image.CopyTo(span[imageStart..]);
        if (!alpha.IsEmpty)
        {
            alpha.CopyTo(span[alphaStart..]);
        }

        if (container is not null)
        {
            int previewDirectory = BinaryPrimitives.ReadInt32LittleEndian(span[link..]);
            SetPlacement(span[previewDirectory..], previewStart, previewStart + container.AlphaOffset - container.ImageOffset);
            preview.AsSpan(container.ImageOffset).CopyTo(span[previewStart..]);
        }

        return file;
    }

    /// <summary>Creates structural entries ahead of user metadata, protecting the codec's dimensions and offsets.</summary>
    /// <param name="frame">The encoded source.</param>
    /// <param name="orientation">The stored orientation.</param>
    /// <param name="guid">The format GUID position.</param>
    /// <param name="image">The image byte count.</param>
    /// <param name="alpha">The alpha byte count.</param>
    /// <param name="preview">Whether this directory is a thumbnail.</param>
    /// <returns>The structural tags.</returns>
    private static List<TiffEntry> ImageEntries(EncoderFrame frame, int orientation, int guid, int image, int alpha, bool preview)
    {
        var entries = new List<TiffEntry>(AlphaEntries + 1)
        {
            new(0xBC01, ByteType, WordBits, (uint)guid),
            new(0xBC02, LongType, 1, (uint)orientation),
            new(0xBC04, LongType, 1, preview ? 1U : 0U),
            new(0xBC80, LongType, 1, (uint)frame.Width),
            new(0xBC81, LongType, 1, (uint)frame.Height),
            new(0xBC82, FloatType, 1, BitConverter.SingleToUInt32Bits((float)frame.DpiX)),
            new(0xBC83, FloatType, 1, BitConverter.SingleToUInt32Bits((float)frame.DpiY)),
            new(ImagePlacement, LongType, 1, 0),
            new(0xBCC1, LongType, 1, (uint)image),
        };
        if (alpha != 0)
        {
            entries.Add(new(AlphaPlacement, LongType, 1, 0));
            entries.Add(new(0xBCC3, LongType, 1, (uint)alpha));
        }

        return entries;
    }

    /// <summary>Adds frame-level WMP metadata and the first supplied color profile.</summary>
    /// <param name="output">The directory storage.</param>
    /// <param name="entries">The primary entries.</param>
    /// <param name="frame">The source frame.</param>
    private static void AddFrameMetadata(Stream output, List<TiffEntry> entries, EncoderFrame frame)
    {
        if (frame.ColorProfile?.ProfileSnapshot is { Length: > 0 } profile)
        {
            entries.Add(TiffIfdWriter.StoreValue(output, ProfileTag, UndefinedType, (uint)profile.Length, profile));
        }

        if (frame.Metadata?.FormatName != "wmphoto")
        {
            return;
        }

        var parts = FrameMetadataParts.From(frame.Metadata);
        if (parts?.Ifd is not { } directory)
        {
            throw new ArgumentException("Property cannot be found.", nameof(frame));
        }

        TiffWriter.AddPackets(entries, output, parts);
        _ = TiffIfdWriter.Prepare(directory, output, entries);
    }

    /// <summary>Encodes a thumbnail and links its reduced-image directory to the main image.</summary>
    /// <param name="output">The header.</param>
    /// <param name="thumbnail">The thumbnail pixels.</param>
    /// <param name="link">The primary directory's next field.</param>
    /// <returns>The encoded thumbnail.</returns>
    private static byte[] WritePreview(MemoryStream output, EncoderFrame thumbnail, int link)
    {
        int format = (int)thumbnail.NativeFormat.Id;
        var encoded = Encode(thumbnail.NativePixels ?? [], thumbnail.NativeStride, (thumbnail.Width, thumbnail.Height), format, new() { UseWpfQuality = true });
        var container = JpegXrContainer.Read(encoded);
        int guid = checked((int)output.Position);
        output.Write(encoded, GuidOffset, WordBits);
        var entries = ImageEntries(thumbnail, 0, guid, container.ImageByteCount, container.AlphaByteCount, true);
        int directory = TiffIfdWriter.WriteDirectory(output, entries, 0, out _);
        BinaryPrimitives.WriteInt32LittleEndian(output.GetBuffer().AsSpan(link), directory);
        return encoded;
    }

    /// <summary>Fills the absolute codestream positions after sorting and writing the directory.</summary>
    /// <param name="directory">The directory starting at the entry count.</param>
    /// <param name="image">The image offset.</param>
    /// <param name="alpha">The alpha offset.</param>
    private static void SetPlacement(Span<byte> directory, int image, int alpha)
    {
        int count = BinaryPrimitives.ReadUInt16LittleEndian(directory);
        for (int index = 0; index < count; index++)
        {
            var entry = directory[(sizeof(ushort) + (index * EntrySize))..];
            int tag = BinaryPrimitives.ReadUInt16LittleEndian(entry);
            if (tag is ImagePlacement or AlphaPlacement)
            {
                BinaryPrimitives.WriteInt32LittleEndian(entry[GuidOffset..], tag == ImagePlacement ? image : alpha);
            }
        }
    }
}

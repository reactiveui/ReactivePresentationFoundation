// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;

namespace System.Windows.Media.Imaging;

/// <summary>Reads the header of icon images.</summary>
internal static partial class ImageHeaderProbe
{
    /// <summary>The size of the icon directory header.</summary>
    private const int IcoHeaderSize = 6;

    /// <summary>The size of an icon directory entry.</summary>
    private const int IcoEntrySize = 16;

    /// <summary>The offset of the entry count in the directory header.</summary>
    private const int IcoCountOffset = 4;

    /// <summary>The offset of the payload length in an entry.</summary>
    private const int IcoLengthOffset = 8;

    /// <summary>The offset of the payload position in an entry.</summary>
    private const int IcoPayloadOffset = 12;

    /// <summary>The number of bytes of a PNG signature and header chunk start that give the size of an embedded PNG.</summary>
    private const int IcoPngHeaderLength = 24;

    /// <summary>The offset of the width of an embedded PNG.</summary>
    private const int IcoPngWidthOffset = 16;

    /// <summary>The offset of the height of an embedded PNG.</summary>
    private const int IcoPngHeightOffset = 20;

    /// <summary>The offset of the chunk type of an embedded PNG.</summary>
    private const int IcoPngTypeOffset = 12;

    /// <summary>The size of the core bitmap header.</summary>
    private const int IcoCoreHeaderSize = 12;

    /// <summary>The size of the info bitmap header.</summary>
    private const int IcoInfoHeaderSize = 40;

    /// <summary>The offset of the width in a bitmap header.</summary>
    private const int IcoDibWidthOffset = 4;

    /// <summary>The offset of the doubled height in an info bitmap header.</summary>
    private const int IcoDibHeightOffset = 8;

    /// <summary>The offset of the doubled height in a core bitmap header.</summary>
    private const int IcoCoreHeightOffset = 6;

    /// <summary>The factor between the height of an icon bitmap and its stored height, which includes the mask.</summary>
    private const int IcoHeightFactor = 2;

    /// <summary>The signature of a PNG image.</summary>
    private static readonly byte[] PngSignatureBytes = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];

    /// <summary>Reads the header of an icon; the first frame of an icon with several entries is the first frame the image host decodes, so only a host that can report it is asked.</summary>
    /// <param name="ico">The encoded image, or its first bytes.</param>
    /// <param name="complete">Whether <paramref name="ico"/> is the whole image.</param>
    /// <param name="header">The header.</param>
    /// <returns>The outcome; Unsupported for several entries when the host cannot report the first frame.</returns>
    private static ImageHeaderStatus ReadIco(ReadOnlySpan<byte> ico, bool complete, out ImageHeader? header)
    {
        header = null;
        if (ico.Length < IcoHeaderSize + IcoEntrySize)
        {
            return ImageHeaderStatus.NeedMore;
        }

        return BinaryPrimitives.ReadUInt16LittleEndian(ico[IcoCountOffset..]) != 1
            ? ReadIcoFromHost(ico, complete, out header)
            : ReadIcoEntry(ico, complete, out header);
    }

    /// <summary>Asks the image host for the size of the first frame of an icon with several entries.</summary>
    /// <param name="ico">The encoded image, or its first bytes.</param>
    /// <param name="complete">Whether <paramref name="ico"/> is the whole image.</param>
    /// <param name="header">The header.</param>
    /// <returns>NeedMore until the whole image is available, Ready when the host reported the size, otherwise Unsupported.</returns>
    private static ImageHeaderStatus ReadIcoFromHost(ReadOnlySpan<byte> ico, bool complete, out ImageHeader? header)
    {
        header = null;
        if (ImageServices.RegisteredDecoder is not IImageFrameHeaderDecoder reader)
        {
            return ImageHeaderStatus.Unsupported;
        }

        if (!complete)
        {
            return ImageHeaderStatus.NeedMore;
        }

        return reader.TryReadFirstFrameSize(ico, out var width, out var height) ? CreateIcoHeader(width, height, out header) : ImageHeaderStatus.Unsupported;
    }

    /// <summary>Reads the only entry of an icon.</summary>
    /// <param name="ico">The encoded image, or its first bytes; at least the directory header and one entry.</param>
    /// <param name="complete">Whether <paramref name="ico"/> is the whole image.</param>
    /// <param name="header">The header.</param>
    /// <returns>The outcome.</returns>
    private static ImageHeaderStatus ReadIcoEntry(ReadOnlySpan<byte> ico, bool complete, out ImageHeader? header)
    {
        header = null;
        var entry = ico.Slice(IcoHeaderSize, IcoEntrySize);
        uint length = BinaryPrimitives.ReadUInt32LittleEndian(entry[IcoLengthOffset..]);
        uint offset = BinaryPrimitives.ReadUInt32LittleEndian(entry[IcoPayloadOffset..]);
        if (!IcoEntryFits(ico.Length, length, offset, complete))
        {
            return ImageHeaderStatus.Invalid;
        }

        if (offset >= ico.Length)
        {
            return ImageHeaderStatus.NeedMore;
        }

        var payload = ico[(int)offset..];
        if (payload.Length > length)
        {
            payload = payload[..(int)length];
        }

        return ReadIcoSize(payload, complete || payload.Length == length, out header);
    }

    /// <summary>Tells whether an entry can be valid.</summary>
    /// <param name="available">The number of bytes of the image that are available.</param>
    /// <param name="length">The payload length that the entry states.</param>
    /// <param name="offset">The payload position that the entry states.</param>
    /// <param name="complete">Whether all bytes of the image are available.</param>
    /// <returns>False for an empty payload, a payload inside the directory, or a payload beyond the end of a complete image.</returns>
    private static bool IcoEntryFits(int available, uint length, uint offset, bool complete) =>
        length != 0 && offset >= IcoHeaderSize + IcoEntrySize && (!complete || (offset <= available && length <= available - offset));

    /// <summary>Tells whether the data of an entry is an embedded PNG image.</summary>
    /// <param name="payload">The data of the entry, or its first bytes.</param>
    /// <returns>Whether the signature and the header chunk type are present.</returns>
    private static bool IsEmbeddedPng(ReadOnlySpan<byte> payload) =>
        payload.Length >= IcoPngHeaderLength && payload.StartsWith(PngSignatureBytes) && payload.Slice(IcoPngTypeOffset, sizeof(uint)).SequenceEqual("IHDR"u8);

    /// <summary>Reads the size of the image of an icon entry: an embedded PNG, or a bitmap with a stored height that includes the mask.</summary>
    /// <param name="payload">The data of the entry, or its first bytes.</param>
    /// <param name="whole">Whether <paramref name="payload"/> is the whole entry.</param>
    /// <param name="header">The header.</param>
    /// <returns>The outcome.</returns>
    private static ImageHeaderStatus ReadIcoSize(ReadOnlySpan<byte> payload, bool whole, out ImageHeader? header)
    {
        header = null;
        if (IsEmbeddedPng(payload))
        {
            return CreateIcoHeader(BinaryPrimitives.ReadInt32BigEndian(payload[IcoPngWidthOffset..]), BinaryPrimitives.ReadInt32BigEndian(payload[IcoPngHeightOffset..]), out header);
        }

        if (payload.Length < IcoCoreHeaderSize)
        {
            return whole ? ImageHeaderStatus.Invalid : ImageHeaderStatus.NeedMore;
        }

        return ReadIcoBitmapSize(payload, whole, out header);
    }

    /// <summary>Reads the size of an icon bitmap from its core or info header.</summary>
    /// <param name="payload">The data of the entry, at least the size of a core header.</param>
    /// <param name="whole">Whether <paramref name="payload"/> is the whole entry.</param>
    /// <param name="header">The header.</param>
    /// <returns>The outcome.</returns>
    private static ImageHeaderStatus ReadIcoBitmapSize(ReadOnlySpan<byte> payload, bool whole, out ImageHeader? header)
    {
        header = null;
        uint headerSize = BinaryPrimitives.ReadUInt32LittleEndian(payload);
        if (headerSize == IcoCoreHeaderSize)
        {
            return CreateIcoHeader(
                BinaryPrimitives.ReadUInt16LittleEndian(payload[IcoDibWidthOffset..]),
                BinaryPrimitives.ReadUInt16LittleEndian(payload[IcoCoreHeightOffset..]),
                IcoHeightFactor,
                out header);
        }

        if (headerSize < IcoInfoHeaderSize)
        {
            return ImageHeaderStatus.Invalid;
        }

        if (headerSize > payload.Length)
        {
            return whole ? ImageHeaderStatus.Invalid : ImageHeaderStatus.NeedMore;
        }

        return CreateIcoHeader(
            BinaryPrimitives.ReadInt32LittleEndian(payload[IcoDibWidthOffset..]),
            BinaryPrimitives.ReadInt32LittleEndian(payload[IcoDibHeightOffset..]),
            IcoHeightFactor,
            out header);
    }

    /// <summary>Creates the header of an icon entry whose stored height holds the image and the mask.</summary>
    /// <param name="width">The width.</param>
    /// <param name="storedHeight">The stored height.</param>
    /// <param name="factor">The factor between the stored height and the height of the image.</param>
    /// <param name="header">The header.</param>
    /// <returns>Ready, or Invalid for a stored height that is not positive and even.</returns>
    private static ImageHeaderStatus CreateIcoHeader(int width, int storedHeight, int factor, out ImageHeader? header)
    {
        header = null;
        return storedHeight <= 0 || storedHeight % factor != 0
            ? ImageHeaderStatus.Invalid
            : CreateIcoHeader(width, storedHeight / factor, out header);
    }

    /// <summary>Creates the header of an icon entry.</summary>
    /// <param name="width">The width.</param>
    /// <param name="height">The height.</param>
    /// <param name="header">The header.</param>
    /// <returns>Ready, or Invalid for a size that is not positive.</returns>
    private static ImageHeaderStatus CreateIcoHeader(int width, int height, out ImageHeader? header)
    {
        header = null;
        if (width <= 0 || height <= 0)
        {
            return ImageHeaderStatus.Invalid;
        }

        header = WithoutDpi(width, height, PixelFormats.Bgra32) with { HasDpi = true };
        return ImageHeaderStatus.Ready;
    }
}

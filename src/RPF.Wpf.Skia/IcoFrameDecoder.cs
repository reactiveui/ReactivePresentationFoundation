// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;
using System.Windows.Media.Imaging;

namespace RPF.Wpf.Skia;

/// <summary>Decodes each ICO directory entry into an independent straight-alpha snapshot.</summary>
internal static class IcoFrameDecoder
{
    /// <summary>The maximum encoded container size.</summary>
    private const int MaximumBytes = 32 * 1024 * 1024;

    /// <summary>The maximum number of entries in one container.</summary>
    private const int MaximumEntries = 4096;

    /// <summary>Maximum frame count whose equal-size tie ordering is implemented.</summary>
    private const int MaximumTestedTieEntries = 3;

    /// <summary>The maximum aggregate decoded frame area.</summary>
    private const int MaximumTotalPixels = 67_108_864;

    /// <summary>The maximum aggregate payload bytes copied across all entries.</summary>
    private const long MaximumTotalEncodedBytes = 64 * 1024 * 1024;

    /// <summary>The maximum decoded dimension.</summary>
    private const int MaximumDimension = 32_768;

    /// <summary>The directory header size.</summary>
    private const int HeaderSize = 6;

    /// <summary>The directory entry size.</summary>
    private const int EntrySize = 16;

    /// <summary>The payload position in a single-entry container.</summary>
    private const int SingleImageOffset = HeaderSize + EntrySize;

    /// <summary>The offset of the payload size within a directory entry.</summary>
    private const int PayloadLengthOffset = 8;

    /// <summary>The offset of the payload position within a directory entry.</summary>
    private const int PayloadOffsetOffset = 12;

    /// <summary>The offset of the entry count in the directory header.</summary>
    private const int EntryCountOffset = 4;

    /// <summary>The number of bytes per decoded BGRA pixel.</summary>
    private const int BytesPerPixel = 4;

    /// <summary>The directory value representing a 256-pixel dimension.</summary>
    private const int LargestDirectoryDimension = 256;

    /// <summary>The little-endian ICO signature.</summary>
    private const uint IconSignature = 0x00010000;

    /// <summary>The little-endian PNG signature.</summary>
    private const ulong PngSignature = 0x0a1a0a0d474e5089;

    /// <summary>The resolution exposed by WPF for every ICO frame.</summary>
    private const double FrameDpi = 96;

    /// <summary>The error for a malformed or unsupported icon.</summary>
    private const string InvalidIcon = "The icon directory or image data cannot be decoded.";

    /// <summary>The error for an icon layout with unimplemented ordering.</summary>
    private const string UnsupportedOrder = "WPF ordering for this multi-entry icon layout is not yet supported.";

    /// <summary>Checks the container signature without accepting cursor containers.</summary>
    /// <param name="data">The encoded container.</param>
    /// <returns>Whether the bytes begin with an ICO signature.</returns>
    internal static bool IsIco(ReadOnlySpan<byte> data) =>
        data.Length >= sizeof(uint) && BinaryPrimitives.ReadUInt32LittleEndian(data) == IconSignature;

    /// <summary>Decodes every entry into a frozen BGRA32 snapshot, independent of preserve-format options.</summary>
    /// <param name="data">The complete ICO container.</param>
    /// <returns>The decoded snapshots in frame order.</returns>
    internal static BitmapSource[] DecodeFrames(ReadOnlySpan<byte> data)
    {
        Entry[] entries = ReadEntries(data);
        ValidateFrameOrdering(data, entries);
        SortEntries(data, entries);
        var frames = new BitmapSource[entries.Length];
        for (int i = 0; i < entries.Length; i++)
        {
            Entry entry = entries[i];
            byte[] pixels = DecodePixels(data, entry);
            var frame = BitmapSource.Create(entry.Width, entry.Height, FrameDpi, FrameDpi, PixelFormats.Bgra32, null, pixels, entry.Width * BytesPerPixel);
            frame.Freeze();
            frames[i] = frame;
        }

        return frames;
    }

    /// <summary>Reads the size of the first frame in WPF frame order from the directory and the image headers, without decoding any pixels.</summary>
    /// <param name="data">The complete ICO container.</param>
    /// <param name="pixelWidth">The width of the first frame.</param>
    /// <param name="pixelHeight">The height of the first frame.</param>
    /// <returns>False when the container is malformed or its layout is one whose frame order is not implemented, which <see cref="DecodeFrames"/> reports.</returns>
    internal static bool TryReadFirstFrameSize(ReadOnlySpan<byte> data, out int pixelWidth, out int pixelHeight)
    {
        pixelWidth = 0;
        pixelHeight = 0;
        try
        {
            Entry[] entries = ReadEntries(data);
            ValidateFrameOrdering(data, entries);
            SortEntries(data, entries);
            pixelWidth = entries[0].Width;
            pixelHeight = entries[0].Height;
            return true;
        }
        catch (Exception exception) when (exception is FormatException or NotSupportedException or ArgumentException or OverflowException)
        {
            return false;
        }
    }

    /// <summary>Decodes the thumbnail for an entry in WPF frame order.</summary>
    /// <param name="data">The encoded icon container.</param>
    /// <param name="frameIndex">The frame index in decoded order.</param>
    /// <param name="frame">The frozen decoded frame pixels.</param>
    /// <returns>The frozen thumbnail.</returns>
    internal static BitmapSource DecodeThumbnail(ReadOnlySpan<byte> data, int frameIndex, BitmapSource frame)
    {
        Entry[] entries = ReadEntries(data);
        ValidateFrameOrdering(data, entries);
        SortEntries(data, entries);
        if ((uint)frameIndex >= (uint)entries.Length)
        {
            throw new ArgumentOutOfRangeException(nameof(frameIndex));
        }

        var entry = entries[frameIndex];
        return IcoThumbnailDecoder.Decode(data.Slice(entry.Offset, entry.Length), frame);
    }

    /// <summary>Rejects multi-entry layouts whose WPF frame ordering is not yet implemented.</summary>
    /// <param name="data">The encoded icon container.</param>
    /// <param name="entries">The validated entries.</param>
    private static void ValidateFrameOrdering(ReadOnlySpan<byte> data, Entry[] entries)
    {
        if (entries.Length == 1 || SupportsUniformOrdering(data, entries))
        {
            return;
        }

        bool allSquare = true;
        bool allSingleRow = true;
        HashSet<int>? areas = entries.Length > MaximumTestedTieEntries ? [] : null;
        foreach (var entry in entries)
        {
            if (!SupportsPngOrdering(data.Slice(entry.Offset, entry.Length), entry))
            {
                throw new NotSupportedException(UnsupportedOrder);
            }

            allSquare &= entry.Width == entry.Height;
            allSingleRow &= entry.Height == 1;
            if (areas?.Add(entry.DirectoryWidth * entry.DirectoryHeight) == false)
            {
                throw new NotSupportedException(UnsupportedOrder);
            }
        }

        if (allSquare || allSingleRow)
        {
            return;
        }

        throw new NotSupportedException(UnsupportedOrder);
    }

    /// <summary>Checks the supported uniform-key icon layouts.</summary>
    /// <param name="data">The encoded icon.</param>
    /// <param name="entries">The directory entries.</param>
    /// <returns>Whether all entries share a supported ordering key.</returns>
    private static bool SupportsUniformOrdering(ReadOnlySpan<byte> data, Entry[] entries) =>
        SupportsUniformDibOrdering(data, entries) || SupportsUniformPngOrdering(data, entries);

    /// <summary>Checks the tested equal-size, equal-depth uncompressed DIB ordering subset.</summary>
    /// <param name="data">The encoded icon container.</param>
    /// <param name="entries">The validated directory entries.</param>
    /// <returns>Whether the entries use the tested uniform-key ordering.</returns>
    private static bool SupportsUniformDibOrdering(ReadOnlySpan<byte> data, Entry[] entries)
    {
        const int DepthOffset = 14;
        Entry first = entries[0];
        if (first.Width != first.Height && first.Height != 1)
        {
            return false;
        }

        int depth = 0;
        foreach (Entry entry in entries)
        {
            ReadOnlySpan<byte> payload = data.Slice(entry.Offset, entry.Length);
            if (!HasMatchingDibLayout(payload, entry, first))
            {
                return false;
            }

            if (!HasUniformDirectoryKey(data, entry, first, entries.Length))
            {
                return false;
            }

            int currentDepth = BinaryPrimitives.ReadUInt16LittleEndian(payload[DepthOffset..]);
            if (!IsSupportedUniformDepth(currentDepth) || (depth != 0 && currentDepth != depth))
            {
                return false;
            }

            depth = currentDepth;
        }

        return true;
    }

    /// <summary>Checks equal-size PNG entries in the tested ordering subset.</summary>
    /// <param name="data">The encoded icon.</param>
    /// <param name="entries">The directory entries.</param>
    /// <returns>Whether every frame has the same supported PNG ordering key.</returns>
    private static bool SupportsUniformPngOrdering(ReadOnlySpan<byte> data, Entry[] entries)
    {
        Entry first = entries[0];
        if (first.Width != first.Height && first.Height != 1)
        {
            return false;
        }

        foreach (Entry entry in entries)
        {
            if (entry.Width != first.Width || entry.Height != first.Height ||
                !SupportsPngOrdering(data.Slice(entry.Offset, entry.Length), entry) ||
                !HasUniformDirectoryKey(data, entry, first, entries.Length))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Checks tested directory metadata for larger groups of equal-size frames.</summary>
    /// <param name="data">The encoded icon.</param>
    /// <param name="entry">The current directory entry.</param>
    /// <param name="first">The first directory entry.</param>
    /// <param name="count">The number of frames.</param>
    /// <returns>Whether directory metadata has a tested relationship.</returns>
    private static bool HasUniformDirectoryKey(ReadOnlySpan<byte> data, in Entry entry, in Entry first, int count) =>
        count <= MaximumTestedTieEntries || data.Slice(entry.DirectoryOffset, PayloadLengthOffset).SequenceEqual(data.Slice(first.DirectoryOffset, PayloadLengthOffset));

    /// <summary>Orders tested uniform ties using WPF's observed halving-gap exchanges.</summary>
    /// <param name="data">The encoded icon.</param>
    /// <param name="entries">The directory entries to reorder.</param>
    private static void SortEntries(ReadOnlySpan<byte> data, Entry[] entries)
    {
        const int GapDivisor = 2;
        if (entries.Length <= 1)
        {
            return;
        }

        if (!SupportsUniformOrdering(data, entries))
        {
            Array.Sort(entries, CompareEntries);
            return;
        }

        for (int gap = entries.Length / GapDivisor; gap > 0; gap /= GapDivisor)
        {
            for (int start = 0; start < gap; start++)
            {
                int last = start + (((entries.Length - 1 - start) / gap) * gap);
                for (int left = start, right = last; left < right; left += gap, right -= gap)
                {
                    (entries[left], entries[right]) = (entries[right], entries[left]);
                }
            }
        }
    }

    /// <summary>Checks the DIB depths covered by ordering and decoding tests.</summary>
    /// <param name="depth">The DIB bits per pixel.</param>
    /// <returns>Whether the depth is supported.</returns>
    private static bool IsSupportedUniformDepth(int depth)
    {
        const int Rgb555Depth = 16;
        const int BgrDepth = 24;
        const int BgraDepth = 32;
        const int Indexed4Depth = 4;
        const int Indexed8Depth = 8;
        return depth is 1 or Indexed4Depth or Indexed8Depth or Rgb555Depth or BgrDepth or BgraDepth;
    }

    /// <summary>Checks the dimensions and basic header of a supported uncompressed DIB.</summary>
    /// <param name="payload">The DIB bytes.</param>
    /// <param name="entry">The current directory entry.</param>
    /// <param name="first">The first directory entry.</param>
    /// <returns>Whether the layout matches.</returns>
    private static bool HasMatchingDibLayout(ReadOnlySpan<byte> payload, in Entry entry, in Entry first)
    {
        const int DibHeaderSize = 40;
        const int PlanesOffset = 12;
        const int CompressionOffset = 16;
        return entry.Width == first.Width && entry.Height == first.Height && entry.Width == entry.DirectoryWidth &&
            entry.Height == entry.DirectoryHeight && payload.Length >= DibHeaderSize &&
            BinaryPrimitives.ReadUInt32LittleEndian(payload) == DibHeaderSize &&
            BinaryPrimitives.ReadUInt16LittleEndian(payload[PlanesOffset..]) == 1 &&
            BinaryPrimitives.ReadUInt32LittleEndian(payload[CompressionOffset..]) == 0;
    }

    /// <summary>Checks whether a PNG entry is in the tested ordering subset.</summary>
    /// <param name="payload">The image payload.</param>
    /// <param name="entry">The validated directory entry.</param>
    /// <returns>Whether its encoding and dimensions are supported.</returns>
    private static bool SupportsPngOrdering(ReadOnlySpan<byte> payload, in Entry entry)
    {
        const int BitDepthOffset = 24;
        const int ColorTypeOffset = 25;
        const byte BitDepth = 8;
        const byte RgbaColorType = 6;
        return payload.Length > ColorTypeOffset && BinaryPrimitives.ReadUInt64LittleEndian(payload) == PngSignature &&
            payload[BitDepthOffset] == BitDepth && payload[ColorTypeOffset] == RgbaColorType &&
            entry.Width == entry.DirectoryWidth && entry.Height == entry.DirectoryHeight;
    }

    /// <summary>Validates all entry bounds and actual dimensions before allocating pixel buffers.</summary>
    /// <param name="data">The encoded container.</param>
    /// <returns>The validated directory entries.</returns>
    private static Entry[] ReadEntries(ReadOnlySpan<byte> data)
    {
        if (!IsIco(data) || data.Length < HeaderSize || data.Length > MaximumBytes)
        {
            throw new FormatException(InvalidIcon);
        }

        int count = BinaryPrimitives.ReadUInt16LittleEndian(data[EntryCountOffset..]);
        int directoryEnd = HeaderSize + (count * EntrySize);
        if (count is 0 or > MaximumEntries || directoryEnd > data.Length)
        {
            throw new FormatException(InvalidIcon);
        }

        var entries = new Entry[count];
        int remainingPixels = MaximumTotalPixels;
        long totalEncodedBytes = 0;
        for (int i = 0; i < entries.Length; i++)
        {
            Entry entry = ReadEntry(data, i, directoryEnd, remainingPixels);
            totalEncodedBytes += entry.Length;
            if (totalEncodedBytes > MaximumTotalEncodedBytes)
            {
                throw new FormatException("The icon frame payloads exceed the aggregate limit.");
            }

            remainingPixels -= entry.Width * entry.Height;
            entries[i] = entry;
        }

        return entries;
    }

    /// <summary>Validates and reads one directory entry.</summary>
    /// <param name="data">The encoded container.</param>
    /// <param name="index">The directory index.</param>
    /// <param name="directoryEnd">The first permitted payload position.</param>
    /// <param name="remainingPixels">The remaining aggregate frame budget.</param>
    /// <returns>The validated entry.</returns>
    private static Entry ReadEntry(ReadOnlySpan<byte> data, int index, int directoryEnd, int remainingPixels)
    {
        int directoryOffset = HeaderSize + (index * EntrySize);
        ReadOnlySpan<byte> entry = data.Slice(directoryOffset, EntrySize);
        uint length = BinaryPrimitives.ReadUInt32LittleEndian(entry[PayloadLengthOffset..]);
        uint offset = BinaryPrimitives.ReadUInt32LittleEndian(entry[PayloadOffsetOffset..]);
        if (length == 0 || offset < directoryEnd || offset > data.Length || length > data.Length - offset)
        {
            throw new FormatException(InvalidIcon);
        }

        var (width, height) = ReadDimensions(data.Slice((int)offset, (int)length));
        if (!ValidDimensions(width, height, remainingPixels))
        {
            throw new FormatException(InvalidIcon);
        }

        int directoryWidth = entry[0] == 0 ? LargestDirectoryDimension : entry[0];
        int directoryHeight = entry[1] == 0 ? LargestDirectoryDimension : entry[1];
        return new(directoryOffset, (int)offset, (int)length, width, height, directoryWidth, directoryHeight, index);
    }

    /// <summary>Checks actual dimensions against frame and aggregate allocation limits.</summary>
    /// <param name="width">The actual image width.</param>
    /// <param name="height">The actual image height.</param>
    /// <param name="remainingPixels">The remaining aggregate frame budget.</param>
    /// <returns>Whether the dimensions are supported.</returns>
    private static bool ValidDimensions(int width, int height, int remainingPixels) =>
        width > 0 && height > 0 && width <= MaximumDimension && height <= MaximumDimension && (long)width * height <= remainingPixels;

    /// <summary>Reads actual PNG or doubled-height DIB dimensions independently of directory hints.</summary>
    /// <param name="payload">The encoded image payload.</param>
    /// <returns>The actual image dimensions.</returns>
    private static (int Width, int Height) ReadDimensions(ReadOnlySpan<byte> payload)
    {
        const int PngHeaderLength = 24;
        const int PngSignatureLength = 8;
        const int PngTypeOffset = 12;
        const int PngWidthOffset = 16;
        const int PngHeightOffset = 20;
        const int CoreHeaderSize = 12;
        const int InfoHeaderSize = 40;
        const int DibWidthOffset = 4;
        const int DibHeightOffset = 8;
        const int CoreHeightOffset = 6;
        const int HeightMultiplier = 2;
        if (payload.Length >= PngHeaderLength && BinaryPrimitives.ReadUInt64LittleEndian(payload[..PngSignatureLength]) == PngSignature &&
            payload.Slice(PngTypeOffset, sizeof(uint)).SequenceEqual("IHDR"u8))
        {
            return (BinaryPrimitives.ReadInt32BigEndian(payload[PngWidthOffset..]), BinaryPrimitives.ReadInt32BigEndian(payload[PngHeightOffset..]));
        }

        if (payload.Length < CoreHeaderSize)
        {
            throw new FormatException(InvalidIcon);
        }

        uint headerSize = BinaryPrimitives.ReadUInt32LittleEndian(payload);
        int width;
        int doubledHeight;
        if (headerSize == CoreHeaderSize)
        {
            width = BinaryPrimitives.ReadUInt16LittleEndian(payload[DibWidthOffset..]);
            doubledHeight = BinaryPrimitives.ReadUInt16LittleEndian(payload[CoreHeightOffset..]);
        }
        else if (headerSize >= InfoHeaderSize && headerSize <= payload.Length)
        {
            width = BinaryPrimitives.ReadInt32LittleEndian(payload[DibWidthOffset..]);
            doubledHeight = BinaryPrimitives.ReadInt32LittleEndian(payload[DibHeightOffset..]);
        }
        else
        {
            throw new FormatException(InvalidIcon);
        }

        if (doubledHeight <= 0 || (doubledHeight & 1) != 0)
        {
            throw new FormatException(InvalidIcon);
        }

        return (width, doubledHeight / HeightMultiplier);
    }

    /// <summary>Decodes one entry without Skia selecting a different image from the directory.</summary>
    /// <param name="data">The original ICO container.</param>
    /// <param name="entry">The validated entry.</param>
    /// <returns>The top-down straight-alpha BGRA pixels.</returns>
    private static byte[] DecodePixels(ReadOnlySpan<byte> data, in Entry entry)
    {
        ReadOnlySpan<byte> payload = data.Slice(entry.Offset, entry.Length);
        if (IcoRgb555Decoder.IsRgb555(payload))
        {
            return IcoRgb555Decoder.Decode(payload, entry.Width, entry.Height, thumbnail: false);
        }

        var single = new byte[SingleImageOffset + entry.Length];
        data[..HeaderSize].CopyTo(single);
        BinaryPrimitives.WriteUInt16LittleEndian(single.AsSpan(EntryCountOffset), 1);
        data.Slice(entry.DirectoryOffset, EntrySize).CopyTo(single.AsSpan(HeaderSize));
        BinaryPrimitives.WriteUInt32LittleEndian(single.AsSpan(HeaderSize + PayloadOffsetOffset), SingleImageOffset);
        data.Slice(entry.Offset, entry.Length).CopyTo(single.AsSpan(SingleImageOffset));

        using var source = new SKMemoryStream(single);
        using var codec = SKCodec.Create(source, out var result);
        if (result != SKCodecResult.Success || codec.Info.Width != entry.Width || codec.Info.Height != entry.Height)
        {
            throw new FormatException(InvalidIcon);
        }

        var info = new SKImageInfo(entry.Width, entry.Height, SKColorType.Bgra8888, SKAlphaType.Unpremul);
        var pixels = new byte[checked(entry.Width * entry.Height * BytesPerPixel)];
        if (codec.GetPixels(info, pixels) != SKCodecResult.Success)
        {
            throw new FormatException(InvalidIcon);
        }

        ApplyLegacyTransparency(data.Slice(entry.Offset, entry.Length), entry.Width, entry.Height, pixels);
        return pixels;
    }

    /// <summary>Applies the AND mask when an uncompressed 32-bit DIB has no nonzero alpha values.</summary>
    /// <param name="payload">The encoded image payload.</param>
    /// <param name="width">The actual image width.</param>
    /// <param name="height">The actual image height.</param>
    /// <param name="pixels">The decoded BGRA pixels to correct.</param>
    private static void ApplyLegacyTransparency(ReadOnlySpan<byte> payload, int width, int height, Span<byte> pixels)
    {
        const int ColorsUsedOffset = 32;
        const int AlphaOffset = 3;
        const int BitsPerDword = 32;
        const int BytesPerDword = 4;
        const int BitsPerByte = 8;
        if (!IsLegacyDib(payload))
        {
            return;
        }

        long colorCount = BinaryPrimitives.ReadUInt32LittleEndian(payload[ColorsUsedOffset..]);
        long xorOffset = BinaryPrimitives.ReadUInt32LittleEndian(payload) + (colorCount * BytesPerPixel);
        int xorStride = width * BytesPerPixel;
        long maskOffset = xorOffset + ((long)xorStride * height);
        if (xorOffset > payload.Length || maskOffset > payload.Length)
        {
            throw new FormatException(InvalidIcon);
        }

        ReadOnlySpan<byte> xor = payload.Slice((int)xorOffset, xorStride * height);
        if (HasAlpha(xor))
        {
            return;
        }

        int maskStride = ((width + BitsPerDword - 1) / BitsPerDword) * BytesPerDword;
        if ((long)maskStride * height > payload.Length - maskOffset)
        {
            throw new FormatException(InvalidIcon);
        }

        var mask = payload[(int)maskOffset..];
        for (int y = 0; y < height; y++)
        {
            int maskRow = (height - y - 1) * maskStride;
            for (int x = 0; x < width; x++)
            {
                int pixelOffset = ((y * width) + x) * BytesPerPixel;
                bool transparent = (mask[maskRow + (x / BitsPerByte)] & (0x80 >> (x % BitsPerByte))) != 0;
                if (transparent)
                {
                    pixels.Slice(pixelOffset, BytesPerPixel).Clear();
                }
                else
                {
                    pixels[pixelOffset + AlphaOffset] = byte.MaxValue;
                }
            }
        }
    }

    /// <summary>Identifies the standard uncompressed 32-bit DIB layout.</summary>
    /// <param name="payload">The encoded image payload.</param>
    /// <returns>Whether legacy alpha-mask fallback applies to the layout.</returns>
    private static bool IsLegacyDib(ReadOnlySpan<byte> payload)
    {
        const int InfoHeaderSize = 40;
        const int BitCountOffset = 14;
        const int CompressionOffset = 16;
        const int BitsPerPixel = 32;
        return payload.Length >= InfoHeaderSize && BinaryPrimitives.ReadUInt32LittleEndian(payload) >= InfoHeaderSize &&
            BinaryPrimitives.ReadUInt16LittleEndian(payload[BitCountOffset..]) == BitsPerPixel &&
            BinaryPrimitives.ReadUInt32LittleEndian(payload[CompressionOffset..]) == 0;
    }

    /// <summary>Checks whether any raw DIB pixel has a nonzero alpha component.</summary>
    /// <param name="pixels">The encoded BGRA pixels.</param>
    /// <returns>Whether the pixels carry alpha information.</returns>
    private static bool HasAlpha(ReadOnlySpan<byte> pixels)
    {
        const int AlphaOffset = 3;
        for (int i = AlphaOffset; i < pixels.Length; i += BytesPerPixel)
        {
            if (pixels[i] != 0)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Compares directory image areas, placing later entries first when sizes match.</summary>
    /// <param name="left">The first entry.</param>
    /// <param name="right">The second entry.</param>
    /// <returns>The relative frame order.</returns>
    private static int CompareEntries(Entry left, Entry right)
    {
        int result = (left.DirectoryWidth * left.DirectoryHeight).CompareTo(right.DirectoryWidth * right.DirectoryHeight);
        return result != 0 ? result : right.Index.CompareTo(left.Index);
    }

    /// <summary>A directory entry with validated encoded bounds and actual image dimensions.</summary>
    /// <param name="DirectoryOffset">The position of the original directory entry.</param>
    /// <param name="Offset">The position of the encoded image.</param>
    /// <param name="Length">The encoded image length.</param>
    /// <param name="Width">The actual decoded width.</param>
    /// <param name="Height">The actual decoded height.</param>
    /// <param name="DirectoryWidth">The advertised width used for frame ordering.</param>
    /// <param name="DirectoryHeight">The advertised height used for frame ordering.</param>
    /// <param name="Index">The original directory index.</param>
    private readonly record struct Entry(int DirectoryOffset, int Offset, int Length, int Width, int Height, int DirectoryWidth, int DirectoryHeight, int Index);
}

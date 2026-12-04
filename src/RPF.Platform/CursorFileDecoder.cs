// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;
using System.Windows.Media.Imaging;

namespace RPF.Platform;

/// <summary>Decodes the cursor files of Windows: static cursors (.cur) and animated cursors (.ani), whose images are stored as device-independent bitmaps or PNG.</summary>
internal static class CursorFileDecoder
{
    /// <summary>The side in pixels of the image that is chosen when a cursor file holds several sizes.</summary>
    internal const int DefaultSide = 32;

    /// <summary>The number of jiffies in a second, the unit of animated cursor timing.</summary>
    private const int JiffiesPerSecond = 60;

    /// <summary>The number of milliseconds in a second.</summary>
    private const int MillisecondsPerSecond = 1000;

    /// <summary>The shortest time in milliseconds that a step is shown.</summary>
    private const int MinimumDelay = 10;

    /// <summary>The size of the directory that starts a cursor file.</summary>
    private const int DirectorySize = 6;

    /// <summary>The offset of the type in the directory.</summary>
    private const int TypeOffset = 2;

    /// <summary>The offset of the image count in the directory.</summary>
    private const int CountOffset = 4;

    /// <summary>The size of one directory entry.</summary>
    private const int EntrySize = 16;

    /// <summary>The offset of the horizontal hot spot in a directory entry.</summary>
    private const int HotspotXOffset = 4;

    /// <summary>The offset of the vertical hot spot in a directory entry.</summary>
    private const int HotspotYOffset = 6;

    /// <summary>The offset of the image size in a directory entry.</summary>
    private const int ImageSizeOffset = 8;

    /// <summary>The offset of the image offset in a directory entry.</summary>
    private const int ImageOffsetOffset = 12;

    /// <summary>The directory type of a cursor file.</summary>
    private const int CursorType = 2;

    /// <summary>The side that a directory entry of zero stands for.</summary>
    private const int ZeroSide = 256;

    /// <summary>The bytes in one pixel of the result.</summary>
    private const int BytesPerPixel = 4;

    /// <summary>The index of the alpha byte in a pixel.</summary>
    private const int AlphaIndex = 3;

    /// <summary>The bytes of the colour of a pixel without alpha.</summary>
    private const int ColorBytes = 3;

    /// <summary>The size of the smallest bitmap header.</summary>
    private const int MinimumHeaderSize = 40;

    /// <summary>The offset of the width in a bitmap header.</summary>
    private const int HeaderWidthOffset = 4;

    /// <summary>The offset of the height in a bitmap header.</summary>
    private const int HeaderHeightOffset = 8;

    /// <summary>The offset of the bits in each pixel in a bitmap header.</summary>
    private const int BitCountOffset = 14;

    /// <summary>The offset of the compression in a bitmap header.</summary>
    private const int CompressionOffset = 16;

    /// <summary>The offset of the number of colours in a bitmap header.</summary>
    private const int ColorsUsedOffset = 32;

    /// <summary>The number that the height of a cursor bitmap is divided by, because it also counts the mask.</summary>
    private const int MaskHeightFactor = 2;

    /// <summary>The largest side of an image in pixels.</summary>
    private const int MaximumSide = 1024;

    /// <summary>The alpha of an opaque pixel.</summary>
    private const byte Opaque = 0xFF;

    /// <summary>The BI_BITFIELDS compression.</summary>
    private const uint BitFields = 3;

    /// <summary>The bits in a byte.</summary>
    private const int BitsPerByte = 8;

    /// <summary>The bits per pixel of a bitmap with 16 colours.</summary>
    private const int Bits4 = 4;

    /// <summary>The bits per pixel of a bitmap with 256 colours.</summary>
    private const int Bits8 = 8;

    /// <summary>The bits per pixel of a bitmap without alpha.</summary>
    private const int Bits24 = 24;

    /// <summary>The bits per pixel of a bitmap with alpha.</summary>
    private const int Bits32 = 32;

    /// <summary>The bits that a row is aligned to.</summary>
    private const int RowAlignmentBits = 32;

    /// <summary>The bytes in a colour table entry.</summary>
    private const int PaletteEntrySize = 4;

    /// <summary>The bytes of the colour masks that follow a minimal header of a BI_BITFIELDS bitmap.</summary>
    private const int BitFieldMasksSize = 12;

    /// <summary>The flag of the header of an animated cursor that says the file holds a sequence.</summary>
    private const uint SequenceFlag = 2;

    /// <summary>The bytes of a chunk header: an identifier and a size.</summary>
    private const int ChunkHeaderSize = 8;

    /// <summary>The bytes of the identifier of a chunk or of the type of a form.</summary>
    private const int IdSize = 4;

    /// <summary>The offset of the size in a chunk header.</summary>
    private const int ChunkSizeOffset = 4;

    /// <summary>The offset of the form type in a RIFF file.</summary>
    private const int FormTypeOffset = 8;

    /// <summary>The bytes that precede the chunks of a RIFF file: the identifier, the size and the form type.</summary>
    private const int RiffHeaderSize = 12;

    /// <summary>Gets the bytes that start a PNG file.</summary>
    private static ReadOnlySpan<byte> PngSignature => [0x89, 0x50, 0x4E, 0x47];

    /// <summary>Decodes the bytes of a cursor file.</summary>
    /// <param name="data">The bytes of a .cur or .ani file.</param>
    /// <param name="cursor">Receives the decoded cursor.</param>
    /// <param name="preferredSide">The side in pixels of the image to use when the file holds several.</param>
    /// <returns>Whether the data is a cursor file that could be decoded.</returns>
    internal static bool TryDecode(ReadOnlySpan<byte> data, out DecodedCursor cursor, int preferredSide = DefaultSide)
    {
        cursor = default;
        if (data.Length >= RiffHeaderSize && data[..IdSize].SequenceEqual("RIFF"u8) && data.Slice(FormTypeOffset, IdSize).SequenceEqual("ACON"u8))
        {
            return TryDecodeAnimated(data, preferredSide, out cursor);
        }

        if (!TryDecodeStatic(data, preferredSide, out var frame))
        {
            return false;
        }

        cursor = new([frame], [0], [0]);
        return true;
    }

    /// <summary>Decodes a static cursor file, which may hold several images of different sizes.</summary>
    /// <param name="data">The bytes of the file.</param>
    /// <param name="preferredSide">The side in pixels of the image to use.</param>
    /// <param name="frame">Receives the image.</param>
    /// <returns>Whether the data is a cursor file that could be decoded.</returns>
    internal static bool TryDecodeStatic(ReadOnlySpan<byte> data, int preferredSide, out CursorFrame frame)
    {
        frame = default;
        if (data.Length < DirectorySize + EntrySize || BinaryPrimitives.ReadUInt16LittleEndian(data[TypeOffset..]) != CursorType)
        {
            return false;
        }

        var count = BinaryPrimitives.ReadUInt16LittleEndian(data[CountOffset..]);
        var best = -1;
        var bestDistance = int.MaxValue;
        for (var index = 0; index < count && DirectorySize + ((index + 1) * EntrySize) <= data.Length; index++)
        {
            var entry = data.Slice(DirectorySize + (index * EntrySize), EntrySize);
            var side = entry[0] == 0 ? ZeroSide : entry[0];
            var distance = Math.Abs(side - preferredSide);
            if (distance < bestDistance)
            {
                best = index;
                bestDistance = distance;
            }
        }

        return best >= 0 && TryDecodeEntry(data, data.Slice(DirectorySize + (best * EntrySize), EntrySize), out frame);
    }

    /// <summary>Decodes the image of a directory entry.</summary>
    /// <param name="data">The bytes of the file.</param>
    /// <param name="entry">The directory entry.</param>
    /// <param name="frame">Receives the image.</param>
    /// <returns>Whether the image could be decoded.</returns>
    private static bool TryDecodeEntry(ReadOnlySpan<byte> data, ReadOnlySpan<byte> entry, out CursorFrame frame)
    {
        frame = default;
        var hotspotX = BinaryPrimitives.ReadUInt16LittleEndian(entry[HotspotXOffset..]);
        var hotspotY = BinaryPrimitives.ReadUInt16LittleEndian(entry[HotspotYOffset..]);
        var size = BinaryPrimitives.ReadUInt32LittleEndian(entry[ImageSizeOffset..]);
        var offset = BinaryPrimitives.ReadUInt32LittleEndian(entry[ImageOffsetOffset..]);
        if (offset > data.Length || size > data.Length - offset)
        {
            return false;
        }

        var image = data.Slice((int)offset, (int)size);
        return image.StartsWith(PngSignature)
            ? TryDecodePng(image, hotspotX, hotspotY, out frame)
            : TryDecodeDib(image, hotspotX, hotspotY, out frame);
    }

    /// <summary>Decodes a PNG image through the image decoder that the host registered.</summary>
    /// <param name="image">The bytes of the PNG file.</param>
    /// <param name="hotspotX">The horizontal hot spot.</param>
    /// <param name="hotspotY">The vertical hot spot.</param>
    /// <param name="frame">Receives the image.</param>
    /// <returns>Whether the image could be decoded.</returns>
    private static bool TryDecodePng(ReadOnlySpan<byte> image, int hotspotX, int hotspotY, out CursorFrame frame)
    {
        frame = default;
        BitmapSource bitmap;
        try
        {
            bitmap = BitmapSource.Decode(image);
        }
        catch (Exception failure) when (failure is InvalidOperationException or NotSupportedException or ArgumentException or InvalidDataException or FormatException)
        {
            return false;
        }

        if (!WindowIconPixels.TryRead(bitmap, out var width, out var height, out var bgra))
        {
            return false;
        }

        frame = new(width, height, hotspotX, hotspotY, bgra);
        return true;
    }

    /// <summary>Decodes an image stored as a device-independent bitmap whose height covers the colours and the mask.</summary>
    /// <param name="image">The bytes of the bitmap, without a file header.</param>
    /// <param name="hotspotX">The horizontal hot spot.</param>
    /// <param name="hotspotY">The vertical hot spot.</param>
    /// <param name="frame">Receives the image.</param>
    /// <returns>Whether the image could be decoded.</returns>
    private static bool TryDecodeDib(ReadOnlySpan<byte> image, int hotspotX, int hotspotY, out CursorFrame frame)
    {
        frame = default;
        if (!TryReadHeader(image, out var header))
        {
            return false;
        }

        var width = header.Width;
        var height = header.Height;
        var paletteCount = header.BitCount <= BitsPerByte ? PaletteLength(image, header.BitCount) : 0;
        var paletteOffset = header.HeaderSize + (header.Compression == BitFields && header.HeaderSize == MinimumHeaderSize ? BitFieldMasksSize : 0);
        var pixelsOffset = paletteOffset + (paletteCount * PaletteEntrySize);
        var rowBytes = RowBytesOf(width * header.BitCount);
        var maskRowBytes = RowBytesOf(width);
        var maskOffset = pixelsOffset + (rowBytes * height);
        if (maskOffset > image.Length)
        {
            return false;
        }

        var hasMask = maskOffset + (maskRowBytes * height) <= image.Length;
        var layout = new DibLayout(width, height, header.BitCount, paletteOffset, pixelsOffset, rowBytes);
        var bgra = new byte[checked(width * height * BytesPerPixel)];
        var anyAlpha = ReadColors(image, layout, bgra);
        if (!anyAlpha)
        {
            ApplyMask(image[maskOffset..], maskRowBytes, hasMask, bgra, (width, height));
        }

        frame = new(width, height, hotspotX, hotspotY, bgra);
        return true;
    }

    /// <summary>Reads and checks the header of a bitmap.</summary>
    /// <param name="image">The bytes of the bitmap.</param>
    /// <param name="header">Receives the header, with the height of the colours alone.</param>
    /// <returns>Whether the header describes a bitmap that can be read.</returns>
    private static bool TryReadHeader(ReadOnlySpan<byte> image, out DibHeader header)
    {
        header = default;
        if (image.Length < MinimumHeaderSize)
        {
            return false;
        }

        var headerSize = BinaryPrimitives.ReadInt32LittleEndian(image);
        var width = BinaryPrimitives.ReadInt32LittleEndian(image[HeaderWidthOffset..]);
        var height = Math.Abs(BinaryPrimitives.ReadInt32LittleEndian(image[HeaderHeightOffset..])) / MaskHeightFactor;
        var bitCount = BinaryPrimitives.ReadUInt16LittleEndian(image[BitCountOffset..]);
        if (headerSize < MinimumHeaderSize || !IsValidSide(width) || !IsValidSide(height) || !IsSupportedBitCount(bitCount))
        {
            return false;
        }

        header = new(headerSize, width, height, bitCount, BinaryPrimitives.ReadUInt32LittleEndian(image[CompressionOffset..]));
        return true;
    }

    /// <summary>Gets whether a side is a size that is decoded.</summary>
    /// <param name="side">The side in pixels.</param>
    /// <returns>Whether the side is positive and not above the maximum.</returns>
    private static bool IsValidSide(int side) => side is > 0 and <= MaximumSide;

    /// <summary>Gets whether a bitmap with the given bits in each pixel is decoded.</summary>
    /// <param name="bitCount">The bits in each pixel.</param>
    /// <returns>Whether the depth is supported.</returns>
    private static bool IsSupportedBitCount(int bitCount) => bitCount is 1 or Bits4 or Bits8 or Bits24 or Bits32;

    /// <summary>Gets the bytes in a bitmap row, which is aligned to four bytes.</summary>
    /// <param name="bits">The bits that the row needs.</param>
    /// <returns>The bytes in the row.</returns>
    private static int RowBytesOf(int bits) => (bits + RowAlignmentBits - 1) / RowAlignmentBits * PaletteEntrySize;

    /// <summary>Gets the number of entries of the colour table of a bitmap.</summary>
    /// <param name="image">The bytes of the bitmap.</param>
    /// <param name="bitCount">The bits in each pixel.</param>
    /// <returns>The number of entries.</returns>
    private static int PaletteLength(ReadOnlySpan<byte> image, int bitCount)
    {
        var used = BinaryPrimitives.ReadUInt32LittleEndian(image[ColorsUsedOffset..]);
        return used == 0 || used > (1 << bitCount) ? 1 << bitCount : (int)used;
    }

    /// <summary>Reads the colours of a bitmap into straight pixels, bottom-up rows becoming top-down.</summary>
    /// <param name="image">The bytes of the bitmap.</param>
    /// <param name="layout">The layout of the bitmap.</param>
    /// <param name="bgra">Receives the pixels; the alpha of 32 bit pixels is the alpha of the file, any other alpha is opaque.</param>
    /// <returns>Whether any pixel has an alpha other than zero.</returns>
    private static bool ReadColors(ReadOnlySpan<byte> image, DibLayout layout, byte[] bgra)
    {
        var anyAlpha = false;
        for (var y = 0; y < layout.Height; y++)
        {
            var row = image.Slice(layout.PixelsOffset + ((layout.Height - 1 - y) * layout.RowBytes), layout.RowBytes);
            for (var x = 0; x < layout.Width; x++)
            {
                var target = bgra.AsSpan(((y * layout.Width) + x) * BytesPerPixel, BytesPerPixel);
                anyAlpha |= ReadPixel(image, row, layout, x, target);
            }
        }

        return anyAlpha;
    }

    /// <summary>Reads one pixel of a row.</summary>
    /// <param name="image">The bytes of the bitmap, which hold the colour table.</param>
    /// <param name="row">The row.</param>
    /// <param name="layout">The layout of the bitmap.</param>
    /// <param name="x">The column.</param>
    /// <param name="target">Receives blue, green, red and alpha.</param>
    /// <returns>Whether the pixel has alpha.</returns>
    private static bool ReadPixel(ReadOnlySpan<byte> image, ReadOnlySpan<byte> row, DibLayout layout, int x, Span<byte> target)
    {
        if (layout.BitCount == Bits32)
        {
            row.Slice(x * BytesPerPixel, BytesPerPixel).CopyTo(target);
            return target[AlphaIndex] != 0;
        }

        if (layout.BitCount == Bits24)
        {
            row.Slice(x * ColorBytes, ColorBytes).CopyTo(target);
            target[AlphaIndex] = Opaque;
            return false;
        }

        var perByte = BitsPerByte / layout.BitCount;
        var shift = BitsPerByte - (layout.BitCount * ((x % perByte) + 1));
        var index = (row[x / perByte] >> shift) & ((1 << layout.BitCount) - 1);
        image.Slice(layout.PaletteOffset + (index * PaletteEntrySize), ColorBytes).CopyTo(target);
        target[AlphaIndex] = Opaque;
        return false;
    }

    /// <summary>Applies the AND mask of a cursor as alpha: a set bit hides the pixel.</summary>
    /// <param name="mask">The mask rows, bottom-up.</param>
    /// <param name="maskRowBytes">The bytes in a mask row.</param>
    /// <param name="hasMask">Whether the file holds a mask; otherwise the pixels are opaque.</param>
    /// <param name="bgra">The pixels, changed in place.</param>
    /// <param name="size">The width and height in pixels.</param>
    private static void ApplyMask(ReadOnlySpan<byte> mask, int maskRowBytes, bool hasMask, byte[] bgra, (int Width, int Height) size)
    {
        for (var y = 0; y < size.Height; y++)
        {
            var row = hasMask ? mask.Slice((size.Height - 1 - y) * maskRowBytes, maskRowBytes) : default;
            for (var x = 0; x < size.Width; x++)
            {
                var hidden = hasMask && ((row[x / BitsPerByte] >> (BitsPerByte - 1 - (x % BitsPerByte))) & 1) != 0;
                bgra[((((y * size.Width) + x) * BytesPerPixel) + BytesPerPixel) - 1] = hidden ? (byte)0 : Opaque;
            }
        }
    }

    /// <summary>Decodes an animated cursor: a RIFF file whose chunks hold the header, the timing and the images.</summary>
    /// <param name="data">The bytes of the file.</param>
    /// <param name="preferredSide">The side in pixels of the image to use for each frame.</param>
    /// <param name="cursor">Receives the cursor.</param>
    /// <returns>Whether the file could be decoded.</returns>
    private static bool TryDecodeAnimated(ReadOnlySpan<byte> data, int preferredSide, out DecodedCursor cursor)
    {
        cursor = default;
        List<CursorFrame> frames = [];
        AnimationChunks chunks = default;
        var position = RiffHeaderSize;
        while (TryReadChunk(data, ref position, out var id, out var body))
        {
            if (!id.SequenceEqual("LIST"u8))
            {
                chunks.Apply(id, body);
            }
            else if (body.Length >= IdSize && body[..IdSize].SequenceEqual("fram"u8) && !ReadFrames(body[IdSize..], preferredSide, frames))
            {
                return false;
            }
        }

        return frames.Count != 0 && BuildCursor(frames, chunks, out cursor);
    }

    /// <summary>Reads the chunk at a position of a RIFF file and moves the position past it.</summary>
    /// <param name="data">The bytes of the file or of a list.</param>
    /// <param name="position">The position of the chunk; receives the position of the next chunk.</param>
    /// <param name="id">Receives the identifier of the chunk.</param>
    /// <param name="body">Receives the bytes of the chunk, cut to the data that is there.</param>
    /// <returns>Whether a chunk header is at the position.</returns>
    private static bool TryReadChunk(ReadOnlySpan<byte> data, scoped ref int position, out ReadOnlySpan<byte> id, out ReadOnlySpan<byte> body)
    {
        id = default;
        body = default;
        if (position + ChunkHeaderSize > data.Length)
        {
            return false;
        }

        id = data.Slice(position, IdSize);
        var size = (int)Math.Min(BinaryPrimitives.ReadUInt32LittleEndian(data[(position + ChunkSizeOffset)..]), (uint)(data.Length - position - ChunkHeaderSize));
        body = data.Slice(position + ChunkHeaderSize, size);
        position += ChunkHeaderSize + size + (size & 1);
        return true;
    }

    /// <summary>Decodes the icon chunks of the frame list of an animated cursor.</summary>
    /// <param name="list">The bytes after the list type.</param>
    /// <param name="preferredSide">The side in pixels of the image to use.</param>
    /// <param name="frames">Receives the frames.</param>
    /// <returns>Whether every icon decoded.</returns>
    private static bool ReadFrames(ReadOnlySpan<byte> list, int preferredSide, List<CursorFrame> frames)
    {
        var position = 0;
        while (TryReadChunk(list, ref position, out var id, out var body))
        {
            if (!id.SequenceEqual("icon"u8))
            {
                continue;
            }

            if (!TryDecodeStatic(body, preferredSide, out var frame))
            {
                return false;
            }

            frames.Add(frame);
        }

        return true;
    }

    /// <summary>Builds the steps of an animated cursor from the chunks.</summary>
    /// <param name="frames">The decoded images.</param>
    /// <param name="chunks">The header, rate and sequence chunks.</param>
    /// <param name="cursor">Receives the cursor.</param>
    /// <returns>Whether the cursor was built.</returns>
    private static bool BuildCursor(List<CursorFrame> frames, AnimationChunks chunks, out DecodedCursor cursor)
    {
        var steps = chunks.Steps == 0 ? frames.Count : (int)Math.Min(chunks.Steps, (uint)MaximumSide);
        var order = new int[steps];
        var delays = new int[steps];
        var hasSequence = (chunks.Flags & SequenceFlag) != 0;
        for (var step = 0; step < steps; step++)
        {
            var frame = hasSequence ? (int)ReadStep(chunks.Sequence, step, (uint)step) : step;
            order[step] = frame < frames.Count ? frame : 0;
            var rate = ReadStep(chunks.Rates, step, chunks.Jiffies);
            delays[step] = Math.Max(MinimumDelay, (int)(rate * MillisecondsPerSecond / JiffiesPerSecond));
        }

        cursor = new([.. frames], order, delays);
        return true;
    }

    /// <summary>Reads the value of a step from an array of 32 bit numbers.</summary>
    /// <param name="values">The bytes of the array.</param>
    /// <param name="step">The index of the step.</param>
    /// <param name="fallback">The value when the array is too short.</param>
    /// <returns>The value of the step.</returns>
    private static uint ReadStep(ReadOnlySpan<byte> values, int step, uint fallback) =>
        (step + 1) * sizeof(uint) <= values.Length ? BinaryPrimitives.ReadUInt32LittleEndian(values[(step * sizeof(uint))..]) : fallback;

    /// <summary>The layout of the pixels of a device-independent bitmap.</summary>
    /// <param name="Width">The width in pixels.</param>
    /// <param name="Height">The height in pixels, not counting the mask.</param>
    /// <param name="BitCount">The bits in each pixel.</param>
    /// <param name="PaletteOffset">The offset of the colour table.</param>
    /// <param name="PixelsOffset">The offset of the first stored row.</param>
    /// <param name="RowBytes">The bytes in a row.</param>
    private readonly record struct DibLayout(int Width, int Height, int BitCount, int PaletteOffset, int PixelsOffset, int RowBytes);

    /// <summary>The fields of the header of a device-independent bitmap that decoding needs.</summary>
    /// <param name="HeaderSize">The size of the header.</param>
    /// <param name="Width">The width in pixels.</param>
    /// <param name="Height">The height in pixels, not counting the mask.</param>
    /// <param name="BitCount">The bits in each pixel.</param>
    /// <param name="Compression">The compression.</param>
    private readonly record struct DibHeader(int HeaderSize, int Width, int Height, int BitCount, uint Compression);

    /// <summary>The chunks of an animated cursor that describe its timing.</summary>
    private ref struct AnimationChunks
    {
        /// <summary>The jiffies that an animated cursor shows a step when it names no rate.</summary>
        private const int DefaultJiffyRate = 6;

        /// <summary>The size of the header chunk of an animated cursor.</summary>
        private const int AnimationHeaderSize = 36;

        /// <summary>The offset of the step count in the header chunk of an animated cursor.</summary>
        private const int AnimationStepsOffset = 8;

        /// <summary>The offset of the default rate in the header chunk of an animated cursor.</summary>
        private const int AnimationRateOffset = 28;

        /// <summary>The offset of the flags in the header chunk of an animated cursor.</summary>
        private const int AnimationFlagsOffset = 32;

        /// <summary>Gets the number of steps.</summary>
        public uint Steps { get; private set; }

        /// <summary>Gets a value indicating whether a header chunk was read.</summary>
        public bool HasHeader { get; private set; }

        /// <summary>Gets the jiffies that a step is shown when the rate chunk does not say.</summary>
        public readonly uint Jiffies => HasHeader ? HeaderJiffies : DefaultJiffyRate;

        /// <summary>Gets the flags of the header.</summary>
        public uint Flags { get; private set; }

        /// <summary>Gets the bytes of the rate chunk, or empty.</summary>
        public ReadOnlySpan<byte> Rates { get; private set; }

        /// <summary>Gets the bytes of the sequence chunk, or empty.</summary>
        public ReadOnlySpan<byte> Sequence { get; private set; }

        /// <summary>Gets or sets the jiffies that the header names.</summary>
        private uint HeaderJiffies { get; set; }

        /// <summary>Reads a chunk if it is one of the timing chunks.</summary>
        /// <param name="id">The identifier of the chunk.</param>
        /// <param name="body">The bytes of the chunk.</param>
        public void Apply(ReadOnlySpan<byte> id, ReadOnlySpan<byte> body)
        {
            if (id.SequenceEqual("anih"u8) && body.Length >= AnimationHeaderSize)
            {
                Steps = BinaryPrimitives.ReadUInt32LittleEndian(body[AnimationStepsOffset..]);
                HasHeader = true;
                HeaderJiffies = BinaryPrimitives.ReadUInt32LittleEndian(body[AnimationRateOffset..]);
                Flags = BinaryPrimitives.ReadUInt32LittleEndian(body[AnimationFlagsOffset..]);
            }
            else if (id.SequenceEqual("rate"u8))
            {
                Rates = body;
            }
            else if (id.SequenceEqual("seq "u8))
            {
                Sequence = body;
            }
        }
    }
}

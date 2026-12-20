// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers;
using System.Buffers.Binary;
using System.IO.Compression;

namespace RPF.Wpf.Skia;

/// <summary>Decompresses TIFF strips and tiles and undoes their predictors.</summary>
internal static partial class TiffFrameDecoder
{
    /// <summary>Validates every segment, then decodes them into the output pixels.</summary>
    /// <param name="data">The encoded image.</param>
    /// <param name="layout">The validated layout.</param>
    /// <returns>The output pixels.</returns>
    private static byte[] DecodePixels(ReadOnlySpan<byte> data, TiffLayout layout)
    {
        var (scratchSize, inputSize) = ValidateSegments(data, layout);
        var pixels = new byte[checked(layout.Stride * layout.Height)];
        if (layout.Kind == PixelKind.Bgra && layout.Planar)
        {
            for (int alpha = AlphaOffset; alpha < pixels.Length; alpha += BytesPerPixel)
            {
                pixels[alpha] = byte.MaxValue;
            }
        }

        byte[] scratch = ArrayPool<byte>.Shared.Rent(Math.Max(scratchSize, 1));
        byte[] input = ArrayPool<byte>.Shared.Rent(Math.Max(inputSize, 1));
        try
        {
            int perPlane = layout.Across * layout.Down;
            for (int segment = 0; segment < layout.Offsets.Length; segment++)
            {
                int plane = segment / perPlane;
                int index = segment % perPlane;
                int x = (index % layout.Across) * layout.SegmentWidth;
                int y = (index / layout.Across) * layout.SegmentHeight;
                int rows = SegmentRows(layout, y);
                ReadOnlySpan<byte> decoded = DecodeSegment(data, layout, segment, rows, scratch, input);
                EmitSegment(decoded, pixels, layout, plane, x, y, rows);
            }
        }
        finally
        {
            ArrayPool<byte>.Shared.Return(input);
            ArrayPool<byte>.Shared.Return(scratch);
        }

        return pixels;
    }

    /// <summary>Gets the rows a segment holds: a whole tile, or the rows of a strip that remain.</summary>
    /// <param name="layout">The layout.</param>
    /// <param name="y">The first row of the segment.</param>
    /// <returns>The rows.</returns>
    private static int SegmentRows(TiffLayout layout, int y) => layout.Tiled ? layout.SegmentHeight : Math.Min(layout.SegmentHeight, layout.Height - y);

    /// <summary>Gets the bytes of one decoded segment row.</summary>
    /// <param name="layout">The layout.</param>
    /// <returns>The row length.</returns>
    private static int SegmentRowBytes(TiffLayout layout) => layout.Kind == PixelKind.Jpeg
        ? checked(layout.SegmentWidth * BytesPerPixel)
        : checked((int)((((long)layout.SegmentWidth * layout.SegmentSamples * layout.Bits) + ByteBits - 1) / ByteBits));

    /// <summary>Gets the decoded size of a segment.</summary>
    /// <param name="layout">The layout.</param>
    /// <param name="rows">The rows of the segment.</param>
    /// <returns>The size in bytes.</returns>
    private static long SegmentBytes(TiffLayout layout, int rows)
    {
        if (layout.Kind == PixelKind.YCbCr)
        {
            long across = (layout.SegmentWidth + layout.SubsampleX - 1) / layout.SubsampleX;
            long down = (rows + layout.SubsampleY - 1) / layout.SubsampleY;
            return across * down * ((layout.SubsampleX * layout.SubsampleY) + ChromaSamples);
        }

        return (long)SegmentRowBytes(layout) * rows;
    }

    /// <summary>Checks the bounds and expanded size of every segment before any pixel is allocated.</summary>
    /// <param name="data">The encoded image.</param>
    /// <param name="layout">The layout.</param>
    /// <returns>The largest scratch and copied input sizes the segments need.</returns>
    private static (int Scratch, int Input) ValidateSegments(ReadOnlySpan<byte> data, TiffLayout layout)
    {
        bool copies = layout.Compressed || layout.ReverseBits || layout.Predictor != 1;
        long largestExpanded = 0;
        long largestStored = 0;
        for (int segment = 0; segment < layout.Offsets.Length; segment++)
        {
            largestExpanded = Math.Max(largestExpanded, CheckSegment(data, layout, segment, copies));
            largestStored = Math.Max(largestStored, layout.Lengths[segment]);
        }

        long input = CopiesInput(layout) ? largestStored + layout.TablesLength : 0;
        long scratch = copies ? largestExpanded : 0;
        return input > MaximumExpandedStrip + (long)MaximumExpandedStrip ? throw new FormatException(InvalidData) : ((int)scratch, (int)input);
    }

    /// <summary>Checks whether compressed segments are copied before decoding.</summary>
    /// <param name="layout">The layout.</param>
    /// <returns>Whether an input buffer is needed.</returns>
    private static bool CopiesInput(TiffLayout layout) =>
        layout.Compressed && (layout.ReverseBits || layout.Compression is Deflate or LegacyDeflate || layout.Kind == PixelKind.Jpeg);

    /// <summary>Checks that one segment lies within the data and expands to a bounded size.</summary>
    /// <param name="data">The encoded image.</param>
    /// <param name="layout">The layout.</param>
    /// <param name="segment">The segment index.</param>
    /// <param name="copies">Whether the segment is expanded into scratch memory.</param>
    /// <returns>The expanded size of the segment.</returns>
    private static long CheckSegment(ReadOnlySpan<byte> data, TiffLayout layout, int segment, bool copies)
    {
        int perPlane = layout.Across * layout.Down;
        int y = ((segment % perPlane) / layout.Across) * layout.SegmentHeight;
        long expected = SegmentBytes(layout, SegmentRows(layout, y));
        uint length = layout.Lengths[segment];
        if (!layout.Compressed && length < expected)
        {
            throw new FormatException(InvalidData);
        }

        _ = CheckedOffset(data, layout.Offsets[segment], length);
        return copies && expected > MaximumExpandedStrip ? throw new FormatException(InvalidData) : expected;
    }

    /// <summary>Decodes one segment to its stored samples, or to BGRA for JPEG.</summary>
    /// <param name="data">The encoded image.</param>
    /// <param name="layout">The layout.</param>
    /// <param name="segment">The segment index.</param>
    /// <param name="rows">The rows of the segment.</param>
    /// <param name="scratch">The decoded-sample buffer.</param>
    /// <param name="input">The buffer for encoded bytes that must be copied.</param>
    /// <returns>The decoded segment.</returns>
    private static ReadOnlySpan<byte> DecodeSegment(ReadOnlySpan<byte> data, TiffLayout layout, int segment, int rows, byte[] scratch, byte[] input)
    {
        int expected = (int)SegmentBytes(layout, rows);
        int offset = (int)layout.Offsets[segment];
        if (!layout.Compressed)
        {
            return DecodeUncompressed(data.Slice(offset, expected), layout, rows, scratch);
        }

        int length = (int)layout.Lengths[segment];
        ReadOnlySpan<byte> source = data.Slice(offset, length);
        if (layout.ReverseBits)
        {
            CopyBits(source, input.AsSpan(0, length), reverse: true);
            source = input.AsSpan(0, length);
        }

        if (layout.Kind == PixelKind.Jpeg)
        {
            return DecodeJpeg(data, layout, source, rows, scratch, input);
        }

        Span<byte> target = scratch.AsSpan(0, expected);
        Expand(source, target, layout, rows, input);
        UndoPredictor(target, layout, rows);
        return target;
    }

    /// <summary>Expands a compressed segment to its stored samples.</summary>
    /// <param name="source">The compressed segment.</param>
    /// <param name="target">The samples, of exactly the expanded size.</param>
    /// <param name="layout">The layout.</param>
    /// <param name="rows">The rows of the segment.</param>
    /// <param name="input">The buffer for encoded bytes that must be copied.</param>
    private static void Expand(ReadOnlySpan<byte> source, Span<byte> target, TiffLayout layout, int rows, byte[] input)
    {
        if (layout.Compression == PackBits)
        {
            DecodePackBits(source, target);
        }
        else if (layout.Compression == Lzw)
        {
            TiffLzwDecoder.Decode(source, target);
        }
        else if (layout.Compression is Deflate or LegacyDeflate)
        {
            DecodeDeflate(source, target, input);
        }
        else
        {
            TiffCcittDecoder.Decode(source, target, layout.SegmentWidth, rows, layout.Compression, layout.CodingOptions);
        }
    }

    /// <summary>Returns stored samples, copied when the bits are reversed or a predictor applies.</summary>
    /// <param name="source">The stored segment.</param>
    /// <param name="layout">The layout.</param>
    /// <param name="rows">The rows in the segment.</param>
    /// <param name="scratch">The scratch buffer.</param>
    /// <returns>The samples.</returns>
    private static ReadOnlySpan<byte> DecodeUncompressed(ReadOnlySpan<byte> source, TiffLayout layout, int rows, byte[] scratch)
    {
        if (!layout.ReverseBits && layout.Predictor == 1)
        {
            return source;
        }

        Span<byte> copy = scratch.AsSpan(0, source.Length);
        CopyBits(source, copy, layout.ReverseBits);
        UndoPredictor(copy, layout, rows);
        return copy;
    }

    /// <summary>Expands a zlib-wrapped Deflate segment to its exact expected length.</summary>
    /// <param name="source">The encoded segment.</param>
    /// <param name="output">The destination of the expected length.</param>
    /// <param name="input">A buffer at least as long as the encoded segment, for the stream.</param>
    private static void DecodeDeflate(ReadOnlySpan<byte> source, Span<byte> output, byte[] input)
    {
        if (!source.Overlaps(input.AsSpan()))
        {
            source.CopyTo(input);
        }

        try
        {
            using var stream = new MemoryStream(input, 0, source.Length, writable: false);
            using var decoder = new ZLibStream(stream, CompressionMode.Decompress);
            decoder.ReadExactly(output);
            if (decoder.ReadByte() != -1)
            {
                throw new FormatException(InvalidData);
            }
        }
        catch (IOException exception)
        {
            throw new FormatException(InvalidData, exception);
        }
        catch (InvalidDataException exception)
        {
            throw new FormatException(InvalidData, exception);
        }

        if (source.Length < HeaderSize || BinaryPrimitives.ReadUInt32BigEndian(source[^LongSize..]) != Adler32(output))
        {
            throw new FormatException(InvalidData);
        }
    }

    /// <summary>Calculates the zlib Adler-32 trailer over expanded bytes.</summary>
    /// <param name="data">The expanded segment.</param>
    /// <returns>The checksum.</returns>
    private static uint Adler32(ReadOnlySpan<byte> data)
    {
        const uint Modulus = 65_521;
        const int BlockSize = 5_552;
        const int HighShift = 16;
        uint first = 1;
        uint second = 0;
        while (!data.IsEmpty)
        {
            int count = Math.Min(data.Length, BlockSize);
            ReadOnlySpan<byte> block = data[..count];
            for (int index = 0; index < block.Length; index++)
            {
                first += block[index];
                second += first;
            }

            first %= Modulus;
            second %= Modulus;
            data = data[count..];
        }

        return (second << HighShift) | first;
    }

    /// <summary>Decodes PackBits literal and repeated-byte runs into a fixed-size segment.</summary>
    /// <param name="source">The encoded segment.</param>
    /// <param name="output">The destination of the exact expected length.</param>
    private static void DecodePackBits(ReadOnlySpan<byte> source, Span<byte> output)
    {
        int length = output.Length;
        int input = 0;
        int written = 0;
        while (written < length)
        {
            if (input >= source.Length)
            {
                throw new FormatException(InvalidData);
            }

            int control = unchecked((sbyte)source[input]);
            input++;
            if (control >= 0)
            {
                int count = control + 1;
                if (count > source.Length - input || count > length - written)
                {
                    throw new FormatException(InvalidData);
                }

                source.Slice(input, count).CopyTo(output[written..]);
                input += count;
                written += count;
            }
            else if (control != sbyte.MinValue)
            {
                int count = 1 - control;
                if (input >= source.Length || count > length - written)
                {
                    throw new FormatException(InvalidData);
                }

                output.Slice(written, count).Fill(source[input]);
                input++;
                written += count;
            }
        }
    }

    /// <summary>Copies encoded bytes, reversing the bit order of each when the fill order is low-order first.</summary>
    /// <param name="source">The bytes.</param>
    /// <param name="target">The destination of the same length.</param>
    /// <param name="reverse">Whether to reverse the bits.</param>
    private static void CopyBits(ReadOnlySpan<byte> source, Span<byte> target, bool reverse)
    {
        if (!reverse)
        {
            source.CopyTo(target);
            return;
        }

        const int PairMask = 0x55;
        const int NibbleMask = 0x33;
        const int HalfByteMask = 0x0F;
        const int HalfByteBits = 4;
        const int PairBits = 2;
        for (int index = 0; index < source.Length; index++)
        {
            int value = source[index];
            value = ((value & PairMask) << 1) | ((value >> 1) & PairMask);
            value = ((value & NibbleMask) << PairBits) | ((value >> PairBits) & NibbleMask);
            target[index] = (byte)(((value & HalfByteMask) << HalfByteBits) | (value >> HalfByteBits));
        }
    }

    /// <summary>Undoes the horizontal or floating-point predictor of a decoded segment.</summary>
    /// <param name="segment">The decoded segment.</param>
    /// <param name="layout">The layout.</param>
    /// <param name="rows">The rows of the segment.</param>
    private static void UndoPredictor(Span<byte> segment, TiffLayout layout, int rows)
    {
        if (layout.Predictor == 1)
        {
            return;
        }

        int rowBytes = SegmentRowBytes(layout);
        int samples = layout.SegmentSamples;
        if (layout.Predictor == FloatingPointPredictor)
        {
            byte[] planes = ArrayPool<byte>.Shared.Rent(rowBytes);
            try
            {
                for (int row = 0; row < rows; row++)
                {
                    UndoFloatingPoint(segment.Slice(row * rowBytes, rowBytes), samples, planes);
                }
            }
            finally
            {
                ArrayPool<byte>.Shared.Return(planes);
            }

            return;
        }

        for (int row = 0; row < rows; row++)
        {
            Span<byte> line = segment.Slice(row * rowBytes, rowBytes);
            if (layout.Bits == ByteBits)
            {
                for (int index = samples; index < line.Length; index++)
                {
                    line[index] = unchecked((byte)(line[index] + line[index - samples]));
                }
            }
            else
            {
                UndoWordDifferences(line, samples, layout.BigEndian);
            }
        }
    }

    /// <summary>Reconstructs one row of 16-bit samples from horizontal differences, in the file's byte order.</summary>
    /// <param name="line">The row.</param>
    /// <param name="samples">The samples per pixel.</param>
    /// <param name="bigEndian">Whether the samples are big-endian.</param>
    private static void UndoWordDifferences(Span<byte> line, int samples, bool bigEndian)
    {
        int step = samples * ShortSize;
        for (int index = step; index + ShortSize <= line.Length; index += ShortSize)
        {
            Span<byte> value = line.Slice(index, ShortSize);
            ReadOnlySpan<byte> left = line.Slice(index - step, ShortSize);
            if (bigEndian)
            {
                BinaryPrimitives.WriteUInt16BigEndian(value, unchecked((ushort)(BinaryPrimitives.ReadUInt16BigEndian(value) + BinaryPrimitives.ReadUInt16BigEndian(left))));
            }
            else
            {
                BinaryPrimitives.WriteUInt16LittleEndian(value, unchecked((ushort)(BinaryPrimitives.ReadUInt16LittleEndian(value) + BinaryPrimitives.ReadUInt16LittleEndian(left))));
            }
        }
    }

    /// <summary>Undoes the floating-point predictor of one row: byte differences, then the byte planes (most significant first) back into little-endian values.</summary>
    /// <param name="line">The row of 32-bit samples.</param>
    /// <param name="samples">The samples per pixel.</param>
    /// <param name="planes">A scratch buffer at least as long as the row.</param>
    private static void UndoFloatingPoint(Span<byte> line, int samples, byte[] planes)
    {
        for (int index = samples; index < line.Length; index++)
        {
            line[index] = unchecked((byte)(line[index] + line[index - samples]));
        }

        int count = line.Length / LongSize;
        line.CopyTo(planes);
        for (int value = 0; value < count; value++)
        {
            for (int part = 0; part < LongSize; part++)
            {
                line[(value * LongSize) + part] = planes[((LongSize - 1 - part) * count) + value];
            }
        }
    }
}

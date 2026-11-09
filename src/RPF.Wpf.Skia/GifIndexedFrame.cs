// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;

namespace RPF.Wpf.Skia;

/// <summary>Reads GIF images as palette indices, without compositing the logical screen.</summary>
internal sealed class GifIndexedFrame
{
    /// <summary>The largest supported frame area.</summary>
    private const int MaximumPixels = 67_108_864;

    /// <summary>The largest total frame area decoded from one GIF.</summary>
    private const int MaximumTotalPixels = 67_108_864;

    /// <summary>The largest number of frames decoded from one GIF.</summary>
    private const int MaximumFrames = 4096;

    /// <summary>The largest supported frame dimension.</summary>
    private const int MaximumDimension = 32_768;

    /// <summary>The maximum number of LZW dictionary entries.</summary>
    private const int MaximumCode = 4096;

    /// <summary>Length of the header and logical screen descriptor.</summary>
    private const int HeaderLength = 13;

    /// <summary>Length of the GIF signature and version.</summary>
    private const int SignatureLength = 6;

    /// <summary>Offset of the logical screen packed fields.</summary>
    private const int PackedFieldsOffset = 10;

    /// <summary>Flag indicating a color table.</summary>
    private const int ColorTableFlag = 0x80;

    /// <summary>Mask for the encoded color table size.</summary>
    private const int ColorTableSizeMask = 7;

    /// <summary>Length of an image descriptor.</summary>
    private const int ImageDescriptorLength = 9;

    /// <summary>Length of a graphics control extension including its terminator.</summary>
    private const int GraphicControlLength = 6;

    /// <summary>Graphics control extension payload length.</summary>
    private const int GraphicControlBlockSize = 4;

    /// <summary>Offset of the transparent color index in a graphics control extension.</summary>
    private const int TransparentIndexOffset = 4;

    /// <summary>Offset of the graphics control extension terminator.</summary>
    private const int GraphicControlTerminatorOffset = 5;

    /// <summary>Offset of the image width in the image descriptor.</summary>
    private const int ImageWidthOffset = 4;

    /// <summary>Offset of the image height in the image descriptor.</summary>
    private const int ImageHeightOffset = 6;

    /// <summary>Offset of the packed fields in the image descriptor.</summary>
    private const int ImageFlagsOffset = 8;

    /// <summary>Number of bytes in a GIF dimension.</summary>
    private const int DimensionBytes = 2;

    /// <summary>Number of bytes in a palette entry.</summary>
    private const int ColorBytes = 3;

    /// <summary>Offset of the blue component in a palette entry.</summary>
    private const int BlueOffset = 2;

    /// <summary>Minimum GIF LZW code size.</summary>
    private const int MinimumInitialCodeSize = 2;

    /// <summary>Maximum GIF LZW initial code size.</summary>
    private const int MaximumInitialCodeSize = 8;

    /// <summary>Number of bits in a byte.</summary>
    private const int BitsPerByte = 8;

    /// <summary>Maximum size of a GIF LZW code in bits.</summary>
    private const int MaximumCodeSize = 12;

    /// <summary>Initializes a new instance of the <see cref="GifIndexedFrame"/> class.</summary>
    /// <param name="width">The frame width.</param>
    /// <param name="height">The frame height.</param>
    /// <param name="pixels">The row-major palette indices.</param>
    /// <param name="colors">The source palette.</param>
    private GifIndexedFrame(int width, int height, byte[] pixels, Color[] colors)
    {
        Width = width;
        Height = height;
        Pixels = pixels;
        Colors = colors;
    }

    /// <summary>Gets the frame width.</summary>
    internal int Width { get; }

    /// <summary>Gets the frame height.</summary>
    internal int Height { get; }

    /// <summary>Gets the row-major palette indices.</summary>
    internal byte[] Pixels { get; }

    /// <summary>Gets the source palette, including transparent RGB components.</summary>
    internal Color[] Colors { get; }

    /// <summary>Decodes the first image, including supported truncated image data.</summary>
    /// <param name="data">The encoded GIF data.</param>
    /// <param name="frame">The decoded frame, when successful.</param>
    /// <returns>Whether a frame was decoded.</returns>
    internal static bool TryDecode(ReadOnlySpan<byte> data, out GifIndexedFrame? frame)
    {
        frame = null;
        if (data.Length < HeaderLength || !(data[..SignatureLength].SequenceEqual("GIF87a"u8) || data[..SignatureLength].SequenceEqual("GIF89a"u8)))
        {
            return false;
        }

        int offset = HeaderLength;
        int globalSize = GetColorTableSize(data[PackedFieldsOffset]);
        if (!ReadPalette(data, ref offset, globalSize, out Color[] globalColors))
        {
            return false;
        }

        int transparency = -1;
        while (offset < data.Length)
        {
            byte marker = data[offset];
            offset++;
            if (marker == 0x21)
            {
                if (!ReadExtension(data, ref offset, ref transparency))
                {
                    return false;
                }

                continue;
            }

            return marker == 0x2c && ReadImage(data, ref offset, globalColors, transparency, MaximumPixels, out frame);
        }

        return false;
    }

    /// <summary>Decodes images, preserving each raw frame rectangle.</summary>
    /// <param name="data">The encoded GIF data.</param>
    /// <param name="frames">The decoded frames, or an empty array on failure.</param>
    /// <returns>Whether at least one frame was decoded.</returns>
    internal static bool TryDecodeAll(ReadOnlySpan<byte> data, out GifIndexedFrame[] frames)
    {
        frames = [];
        if (data.Length < HeaderLength || !(data[..SignatureLength].SequenceEqual("GIF87a"u8) || data[..SignatureLength].SequenceEqual("GIF89a"u8)))
        {
            return false;
        }

        int offset = HeaderLength;
        int globalSize = GetColorTableSize(data[PackedFieldsOffset]);
        if (!ReadPalette(data, ref offset, globalSize, out Color[] globalColors))
        {
            return false;
        }

        return ReadAllImages(data, offset, globalColors, out frames);
    }

    /// <summary>Reads image and extension blocks until the trailer or a block-aligned end of input.</summary>
    /// <param name="data">The encoded container.</param>
    /// <param name="offset">The first block position.</param>
    /// <param name="globalColors">The global palette.</param>
    /// <param name="frames">The decoded frames.</param>
    /// <returns>Whether all complete blocks were decoded.</returns>
    private static bool ReadAllImages(ReadOnlySpan<byte> data, int offset, Color[] globalColors, out GifIndexedFrame[] frames)
    {
        frames = [];
        var decoded = new List<GifIndexedFrame>();
        int remainingPixels = MaximumTotalPixels;

        // WPF's GIF frame palettes retain this index until another graphics control extension changes it.
        int transparency = -1;
        while (offset < data.Length)
        {
            byte marker = data[offset];
            offset++;
            if (marker == 0x3b)
            {
                break;
            }

            if (marker == 0x21)
            {
                if (!ReadExtension(data, ref offset, ref transparency))
                {
                    return false;
                }

                continue;
            }

            if (marker != 0x2c || decoded.Count >= MaximumFrames ||
                !ReadImage(data, ref offset, globalColors, transparency, remainingPixels, out GifIndexedFrame? frame) || frame is null)
            {
                return false;
            }

            decoded.Add(frame);
            remainingPixels -= frame.Width * frame.Height;
        }

        if (decoded.Count == 0)
        {
            return false;
        }

        frames = decoded.ToArray();
        return true;
    }

    /// <summary>Gets the number of colors indicated by packed GIF fields.</summary>
    /// <param name="flags">The packed fields.</param>
    /// <returns>The color count, or zero when no table is present.</returns>
    private static int GetColorTableSize(byte flags) =>
        (flags & ColorTableFlag) != 0 ? 1 << ((flags & ColorTableSizeMask) + 1) : 0;

    /// <summary>Reads an extension and updates the pending transparency.</summary>
    /// <param name="data">The encoded data.</param>
    /// <param name="offset">The current position.</param>
    /// <param name="transparency">The pending transparent palette index.</param>
    /// <returns>Whether the extension was complete.</returns>
    private static bool ReadExtension(ReadOnlySpan<byte> data, ref int offset, ref int transparency)
    {
        if (offset >= data.Length)
        {
            return false;
        }

        byte label = data[offset];
        offset++;
        if (label == 0xf9)
        {
            if (data.Length - offset < GraphicControlLength || data[offset] != GraphicControlBlockSize || data[offset + GraphicControlTerminatorOffset] != 0)
            {
                return false;
            }

            transparency = (data[offset + 1] & 1) != 0 ? data[offset + TransparentIndexOffset] : -1;
            offset += GraphicControlLength;
            return true;
        }

        if (!SkipBlocks(data, ref offset))
        {
            return false;
        }

        // A plain text extension consumes any preceding graphics control extension.
        transparency = label == 0x01 ? -1 : transparency;
        return true;
    }

    /// <summary>Reads an image descriptor and pixels.</summary>
    /// <param name="data">The encoded data.</param>
    /// <param name="offset">The current position.</param>
    /// <param name="globalColors">The global color table.</param>
    /// <param name="transparency">The transparent palette index.</param>
    /// <param name="pixelBudget">The remaining number of pixels permitted.</param>
    /// <param name="frame">The decoded frame.</param>
    /// <returns>Whether the image was decoded.</returns>
    private static bool ReadImage(ReadOnlySpan<byte> data, ref int offset, Color[] globalColors, int transparency, int pixelBudget, out GifIndexedFrame? frame)
    {
        frame = null;
        if (data.Length - offset < ImageDescriptorLength)
        {
            return false;
        }

        int width = BinaryPrimitives.ReadUInt16LittleEndian(data.Slice(offset + ImageWidthOffset, DimensionBytes));
        int height = BinaryPrimitives.ReadUInt16LittleEndian(data.Slice(offset + ImageHeightOffset, DimensionBytes));
        byte flags = data[offset + ImageFlagsOffset];
        offset += ImageDescriptorLength;
        if (!ValidDimensions(width, height) || (long)width * height > pixelBudget)
        {
            return false;
        }

        int localSize = GetColorTableSize(flags);
        if (!ReadPalette(data, ref offset, localSize, out Color[] localColors))
        {
            return false;
        }

        Color[] colors = localSize != 0 ? localColors : (Color[])globalColors.Clone();
        if (colors.Length == 0 || transparency >= colors.Length || offset >= data.Length)
        {
            return false;
        }

        if (transparency >= 0)
        {
            Color color = colors[transparency];
            colors[transparency] = Color.FromArgb(0, color.R, color.G, color.B);
        }

        return ReadImagePixels(data, ref offset, (width, height, flags), colors, out frame);
    }

    /// <summary>Checks the frame dimensions against the supported limits.</summary>
    /// <param name="width">The image width.</param>
    /// <param name="height">The image height.</param>
    /// <returns>Whether the dimensions are supported.</returns>
    private static bool ValidDimensions(int width, int height) =>
        width > 0 && height > 0 && width <= MaximumDimension && height <= MaximumDimension && (long)width * height <= MaximumPixels;

    /// <summary>Reads compressed image pixels and creates the frame.</summary>
    /// <param name="data">The encoded data.</param>
    /// <param name="offset">The current position.</param>
    /// <param name="descriptor">The image dimensions and flags.</param>
    /// <param name="colors">The selected palette.</param>
    /// <param name="frame">The decoded frame.</param>
    /// <returns>Whether the pixels were decoded.</returns>
    private static bool ReadImagePixels(ReadOnlySpan<byte> data, ref int offset, (int Width, int Height, byte Flags) descriptor, Color[] colors, out GifIndexedFrame? frame)
    {
        frame = null;
        int minimumCodeSize = data[offset];
        offset++;
        if (minimumCodeSize is < MinimumInitialCodeSize or > MaximumInitialCodeSize || !ReadBlocks(data, ref offset, out byte[] compressed))
        {
            return false;
        }

        var pixels = new byte[descriptor.Width * descriptor.Height];
        if (!DecodeLzw(compressed, minimumCodeSize, pixels, colors.Length))
        {
            return false;
        }

        if ((descriptor.Flags & 0x40) != 0)
        {
            pixels = Deinterlace(pixels, descriptor.Width, descriptor.Height);
        }

        frame = new(descriptor.Width, descriptor.Height, pixels, colors);
        return true;
    }

    /// <summary>Reads a GIF color table.</summary>
    /// <param name="data">The encoded GIF data.</param>
    /// <param name="offset">The current data position.</param>
    /// <param name="count">The number of colors.</param>
    /// <param name="colors">The decoded palette.</param>
    /// <returns>Whether the complete palette was available.</returns>
    private static bool ReadPalette(ReadOnlySpan<byte> data, ref int offset, int count, out Color[] colors)
    {
        colors = [];
        if (count > (data.Length - offset) / ColorBytes)
        {
            return false;
        }

        colors = new Color[count];
        for (int i = 0; i < count; i++)
        {
            colors[i] = Color.FromRgb(data[offset], data[offset + 1], data[offset + BlueOffset]);
            offset += ColorBytes;
        }

        return true;
    }

    /// <summary>Skips a terminated sequence of GIF data sub-blocks.</summary>
    /// <param name="data">The encoded GIF data.</param>
    /// <param name="offset">The current data position.</param>
    /// <returns>Whether the blocks were complete.</returns>
    private static bool SkipBlocks(ReadOnlySpan<byte> data, ref int offset)
    {
        while (offset < data.Length)
        {
            int length = data[offset];
            offset++;
            if (length == 0)
            {
                return true;
            }

            if (length > data.Length - offset)
            {
                return false;
            }

            offset += length;
        }

        return false;
    }

    /// <summary>Concatenates complete GIF image data sub-blocks.</summary>
    /// <param name="data">The encoded GIF data.</param>
    /// <param name="offset">The current data position.</param>
    /// <param name="bytes">The concatenated block data.</param>
    /// <returns>Whether the available blocks could be read.</returns>
    private static bool ReadBlocks(ReadOnlySpan<byte> data, ref int offset, out byte[] bytes)
    {
        int start = offset;
        while (offset < data.Length)
        {
            int count = data[offset];
            offset++;
            if (count == 0)
            {
                break;
            }

            if (count > data.Length - offset)
            {
                // WPF ignores an incomplete data sub-block, including its available bytes.
                offset = data.Length;
                break;
            }

            offset += count;
        }

        // Sub-block length bytes are removed before reading the continuous LZW bit stream.
        bytes = new byte[offset - start];
        int written = 0;
        while (start < offset)
        {
            int count = data[start];
            start++;
            if (count == 0)
            {
                break;
            }

            if (count > offset - start)
            {
                break;
            }

            data.Slice(start, count).CopyTo(bytes.AsSpan(written));
            start += count;
            written += count;
        }

        Array.Resize(ref bytes, written);
        return true;
    }

    /// <summary>Expands GIF LZW codes into palette indices.</summary>
    /// <param name="input">The concatenated data sub-blocks.</param>
    /// <param name="minimumSize">The initial LZW code size.</param>
    /// <param name="output">The destination pixels.</param>
    /// <param name="colorCount">The palette length.</param>
    /// <returns>Whether the available codes were valid.</returns>
    private static bool DecodeLzw(ReadOnlySpan<byte> input, int minimumSize, Span<byte> output, int colorCount)
    {
        Span<short> prefix = stackalloc short[MaximumCode];
        Span<byte> suffix = stackalloc byte[MaximumCode];
        Span<byte> stack = stackalloc byte[MaximumCode];
        int clear = 1 << minimumSize;
        int end = clear + 1;
        int available = end + 1;
        int codeSize = minimumSize + 1;
        int previous = -1;
        int first = 0;
        int bit = 0;
        int written = 0;
        bool sawClear = false;
        while (bit + codeSize <= input.Length * (long)BitsPerByte)
        {
            int code = ReadCode(input, bit, codeSize);
            bit += codeSize;
            if (code == clear)
            {
                available = end + 1;
                codeSize = minimumSize + 1;
                previous = -1;
                sawClear = true;
                continue;
            }

            if (code == end)
            {
                return sawClear;
            }

            if (!IsValidCode(code, available, previous, sawClear))
            {
                return false;
            }

            int current = code;
            if (!ExpandCode(code, (available, previous, clear, colorCount), prefix, suffix, stack, ref first, out int stackLength))
            {
                return false;
            }

            if (stackLength > output.Length - written)
            {
                return false;
            }

            WritePixels(stack, stackLength, output, ref written);
            if (written == output.Length)
            {
                return true;
            }

            AddDictionaryEntry(prefix, suffix, previous, first, ref available, ref codeSize);

            previous = current;
        }

        // WPF leaves missing pixels at palette index zero when image data ends early.
        return true;
    }

    /// <summary>Tests whether a code can be expanded using the current dictionary.</summary>
    /// <param name="code">The code to test.</param>
    /// <param name="available">The next available dictionary entry.</param>
    /// <param name="previous">The previous code.</param>
    /// <param name="sawClear">Whether a clear code has been read.</param>
    /// <returns>Whether the code is valid.</returns>
    private static bool IsValidCode(int code, int available, int previous, bool sawClear) =>
        sawClear && code <= available && (code != available || previous >= 0);

    /// <summary>Copies an expanded code to the output in forward order.</summary>
    /// <param name="stack">The reversed indices.</param>
    /// <param name="stackLength">The number of indices.</param>
    /// <param name="output">The output pixels.</param>
    /// <param name="written">The number of pixels already written.</param>
    private static void WritePixels(ReadOnlySpan<byte> stack, int stackLength, Span<byte> output, ref int written)
    {
        while (stackLength > 0)
        {
            stackLength--;
            output[written] = stack[stackLength];
            written++;
        }
    }

    /// <summary>Adds an LZW dictionary entry and grows the code size as needed.</summary>
    /// <param name="prefix">The prefix dictionary.</param>
    /// <param name="suffix">The suffix dictionary.</param>
    /// <param name="previous">The preceding code.</param>
    /// <param name="first">The first index of the current code.</param>
    /// <param name="available">The next available dictionary entry.</param>
    /// <param name="codeSize">The current size of encoded codes.</param>
    private static void AddDictionaryEntry(Span<short> prefix, Span<byte> suffix, int previous, int first, ref int available, ref int codeSize)
    {
        if (previous < 0 || available >= MaximumCode)
        {
            return;
        }

        prefix[available] = (short)previous;
        suffix[available] = (byte)first;
        available++;
        codeSize += available == (1 << codeSize) && codeSize < MaximumCodeSize ? 1 : 0;
    }

    /// <summary>Reads an LZW code from the little-endian bit stream.</summary>
    /// <param name="input">The compressed data.</param>
    /// <param name="bit">The starting bit position.</param>
    /// <param name="codeSize">The number of bits in the code.</param>
    /// <returns>The decoded code.</returns>
    private static int ReadCode(ReadOnlySpan<byte> input, int bit, int codeSize)
    {
        int code = 0;
        for (int i = 0; i < codeSize; i++)
        {
            code |= ((input[(bit + i) / BitsPerByte] >> ((bit + i) % BitsPerByte)) & 1) << i;
        }

        return code;
    }

    /// <summary>Expands a dictionary code into a reversed stack of palette indices.</summary>
    /// <param name="code">The code to expand.</param>
    /// <param name="state">The current dictionary bounds and previous code.</param>
    /// <param name="prefix">The prefix dictionary.</param>
    /// <param name="suffix">The suffix dictionary.</param>
    /// <param name="stack">The destination stack.</param>
    /// <param name="first">The first index of the preceding and current code.</param>
    /// <param name="stackLength">The resulting stack length.</param>
    /// <returns>Whether the code was valid.</returns>
    private static bool ExpandCode(
        int code,
        (int Available, int Previous, int Clear, int ColorCount) state,
        ReadOnlySpan<short> prefix,
        ReadOnlySpan<byte> suffix,
        Span<byte> stack,
        ref int first,
        out int stackLength)
    {
        stackLength = 0;
        if (code == state.Available)
        {
            stack[stackLength] = (byte)first;
            stackLength++;
            code = state.Previous;
        }

        while (code >= state.Clear)
        {
            if (code >= state.Available || stackLength >= stack.Length)
            {
                return false;
            }

            stack[stackLength] = suffix[code];
            stackLength++;
            code = prefix[code];
        }

        first = code;
        if (first >= state.ColorCount || stackLength >= stack.Length)
        {
            return false;
        }

        stack[stackLength] = (byte)first;
        stackLength++;
        return true;
    }

    /// <summary>Reorders the four GIF interlace passes into top-down rows.</summary>
    /// <param name="source">The interlaced pixels.</param>
    /// <param name="width">The frame width.</param>
    /// <param name="height">The frame height.</param>
    /// <returns>The top-down pixels.</returns>
    private static byte[] Deinterlace(byte[] source, int width, int height)
    {
        var result = new byte[source.Length];
        int sourceRow = 0;
        ReadOnlySpan<int> starts = [0, 4, 2, 1];
        ReadOnlySpan<int> steps = [8, 8, 4, 2];
        for (int pass = 0; pass < starts.Length; pass++)
        {
            for (int y = starts[pass]; y < height; y += steps[pass])
            {
                source.AsSpan(sourceRow * width, width).CopyTo(result.AsSpan(y * width, width));
                sourceRow++;
            }
        }

        return result;
    }
}

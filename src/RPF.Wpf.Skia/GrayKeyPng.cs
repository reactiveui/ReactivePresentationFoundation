// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;
using System.Windows.Media.Imaging;

namespace RPF.Wpf.Skia;

/// <summary>Reconstructs WPF's native indexed representation of grayscale PNG transparency keys.</summary>
internal static class GrayKeyPng
{
    /// <summary>Finds a supported grayscale PNG transparency key.</summary>
    /// <param name="data">The encoded PNG data.</param>
    /// <param name="depth">The sample depth.</param>
    /// <param name="key">The indexed transparency key.</param>
    /// <returns>Whether a supported key was found.</returns>
    internal static bool TryGetKey(ReadOnlySpan<byte> data, out int depth, out int key)
    {
        const int HeaderLength = 26;
        const int DepthOffset = 24;
        const int ColorTypeOffset = 25;
        const byte TwoBits = 2;
        const byte FourBits = 4;
        const byte EightBits = 8;
        ReadOnlySpan<byte> signature = [137, 80, 78, 71, 13, 10, 26, 10, 0, 0, 0, 13, 73, 72, 68, 82];
        depth = 0;
        key = 0;
        if (data.Length < HeaderLength || !data.StartsWith(signature) || data[ColorTypeOffset] != 0 || data[DepthOffset] is not (1 or TwoBits or FourBits or EightBits))
        {
            return false;
        }

        depth = data[DepthOffset];
        return FindKey(data, depth, out key);
    }

    /// <summary>Creates an encoded bitmap with its indexed palette and samples.</summary>
    /// <param name="bitmap">The encoded bitmap.</param>
    /// <param name="encoded">The original encoded image.</param>
    /// <param name="bgra">Straight-alpha decoded pixels.</param>
    /// <param name="depth">The source sample depth.</param>
    /// <param name="key">The transparency index.</param>
    /// <returns>The encoded and decoded snapshot.</returns>
    internal static BitmapSource Create(BitmapSource bitmap, ReadOnlySpan<byte> encoded, byte[] bgra, int depth, int key)
    {
        int count = 1 << depth;
        var colors = new Color[count];
        for (int index = 0; index < colors.Length; index++)
        {
            byte gray = (byte)((index * byte.MaxValue) / (count - 1));
            colors[index] = index == key ? Color.FromArgb(0, 0, 0, 0) : Color.FromRgb(gray, gray, gray);
        }

        const int TwoBits = 2;
        const int FourBits = 4;
        PixelFormat format = depth switch { 1 => PixelFormats.Indexed1, TwoBits => PixelFormats.Indexed2, FourBits => PixelFormats.Indexed4, _ => PixelFormats.Indexed8 };
        byte[] pixels = PackPixels(bgra, bitmap.PixelWidth, bitmap.PixelHeight, depth, key);
        int stride = pixels.Length / bitmap.PixelHeight;
        var decoded = BitmapSource.Create(bitmap.PixelWidth, bitmap.PixelHeight, bitmap.DpiX, bitmap.DpiY, format, new(colors), pixels, stride);
        return RPF.Presentation.BitmapSourceHost.CreateEncodedSnapshot(encoded, decoded);
    }

    /// <summary>Reads the key before the first image data chunk.</summary>
    /// <param name="data">The encoded PNG.</param>
    /// <param name="depth">The grayscale sample depth.</param>
    /// <param name="key">The transparency index.</param>
    /// <returns>Whether the key is present and valid.</returns>
    private static bool FindKey(ReadOnlySpan<byte> data, int depth, out int key)
    {
        const int FirstChunk = 8;
        const int Overhead = 12;
        const int TypeOffset = 4;
        const int DataOffset = 8;
        key = 0;
        for (int offset = FirstChunk; offset <= data.Length - Overhead;)
        {
            uint length = BinaryPrimitives.ReadUInt32BigEndian(data.Slice(offset, sizeof(uint)));
            if (length > (uint)(data.Length - offset - Overhead))
            {
                return false;
            }

            ReadOnlySpan<byte> type = data.Slice(offset + TypeOffset, sizeof(uint));
            if (type.SequenceEqual("tRNS"u8))
            {
                if (length != sizeof(ushort))
                {
                    return false;
                }

                key = BinaryPrimitives.ReadUInt16BigEndian(data.Slice(offset + DataOffset, sizeof(ushort))) & ((1 << depth) - 1);
                return true;
            }

            if (type.SequenceEqual("IDAT"u8))
            {
                return false;
            }

            offset += (int)length + Overhead;
        }

        return false;
    }

    /// <summary>Packs decoded grayscale samples into their native row layout.</summary>
    /// <param name="bgra">Straight-alpha decoded pixels.</param>
    /// <param name="width">The pixel width.</param>
    /// <param name="height">The pixel height.</param>
    /// <param name="depth">The source bit depth.</param>
    /// <param name="key">The transparency index.</param>
    /// <returns>The packed top-down rows.</returns>
    private static byte[] PackPixels(byte[] bgra, int width, int height, int depth, int key)
    {
        const int Channels = 4;
        const int AlphaOffset = 3;
        const int BitsPerByte = 8;
        int count = (1 << depth) - 1;
        int stride = checked((int)((((long)width * depth) + BitsPerByte - 1) / BitsPerByte));
        var packed = new byte[checked(stride * height)];
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                int offset = ((y * width) + x) * Channels;
                int sample = bgra[offset + AlphaOffset] == 0 ? key : (bgra[offset] * count) / byte.MaxValue;
                int bit = x * depth;
                packed[(y * stride) + (bit / BitsPerByte)] |= (byte)(sample << (BitsPerByte - depth - (bit % BitsPerByte)));
            }
        }

        return packed;
    }
}

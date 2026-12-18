// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Ported from jxrlib (jxrgluelib/JXRGlueJxr.c, ReadContainer, ParsePFD and ParsePFDEntry),
// Copyright (c) Microsoft Corporation, BSD-2-Clause; see third-party/jxrlib/LICENSE.
using System.Buffers.Binary;

namespace System.Windows.Media.Imaging;

/// <summary>Reads the image file directory of a JPEG XR file.</summary>
internal sealed class JpegXrContainer
{
    /// <summary>The identifier of the file format in the second header word.</summary>
    private const int FormatIdentifier = 0xBC;

    /// <summary>The largest version of the file format.</summary>
    private const int MaximumVersion = 1;

    /// <summary>The length of the file header.</summary>
    private const int HeaderLength = 8;

    /// <summary>The position of the directory offset in the file header.</summary>
    private const int DirectoryOffsetPosition = 4;

    /// <summary>The length of a directory entry.</summary>
    private const int EntryLength = 12;

    /// <summary>The length of the entry count that starts a directory.</summary>
    private const int CountLength = 2;

    /// <summary>The position of the format identifier in the file header; the version follows it.</summary>
    private const int IdentifierPosition = 2;

    /// <summary>The position of the entry count.</summary>
    private const int CountPosition = 4;

    /// <summary>The position of the entry value.</summary>
    private const int ValuePosition = 8;

    /// <summary>The length of a GUID.</summary>
    private const int GuidLength = 16;

    /// <summary>The tag of the pixel format.</summary>
    private const int PixelFormatTag = 0xBC01;

    /// <summary>The tag of the width resolution.</summary>
    private const int WidthResolutionTag = 0xBC82;

    /// <summary>The tag of the height resolution.</summary>
    private const int HeightResolutionTag = 0xBC83;

    /// <summary>The tag of the image offset.</summary>
    private const int ImageOffsetTag = 0xBCC0;

    /// <summary>The tag of the image byte count.</summary>
    private const int ImageByteCountTag = 0xBCC1;

    /// <summary>The tag of the alpha offset.</summary>
    private const int AlphaOffsetTag = 0xBCC2;

    /// <summary>The tag of the alpha byte count.</summary>
    private const int AlphaByteCountTag = 0xBCC3;

    /// <summary>The resolution used when the file stores none.</summary>
    private const double DefaultDpi = 96;

    /// <summary>The pixel format GUID as the file stores it.</summary>
    private readonly byte[] _pixelFormat = new byte[GuidLength];

    /// <summary>Whether the pixel format tag was found.</summary>
    private bool _hasPixelFormat;

    /// <summary>Initializes a new instance of the <see cref="JpegXrContainer"/> class.</summary>
    private JpegXrContainer()
    {
    }

    /// <summary>Gets the container pixel format.</summary>
    internal JpegXrNativeFormat Format { get; private set; }

    /// <summary>Gets the horizontal resolution.</summary>
    internal double DpiX { get; private set; } = DefaultDpi;

    /// <summary>Gets the vertical resolution.</summary>
    internal double DpiY { get; private set; } = DefaultDpi;

    /// <summary>Gets the offset of the image codestream.</summary>
    internal int ImageOffset { get; private set; }

    /// <summary>Gets the length of the image codestream.</summary>
    internal int ImageByteCount { get; private set; }

    /// <summary>Gets the offset of the planar alpha codestream.</summary>
    internal int AlphaOffset { get; private set; }

    /// <summary>Gets the length of the planar alpha codestream.</summary>
    internal int AlphaByteCount { get; private set; }

    /// <summary>Gets a value indicating whether the alpha samples are in a separate codestream.</summary>
    internal bool HasPlanarAlpha => Format.HasAlpha && AlphaOffset != 0 && AlphaByteCount != 0;

    /// <summary>Returns whether data starts with the JPEG XR file header.</summary>
    /// <param name="data">The data.</param>
    /// <returns><see langword="true"/> for a JPEG XR file.</returns>
    internal static bool IsJpegXr(ReadOnlySpan<byte> data) =>
        data.Length >= DirectoryOffsetPosition && data[0] == (byte)'I' && data[1] == (byte)'I' && data[IdentifierPosition] == FormatIdentifier;

    /// <summary>Reads the directory of a file.</summary>
    /// <param name="data">The file.</param>
    /// <returns>The container.</returns>
    /// <exception cref="FileFormatException">The directory is invalid.</exception>
    internal static JpegXrContainer Read(ReadOnlySpan<byte> data)
    {
        if (data.Length < HeaderLength || !IsJpegXr(data) || data[IdentifierPosition + 1] > MaximumVersion)
        {
            throw JpegXrImageHeader.Invalid();
        }

        var directory = BinaryPrimitives.ReadUInt32LittleEndian(data[DirectoryOffsetPosition..]);
        if (directory > (uint)(data.Length - CountLength))
        {
            throw JpegXrImageHeader.Invalid();
        }

        var position = (int)directory;
        int count = BinaryPrimitives.ReadUInt16LittleEndian(data[position..]);
        if (count is 0 or ushort.MaxValue || (long)position + CountLength + ((long)count * EntryLength) > data.Length)
        {
            throw JpegXrImageHeader.Invalid();
        }

        var container = new JpegXrContainer();
        for (var i = 0; i < count; i++)
        {
            container.ReadEntry(data, data.Slice(position + CountLength + (i * EntryLength), EntryLength));
        }

        container.Validate(data.Length);
        return container;
    }

    /// <summary>Returns a value as a positive offset or length.</summary>
    /// <param name="value">The stored value.</param>
    /// <returns>The value.</returns>
    private static int ToLength(uint value) => value > int.MaxValue ? throw JpegXrImageHeader.Invalid() : (int)value;

    /// <summary>Returns a resolution, or the default when the stored one is not positive.</summary>
    /// <param name="value">The stored bits of the float value.</param>
    /// <returns>The resolution.</returns>
    private static double ToDpi(uint value)
    {
        var dpi = BitConverter.UInt32BitsToSingle(value);
        return float.IsFinite(dpi) && dpi > 0 ? dpi : DefaultDpi;
    }

    /// <summary>Reads one directory entry.</summary>
    /// <param name="data">The file.</param>
    /// <param name="entry">The entry.</param>
    private void ReadEntry(ReadOnlySpan<byte> data, ReadOnlySpan<byte> entry)
    {
        var tag = BinaryPrimitives.ReadUInt16LittleEndian(entry);
        var count = BinaryPrimitives.ReadUInt32LittleEndian(entry[CountPosition..]);
        var value = BinaryPrimitives.ReadUInt32LittleEndian(entry[ValuePosition..]);
        if (tag == PixelFormatTag)
        {
            if (value > (uint)(data.Length - GuidLength))
            {
                throw JpegXrImageHeader.Invalid();
            }

            data.Slice((int)value, GuidLength).CopyTo(_pixelFormat);
            _hasPixelFormat = true;
        }
        else if (tag == WidthResolutionTag)
        {
            DpiX = ToDpi(value);
        }
        else if (tag == HeightResolutionTag)
        {
            DpiY = ToDpi(value);
        }
        else
        {
            ReadPlacement(tag, count, value);
        }
    }

    /// <summary>Reads an entry that places a codestream.</summary>
    /// <param name="tag">The tag.</param>
    /// <param name="count">The value count.</param>
    /// <param name="value">The value.</param>
    private void ReadPlacement(int tag, uint count, uint value)
    {
        if (tag is < ImageOffsetTag or > AlphaByteCountTag)
        {
            return;
        }

        if (count != 1)
        {
            throw JpegXrImageHeader.Invalid();
        }

        var length = ToLength(value);
        if (tag == ImageOffsetTag)
        {
            ImageOffset = length;
        }
        else if (tag == ImageByteCountTag)
        {
            ImageByteCount = length;
        }
        else if (tag == AlphaOffsetTag)
        {
            AlphaOffset = length;
        }
        else
        {
            AlphaByteCount = length;
        }
    }

    /// <summary>Checks the codestreams lie in the file and finds the pixel format.</summary>
    /// <param name="length">The length of the file.</param>
    private void Validate(int length)
    {
        if (!_hasPixelFormat || ImageOffset <= 0 || ImageOffset >= length)
        {
            throw JpegXrImageHeader.Invalid();
        }

        if (ImageByteCount <= 0 || ImageByteCount > length - ImageOffset)
        {
            ImageByteCount = length - ImageOffset;
        }

        Format = JpegXrPixelFormats.Find(_pixelFormat);
        if (!HasPlanarAlpha)
        {
            return;
        }

        if (AlphaOffset >= length)
        {
            throw JpegXrImageHeader.Invalid();
        }

        // The reference encoder stores the length of the file as the alpha byte count; the reference decoder reads to the end of the file.
        AlphaByteCount = Math.Min(AlphaByteCount, length - AlphaOffset);
    }
}

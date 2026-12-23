// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Ported from jxrlib (image/decode/strdec.c, ReadWMIHeader),
// Copyright (c) Microsoft Corporation, BSD-2-Clause; see third-party/jxrlib/LICENSE.
using System.Buffers.Binary;

namespace System.Windows.Media.Imaging;

/// <summary>Holds the image header of a JPEG XR codestream.</summary>
internal sealed class JpegXrImageHeader
{
    /// <summary>The length of the codestream signature.</summary>
    private const int SignatureLength = 8;

    /// <summary>The signature that starts a codestream, "WMPHOTO" and a zero byte, read as a little-endian value.</summary>
    private const ulong SignatureValue = 0x004F_544F_4850_4D57;

    /// <summary>The only codec version the format defines.</summary>
    private const int CodecVersion = 1;

    /// <summary>The subversion with the altered operators and soft tiles.</summary>
    private const int SoftTilesSubVersion = 1;

    /// <summary>The subversion with the altered operators and hard tiles.</summary>
    private const int HardTilesSubVersion = 9;

    /// <summary>The width of the version fields.</summary>
    private const int VersionBits = 4;

    /// <summary>The width of the orientation field.</summary>
    private const int OrientationBits = 3;

    /// <summary>The width of the overlap field.</summary>
    private const int OverlapBits = 2;

    /// <summary>The width of the format fields.</summary>
    private const int FormatBits = 4;

    /// <summary>The width of the short size fields.</summary>
    private const int ShortBits = 16;

    /// <summary>The width of the long size fields.</summary>
    private const int LongBits = 32;

    /// <summary>The width of the tile count fields.</summary>
    private const int TileCountBits = 12;

    /// <summary>The width of the short tile size fields.</summary>
    private const int ShortTileBits = 8;

    /// <summary>The width of the window margin fields.</summary>
    private const int MarginBits = 6;

    /// <summary>The bit depth value that marks a black foreground bilevel image.</summary>
    private const int BlackForeground = 15;

    /// <summary>The number of pixels in a macroblock row.</summary>
    private const int MacroblockSize = 16;

    /// <summary>The largest width or height the decoder accepts, which keeps the macroblock row buffers within the length of an array.</summary>
    private const int MaximumDimension = 1 << 26;

    /// <summary>Whether the tile layout is present.</summary>
    private bool _tiling;

    /// <summary>Whether the size fields are short.</summary>
    private bool _abbreviated;

    /// <summary>Whether the window margins are present.</summary>
    private bool _inscribed;

    /// <summary>Whether tile stretch fields are present.</summary>
    private bool _tileStretch;

    /// <summary>Gets the codec subversion; zero selects the original transform operators.</summary>
    internal int SubVersion { get; private set; }

    /// <summary>Gets a value indicating whether tile edges are coded as image edges.</summary>
    internal bool HardTiles { get; private set; }

    /// <summary>Gets or sets whether WPF tile geometry is requested.</summary>
    internal bool WpfTileGeometry { get; set; }

    /// <summary>Gets a value indicating whether the bitstream is in frequency order.</summary>
    internal bool FrequencyOrder { get; private set; }

    /// <summary>Gets the orientation the image is stored in.</summary>
    internal int Orientation { get; private set; }

    /// <summary>Gets a value indicating whether the codestream has an index table.</summary>
    internal bool IndexTable { get; private set; }

    /// <summary>Gets the overlap filtering.</summary>
    internal JpegXrOverlap Overlap { get; private set; }

    /// <summary>Gets a value indicating whether highpass packets start with a trim count.</summary>
    internal bool TrimFlexbits { get; private set; }

    /// <summary>Gets a value indicating whether red and blue are swapped in the packed formats.</summary>
    internal bool RedBlueSwapped { get; private set; }

    /// <summary>Gets a value indicating whether an alpha plane follows the image plane.</summary>
    internal bool HasAlpha { get; private set; }

    /// <summary>Gets the color format of the source image.</summary>
    internal JpegXrColorFormat SourceFormat { get; private set; }

    /// <summary>Gets the sample format of the source image.</summary>
    internal JpegXrBitDepth BitDepth { get; private set; }

    /// <summary>Gets a value indicating whether a bilevel image has a black foreground.</summary>
    internal bool BlackWhite { get; private set; }

    /// <summary>Gets the width of the image.</summary>
    internal int Width { get; private set; }

    /// <summary>Gets the height of the image.</summary>
    internal int Height { get; private set; }

    /// <summary>Gets the coded columns left of the image.</summary>
    internal int ExtraLeft { get; private set; }

    /// <summary>Gets the coded rows above the image.</summary>
    internal int ExtraTop { get; private set; }

    /// <summary>Gets the coded columns right of the image.</summary>
    internal int ExtraRight { get; private set; }

    /// <summary>Gets the coded rows below the image.</summary>
    internal int ExtraBottom { get; private set; }

    /// <summary>Gets the number of tile columns minus one.</summary>
    internal int TileColumnsMinus1 { get; private set; }

    /// <summary>Gets the number of tile rows minus one.</summary>
    internal int TileRowsMinus1 { get; private set; }

    /// <summary>Gets the first macroblock column of each tile column.</summary>
    internal int[] TileColumnStarts { get; private set; } = [0];

    /// <summary>Gets the first macroblock row of each tile row.</summary>
    internal int[] TileRowStarts { get; private set; } = [0];

    /// <summary>Gets the coded width, a multiple of the macroblock size.</summary>
    internal int CodedWidth => Width + ExtraLeft + ExtraRight;

    /// <summary>Gets the coded height, a multiple of the macroblock size.</summary>
    internal int CodedHeight => Height + ExtraTop + ExtraBottom;

    /// <summary>Reads the image header.</summary>
    /// <param name="data">The codestream.</param>
    /// <param name="start">The first byte of the codestream.</param>
    /// <param name="end">The end of the codestream.</param>
    /// <param name="reader">Receives the reader, positioned after the image header.</param>
    /// <returns>The header.</returns>
    /// <exception cref="FileFormatException">The header is invalid.</exception>
    internal static JpegXrImageHeader Read(byte[] data, int start, int end, out JpegXrHeaderReader reader)
    {
        if (end - start < SignatureLength || BinaryPrimitives.ReadUInt64LittleEndian(data.AsSpan(start)) != SignatureValue)
        {
            throw Invalid();
        }

        reader = new(data, start + SignatureLength, end);
        var header = new JpegXrImageHeader();
        header.ReadFlags(reader);
        header.ReadSize(reader);
        header.ReadTiles(reader);
        header.ReadWindow(reader);
        reader.FlushToByte();
        return header;
    }

    /// <summary>Creates the exception for an invalid codestream.</summary>
    /// <returns>The exception.</returns>
    internal static FileFormatException Invalid() => new(ImagingFailures.DecoderErrorMessage);

    /// <summary>Reads the cumulative starts of the tiles along one axis.</summary>
    /// <param name="reader">The header reader.</param>
    /// <param name="countMinus1">The number of tiles minus one.</param>
    /// <param name="bits">The width of each size field.</param>
    /// <returns>The first macroblock of each tile.</returns>
    private static int[] ReadTileStarts(JpegXrHeaderReader reader, int countMinus1, int bits)
    {
        var starts = new int[countMinus1 + 1];
        for (var i = 0; i < countMinus1; i++)
        {
            starts[i + 1] = reader.ReadInt(bits) + starts[i];
        }

        return starts;
    }

    /// <summary>Reads the version and the flags.</summary>
    /// <param name="reader">The header reader.</param>
    private void ReadFlags(JpegXrHeaderReader reader)
    {
        var version = reader.ReadInt(VersionBits);
        var subVersion = reader.ReadInt(VersionBits);
        if (version != CodecVersion || subVersion is not (0 or SoftTilesSubVersion or HardTilesSubVersion))
        {
            throw Invalid();
        }

        SubVersion = subVersion;
        HardTiles = subVersion == HardTilesSubVersion;
        _tiling = reader.ReadBit();
        FrequencyOrder = reader.ReadBit();
        Orientation = reader.ReadInt(OrientationBits);
        IndexTable = reader.ReadBit();
        var overlap = reader.ReadInt(OverlapBits);
        if (overlap > (int)JpegXrOverlap.Two)
        {
            throw Invalid();
        }

        Overlap = (JpegXrOverlap)overlap;
        _abbreviated = reader.ReadBit();
        _ = reader.ReadBit();
        _inscribed = reader.ReadBit();
        TrimFlexbits = reader.ReadBit();
        _tileStretch = reader.ReadBit();
        RedBlueSwapped = reader.ReadBit();
        _ = reader.ReadBit();
        HasAlpha = reader.ReadBit();
        SourceFormat = (JpegXrColorFormat)reader.ReadInt(FormatBits);
        var bitDepth = reader.ReadInt(FormatBits);
        BlackWhite = bitDepth == BlackForeground;
        if (SourceFormat > JpegXrColorFormat.Rgbe || (!BlackWhite && bitDepth > (int)JpegXrBitDepth.Bits565))
        {
            throw Invalid();
        }

        BitDepth = BlackWhite ? JpegXrBitDepth.Bits1 : (JpegXrBitDepth)bitDepth;
    }

    /// <summary>Reads the image size.</summary>
    /// <param name="reader">The header reader.</param>
    private void ReadSize(JpegXrHeaderReader reader)
    {
        var bits = _abbreviated ? ShortBits : LongBits;
        var width = reader.Read(bits) + 1L;
        var height = reader.Read(bits) + 1L;
        if (width > MaximumDimension || height > MaximumDimension)
        {
            throw ImagingFailures.FromHResult(ImagingFailures.ImageSizeOutOfRange);
        }

        Width = (int)width;
        Height = (int)height;
        if (!_inscribed)
        {
            ExtraRight = (MacroblockSize - (Width % MacroblockSize)) % MacroblockSize;
            ExtraBottom = (MacroblockSize - (Height % MacroblockSize)) % MacroblockSize;
        }
    }

    /// <summary>Reads the tile layout.</summary>
    /// <param name="reader">The header reader.</param>
    private void ReadTiles(JpegXrHeaderReader reader)
    {
        if (_tiling)
        {
            TileColumnsMinus1 = reader.ReadInt(TileCountBits);
            TileRowsMinus1 = reader.ReadInt(TileCountBits);
        }

        if (!IndexTable && (FrequencyOrder || TileColumnsMinus1 + TileRowsMinus1 > 0))
        {
            throw Invalid();
        }

        var bits = _abbreviated ? ShortTileBits : ShortBits;
        TileColumnStarts = ReadTileStarts(reader, TileColumnsMinus1, bits);
        TileRowStarts = ReadTileStarts(reader, TileRowsMinus1, bits);
        if (_tileStretch)
        {
            var tiles = (TileColumnsMinus1 + 1) * (TileRowsMinus1 + 1);
            for (var i = 0; i < tiles; i++)
            {
                _ = reader.Read(ShortTileBits);
            }
        }
    }

    /// <summary>Reads the window margins and checks them against the size.</summary>
    /// <param name="reader">The header reader.</param>
    private void ReadWindow(JpegXrHeaderReader reader)
    {
        if (_inscribed)
        {
            ExtraTop = reader.ReadInt(MarginBits);
            ExtraLeft = reader.ReadInt(MarginBits);
            ExtraBottom = reader.ReadInt(MarginBits);
            ExtraRight = reader.ReadInt(MarginBits);
        }

        if ((CodedWidth % MacroblockSize) + (CodedHeight % MacroblockSize) == 0)
        {
            return;
        }

        if ((Width % MacroblockSize) + (Height % MacroblockSize) + ExtraLeft + ExtraTop != 0 || Width <= ExtraRight || Height <= ExtraBottom)
        {
            throw Invalid();
        }

        Width -= ExtraRight;
        Height -= ExtraBottom;
    }
}

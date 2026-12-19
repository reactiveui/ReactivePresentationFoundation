// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Ported from jxrlib (image/decode/strdec.c),
// Copyright (c) Microsoft Corporation, BSD-2-Clause; see third-party/jxrlib/LICENSE.
namespace System.Windows.Media.Imaging;

/// <summary>Parses a JPEG XR codestream and drives the decode of its planes one macroblock row at a time.</summary>
internal sealed class JpegXrCodestream
{
    /// <summary>The number of bands of a codestream with every band.</summary>
    private const int AllBands = 4;

    /// <summary>The value that starts the index table.</summary>
    private const int IndexTableMarker = 1;

    /// <summary>The width of a short field.</summary>
    private const int WordBits = 16;

    /// <summary>The width of a long packet length field.</summary>
    private const int DoubleWordBits = 32;

    /// <summary>The index of the highpass band of a tile, which is also the number of bands before it.</summary>
    private const int HighpassBand = 2;

    /// <summary>The index of the flexbits band of a tile, which is also the number of bands before it.</summary>
    private const int FlexbitsBand = 3;

    /// <summary>The width of a byte field.</summary>
    private const int ByteBits = 8;

    /// <summary>The first escape value of a variable-length word.</summary>
    private const int EscapeStart = 0xfb;

    /// <summary>The escape value that marks a 64-bit word.</summary>
    private const int LongEscape = 0xfc;

    /// <summary>The first escape value that marks an empty word.</summary>
    private const int EmptyEscape = 0xfd;

    /// <summary>The packet start code length, in bytes.</summary>
    private const int StartCodeLength = 3;

    /// <summary>The width of the trim count.</summary>
    private const int TrimBits = 4;

    /// <summary>The codestream bytes.</summary>
    private readonly byte[] _data;

    /// <summary>The end of the codestream.</summary>
    private readonly int _end;

    /// <summary>The reader of each packet, or the single reader of a codestream without an index table.</summary>
    private readonly JpegXrBitReader[] _readers;

    /// <summary>The start of each packet relative to the data start, per tile row.</summary>
    private readonly long[] _indexTable;

    /// <summary>The number of packet readers; zero without an index table.</summary>
    private readonly int _packetCount;

    /// <summary>The number of bands per tile.</summary>
    private readonly int _bands;

    /// <summary>The first byte of the codestream.</summary>
    private readonly int _codestreamStart;

    /// <summary>The position of the first packet relative to the codestream start.</summary>
    private readonly long _dataStart;

    /// <summary>Initializes a new instance of the <see cref="JpegXrCodestream"/> class.</summary>
    /// <param name="data">The bytes that hold the codestream.</param>
    /// <param name="start">The first byte of the codestream.</param>
    /// <param name="end">The end of the codestream.</param>
    /// <exception cref="FileFormatException">The codestream is invalid.</exception>
    internal JpegXrCodestream(byte[] data, int start, int end)
    {
        _data = data;
        _end = end;
        Image = JpegXrImageHeader.Read(data, start, end, out var header);
        Primary = JpegXrPlaneHeader.Read(header, Image, false);
        if (Image.HasAlpha)
        {
            AlphaHeader = JpegXrPlaneHeader.Read(header, Image, true);
        }

        _bands = Primary.Subband switch
        {
            JpegXrSubband.DcOnly => 1,
            JpegXrSubband.NoHighpass => HighpassBand,
            JpegXrSubband.NoFlexbits => FlexbitsBand,
            _ => AllBands,
        };
        var columns = Image.TileColumnsMinus1 + 1;
        if (Image.IndexTable)
        {
            _packetCount = Image.FrequencyOrder ? columns * _bands : columns;
        }

        var position = header.Position;
        var reader = new JpegXrBitReader();
        reader.Attach(data, position, end);
        _indexTable = ReadIndexTable(reader, (Image.TileRowsMinus1 + 1) * _packetCount);
        _dataStart = ReadWord(reader);
        reader.FlushToByte();
        _dataStart += reader.BytePosition - start;
        _readers = new JpegXrBitReader[Math.Max(_packetCount, 1)];
        _readers[0] = reader;
        for (var i = 1; i < _readers.Length; i++)
        {
            _readers[i] = new();
        }

        _codestreamStart = start;
    }

    /// <summary>Gets the image header.</summary>
    internal JpegXrImageHeader Image { get; }

    /// <summary>Gets the header of the image plane.</summary>
    internal JpegXrPlaneHeader Primary { get; }

    /// <summary>Gets the header of the alpha plane, or <see langword="null"/> without one.</summary>
    internal JpegXrPlaneHeader? AlphaHeader { get; }

    /// <summary>Decodes the image and passes each finished macroblock row to the writer.</summary>
    /// <param name="writer">The writer of the output rows.</param>
    /// <exception cref="FileFormatException">The codestream is invalid.</exception>
    internal void Decode(JpegXrPixelWriter writer)
    {
        using var primary = new JpegXrPlane(Image, Primary);
        using var alpha = AlphaHeader is null ? null : new JpegXrPlane(Image, AlphaHeader);
        if (alpha is not null)
        {
            primary.DecodeSubband = alpha.Header.Subband;
        }

        AssignReaders(primary);
        if (alpha is not null)
        {
            AssignReaders(alpha);
        }

        var width = primary.MacroblockWidth;
        var height = primary.MacroblockHeight;
        for (var row = 0; row <= height; row++)
        {
            primary.BeginRow(row);
            alpha?.BeginRow(row);
            for (var column = 0; column <= width; column++)
            {
                ProcessMacroblock(primary, alpha, column, row < height && column < width);
            }

            if (row > 0)
            {
                writer.WriteRow(primary, alpha, row - 1);
            }

            primary.EndRow();
            alpha?.EndRow();
        }
    }

    /// <summary>Reads a packet header.</summary>
    /// <param name="reader">The packet reader.</param>
    /// <param name="required">Whether a bad header is an error.</param>
    private static void ReadPacketHeader(JpegXrBitReader reader, bool required)
    {
        var valid = true;
        for (var i = 0; i < StartCodeLength; i++)
        {
            var expected = i == StartCodeLength - 1 ? 1 : 0;
            if (reader.Read(ByteBits) != expected)
            {
                valid = false;
                break;
            }
        }

        if (!valid && required)
        {
            throw JpegXrImageHeader.Invalid();
        }

        if (valid)
        {
            _ = reader.Read(ByteBits);
        }
    }

    /// <summary>Reads the index table.</summary>
    /// <param name="reader">The header reader.</param>
    /// <param name="entries">The number of entries.</param>
    /// <returns>The packet offsets.</returns>
    private static long[] ReadIndexTable(JpegXrBitReader reader, int entries)
    {
        if (entries == 0)
        {
            return [];
        }

        if (reader.Read(WordBits) != IndexTableMarker)
        {
            throw JpegXrImageHeader.Invalid();
        }

        var table = new long[entries];
        for (var i = 0; i < entries; i++)
        {
            table[i] = ReadWord(reader);
        }

        return table;
    }

    /// <summary>Reads a variable-length word.</summary>
    /// <param name="reader">The reader.</param>
    /// <returns>The word; escapes read as zero.</returns>
    private static long ReadWord(JpegXrBitReader reader)
    {
        var first = reader.Read(ByteBits);
        if (first >= EmptyEscape)
        {
            return 0;
        }

        if (first < EscapeStart)
        {
            return (first << ByteBits) | reader.Read(ByteBits);
        }

        long value = 0;
        if (first == LongEscape)
        {
            value = (long)reader.ReadLong(DoubleWordBits) << DoubleWordBits;
        }

        return value | reader.ReadLong(DoubleWordBits);
    }

    /// <summary>Decodes and transforms one macroblock of each plane.</summary>
    /// <param name="primary">The image plane.</param>
    /// <param name="alpha">The alpha plane, or <see langword="null"/>.</param>
    /// <param name="column">The macroblock column.</param>
    /// <param name="decode">Whether the macroblock is inside the image.</param>
    private void ProcessMacroblock(JpegXrPlane primary, JpegXrPlane? alpha, int column, bool decode)
    {
        if (!decode)
        {
            primary.SkipMacroblock(column);
            primary.Transform();
            if (alpha is not null)
            {
                alpha.SkipMacroblock(column);
                alpha.Transform();
            }

            return;
        }

        if (primary.BeginMacroblock(column))
        {
            StartTileRow(primary);
        }

        if (primary.StartsTile)
        {
            ReadTileHeaders(primary, alpha);
        }

        primary.DecodeMacroblock();
        primary.Transform();
        if (alpha is null)
        {
            return;
        }

        if (alpha.BeginMacroblock(column))
        {
            alpha.ResetContexts(_packetCount > 0 ? alpha.Contexts.Length : 1);
        }

        alpha.DecodeMacroblock();
        alpha.Transform();
    }

    /// <summary>Attaches the packet readers and reads the packet headers at the start of a tile row.</summary>
    /// <param name="primary">The image plane.</param>
    private void StartTileRow(JpegXrPlane primary)
    {
        var tileRow = TileRowOf(primary.Row);
        if (_packetCount == 0)
        {
            Attach(_readers[0], _dataStart);
        }

        for (var k = 0; k < _packetCount; k++)
        {
            Attach(_readers[k], _indexTable[(_packetCount * tileRow) + k] + _dataStart);
        }

        var contexts = primary.Contexts;
        for (var k = 0; k < contexts.Length; k++)
        {
            var context = contexts[k];
            if (!Image.FrequencyOrder)
            {
                ReadPacketHeader(context.Dc!, true);
                context.TrimFlexBits = Image.TrimFlexbits ? context.Dc!.Read(TrimBits) : 0;
            }
            else
            {
                ReadFrequencyPacketHeaders(context);
            }

            context.Reset();
        }
    }

    /// <summary>Reads the packet headers of the bands of one tile of a frequency-ordered codestream.</summary>
    /// <param name="context">The coding context of the tile.</param>
    private void ReadFrequencyPacketHeaders(JpegXrCodingContext context)
    {
        ReadPacketHeader(context.Dc!, true);
        if (_bands > 1)
        {
            ReadPacketHeader(context.Lowpass!, true);
        }

        if (_bands > HighpassBand)
        {
            ReadPacketHeader(context.Highpass!, true);
        }

        if (_bands > FlexbitsBand)
        {
            ReadPacketHeader(context.Flexbits!, false);
            context.TrimFlexBits = Image.TrimFlexbits ? context.Flexbits!.Read(TrimBits) : 0;
        }
    }

    /// <summary>Reads the tile headers of both planes at the start of a tile.</summary>
    /// <param name="primary">The image plane.</param>
    /// <param name="alpha">The alpha plane, or <see langword="null"/>.</param>
    private void ReadTileHeaders(JpegXrPlane primary, JpegXrPlane? alpha)
    {
        var context = primary.Contexts[primary.TileColumn];
        alpha?.SetTileColumn(primary.TileColumn);
        primary.ReadTileHeaderDc(context.Dc!);
        alpha?.ReadTileHeaderDc(context.Dc!);
        if (_bands > 1)
        {
            primary.ReadTileHeaderLowpass(context.Lowpass!);
            alpha?.ReadTileHeaderLowpass(context.Lowpass!);
        }

        if (_bands > HighpassBand)
        {
            primary.ReadTileHeaderHighpass(context.Highpass!);
            alpha?.ReadTileHeaderHighpass(context.Highpass!);
        }
    }

    /// <summary>Returns the tile row of a macroblock row.</summary>
    /// <param name="row">The macroblock row.</param>
    /// <returns>The tile row.</returns>
    private int TileRowOf(int row)
    {
        var starts = Image.TileRowStarts;
        var tileRow = 0;
        while (tileRow < Image.TileRowsMinus1 && row >= starts[tileRow + 1])
        {
            tileRow++;
        }

        return tileRow;
    }

    /// <summary>Gives each coding context of a plane its readers.</summary>
    /// <param name="plane">The plane.</param>
    private void AssignReaders(JpegXrPlane plane)
    {
        var contexts = plane.Contexts;
        for (var i = 0; i < contexts.Length; i++)
        {
            var context = contexts[i];
            if (_packetCount == 0 || !Image.FrequencyOrder)
            {
                var reader = _readers[_packetCount == 0 ? 0 : i];
                context.Dc = reader;
                context.Lowpass = reader;
                context.Highpass = reader;
                context.Flexbits = reader;
                continue;
            }

            var first = i * _bands;
            context.Dc = _readers[first];
            context.Lowpass = _bands > 1 ? _readers[first + 1] : null;
            context.Highpass = _bands > HighpassBand ? _readers[first + HighpassBand] : null;
            context.Flexbits = _bands > FlexbitsBand ? _readers[first + FlexbitsBand] : null;
        }
    }

    /// <summary>Attaches a reader to a position of the codestream.</summary>
    /// <param name="reader">The reader.</param>
    /// <param name="offset">The offset from the codestream start.</param>
    private void Attach(JpegXrBitReader reader, long offset)
    {
        var position = _codestreamStart + offset;
        if (offset < 0 || position > _end)
        {
            throw JpegXrImageHeader.Invalid();
        }

        reader.Attach(_data, (int)position, _end);
    }
}

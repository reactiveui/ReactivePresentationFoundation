// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Ported from jxrlib (image/encode/strenc.c),
// Copyright (c) Microsoft Corporation, BSD-2-Clause; see third-party/jxrlib/LICENSE.
namespace System.Windows.Media.Imaging;

/// <summary>Holds the bitstreams of one JPEG XR codestream: the header and one packet stream per tile column and band.</summary>
internal sealed class JpegXrEncoderStreams : IDisposable
{
    /// <summary>The band of the DC packets.</summary>
    internal const int DcBand = 0;

    /// <summary>The band of the lowpass packets.</summary>
    internal const int LowpassBand = 1;

    /// <summary>The band of the highpass packets.</summary>
    internal const int HighpassBand = 2;

    /// <summary>The band of the flexible-bit packets.</summary>
    internal const int FlexbitsBand = 3;

    /// <summary>The number 2.</summary>
    private const int Number2 = 2;

    /// <summary>The length of a packet that holds only its header; such packets are dropped.</summary>
    private const int MinimumPacketLength = 4;

    /// <summary>The escape of an index table entry whose packet is dropped, and of the end of the table.</summary>
    private const int Escape = 0xff;

    /// <summary>The largest entry written in sixteen bits.</summary>
    private const int ShortEntryLimit = 0xfb00;

    /// <summary>The escape of an entry written in thirty-two bits.</summary>
    private const int LongEscape = 0xfb;

    /// <summary>The number of bits of an index table word.</summary>
    private const int WordBits = 16;

    /// <summary>The number of bits of a byte.</summary>
    private const int ByteBits = 8;

    /// <summary>The profile written in the profile block of a codestream without an index table.</summary>
    private const int DefaultProfile = 111;

    /// <summary>The level written in the profile block of a codestream without an index table.</summary>
    private const int DefaultLevel = 255;

    /// <summary>The length of the profile block of a codestream without an index table.</summary>
    private const int ProfileBlockLength = 4;

    /// <summary>The largest number of bands.</summary>
    private const int MaximumBands = 4;

    /// <summary>The packet streams.</summary>
    private readonly JpegXrBitWriter[] _writers;

    /// <summary>The end of each packet stream after each tile row.</summary>
    private readonly int[] _index;

    /// <summary>The number of tile columns.</summary>
    private readonly int _tileColumns;

    /// <summary>The number of tile rows.</summary>
    private readonly int _tileRows;

    /// <summary>Initializes a new instance of the <see cref="JpegXrEncoderStreams"/> class.</summary>
    /// <param name="frequency">Whether the codestream is in frequency order.</param>
    /// <param name="bands">The number of bands the codestream keeps.</param>
    /// <param name="tileColumns">The number of tile columns.</param>
    /// <param name="tileRows">The number of tile rows.</param>
    internal JpegXrEncoderStreams(bool frequency, int bands, int tileColumns, int tileRows)
    {
        Frequency = frequency;
        Bands = bands;
        _tileColumns = tileColumns;
        _tileRows = tileRows;
        HasIndexTable = frequency || tileColumns + tileRows > Number2;
        var perColumn = frequency ? bands : 1;
        var count = HasIndexTable ? tileColumns * perColumn : 0;
        _writers = new JpegXrBitWriter[count];
        for (var i = 0; i < count; i++)
        {
            _writers[i] = new();
        }

        _index = new int[count * tileRows];
    }

    /// <summary>Gets the header stream, which also holds the packets when there is no index table.</summary>
    internal JpegXrBitWriter Header { get; } = new();

    /// <summary>Gets a value indicating whether the codestream is in frequency order.</summary>
    internal bool Frequency { get; }

    /// <summary>Gets the number of bands the codestream keeps.</summary>
    internal int Bands { get; }

    /// <summary>Gets a value indicating whether the codestream has an index table.</summary>
    internal bool HasIndexTable { get; }

    /// <inheritdoc/>
    public void Dispose()
    {
        Header.Dispose();
        for (var i = 0; i < _writers.Length; i++)
        {
            _writers[i].Dispose();
        }
    }

    /// <summary>Returns the stream of a band of a tile column.</summary>
    /// <param name="tileColumn">The tile column.</param>
    /// <param name="band">The band.</param>
    /// <returns>The stream.</returns>
    internal JpegXrBitWriter Writer(int tileColumn, int band)
    {
        if (!HasIndexTable)
        {
            return Header;
        }

        return Frequency ? _writers[(tileColumn * Bands) + Math.Min(band, Bands - 1)] : _writers[tileColumn];
    }

    /// <summary>Writes the profile block that follows the plane headers of a codestream without an index table.</summary>
    internal void WriteProfileBlock()
    {
        if (HasIndexTable)
        {
            return;
        }

        var header = Header;
        header.FillToByte();
        header.Write(ProfileBlockLength, WordBits);
        header.Write(DefaultProfile, ByteBits);
        header.Write(DefaultLevel, ByteBits);
        header.Write(1, WordBits);
    }

    /// <summary>Aligns every packet stream at the end of a tile row and records where each ends.</summary>
    /// <param name="tileRow">The tile row.</param>
    internal void EndTileRow(int tileRow)
    {
        var count = _writers.Length;
        for (var k = 0; k < count; k++)
        {
            var writer = _writers[k];
            writer.FillToByte();
            _index[(count * tileRow) + k] = writer.ByteLength;
        }
    }

    /// <summary>Writes the index table and the packets after the header and returns the codestream.</summary>
    /// <param name="output">The stream that receives the codestream.</param>
    internal void Finish(JpegXrBitWriter output)
    {
        var header = Header;
        header.FillToByte();
        if (HasIndexTable)
        {
            WriteIndexTable(header);
        }

        output.WriteBytes(header.Written);
        if (!HasIndexTable)
        {
            return;
        }

        var bands = Frequency ? Bands : 1;
        for (var band = 0; band < bands; band++)
        {
            WriteBandPackets(output, band);
        }
    }

    /// <summary>Writes a byte-aligned index table entry.</summary>
    /// <param name="writer">The header stream.</param>
    /// <param name="value">The entry.</param>
    private static void WriteEntry(JpegXrBitWriter writer, long value)
    {
        if (value < ShortEntryLimit)
        {
            writer.Write((uint)value, WordBits);
            return;
        }

        writer.Write(LongEscape, ByteBits);
        writer.Write((uint)(value >> WordBits), WordBits);
        writer.Write((uint)value, WordBits);
    }

    /// <summary>Returns where a packet starts in its stream.</summary>
    /// <param name="row">The tile row.</param>
    /// <param name="k">The stream.</param>
    /// <returns>The byte offset.</returns>
    private int PacketStart(int row, int k) => row == 0 ? 0 : _index[(_writers.Length * (row - 1)) + k];

    /// <summary>Returns the length of a packet.</summary>
    /// <param name="row">The tile row.</param>
    /// <param name="k">The stream.</param>
    /// <returns>The number of bytes.</returns>
    private int PacketLength(int row, int k) => _index[(_writers.Length * row) + k] - PacketStart(row, k);

    /// <summary>Writes the packets of a band, tile by tile.</summary>
    /// <param name="output">The stream that receives the packets.</param>
    /// <param name="band">The band.</param>
    private void WriteBandPackets(JpegXrBitWriter output, int band)
    {
        for (var row = 0; row < _tileRows; row++)
        {
            for (var column = 0; column < _tileColumns; column++)
            {
                var k = Frequency ? (column * Bands) + band : column;
                var length = PacketLength(row, k);
                if (length > MinimumPacketLength)
                {
                    output.WriteBytes(_writers[k].Written.Slice(PacketStart(row, k), length));
                }
            }
        }
    }

    /// <summary>Writes the index table: the offset of each packet from the first, in the order the packets follow.</summary>
    /// <param name="header">The header stream.</param>
    private void WriteIndexTable(JpegXrBitWriter header)
    {
        var count = _writers.Length;
        var bands = Frequency ? Bands : 1;
        Span<long> sizes = stackalloc long[MaximumBands];
        for (var row = 0; row < _tileRows; row++)
        {
            for (var k = 0; k < count; k++)
            {
                sizes[k % bands] += PacketLength(row, k);
            }
        }

        Span<long> offsets = stackalloc long[MaximumBands];
        for (var band = 1; band < bands; band++)
        {
            offsets[band] = offsets[band - 1] + sizes[band - 1];
        }

        header.Write(1, WordBits);
        for (var row = 0; row < _tileRows; row++)
        {
            WriteRowEntries(header, row, bands, offsets);
        }

        header.Write(Escape, ByteBits);
        header.FillToByte();
    }

    /// <summary>Writes the index table entries of a tile row.</summary>
    /// <param name="header">The header stream.</param>
    /// <param name="row">The tile row.</param>
    /// <param name="bands">The number of bands per tile column.</param>
    /// <param name="offsets">The running offset of each band.</param>
    private void WriteRowEntries(JpegXrBitWriter header, int row, int bands, Span<long> offsets)
    {
        for (var k = 0; k < _writers.Length; k++)
        {
            var length = PacketLength(row, k);
            var band = k % bands;
            if (length <= MinimumPacketLength)
            {
                header.Write(Escape, ByteBits);
                continue;
            }

            WriteEntry(header, offsets[band]);
            offsets[band] += length;
        }
    }
}

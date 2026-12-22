// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Ported from jxrlib (image/encode/strenc.c, image/encode/encode.c and image/sys/strcodec.c),
// Copyright (c) Microsoft Corporation, BSD-2-Clause; see third-party/jxrlib/LICENSE.
using System.Buffers;

namespace System.Windows.Media.Imaging;

/// <summary>Encodes one image plane of a JPEG XR codestream, one macroblock row at a time.</summary>
/// <remarks>The transform and the entropy coder lag the input by one macroblock row and column, as in the reference encoder.</remarks>
internal sealed partial class JpegXrEncoderPlane : IDisposable
{
    /// <summary>The number of samples before each macroblock row buffer.</summary>
    internal const int Guard = FullLength;

    /// <summary>The number of coefficients of a full-resolution macroblock.</summary>
    internal const int FullLength = 256;

    /// <summary>The number of coefficients of a 4:2:0 chroma macroblock.</summary>
    internal const int Chroma420Length = 64;

    /// <summary>The number of coefficients of a 4:2:2 chroma macroblock.</summary>
    internal const int Chroma422Length = 128;

    /// <summary>The number of coefficients in a 4x4 block.</summary>
    private const int BlockLength = 16;

    /// <summary>The number of macroblocks between context resets inside a tile.</summary>
    private const int ResetInterval = 16;

    /// <summary>The number of saved first row and column lowpass coefficients per channel.</summary>
    private const int AdLength = 6;

    /// <summary>The largest number of channels.</summary>
    private const int MaximumChannels = 16;

    /// <summary>The number of quantizer fields: step, multiplier, shift and rounding offset.</summary>
    private const int QuantizerFields = 4;

    /// <summary>The position of the rounding offset in a quantizer.</summary>
    private const int OffsetField = 3;

    /// <summary>The position of the shift in a quantizer.</summary>
    private const int ShiftField = 2;

    /// <summary>The number of packet types: spatial, DC, lowpass, highpass and flexible bits.</summary>
    private const int PacketHeaderBits = 3;

    /// <summary>The mask of the packet identifier.</summary>
    private const int PacketIdMask = 0x1f;

    /// <summary>The number of bits of a packet start code byte.</summary>
    private const int ByteBits = 8;

    /// <summary>The number of bits of the subband field of the plane header.</summary>
    private const int SubbandBits = 4;

    /// <summary>The settings of the plane.</summary>
    private readonly JpegXrEncoderPlaneSettings _settings;

    /// <summary>The bitstreams the plane writes to.</summary>
    private readonly JpegXrEncoderStreams _streams;

    /// <summary>Whether the plane is an interleaved alpha plane that writes no packet headers.</summary>
    private readonly bool _secondary;

    /// <summary>Whether the plane records the end of each tile row in the index table.</summary>
    private readonly bool _recordsIndex;

    /// <summary>The coding context of each tile column.</summary>
    private readonly JpegXrCodingContext[] _contexts;

    /// <summary>The DC, lowpass and highpass quantizers of each channel: step, multiplier, shift and offset.</summary>
    private readonly int[] _quantizers;

    /// <summary>The DC and lowpass coefficients of the current macroblock, 16 per channel.</summary>
    private readonly int[] _blockDc;

    /// <summary>The coded block pattern of each channel of the current macroblock.</summary>
    private readonly int[] _cbp = new int[MaximumChannels];

    /// <summary>The predicted coded block pattern of each channel of the current macroblock.</summary>
    private readonly int[] _diffCbp = new int[MaximumChannels];

    /// <summary>The run and level pairs of each channel's lowpass block.</summary>
    private readonly int[] _runLevels;

    /// <summary>The number of nonzero lowpass coefficients of each channel.</summary>
    private readonly int[] _nonzero = new int[MaximumChannels];

    /// <summary>The flexible-bit residuals of each channel's lowpass block, or of a highpass block.</summary>
    private readonly int[] _residuals;

    /// <summary>The run and level pairs of a highpass block.</summary>
    private readonly int[] _blockRunLevels = new int[2 * BlockLength];

    /// <summary>The magnitudes of the subsampled chroma lowpass coefficients, U then V.</summary>
    private readonly int[] _chromaMagnitudes = new int[2 * BlockLength];

    /// <summary>The DC predictions saved before the chroma overlap filter of the edge columns, per chroma channel and row.</summary>
    private readonly int[] _predictionBefore = new int[4];

    /// <summary>The DC predictions saved after the chroma overlap filter of the edge columns, per chroma channel and row.</summary>
    private readonly int[] _predictionAfter = new int[4];

    /// <summary>The DC of each macroblock of the current row, per channel.</summary>
    private int[] _predictionDc;

    /// <summary>The DC of each macroblock of the previous row, per channel.</summary>
    private int[] _previousDc;

    /// <summary>The first row and column lowpass coefficients of the current row.</summary>
    private int[] _predictionAd;

    /// <summary>The first row and column lowpass coefficients of the previous row.</summary>
    private int[] _previousAd;

    /// <summary>The coded block pattern of each macroblock of the current row.</summary>
    private int[] _predictionCbp;

    /// <summary>The coded block pattern of each macroblock of the previous row.</summary>
    private int[] _previousCbp;

    /// <summary>The transform column.</summary>
    private int _column;

    /// <summary>The transform row.</summary>
    private int _row;

    /// <summary>The macroblock column being encoded.</summary>
    private int _x;

    /// <summary>The tile column of the macroblock being encoded.</summary>
    private int _tileColumn;

    /// <summary>The tile row of the macroblock being encoded.</summary>
    private int _tileRow;

    /// <summary>Whether the macroblock is the first of its tile row.</summary>
    private bool _contextLeft;

    /// <summary>Whether the macroblock is in the first row of its tile.</summary>
    private bool _contextTop;

    /// <summary>Whether the adaptive tables adapt after the macroblock.</summary>
    private bool _resetContext;

    /// <summary>Whether the adaptive scan totals reset before the macroblock.</summary>
    private bool _resetTotals;

    /// <summary>The highpass scan orientation of the current macroblock.</summary>
    private int _orientation;

    /// <summary>Initializes a new instance of the <see cref="JpegXrEncoderPlane"/> class.</summary>
    /// <param name="settings">The settings of the plane.</param>
    /// <param name="streams">The bitstreams the plane writes to.</param>
    /// <param name="secondary">Whether the plane is an interleaved alpha plane.</param>
    /// <param name="recordsIndex">Whether the plane records the end of each tile row.</param>
    internal JpegXrEncoderPlane(JpegXrEncoderPlaneSettings settings, JpegXrEncoderStreams streams, bool secondary, bool recordsIndex)
    {
        _settings = settings;
        _streams = streams;
        _secondary = secondary;
        _recordsIndex = recordsIndex;
        var channels = settings.Channels;
        var tileColumns = settings.TileColumnStarts.Length;
        _contexts = new JpegXrCodingContext[tileColumns];
        var largeCbp = settings.ColorFormat is not (JpegXrColorFormat.YOnly or JpegXrColorFormat.NComponent or JpegXrColorFormat.Cmyk);
        for (var i = 0; i < tileColumns; i++)
        {
            _contexts[i] = new(largeCbp);
            _contexts[i].Reset();
        }

        _quantizers = new int[channels * QuantizerFields * PacketHeaderBits];
        SetQuantizers();
        _blockDc = new int[channels * BlockLength];
        _runLevels = new int[channels * Number2 * BlockLength];
        _residuals = new int[channels * BlockLength];
        var width = settings.MacroblockWidth;
        Row0 = new int[channels][];
        Row1 = new int[channels][];
        for (var ch = 0; ch < channels; ch++)
        {
            var length = Guard + Guard + ((width + 1) * MacroblockLength(ch));
            Row0[ch] = ArrayPool<int>.Shared.Rent(length);
            Row1[ch] = ArrayPool<int>.Shared.Rent(length);
            Array.Clear(Row0[ch]);
            Array.Clear(Row1[ch]);
        }

        var predictions = channels * width;
        var predictionLength = settings.Adaptive ? predictions + width : predictions;
        _predictionDc = new int[predictionLength];
        _previousDc = new int[predictionLength];
        _predictionAd = new int[predictions * AdLength];
        _previousAd = new int[predictions * AdLength];
        _predictionCbp = new int[predictions];
        _previousCbp = new int[predictions];
    }

    /// <summary>Gets the settings of the plane.</summary>
    internal JpegXrEncoderPlaneSettings Settings => _settings;

    /// <summary>Gets the samples of the previous macroblock row, per channel.</summary>
    internal int[][] Row0 { get; private set; }

    /// <summary>Gets the samples of the current macroblock row, per channel.</summary>
    internal int[][] Row1 { get; private set; }

    /// <inheritdoc/>
    public void Dispose()
    {
        ReturnRows(Row0);
        ReturnRows(Row1);
    }

    /// <summary>Gets the number of coefficients a macroblock of a channel holds.</summary>
    /// <param name="channel">The channel.</param>
    /// <returns>The number of coefficients.</returns>
    internal int MacroblockLength(int channel) => channel == 0
        ? FullLength
        : _settings.ColorFormat switch
        {
            JpegXrColorFormat.Yuv420 => Chroma420Length,
            JpegXrColorFormat.Yuv422 => Chroma422Length,
            _ => FullLength,
        };

    /// <summary>Transforms the macroblock column of the current row and encodes the macroblock before it on the previous row.</summary>
    /// <param name="column">The transform column, from zero to the number of macroblock columns.</param>
    /// <param name="row">The transform row, from zero to the number of macroblock rows.</param>
    internal void Step(int column, int row)
    {
        _column = column;
        _row = row;
        Transform();
        if (column > 0 && row > 0)
        {
            EncodeMacroblock(column - 1, row - 1);
        }
    }

    /// <summary>Ends a transform row: the current row becomes the previous row.</summary>
    /// <param name="row">The transform row that ends.</param>
    internal void EndRow(int row)
    {
        if (row > 0)
        {
            (_predictionDc, _previousDc) = (_previousDc, _predictionDc);
            (_predictionAd, _previousAd) = (_previousAd, _predictionAd);
            (_predictionCbp, _previousCbp) = (_previousCbp, _predictionCbp);
        }

        (Row0, Row1) = (Row1, Row0);
    }

    /// <summary>Writes the plane header.</summary>
    /// <param name="header">The header stream.</param>
    /// <param name="bitDepth">The sample format of the source.</param>
    internal void WriteHeader(JpegXrBitWriter header, JpegXrBitDepth bitDepth)
    {
        var settings = _settings;
        header.Write((int)settings.ColorFormat, PacketHeaderBits);
        header.WriteBit(settings.Scaled);
        header.Write((int)settings.Subband, SubbandBits);
        if (settings.ColorFormat is JpegXrColorFormat.Yuv420 or JpegXrColorFormat.Yuv422 or JpegXrColorFormat.Yuv444)
        {
            header.Write(0, ByteBits);
        }

        WriteDepthParameters(header, bitDepth);
        if (settings.Adaptive)
        {
            // All three quantizer sets are defined in their tile packets.
            header.Write(0, Number5);
            header.FillToByte();
            return;
        }

        header.WriteBit(true);
        WriteQuantizerIndices(header, settings.DcIndices);
        if (settings.Subband != JpegXrSubband.DcOnly)
        {
            header.WriteBit(false);
            header.WriteBit(true);
            WriteQuantizerIndices(header, settings.DcIndices, settings.ChromaLowpassIndex);
            if (settings.Subband != JpegXrSubband.NoHighpass)
            {
                header.WriteBit(false);
                header.WriteBit(true);
                WriteQuantizerIndices(header, settings.HighpassIndices);
            }
        }

        header.FillToByte();
    }

    /// <summary>Returns rented row buffers.</summary>
    /// <param name="rows">The buffers.</param>
    private static void ReturnRows(int[][] rows)
    {
        for (var i = 0; i < rows.Length; i++)
        {
            if (rows[i].Length != 0)
            {
                ArrayPool<int>.Shared.Return(rows[i]);
                rows[i] = [];
            }
        }
    }

    /// <summary>Writes the extra parameters of the deep sample formats.</summary>
    /// <param name="header">The header stream.</param>
    /// <param name="bitDepth">The sample format of the source.</param>
    private static void WriteDepthParameters(JpegXrBitWriter header, JpegXrBitDepth bitDepth)
    {
        if (bitDepth is JpegXrBitDepth.Bits16 or JpegXrBitDepth.Bits16Signed)
        {
            header.Write(0, ByteBits);
        }
        else if (bitDepth is JpegXrBitDepth.Bits32 or JpegXrBitDepth.Bits32Signed)
        {
            header.Write(JpegXrEncoderInput.IntegerShift, ByteBits);
        }
        else if (bitDepth == JpegXrBitDepth.Bits32Float)
        {
            header.Write(JpegXrEncoderInput.FloatMantissaBits, ByteBits);
            header.Write(JpegXrEncoderInput.FloatExponentBias, ByteBits);
        }
    }

    /// <summary>Writes one packet header.</summary>
    /// <param name="writer">The packet stream.</param>
    /// <param name="type">The packet type.</param>
    /// <param name="id">The packet identifier.</param>
    private static void WritePacketHeader(JpegXrBitWriter writer, int type, int id)
    {
        writer.Write(0, ByteBits);
        writer.Write(0, ByteBits);
        writer.Write(1, ByteBits);
        writer.Write((id << PacketHeaderBits) + type, ByteBits);
    }

    /// <summary>Writes the quantizer indices of a band with independent channels.</summary>
    /// <param name="header">The header stream.</param>
    /// <param name="indices">The index of each channel.</param>
    /// <param name="chromaIndex">The shared chroma override, or zero for per-channel indices.</param>
    /// <param name="delta">The adjustment shared by all channels.</param>
    private void WriteQuantizerIndices(JpegXrBitWriter header, int[] indices, int chromaIndex = 0, int delta = 0)
    {
        var channels = _settings.Channels;
        if (channels > 1)
        {
            header.Write(Number2, Number2);
        }

        header.Write(indices[0] + delta, ByteBits);
        for (var i = 1; i < channels; i++)
        {
            header.Write((chromaIndex == 0 ? indices[i] : chromaIndex) + delta, ByteBits);
        }
    }

    /// <summary>Computes the quantizers of every band and channel from their indices.</summary>
    private void SetQuantizers()
    {
        var settings = _settings;
        var channels = settings.Channels;
        var scaled = settings.Scaled;
        for (var ch = 0; ch < channels; ch++)
        {
            var dc = QuantizerIndex(0, ch);
            Remap(settings.DcIndices[ch], ch > 0 ? 0 : 1, scaled, dc);
            _quantizers[dc + OffsetField] = _quantizers[dc] >> 1;
            var lowpass = ch == 0 || settings.ChromaLowpassIndex == 0 ? settings.DcIndices[ch] : settings.ChromaLowpassIndex;
            Remap(lowpass, ch > 0 ? 0 : 1, scaled, QuantizerIndex(1, ch));
            Remap(settings.HighpassIndices[ch], 1, scaled, QuantizerIndex(Number2, ch));
        }
    }

    /// <summary>Returns the position of a quantizer.</summary>
    /// <param name="band">The band: DC, lowpass or highpass.</param>
    /// <param name="channel">The channel.</param>
    /// <returns>The position in <see cref="_quantizers"/>.</returns>
    private int QuantizerIndex(int band, int channel) => ((band * _settings.Channels) + channel) * QuantizerFields;

    /// <summary>Computes a quantizer from its index.</summary>
    /// <param name="index">The quantizer index.</param>
    /// <param name="shift">The scaling shift of the band and channel.</param>
    /// <param name="scaled">Whether the plane uses scaled arithmetic.</param>
    /// <param name="position">The position of the quantizer.</param>
    private void Remap(int index, int shift, bool scaled, int position)
    {
        var q = _quantizers.AsSpan(position, QuantizerFields);
        if (index == 0)
        {
            q[0] = 1;
            q[1] = 0;
            q[ShiftField] = 0;
            q[OffsetField] = 0;
            return;
        }

        JpegXrQuantizerMath.Split(index, shift, scaled, out var mantissa, out var exponent);
        var step = mantissa << exponent;
        q[0] = step;
        q[1] = (int)JpegXrQuantizerMath.Reciprocal(mantissa);
        q[ShiftField] = JpegXrQuantizerMath.ReciprocalShift(mantissa) + exponent;
        q[OffsetField] = ((step * Number3) + 1) >> 3;
    }

    /// <summary>Quantizes one coefficient.</summary>
    /// <param name="value">The coefficient.</param>
    /// <param name="position">The position of the quantizer.</param>
    /// <returns>The quantized coefficient.</returns>
    private int Quantize(int value, int position)
    {
        var q = _quantizers;
        var sign = value >> 31;
        var magnitude = (uint)((value ^ sign) - sign + q[position + OffsetField]);
        var multiplier = (uint)q[position + 1];
        var shift = q[position + ShiftField];
        var quotient = multiplier == 0 ? (int)(magnitude >> shift) : (int)((uint)(((ulong)magnitude * multiplier) >> 32) >> shift);
        return (quotient ^ sign) - sign;
    }

    /// <summary>Finds the tile of a macroblock and the context flags, as the reference encoder's <c>getTilePos</c> does.</summary>
    /// <param name="x">The macroblock column.</param>
    /// <param name="y">The macroblock row.</param>
    private void FindTile(int x, int y)
    {
        var columns = _settings.TileColumnStarts;
        var rows = _settings.TileRowStarts;
        if (x == 0)
        {
            _tileColumn = 0;
        }
        else if (_tileColumn < columns.Length - 1 && x == columns[_tileColumn + 1])
        {
            _tileColumn++;
        }

        if (y == 0)
        {
            _tileRow = 0;
        }
        else if (_tileRow < rows.Length - 1 && y == rows[_tileRow + 1])
        {
            _tileRow++;
        }

        var start = columns[_tileColumn];
        _contextLeft = x == start;
        _contextTop = y == rows[_tileRow];
        _resetTotals = ((x - start) & (ResetInterval - 1)) == 0;
        var next = _tileColumn == columns.Length - 1 ? _settings.MacroblockWidth : columns[_tileColumn + 1];
        _resetContext = _resetTotals || x + 1 == next;
    }

    /// <summary>Encodes one macroblock of the previous row.</summary>
    /// <param name="x">The macroblock column.</param>
    /// <param name="y">The macroblock row.</param>
    private void EncodeMacroblock(int x, int y)
    {
        _x = x;
        FindTile(x, y);
        var context = _contexts[_tileColumn];
        if (_contextLeft && _contextTop && !_secondary)
        {
            WritePacketHeaders();
        }

        var subband = _settings.Subband;
        if (_settings.Adaptive)
        {
            SelectQuantizers();
        }

        EncodeDc(context);
        if (subband != JpegXrSubband.DcOnly)
        {
            EncodeLowpass(context);
        }

        if (subband is JpegXrSubband.All or JpegXrSubband.NoFlexbits)
        {
            EncodeHighpass(context);
        }

        EndMacroblock(x, y);
    }

    /// <summary>Writes the packet headers at the start of a tile.</summary>
    private void WritePacketHeaders()
    {
        var id = ((_tileRow * _settings.TileColumnStarts.Length) + _tileColumn) & PacketIdMask;
        var streams = _streams;
        if (!streams.Frequency)
        {
            WritePacketHeader(streams.Writer(_tileColumn, JpegXrEncoderStreams.DcBand), 0, id);
            return;
        }

        var bands = streams.Bands;
        for (var band = 0; band < bands; band++)
        {
            WritePacketHeader(streams.Writer(_tileColumn, band), band + 1, id);
        }

        if (_settings.Adaptive)
        {
            WriteQuantizerIndices(streams.Writer(_tileColumn, JpegXrEncoderStreams.DcBand), _settings.DcIndices);
            WriteAdaptiveSets(JpegXrEncoderStreams.LowpassBand, _settings.DcIndices, _settings.ChromaLowpassIndex);
            WriteAdaptiveSets(JpegXrEncoderStreams.HighpassBand, _settings.HighpassIndices, 0);
        }
    }

    /// <summary>Records the end of a tile row and resets the coding contexts after the last macroblock of a tile row.</summary>
    /// <param name="x">The macroblock column.</param>
    /// <param name="y">The macroblock row.</param>
    private void EndMacroblock(int x, int y)
    {
        var settings = _settings;
        var rows = settings.TileRowStarts;
        if (x + 1 != settings.MacroblockWidth)
        {
            return;
        }

        var lastRow = y + 1 == settings.MacroblockHeight;
        if (!lastRow && !(_tileRow < rows.Length - 1 && y == rows[_tileRow + 1] - 1))
        {
            return;
        }

        if (_recordsIndex)
        {
            _streams.EndTileRow(_tileRow);
        }

        if (lastRow)
        {
            return;
        }

        for (var k = 0; k < _contexts.Length; k++)
        {
            _contexts[k].Reset();
        }
    }
}

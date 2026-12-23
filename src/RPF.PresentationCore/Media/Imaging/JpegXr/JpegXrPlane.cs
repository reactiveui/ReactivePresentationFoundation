// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Ported from jxrlib (image/decode/strdec.c, image/sys/strcodec.c and image/sys/strPredQuant.c),
// Copyright (c) Microsoft Corporation, BSD-2-Clause; see third-party/jxrlib/LICENSE.
using System.Buffers;

namespace System.Windows.Media.Imaging;

/// <summary>Decodes one image plane of a JPEG XR codestream into two macroblock rows of coefficients.</summary>
/// <remarks>The two macroblock rows are rented from the shared pool and returned by <see cref="Dispose"/>.</remarks>
internal sealed partial class JpegXrPlane : IDisposable
{
    /// <summary>The number of coefficients of a 4:2:0 chroma macroblock.</summary>
    private const int Chroma420Length = 64;

    /// <summary>The number of coefficients of a 4:2:2 chroma macroblock.</summary>
    private const int Chroma422Length = 128;

    /// <summary>The number of macroblocks between context resets inside a tile.</summary>
    private const int ResetInterval = 16;

    /// <summary>The number of saved first row and column coefficients per channel.</summary>
    private const int AdLength = 6;

    /// <summary>The image header.</summary>
    private readonly JpegXrImageHeader _image;

    /// <summary>The plane header.</summary>
    private readonly JpegXrPlaneHeader _header;

    /// <summary>The quantizers of each tile column.</summary>
    private readonly JpegXrQuantizers[] _tiles;

    /// <summary>The number of coefficients of the two macroblock rows of each channel; the rented rows may be longer.</summary>
    private readonly int[] _rowLengths;

    /// <summary>The DC and lowpass coefficients of the current macroblock, 16 per channel.</summary>
    private readonly int[] _blockDc;

    /// <summary>The coded block patterns before prediction.</summary>
    private readonly int[] _differentialCbp = new int[JpegXrPlaneHeader.MaximumChannels];

    /// <summary>The coded block patterns after prediction.</summary>
    private readonly int[] _cbp = new int[JpegXrPlaneHeader.MaximumChannels];

    /// <summary>The run and level pairs of a lowpass block.</summary>
    private readonly int[] _runLevels = new int[2 * JpegXrCodingContext.BlockLength];

    /// <summary>The lowpass coefficients of a subsampled chroma block before remapping.</summary>
    private readonly int[] _chromaTemp = new int[JpegXrCodingContext.BlockLength];

    /// <summary>The DC of each macroblock of the current and previous rows, per channel.</summary>
    private int[] _predictionDc;

    /// <summary>The DC of each macroblock of the previous row, per channel.</summary>
    private int[] _previousDc;

    /// <summary>The first row and column lowpass coefficients of the current row.</summary>
    private int[] _predictionAd;

    /// <summary>The first row and column lowpass coefficients of the previous row.</summary>
    private int[] _previousAd;

    /// <summary>The lowpass quantizer selector of each macroblock of the current row.</summary>
    private int[] _predictionQp;

    /// <summary>The lowpass quantizer selector of each macroblock of the previous row.</summary>
    private int[] _previousQp;

    /// <summary>The coded block pattern of each macroblock of the current row.</summary>
    private int[] _predictionCbp;

    /// <summary>The coded block pattern of each macroblock of the previous row.</summary>
    private int[] _previousCbp;

    /// <summary>The lowpass quantizer selector of the current macroblock.</summary>
    private int _lowpassIndex;

    /// <summary>The highpass quantizer selector of the current macroblock.</summary>
    private int _highpassIndex;

    /// <summary>The highpass scan orientation of the current macroblock.</summary>
    private int _orientation;

    /// <summary>The tile column of the current macroblock.</summary>
    private int _tileColumn;

    /// <summary>The tile row of the current macroblock.</summary>
    private int _tileRow;

    /// <summary>Whether the macroblock is the first of its tile row.</summary>
    private bool _contextLeft;

    /// <summary>Whether the macroblock is in the first row of its tile.</summary>
    private bool _contextTop;

    /// <summary>Whether the adaptive tables adapt after the macroblock.</summary>
    private bool _resetContext;

    /// <summary>Whether the adaptive scan totals reset before the macroblock.</summary>
    private bool _resetTotals;

    /// <summary>The inverse transform of the plane, created on first use.</summary>
    private JpegXrInverseTransform? _transform;

    /// <summary>Initializes a new instance of the <see cref="JpegXrPlane"/> class.</summary>
    /// <param name="image">The image header.</param>
    /// <param name="header">The plane header.</param>
    internal JpegXrPlane(JpegXrImageHeader image, JpegXrPlaneHeader header)
    {
        _image = image;
        _header = header;
        DecodeSubband = header.Subband;
        MacroblockWidth = image.CodedWidth / ResetInterval;
        MacroblockHeight = image.CodedHeight / ResetInterval;
        var channels = header.ChannelCount;
        var tileColumns = image.TileColumnsMinus1 + 1;
        _tiles = new JpegXrQuantizers[tileColumns];
        Contexts = new JpegXrCodingContext[tileColumns];
        var largeCbp = header.ColorFormat is not (JpegXrColorFormat.YOnly or JpegXrColorFormat.NComponent or JpegXrColorFormat.Cmyk);
        for (var i = 0; i < tileColumns; i++)
        {
            _tiles[i] = new(channels);
            Contexts[i] = new(largeCbp);
            Contexts[i].Reset();
        }

        _blockDc = new int[channels * JpegXrCodingContext.BlockLength];
        Row0 = new int[channels][];
        Row1 = new int[channels][];
        _rowLengths = new int[channels];
        for (var ch = 0; ch < channels; ch++)
        {
            var length = JpegXrInverseTransform.Guard + JpegXrInverseTransform.Guard + ((MacroblockWidth + 1) * MacroblockLength(ch));
            _rowLengths[ch] = length;
            Row0[ch] = ArrayPool<int>.Shared.Rent(length);
            Row1[ch] = ArrayPool<int>.Shared.Rent(length);
            Array.Clear(Row0[ch], 0, length);
        }

        var predictions = channels * MacroblockWidth;
        _predictionDc = new int[predictions];
        _previousDc = new int[predictions];
        _predictionAd = new int[predictions * AdLength];
        _previousAd = new int[predictions * AdLength];
        _predictionQp = new int[predictions];
        _previousQp = new int[predictions];
        _predictionCbp = new int[predictions];
        _previousCbp = new int[predictions];
        SetFrameQuantizers();
    }

    /// <summary>Gets the coding context of each tile column.</summary>
    internal JpegXrCodingContext[] Contexts { get; }

    /// <summary>Gets the coefficients of the previous macroblock row, per channel.</summary>
    internal int[][] Row0 { get; private set; }

    /// <summary>Gets the coefficients of the current macroblock row, per channel.</summary>
    internal int[][] Row1 { get; private set; }

    /// <summary>Gets the number of macroblock columns.</summary>
    internal int MacroblockWidth { get; }

    /// <summary>Gets the number of macroblock rows.</summary>
    internal int MacroblockHeight { get; }

    /// <summary>Gets the macroblock column being processed.</summary>
    internal int Column { get; private set; }

    /// <summary>Gets the macroblock row being processed.</summary>
    internal int Row { get; private set; }

    /// <summary>Gets the codec subversion.</summary>
    internal int SubVersion => _image.SubVersion;

    /// <summary>Gets a value indicating whether tile edges are image edges.</summary>
    internal bool HardTiles => _image.HardTiles;

    /// <summary>Gets whether tile axes follow WPF geometry.</summary>
    internal bool WpfTileGeometry => _image.WpfTileGeometry;

    /// <summary>Gets the first macroblock column of each tile column.</summary>
    internal int[] TileColumnStarts => _image.TileColumnStarts;

    /// <summary>Gets the number of tile columns minus one.</summary>
    internal int TileColumnsMinus1 => _image.TileColumnsMinus1;

    /// <summary>Gets the first macroblock row of each tile row.</summary>
    internal int[] TileRowStarts => _image.TileRowStarts;

    /// <summary>Gets the number of tile rows minus one.</summary>
    internal int TileRowsMinus1 => _image.TileRowsMinus1;

    /// <summary>Gets the overlap filtering.</summary>
    internal JpegXrOverlap Overlap => _image.Overlap;

    /// <summary>Gets the internal color format.</summary>
    internal JpegXrColorFormat ColorFormat => _header.ColorFormat;

    /// <summary>Gets the number of channels.</summary>
    internal int ChannelCount => _header.ChannelCount;

    /// <summary>Gets a value indicating whether the plane uses scaled arithmetic.</summary>
    internal bool ScaledArithmetic => _header.ScaledArithmetic;

    /// <summary>Gets a value indicating whether the highpass band is absent.</summary>
    internal bool HighpassAbsent => _header.HighpassAbsent;

    /// <summary>Gets or sets the bands the decoder reads; the reference decoder takes them from the last plane of the image.</summary>
    internal JpegXrSubband DecodeSubband { get; set; }

    /// <summary>Gets the plane header.</summary>
    internal JpegXrPlaneHeader Header => _header;

    /// <summary>Gets the tile column of the current macroblock.</summary>
    internal int TileColumn => _tileColumn;

    /// <summary>Gets a value indicating whether the macroblock starts a tile.</summary>
    internal bool StartsTile => _contextLeft && _contextTop;

    /// <summary>Returns the rented macroblock rows.</summary>
    public void Dispose()
    {
        ReturnRows(Row0);
        ReturnRows(Row1);
    }

    /// <summary>Gets the number of coefficients a macroblock of a channel holds.</summary>
    /// <param name="channel">The channel.</param>
    /// <returns>The number of coefficients.</returns>
    internal int MacroblockLength(int channel) => channel == 0
        ? JpegXrBlockTransform.MacroblockLength
        : _header.ColorFormat switch
        {
            JpegXrColorFormat.Yuv420 => Chroma420Length,
            JpegXrColorFormat.Yuv422 => Chroma422Length,
            _ => JpegXrBlockTransform.MacroblockLength,
        };

    /// <summary>Returns the highpass quantizer of the current macroblock.</summary>
    /// <param name="channel">The quantizer channel.</param>
    /// <returns>The quantizer.</returns>
    internal int CurrentHighpassQuantizer(int channel) =>
        _tiles[_tileColumn].Highpass[(channel * JpegXrQuantizers.MaximumCount) + _highpassIndex];

    /// <summary>Starts a macroblock row: clears the current row buffers.</summary>
    /// <param name="row">The macroblock row.</param>
    internal void BeginRow(int row)
    {
        Row = row;
        for (var ch = 0; ch < Row1.Length; ch++)
        {
            Array.Clear(Row1[ch], 0, _rowLengths[ch]);
        }
    }

    /// <summary>Ends a macroblock row: the current row becomes the previous row.</summary>
    internal void EndRow()
    {
        (Row0, Row1) = (Row1, Row0);
        (_predictionDc, _previousDc) = (_previousDc, _predictionDc);
        (_predictionAd, _previousAd) = (_previousAd, _predictionAd);
        (_predictionQp, _previousQp) = (_previousQp, _predictionQp);
        (_predictionCbp, _previousCbp) = (_previousCbp, _predictionCbp);
    }

    /// <summary>Positions the plane on a macroblock and finds its tile.</summary>
    /// <param name="column">The macroblock column.</param>
    /// <returns><see langword="true"/> when the macroblock starts a tile row.</returns>
    internal bool BeginMacroblock(int column)
    {
        Column = column;
        var columns = _image.TileColumnStarts;
        var rows = _image.TileRowStarts;
        if (column == 0)
        {
            _tileColumn = 0;
        }
        else if (_tileColumn < _image.TileColumnsMinus1 && column == columns[_tileColumn + 1])
        {
            _tileColumn++;
        }

        if (Row == 0)
        {
            _tileRow = 0;
        }
        else if (_tileRow < _image.TileRowsMinus1 && Row == rows[_tileRow + 1])
        {
            _tileRow++;
        }

        var start = columns[_tileColumn];
        _contextLeft = column == start;
        _contextTop = Row == rows[_tileRow];
        _resetTotals = ((column - start) & (ResetInterval - 1)) == 0;
        var next = _tileColumn == _image.TileColumnsMinus1 ? MacroblockWidth : columns[_tileColumn + 1];
        _resetContext = _resetTotals || column + 1 == next;
        return column == 0 && _contextTop;
    }

    /// <summary>Positions the plane on a macroblock that is not decoded.</summary>
    /// <param name="column">The macroblock column.</param>
    internal void SkipMacroblock(int column) => Column = column;

    /// <summary>Sets the tile column whose quantizers the next tile header fills.</summary>
    /// <param name="column">The tile column.</param>
    internal void SetTileColumn(int column) => _tileColumn = column;

    /// <summary>Resets the coding contexts.</summary>
    /// <param name="count">The number of contexts to reset.</param>
    internal void ResetContexts(int count)
    {
        for (var k = 0; k < count; k++)
        {
            Contexts[k].Reset();
        }
    }

    /// <summary>Runs the inverse transform on the current position.</summary>
    internal void Transform() => (_transform ??= new(this)).TransformMacroblock();

    /// <summary>Decodes the macroblock the plane is positioned on.</summary>
    internal void DecodeMacroblock()
    {
        var context = Contexts[_tileColumn];
        DecodeDc(context);
        if (DecodeSubband != JpegXrSubband.DcOnly)
        {
            DecodeLowpass(context);
        }

        PredictDcAc();
        Dequantize();
        if (DecodeSubband is JpegXrSubband.All or JpegXrSubband.NoFlexbits)
        {
            DecodeHighpass(context);
            PredictAc();
        }

        UpdatePrediction();
    }

    /// <summary>Returns rented row buffers once.</summary>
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

    /// <summary>Sets the quantizers that the frame header makes uniform.</summary>
    private void SetFrameQuantizers()
    {
        var header = _header;
        var channels = header.ChannelCount;
        var mode = header.QuantizerMode;
        var first = _tiles[0];
        var scaled = header.ScaledArithmetic;
        if ((mode & JpegXrPlaneHeader.DcVaries) == 0)
        {
            JpegXrQuantizers.Format(header.DcIndices, header.DcMode, channels, true, scaled, first.Dc, 1);
        }

        if (header.Subband != JpegXrSubband.DcOnly && (mode & JpegXrPlaneHeader.LowpassVaries) == 0)
        {
            if ((mode & JpegXrPlaneHeader.LowpassIndependent) == 0)
            {
                first.UseDcForLowpass();
            }
            else
            {
                JpegXrQuantizers.Format(header.LowpassIndices, header.LowpassMode, channels, true, scaled, first.Lowpass, JpegXrQuantizers.MaximumCount);
            }
        }

        if (!header.HighpassAbsent && (mode & JpegXrPlaneHeader.HighpassVaries) == 0)
        {
            if ((mode & JpegXrPlaneHeader.HighpassIndependent) == 0)
            {
                first.UseLowpassForHighpass(1);
            }
            else
            {
                JpegXrQuantizers.Format(header.HighpassIndices, header.HighpassMode, channels, false, scaled, first.Highpass, JpegXrQuantizers.MaximumCount);
            }
        }

        for (var i = 1; i < _tiles.Length; i++)
        {
            _tiles[i].CopyFrom(first);
        }
    }
}

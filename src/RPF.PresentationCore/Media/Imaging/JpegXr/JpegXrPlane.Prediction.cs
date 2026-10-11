// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Ported from jxrlib (image/decode/strPredQuantDec.c and image/sys/strPredQuant.c),
// Copyright (c) Microsoft Corporation, BSD-2-Clause; see third-party/jxrlib/LICENSE.
namespace System.Windows.Media.Imaging;

/// <summary>Runs the JPEG XR coefficient prediction and dequantization of a macroblock.</summary>
internal sealed partial class JpegXrPlane
{
    /// <summary>The weight of the stronger direction of a prediction mode decision.</summary>
    private const int OrientationWeight = 4;

    /// <summary>The prediction mode that predicts from the left.</summary>
    private const int FromLeft = 0;

    /// <summary>The prediction mode that predicts from the top.</summary>
    private const int FromTop = 1;

    /// <summary>The prediction mode that predicts from both neighbors.</summary>
    private const int FromBoth = 2;

    /// <summary>The prediction mode of the first macroblock of a tile.</summary>
    private const int NoPrediction = 3;

    /// <summary>The average number of coded blocks the pattern model expects.</summary>
    private const int AverageDifference = 3;

    /// <summary>The bound of the pattern model counters.</summary>
    private const int CounterBound = 16;

    /// <summary>The number of values a pattern model counter can hold.</summary>
    private const int CounterRange = 2 * CounterBound;

    /// <summary>The pattern model state that predicts a pattern from its neighbors.</summary>
    private const int CbpPredicted = 0;

    /// <summary>The pattern model state that keeps a pattern as decoded.</summary>
    private const int CbpPlain = 1;

    /// <summary>The pattern model state that inverts a pattern.</summary>
    private const int CbpInverted = 2;

    /// <summary>The bit of the top neighbor pattern that predicts the first luma block.</summary>
    private const int LumaTopBit = 10;

    /// <summary>The bit of the left neighbor pattern that predicts the first luma block.</summary>
    private const int LumaLeftBit = 5;

    /// <summary>The bit of the top neighbor pattern that predicts the first 4:2:0 chroma block.</summary>
    private const int Chroma420TopBit = 2;

    /// <summary>The bit of the top neighbor pattern that predicts the first 4:2:2 chroma block.</summary>
    private const int Chroma422TopBit = 6;

    /// <summary>The factor that scales the coded 4:2:0 chroma blocks to sixteen blocks.</summary>
    private const int Chroma420CountScale = 4;

    /// <summary>The factor that scales the coded 4:2:2 chroma blocks to sixteen blocks.</summary>
    private const int Chroma422CountScale = 2;

    /// <summary>The weight of the luma DC difference against the 4:2:0 chroma differences.</summary>
    private const int Yuv420DcScale = 8;

    /// <summary>The weight of the luma DC difference against the 4:2:2 chroma differences.</summary>
    private const int Yuv422DcScale = 4;

    /// <summary>The weight of the luma DC difference against the full-resolution chroma differences.</summary>
    private const int Yuv444DcScale = 2;

    /// <summary>The mask of the DC prediction mode.</summary>
    private const int DcModeMask = 3;

    /// <summary>The length of one row of 4x4 luma blocks.</summary>
    private const int BlockRowLength = 4 * BlockLength;

    /// <summary>The length of one row of 4:2:0 chroma blocks.</summary>
    private const int Chroma420RowLength = 2 * BlockLength;

    /// <summary>The offset of the third 4x4 block, block two.</summary>
    private const int BlockTwo = 2 * BlockLength;

    /// <summary>The offset of the fourth 4x4 block, block three.</summary>
    private const int BlockThree = 3 * BlockLength;

    /// <summary>The step between the left 4:2:2 chroma blocks in block order.</summary>
    private const int Chroma422ColumnStep = 2;

    /// <summary>The position of each lowpass coefficient in the macroblock.</summary>
    private static readonly int[] LowpassOrder = [0, 128, 64, 208, 32, 240, 48, 224, 16, 192, 80, 144, 112, 176, 96, 160];

    /// <summary>The position of each 4:2:2 chroma lowpass coefficient.</summary>
    private static readonly int[] Lowpass422Order = [0, 64, 16, 80, 32, 96, 48, 112];

    /// <summary>The position of each 4:2:0 chroma lowpass coefficient.</summary>
    private static readonly int[] Lowpass420Order = [0, 32, 16, 48];

    /// <summary>The blocks that predict from the block above.</summary>
    private static readonly int[] TopPredicted = [1, 2, 3, 5, 6, 7, 9, 10, 11, 13, 14, 15];

    /// <summary>Gets a value indicating whether the chroma is subsampled.</summary>
    private bool Subsampled => ColorFormat is JpegXrColorFormat.Yuv420 or JpegXrColorFormat.Yuv422;

    /// <summary>Updates the coded block pattern model.</summary>
    /// <param name="context">The coding context.</param>
    /// <param name="model">The model: zero for luma, one for chroma.</param>
    /// <param name="ones">The number of coded blocks, scaled to 16 blocks.</param>
    internal static void UpdateCbpModel(JpegXrCodingContext context, int model, int ones)
    {
        var count0 = Saturate(context.CbpCount0[model] + ones - AverageDifference);
        var count1 = Saturate(context.CbpCount1[model] + BlockLength - ones - AverageDifference);
        context.CbpCount0[model] = count0;
        context.CbpCount1[model] = count1;
        if (count0 < 0)
        {
            context.CbpState[model] = count0 < count1 ? CbpPlain : CbpInverted;
        }
        else
        {
            context.CbpState[model] = count1 < 0 ? CbpInverted : CbpPredicted;
        }
    }

    /// <summary>Chooses a prediction direction from the horizontal and vertical strengths.</summary>
    /// <param name="horizontal">The horizontal strength.</param>
    /// <param name="vertical">The vertical strength.</param>
    /// <returns>One for top, zero for left, two for none.</returns>
    internal static int Direction(int horizontal, int vertical)
    {
        if (horizontal * OrientationWeight < vertical)
        {
            return FromTop;
        }

        return vertical * OrientationWeight < horizontal ? FromLeft : FromBoth;
    }

    /// <summary>Counts the set bits of the low 16 bits.</summary>
    /// <param name="value">The value.</param>
    /// <returns>The number of set bits.</returns>
    private static int CountOnes(int value) => Numerics.BitOperations.PopCount((uint)value & 0xffff);

    /// <summary>Clamps a pattern model counter.</summary>
    /// <param name="value">The counter.</param>
    /// <returns>The clamped counter.</returns>
    private static int Saturate(int value)
    {
        if ((uint)(value + CounterBound) >= CounterRange)
        {
            return value < 0 ? -CounterBound : CounterBound - 1;
        }

        return value;
    }

    /// <summary>Adds the first row of highpass coefficients of the block above.</summary>
    /// <param name="source">The macroblock coefficients.</param>
    /// <param name="offset">The offset of the block.</param>
    /// <param name="distance">The distance to the block above.</param>
    private static void PredictFromTop(Span<int> source, int offset, int distance)
    {
        var block = source[offset..];
        var above = source[(offset - distance)..];
        block[2] += above[2];
        block[10] += above[10];
        block[9] += above[9];
    }

    /// <summary>Adds the first column of highpass coefficients of the block to the left.</summary>
    /// <param name="source">The macroblock coefficients.</param>
    /// <param name="offset">The offset of the block.</param>
    /// <param name="distance">The distance to the block to the left.</param>
    private static void PredictFromLeft(Span<int> source, int offset, int distance)
    {
        var block = source[offset..];
        var left = source[(offset - distance)..];
        block[1] += left[1];
        block[5] += left[5];
        block[6] += left[6];
    }

    /// <summary>Predicts the coded block patterns of the macroblock.</summary>
    /// <param name="context">The coding context.</param>
    private void PredictCbp(JpegXrCodingContext context)
    {
        var channels = Subsampled ? 1 : ChannelCount;
        var width = MacroblockWidth;
        for (var i = 0; i < channels; i++)
        {
            var cbp = PredictLumaCbp(context, _differentialCbp[i], i);
            _cbp[i] = cbp;
            _predictionCbp[(i * width) + Column] = cbp;
        }

        if (!Subsampled)
        {
            return;
        }

        var yuv420 = ColorFormat == JpegXrColorFormat.Yuv420;
        for (var i = 1; i <= LastChroma; i++)
        {
            var cbp = PredictChromaCbp(context, _differentialCbp[i], i, yuv420);
            _cbp[i] = cbp;
            _predictionCbp[(i * width) + Column] = cbp;
        }
    }

    /// <summary>Predicts the coded block pattern of a full-resolution channel.</summary>
    /// <param name="context">The coding context.</param>
    /// <param name="cbp">The decoded pattern.</param>
    /// <param name="channel">The channel.</param>
    /// <returns>The pattern.</returns>
    private int PredictLumaCbp(JpegXrCodingContext context, int cbp, int channel)
    {
        var model = channel != 0 ? 1 : 0;
        var state = context.CbpState[model];
        if (state == CbpPredicted)
        {
            cbp ^= NeighborBit(channel, LumaTopBit, LumaLeftBit);
            cbp ^= 0x02 & (cbp << 1);
            cbp ^= 0x10 & (cbp << 3);
            cbp ^= 0x20 & (cbp << 1);
            cbp ^= (cbp & 0x33) << 2;
            cbp ^= (cbp & 0xcc) << 6;
            cbp ^= (cbp & 0x3300) << 2;
        }
        else if (state == CbpInverted)
        {
            cbp ^= 0xffff;
        }

        UpdateCbpModel(context, model, CountOnes(cbp));
        return cbp;
    }

    /// <summary>Predicts the coded block pattern of a subsampled chroma channel.</summary>
    /// <param name="context">The coding context.</param>
    /// <param name="cbp">The decoded pattern.</param>
    /// <param name="channel">The channel.</param>
    /// <param name="yuv420">Whether the format is 4:2:0.</param>
    /// <returns>The pattern.</returns>
    private int PredictChromaCbp(JpegXrCodingContext context, int cbp, int channel, bool yuv420)
    {
        var state = context.CbpState[1];
        if (state == CbpPredicted)
        {
            cbp ^= NeighborBit(channel, yuv420 ? Chroma420TopBit : Chroma422TopBit, 1);
            if (yuv420)
            {
                cbp ^= 0x02 & (cbp << 1);
                cbp ^= (cbp & 0x3) << 2;
            }
            else
            {
                cbp ^= (cbp & 0x1) << 1;
                cbp ^= (cbp & 0x3) << 2;
                cbp ^= (cbp & 0xc) << 2;
                cbp ^= (cbp & 0x30) << 2;
            }
        }
        else if (state == CbpInverted)
        {
            cbp ^= yuv420 ? 0xf : 0xff;
        }

        UpdateCbpModel(context, 1, CountOnes(cbp) * (yuv420 ? Chroma420CountScale : Chroma422CountScale));
        return cbp;
    }

    /// <summary>Returns the neighbor bit that predicts the first block of a pattern.</summary>
    /// <param name="channel">The channel.</param>
    /// <param name="topBit">The bit of the top neighbor's pattern.</param>
    /// <param name="leftBit">The bit of the left neighbor's pattern.</param>
    /// <returns>The predicting bit.</returns>
    private int NeighborBit(int channel, int topBit, int leftBit)
    {
        var index = (channel * MacroblockWidth) + Column;
        if (!_contextLeft)
        {
            return (_predictionCbp[index - 1] >> leftBit) & 1;
        }

        return _contextTop ? 1 : (_previousCbp[index] >> topBit) & 1;
    }

    /// <summary>Returns the DC prediction mode of the macroblock.</summary>
    /// <param name="x">The macroblock column.</param>
    /// <returns>The mode.</returns>
    private int DcMode(int x)
    {
        if (_contextLeft)
        {
            return _contextTop ? NoPrediction : FromTop;
        }

        return _contextTop ? FromLeft : DcDirection(x);
    }

    /// <summary>Returns the DC and lowpass prediction modes of the macroblock.</summary>
    /// <returns>The DC mode in the low two bits and the lowpass mode above.</returns>
    private int DcAcPredictionMode()
    {
        var x = Column;
        var modeDc = DcMode(x);

        var modeAd = FromBoth;
        if (modeDc == FromTop && _lowpassIndex == _previousQp[x])
        {
            modeAd = FromTop;
        }

        if (modeDc == FromLeft && _lowpassIndex == _predictionQp[x - 1])
        {
            modeAd = FromLeft;
        }

        return modeDc + (modeAd << 2);
    }

    /// <summary>Chooses the DC prediction direction from the neighbors' DC.</summary>
    /// <param name="x">The macroblock column.</param>
    /// <returns>The DC prediction mode.</returns>
    private int DcDirection(int x)
    {
        var left = _predictionDc[x - 1];
        var top = _previousDc[x];
        var topLeft = _previousDc[x - 1];
        int horizontal;
        int vertical;
        if (ColorFormat is JpegXrColorFormat.YOnly or JpegXrColorFormat.NComponent)
        {
            horizontal = Math.Abs(topLeft - left);
            vertical = Math.Abs(topLeft - top);
        }
        else
        {
            var scale = ColorFormat switch
            {
                JpegXrColorFormat.Yuv420 => Yuv420DcScale,
                JpegXrColorFormat.Yuv422 => Yuv422DcScale,
                _ => Yuv444DcScale,
            };
            var u = MacroblockWidth + x;
            var v = u + MacroblockWidth;
            horizontal = (Math.Abs(topLeft - left) * scale)
                + Math.Abs(_previousDc[u - 1] - _predictionDc[u - 1])
                + Math.Abs(_previousDc[v - 1] - _predictionDc[v - 1]);
            vertical = (Math.Abs(topLeft - top) * scale)
                + Math.Abs(_previousDc[u - 1] - _previousDc[u])
                + Math.Abs(_previousDc[v - 1] - _previousDc[v]);
        }

        return Direction(horizontal, vertical);
    }

    /// <summary>Adds the DC and lowpass predictions to the decoded coefficients.</summary>
    private void PredictDcAc()
    {
        var mode = DcAcPredictionMode();
        var modeDc = mode & DcModeMask;
        var modeAd = mode >> 2;
        var channels = Subsampled ? 1 : ChannelCount;
        for (var ch = 0; ch < channels; ch++)
        {
            PredictLumaDcAc(ch, modeDc, modeAd);
        }

        if (ColorFormat == JpegXrColorFormat.Yuv420)
        {
            for (var ch = 1; ch <= LastChroma; ch++)
            {
                PredictChroma420DcAc(ch, modeDc, modeAd);
            }
        }
        else if (ColorFormat == JpegXrColorFormat.Yuv422)
        {
            for (var ch = 1; ch <= LastChroma; ch++)
            {
                PredictChroma422DcAc(ch, modeDc, modeAd);
            }
        }

        _orientation = FromBoth - AcPredictionMode();
    }

    /// <summary>Predicts the DC of a channel.</summary>
    /// <param name="channel">The channel.</param>
    /// <param name="modeDc">The DC prediction mode.</param>
    /// <param name="rounding">The rounding of the mean of both neighbors.</param>
    private void PredictDc(int channel, int modeDc, int rounding)
    {
        var index = (channel * MacroblockWidth) + Column;
        var dc = channel * BlockLength;
        _blockDc[dc] += modeDc switch
        {
            FromTop => _previousDc[index],
            FromLeft => _predictionDc[index - 1],
            FromBoth => (_predictionDc[index - 1] + _previousDc[index] + rounding) >> 1,
            _ => 0,
        };
    }

    /// <summary>Predicts the DC and lowpass coefficients of a full-resolution channel.</summary>
    /// <param name="channel">The channel.</param>
    /// <param name="modeDc">The DC prediction mode.</param>
    /// <param name="modeAd">The lowpass prediction mode.</param>
    private void PredictLumaDcAc(int channel, int modeDc, int modeAd)
    {
        PredictDc(channel, modeDc, 0);
        var org = _blockDc.AsSpan(channel * BlockLength, BlockLength);
        var index = (channel * MacroblockWidth) + Column;
        if (modeAd == FromTop)
        {
            var reference = _previousAd.AsSpan(index * AdLength, AdLength);
            org[4] += reference[3];
            org[8] += reference[4];
            org[12] += reference[5];
        }
        else if (modeAd == FromLeft)
        {
            var reference = _predictionAd.AsSpan((index - 1) * AdLength, AdLength);
            org[1] += reference[0];
            org[2] += reference[1];
            org[3] += reference[2];
        }
    }

    /// <summary>Predicts the DC and lowpass coefficients of a 4:2:0 chroma channel.</summary>
    /// <param name="channel">The channel.</param>
    /// <param name="modeDc">The DC prediction mode.</param>
    /// <param name="modeAd">The lowpass prediction mode.</param>
    private void PredictChroma420DcAc(int channel, int modeDc, int modeAd)
    {
        PredictDc(channel, modeDc, 1);
        var org = _blockDc.AsSpan(channel * BlockLength, BlockLength);
        var index = (channel * MacroblockWidth) + Column;
        if (modeAd == FromTop)
        {
            org[2] += _previousAd[(index * AdLength) + 1];
        }
        else if (modeAd == FromLeft)
        {
            org[1] += _predictionAd[(index - 1) * AdLength];
        }
    }

    /// <summary>Predicts the DC and lowpass coefficients of a 4:2:2 chroma channel.</summary>
    /// <param name="channel">The channel.</param>
    /// <param name="modeDc">The DC prediction mode.</param>
    /// <param name="modeAd">The lowpass prediction mode.</param>
    private void PredictChroma422DcAc(int channel, int modeDc, int modeAd)
    {
        PredictDc(channel, modeDc, 1);
        var org = _blockDc.AsSpan(channel * BlockLength, BlockLength);
        var index = (channel * MacroblockWidth) + Column;
        if (modeAd == FromTop)
        {
            var reference = _previousAd.AsSpan(index * AdLength, AdLength);
            org[4] += reference[4];
            org[2] += reference[3];
            org[6] += org[2];
        }
        else if (modeAd == FromLeft)
        {
            var reference = _predictionAd.AsSpan((index - 1) * AdLength, AdLength);
            org[4] += reference[4];
            org[1] += reference[0];
            org[5] += reference[2];
        }
        else if (modeDc == FromTop)
        {
            org[6] += org[2];
        }
    }

    /// <summary>Chooses the highpass prediction direction from the lowpass coefficients.</summary>
    /// <returns>One for top, zero for left, two for none.</returns>
    private int AcPredictionMode()
    {
        var dc = _blockDc;
        var horizontal = Math.Abs(dc[1]) + Math.Abs(dc[2]) + Math.Abs(dc[3]);
        var vertical = Math.Abs(dc[4]) + Math.Abs(dc[8]) + Math.Abs(dc[12]);
        var format = ColorFormat;
        if (format is not (JpegXrColorFormat.YOnly or JpegXrColorFormat.NComponent))
        {
            var u = dc.AsSpan(BlockLength, BlockLength);
            var v = dc.AsSpan(BlockLength + BlockLength, BlockLength);
            horizontal += Math.Abs(u[1]) + Math.Abs(v[1]);
            if (format == JpegXrColorFormat.Yuv420)
            {
                vertical += Math.Abs(u[2]) + Math.Abs(v[2]);
            }
            else if (format == JpegXrColorFormat.Yuv422)
            {
                vertical += Math.Abs(u[2]) + Math.Abs(v[2]) + Math.Abs(u[6]) + Math.Abs(v[6]);
                horizontal += Math.Abs(u[5]) + Math.Abs(v[5]);
            }
            else
            {
                vertical += Math.Abs(u[4]) + Math.Abs(v[4]);
            }
        }

        return Direction(horizontal, vertical);
    }

    /// <summary>Writes the dequantized DC and lowpass coefficients into the macroblock.</summary>
    private void Dequantize()
    {
        var tile = _tiles[_tileColumn];
        var lowpass = _header.Subband != JpegXrSubband.DcOnly;
        var format = ColorFormat;
        for (var ch = 0; ch < ChannelCount; ch++)
        {
            var block = _blockDc.AsSpan(ch * BlockLength, BlockLength);
            var target = Row1[ch].AsSpan(JpegXrInverseTransform.Guard + (Column * MacroblockLength(ch)));
            target[0] = block[0] * tile.Dc[ch];
            if (!lowpass)
            {
                continue;
            }

            var quantizer = tile.Lowpass[(ch * JpegXrQuantizers.MaximumCount) + _lowpassIndex];
            var order = LowpassOrder;
            var count = BlockLength;
            if (ch > 0 && format == JpegXrColorFormat.Yuv422)
            {
                order = Lowpass422Order;
                count = order.Length;
            }
            else if (ch > 0 && format == JpegXrColorFormat.Yuv420)
            {
                order = Lowpass420Order;
                count = order.Length;
            }

            for (var k = 1; k < count; k++)
            {
                target[order[k]] = block[k] * quantizer;
            }
        }
    }

    /// <summary>Adds the highpass predictions inside the macroblock.</summary>
    private void PredictAc()
    {
        var mode = FromBoth - _orientation;
        var channels = Subsampled ? 1 : ChannelCount;
        for (var ch = 0; ch < channels; ch++)
        {
            var source = Row1[ch].AsSpan(JpegXrInverseTransform.Guard + (Column * JpegXrBlockTransform.MacroblockLength), JpegXrBlockTransform.MacroblockLength);
            if (mode == FromTop)
            {
                for (var j = 0; j < TopPredicted.Length; j++)
                {
                    PredictFromTop(source, BlockLength * TopPredicted[j], BlockLength);
                }
            }
            else if (mode == FromLeft)
            {
                for (var j = BlockRowLength; j < JpegXrBlockTransform.MacroblockLength; j += BlockLength)
                {
                    PredictFromLeft(source, j, BlockRowLength);
                }
            }
        }

        if (ColorFormat == JpegXrColorFormat.Yuv420)
        {
            PredictChroma420Ac(mode);
        }
        else if (ColorFormat == JpegXrColorFormat.Yuv422)
        {
            PredictChroma422Ac(mode);
        }
    }

    /// <summary>Adds the highpass predictions of the 4:2:0 chroma channels.</summary>
    /// <param name="mode">The prediction mode.</param>
    private void PredictChroma420Ac(int mode)
    {
        for (var ch = 1; ch <= LastChroma; ch++)
        {
            var source = Row1[ch].AsSpan(JpegXrInverseTransform.Guard + (Column * Chroma420Length), Chroma420Length);
            if (mode == FromTop)
            {
                PredictFromTop(source, BlockLength, BlockLength);
                PredictFromTop(source, BlockThree, BlockLength);
            }
            else if (mode == FromLeft)
            {
                PredictFromLeft(source, BlockTwo, Chroma420RowLength);
                PredictFromLeft(source, BlockThree, Chroma420RowLength);
            }
        }
    }

    /// <summary>Adds the highpass predictions of the 4:2:2 chroma channels.</summary>
    /// <param name="mode">The prediction mode.</param>
    private void PredictChroma422Ac(int mode)
    {
        for (var ch = 1; ch <= LastChroma; ch++)
        {
            var source = Row1[ch].AsSpan(JpegXrInverseTransform.Guard + (Column * Chroma422Length), Chroma422Length);
            if (mode == FromTop)
            {
                for (var j = 2; j < Lowpass422Order.Length; j++)
                {
                    PredictFromTop(source, BlockOffset422[j], BlockLength);
                }
            }
            else if (mode == FromLeft)
            {
                for (var j = 1; j < Lowpass422Order.Length; j += Chroma422ColumnStep)
                {
                    PredictFromLeft(source, BlockOffset422[j], BlockRowLength);
                }
            }
        }
    }

    /// <summary>Saves the macroblock's DC, lowpass and quantizer selector for the prediction of its neighbors.</summary>
    private void UpdatePrediction()
    {
        var channels = Subsampled ? 1 : ChannelCount;
        var width = MacroblockWidth;
        for (var ch = 0; ch < channels; ch++)
        {
            var p = _blockDc.AsSpan(ch * BlockLength, BlockLength);
            var index = (ch * width) + Column;
            _predictionDc[index] = p[0];
            _predictionQp[index] = _lowpassIndex;
            var ad = _predictionAd.AsSpan(index * AdLength, AdLength);
            ad[0] = p[1];
            ad[1] = p[2];
            ad[2] = p[3];
            ad[3] = p[4];
            ad[4] = p[8];
            ad[5] = p[12];
        }

        if (!Subsampled)
        {
            return;
        }

        for (var ch = 1; ch <= LastChroma; ch++)
        {
            var p = _blockDc.AsSpan(ch * BlockLength, BlockLength);
            var index = (ch * width) + Column;
            _predictionDc[index] = p[0];
            _predictionQp[index] = _lowpassIndex;
            var ad = _predictionAd.AsSpan(index * AdLength, AdLength);
            ad[0] = p[1];
            ad[1] = p[2];
            ad[2] = p[5];
            ad[3] = p[6];
            ad[4] = p[4];
        }
    }
}

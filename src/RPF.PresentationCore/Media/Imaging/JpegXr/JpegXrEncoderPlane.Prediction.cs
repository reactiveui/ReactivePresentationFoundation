// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Ported from jxrlib (image/encode/strPredQuantEnc.c and image/sys/strPredQuant.c),
// Copyright (c) Microsoft Corporation, BSD-2-Clause; see third-party/jxrlib/LICENSE.
namespace System.Windows.Media.Imaging;

/// <summary>Runs the JPEG XR quantization and the coefficient and coded block pattern prediction of a macroblock.</summary>
internal sealed partial class JpegXrEncoderPlane
{
    /// <summary>The prediction mode that predicts from the left.</summary>
    private const int FromLeft = 0;

    /// <summary>The prediction mode that predicts from the top.</summary>
    private const int FromTop = 1;

    /// <summary>The prediction mode that predicts from both neighbors.</summary>
    private const int FromBoth = 2;

    /// <summary>The prediction mode of the first macroblock of a tile.</summary>
    private const int NoPrediction = 3;

    /// <summary>The weight of the luma DC difference against the 4:2:0 chroma differences.</summary>
    private const int Yuv420DcScale = 8;

    /// <summary>The weight of the luma DC difference against the 4:2:2 chroma differences.</summary>
    private const int Yuv422DcScale = 4;

    /// <summary>The weight of the luma DC difference against the full-resolution chroma differences.</summary>
    private const int Yuv444DcScale = 2;

    /// <summary>The bit of the top neighbor pattern that predicts the first luma block.</summary>
    private const int LumaTopBit = 10;

    /// <summary>The bit of the left neighbor pattern that predicts the first luma block.</summary>
    private const int LumaLeftBit = 5;

    /// <summary>The bit of the top neighbor pattern that predicts the first 4:2:0 chroma block.</summary>
    private const int Chroma420TopBit = 2;

    /// <summary>The bit of the top neighbor pattern that predicts the first 4:2:2 chroma block.</summary>
    private const int Chroma422TopBit = 6;

    /// <summary>The bit of the left neighbor pattern that predicts the first subsampled chroma block.</summary>
    private const int ChromaLeftBit = 1;

    /// <summary>The pattern model state that keeps a pattern.</summary>
    private const int CbpPlain = 1;

    /// <summary>The pattern model state that inverts a pattern.</summary>
    private const int CbpInverted = 2;

    /// <summary>The factor that scales the coded 4:2:0 chroma blocks to sixteen blocks.</summary>
    private const int Chroma420CountScale = 4;

    /// <summary>The factor that scales the coded 4:2:2 chroma blocks to sixteen blocks.</summary>
    private const int Chroma422CountScale = 2;

    /// <summary>The length of one row of 4x4 blocks of a full-resolution macroblock.</summary>
    private const int BlockRowLength = 4 * BlockLength;

    /// <summary>The length of one row of 4x4 blocks of a 4:2:0 chroma macroblock.</summary>
    private const int Chroma420RowLength = 2 * BlockLength;

    /// <summary>The position of each 4x4 block of a full-resolution macroblock, in coding order.</summary>
    private static readonly int[] BlockOffsets = [0, 64, 16, 80, 128, 192, 144, 208, 32, 96, 48, 112, 160, 224, 176, 240];

    /// <summary>The position of each 4x4 block of a 4:2:0 chroma macroblock.</summary>
    private static readonly int[] BlockOffsets420 = [0, 32, 16, 48];

    /// <summary>The position of each 4x4 block of a 4:2:2 chroma macroblock.</summary>
    private static readonly int[] BlockOffsets422 = [0, 64, 16, 80, 32, 96, 48, 112];

    /// <summary>The position of each lowpass coefficient of a full-resolution macroblock.</summary>
    private static readonly int[] LowpassOrder = [0, 128, 64, 208, 32, 240, 48, 224, 16, 192, 80, 144, 112, 176, 96, 160];

    /// <summary>Subtracts the first highpass row of the block above.</summary>
    /// <param name="r">The buffer.</param>
    /// <param name="q">The position of the block.</param>
    private static void SubtractTop(int[] r, int q)
    {
        var above = q - BlockLength;
        r[q + Number10] -= r[above + Number10];
        r[q + Number2] -= r[above + Number2];
        r[q + Number9] -= r[above + Number9];
    }

    /// <summary>Subtracts the first highpass column of the block to the left.</summary>
    /// <param name="r">The buffer.</param>
    /// <param name="q">The position of the block.</param>
    /// <param name="distance">The distance to the block to the left.</param>
    private static void SubtractLeft(int[] r, int q, int distance)
    {
        var left = q - distance;
        r[q + Number5] -= r[left + Number5];
        r[q + 1] -= r[left + 1];
        r[q + Number6] -= r[left + Number6];
    }

    /// <summary>Returns the block positions of a channel's macroblock.</summary>
    /// <param name="channel">The channel.</param>
    /// <returns>The positions.</returns>
    private int[] Offsets(int channel) => MacroblockLength(channel) switch
    {
        Chroma420Length => BlockOffsets420,
        Chroma422Length => BlockOffsets422,
        _ => BlockOffsets,
    };

    /// <summary>Returns the position of the encoded macroblock of a channel in the previous row buffer.</summary>
    /// <param name="channel">The channel.</param>
    /// <returns>The position.</returns>
    private int MacroblockStart(int channel) => Guard + (_x * MacroblockLength(channel));

    /// <summary>Quantizes the macroblock in place and gathers the DC and lowpass coefficients of each channel.</summary>
    private void QuantizeMacroblock()
    {
        var subband = _settings.Subband;
        var lowpass = subband != JpegXrSubband.DcOnly;
        var highpass = subband is JpegXrSubband.All or JpegXrSubband.NoFlexbits;
        var channels = _settings.Channels;
        for (var ch = 0; ch < channels; ch++)
        {
            QuantizeChannel(ch, lowpass, highpass);
        }
    }

    /// <summary>Quantizes one channel of the macroblock in place and gathers its DC and lowpass coefficients.</summary>
    /// <param name="ch">The channel.</param>
    /// <param name="lowpass">Whether the codestream keeps the lowpass band.</param>
    /// <param name="highpass">Whether the codestream keeps the highpass band.</param>
    private void QuantizeChannel(int ch, bool lowpass, bool highpass)
    {
        var r = Row0[ch];
        var start = MacroblockStart(ch);
        var offsets = Offsets(ch);
        var dc = QuantizerIndex(0, ch);
        var lp = QuantizerIndex(1, ch);
        var hp = QuantizerIndex(Number2, ch);
        for (var j = 0; j < offsets.Length; j++)
        {
            var q = start + offsets[j];
            if (j == 0)
            {
                r[q] = Quantize(r[q], dc);
            }
            else if (lowpass)
            {
                r[q] = Quantize(r[q], lp);
            }

            if (highpass)
            {
                for (var i = q + 1; i < q + BlockLength; i++)
                {
                    r[i] = Quantize(r[i], hp);
                }
            }
        }

        var order = offsets == BlockOffsets ? LowpassOrder : offsets;
        var block = _blockDc.AsSpan(ch * BlockLength, BlockLength);
        for (var i = 0; i < order.Length; i++)
        {
            block[i] = r[start + order[i]];
        }
    }

    /// <summary>Subtracts the DC, lowpass and highpass predictions of the macroblock.</summary>
    private void PredictMacroblock()
    {
        var modeDc = DcMode(_x);
        var modeAd = modeDc is FromLeft or FromTop ? modeDc : FromBoth;
        var modeAc = AcPredictionMode();
        _orientation = FromBoth - modeAc;
        UpdatePrediction();
        var full = _settings.Subsampled ? 1 : _settings.Channels;
        for (var ch = 0; ch < full; ch++)
        {
            PredictDc(ch, modeDc, 0);
            PredictLumaLowpass(ch, modeAd);
            PredictLumaHighpass(ch, modeAc);
        }

        var format = _settings.ColorFormat;
        if (format == JpegXrColorFormat.Yuv420)
        {
            for (var ch = 1; ch <= Number2; ch++)
            {
                PredictDc(ch, modeDc, 1);
                PredictChroma420(ch, modeAd, modeAc);
            }
        }
        else if (format == JpegXrColorFormat.Yuv422)
        {
            for (var ch = 1; ch <= Number2; ch++)
            {
                PredictDc(ch, modeDc, 1);
                PredictChroma422Lowpass(ch, modeDc, modeAd);
                PredictChroma422Highpass(ch, modeAc);
            }
        }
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

    /// <summary>Chooses the DC prediction direction from the neighbors' DC.</summary>
    /// <param name="x">The macroblock column.</param>
    /// <returns>The DC prediction mode.</returns>
    private int DcDirection(int x)
    {
        var left = _predictionDc[x - 1];
        var top = _previousDc[x];
        var topLeft = _previousDc[x - 1];
        var format = _settings.ColorFormat;
        if (format is JpegXrColorFormat.YOnly or JpegXrColorFormat.NComponent)
        {
            return JpegXrPlane.Direction(Math.Abs(topLeft - left), Math.Abs(topLeft - top));
        }

        var scale = format switch
        {
            JpegXrColorFormat.Yuv420 => Yuv420DcScale,
            JpegXrColorFormat.Yuv422 => Yuv422DcScale,
            _ => Yuv444DcScale,
        };
        var width = _settings.MacroblockWidth;
        var u = width + x;
        var v = u + width;
        var horizontal = (Math.Abs(topLeft - left) * scale)
            + Math.Abs(_previousDc[u - 1] - _predictionDc[u - 1])
            + Math.Abs(_previousDc[v - 1] - _predictionDc[v - 1]);
        var vertical = (Math.Abs(topLeft - top) * scale)
            + Math.Abs(_previousDc[u - 1] - _previousDc[u])
            + Math.Abs(_previousDc[v - 1] - _previousDc[v]);
        return JpegXrPlane.Direction(horizontal, vertical);
    }

    /// <summary>Chooses the highpass prediction direction from the lowpass coefficients.</summary>
    /// <returns>One for top, zero for left, two for none.</returns>
    private int AcPredictionMode()
    {
        var dc = _blockDc;
        var horizontal = Math.Abs(dc[1]) + Math.Abs(dc[2]) + Math.Abs(dc[3]);
        var vertical = Math.Abs(dc[4]) + Math.Abs(dc[8]) + Math.Abs(dc[12]);
        var format = _settings.ColorFormat;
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

        return JpegXrPlane.Direction(horizontal, vertical);
    }

    /// <summary>Saves the macroblock's DC and lowpass coefficients for the prediction of its neighbors.</summary>
    private void UpdatePrediction()
    {
        var subsampled = _settings.Subsampled;
        var channels = _settings.Channels;
        var width = _settings.MacroblockWidth;
        for (var ch = 0; ch < channels; ch++)
        {
            var p = _blockDc.AsSpan(ch * BlockLength, BlockLength);
            var index = (ch * width) + _x;
            _predictionDc[index] = p[0];
            var ad = _predictionAd.AsSpan(index * AdLength, AdLength);
            ad[0] = p[1];
            ad[1] = p[2];
            if (ch == 0 || !subsampled)
            {
                ad[2] = p[3];
                ad[3] = p[4];
                ad[4] = p[8];
                ad[5] = p[12];
            }
            else if (_settings.ColorFormat == JpegXrColorFormat.Yuv422)
            {
                ad[2] = p[5];
                ad[3] = p[6];
                ad[4] = p[4];
            }
        }
    }

    /// <summary>Subtracts the DC prediction of a channel.</summary>
    /// <param name="channel">The channel.</param>
    /// <param name="modeDc">The DC prediction mode.</param>
    /// <param name="rounding">The rounding of the mean of both neighbors.</param>
    private void PredictDc(int channel, int modeDc, int rounding)
    {
        var index = (channel * _settings.MacroblockWidth) + _x;
        _blockDc[channel * BlockLength] -= modeDc switch
        {
            FromTop => _previousDc[index],
            FromLeft => _predictionDc[index - 1],
            FromBoth => (_predictionDc[index - 1] + _previousDc[index] + rounding) >> 1,
            _ => 0,
        };
    }

    /// <summary>Subtracts the lowpass prediction of a full-resolution channel.</summary>
    /// <param name="channel">The channel.</param>
    /// <param name="modeAd">The lowpass prediction mode.</param>
    private void PredictLumaLowpass(int channel, int modeAd)
    {
        var org = _blockDc.AsSpan(channel * BlockLength, BlockLength);
        var index = (channel * _settings.MacroblockWidth) + _x;
        if (modeAd == FromTop)
        {
            var reference = _previousAd.AsSpan(index * AdLength, AdLength);
            org[4] -= reference[3];
            org[8] -= reference[4];
            org[12] -= reference[5];
        }
        else if (modeAd == FromLeft)
        {
            var reference = _predictionAd.AsSpan((index - 1) * AdLength, AdLength);
            org[1] -= reference[0];
            org[2] -= reference[1];
            org[3] -= reference[2];
        }
    }

    /// <summary>Subtracts the highpass prediction inside a full-resolution macroblock.</summary>
    /// <param name="channel">The channel.</param>
    /// <param name="modeAc">The highpass prediction mode.</param>
    private void PredictLumaHighpass(int channel, int modeAc)
    {
        var r = Row0[channel];
        var start = MacroblockStart(channel);
        if (modeAc == FromTop)
        {
            for (var k = 0; k < FullLength; k += BlockRowLength)
            {
                for (var j = BlockRowLength - BlockLength; j > 0; j -= BlockLength)
                {
                    SubtractTop(r, start + k + j);
                }
            }
        }
        else if (modeAc == FromLeft)
        {
            for (var k = 0; k < BlockRowLength; k += BlockLength)
            {
                for (var j = FullLength - BlockRowLength; j > 0; j -= BlockRowLength)
                {
                    SubtractLeft(r, start + k + j, BlockRowLength);
                }
            }
        }
    }

    /// <summary>Subtracts the DC neighbor, lowpass and highpass predictions of a 4:2:0 chroma channel, after its DC.</summary>
    /// <param name="channel">The channel.</param>
    /// <param name="modeAd">The lowpass prediction mode.</param>
    /// <param name="modeAc">The highpass prediction mode.</param>
    private void PredictChroma420(int channel, int modeAd, int modeAc)
    {
        var org = _blockDc.AsSpan(channel * BlockLength, BlockLength);
        var index = (channel * _settings.MacroblockWidth) + _x;
        if (modeAd == FromTop)
        {
            org[2] -= _previousAd[(index * AdLength) + 1];
        }
        else if (modeAd == FromLeft)
        {
            org[1] -= _predictionAd[(index - 1) * AdLength];
        }

        var r = Row0[channel];
        var start = MacroblockStart(channel);
        if (modeAc == FromTop)
        {
            SubtractTop(r, start + BlockLength);
            SubtractTop(r, start + BlockLength + Chroma420RowLength);
        }
        else if (modeAc == FromLeft)
        {
            SubtractLeft(r, start + Chroma420RowLength, Chroma420RowLength);
            SubtractLeft(r, start + Chroma420RowLength + BlockLength, Chroma420RowLength);
        }
    }

    /// <summary>Subtracts the lowpass prediction of a 4:2:2 chroma channel.</summary>
    /// <param name="channel">The channel.</param>
    /// <param name="modeDc">The DC prediction mode.</param>
    /// <param name="modeAd">The lowpass prediction mode.</param>
    private void PredictChroma422Lowpass(int channel, int modeDc, int modeAd)
    {
        var org = _blockDc.AsSpan(channel * BlockLength, BlockLength);
        var index = (channel * _settings.MacroblockWidth) + _x;
        if (modeAd == FromTop)
        {
            var reference = _previousAd.AsSpan(index * AdLength, AdLength);
            org[4] -= reference[4];
            org[6] -= org[2];
            org[2] -= reference[3];
        }
        else if (modeAd == FromLeft)
        {
            var reference = _predictionAd.AsSpan((index - 1) * AdLength, AdLength);
            org[4] -= reference[4];
            org[1] -= reference[0];
            org[5] -= reference[2];
        }
        else if (modeDc == FromTop)
        {
            org[6] -= org[2];
        }
    }

    /// <summary>Subtracts the highpass prediction inside a 4:2:2 chroma macroblock.</summary>
    /// <param name="channel">The channel.</param>
    /// <param name="modeAc">The highpass prediction mode.</param>
    private void PredictChroma422Highpass(int channel, int modeAc)
    {
        var r = Row0[channel];
        var start = MacroblockStart(channel);
        if (modeAc == FromTop)
        {
            for (var j = BlockRowLength - BlockLength; j > 0; j -= BlockLength)
            {
                SubtractTop(r, start + j);
                SubtractTop(r, start + j + BlockRowLength);
            }
        }
        else if (modeAc == FromLeft)
        {
            for (var j = BlockRowLength; j < Chroma422Length; j += BlockLength)
            {
                SubtractLeft(r, start + j, BlockRowLength);
            }
        }
    }

    /// <summary>Computes the coded block pattern of each channel and its prediction difference.</summary>
    /// <param name="context">The coding context.</param>
    private void PredictCbp(JpegXrCodingContext context)
    {
        var channels = _settings.Channels;
        var width = _settings.MacroblockWidth;
        var format = _settings.ColorFormat;
        for (var ch = 0; ch < channels; ch++)
        {
            var cbp = CodedBlocks(ch, context.ModelAc.Bits[ch > 0 ? 1 : 0]);
            _cbp[ch] = cbp;
            _predictionCbp[(ch * width) + _x] = cbp;
            if (ch == 0 || !_settings.Subsampled)
            {
                _diffCbp[ch] = DifferenceLuma(context, cbp, ch);
            }
            else
            {
                _diffCbp[ch] = DifferenceChroma(context, cbp, ch, format == JpegXrColorFormat.Yuv420);
            }
        }
    }

    /// <summary>Returns the blocks of a channel with a significant highpass coefficient.</summary>
    /// <param name="channel">The channel.</param>
    /// <param name="modelBits">The number of flexible bits of the highpass model.</param>
    /// <returns>The coded block pattern.</returns>
    private int CodedBlocks(int channel, int modelBits)
    {
        var threshold = (1 << modelBits) - 1;
        var range = (uint)((threshold * Number2) + 1);
        var r = Row0[channel];
        var start = MacroblockStart(channel);
        var offsets = Offsets(channel);
        var cbp = 0;
        for (var j = 0; j < offsets.Length; j++)
        {
            var q = start + offsets[j];
            for (var i = q + 1; i < q + BlockLength; i++)
            {
                if ((uint)(r[i] + threshold) >= range)
                {
                    cbp |= 1 << j;
                    break;
                }
            }
        }

        return cbp;
    }

    /// <summary>Returns the neighbor bit that predicts the first block of a pattern.</summary>
    /// <param name="channel">The channel.</param>
    /// <param name="topBit">The bit of the top neighbor's pattern.</param>
    /// <param name="leftBit">The bit of the left neighbor's pattern.</param>
    /// <returns>The predicting bit.</returns>
    private int NeighborBit(int channel, int topBit, int leftBit)
    {
        var index = (channel * _settings.MacroblockWidth) + _x;
        if (!_contextLeft)
        {
            return (_predictionCbp[index - 1] >> leftBit) & 1;
        }

        return _contextTop ? 1 : (_previousCbp[index] >> topBit) & 1;
    }

    /// <summary>Returns the coded difference of a full-resolution pattern and updates the pattern model.</summary>
    /// <param name="context">The coding context.</param>
    /// <param name="cbp">The pattern.</param>
    /// <param name="channel">The channel.</param>
    /// <returns>The coded difference.</returns>
    private int DifferenceLuma(JpegXrCodingContext context, int cbp, int channel)
    {
        var predicted = NeighborBit(channel, LumaTopBit, LumaLeftBit);
        predicted |= (cbp & 0x3300) << 2;
        predicted |= (cbp & 0xcc) << 6;
        predicted |= (cbp & 0x33) << 2;
        predicted |= (cbp & 0x11) << 1;
        predicted |= (cbp & 0x2) << 3;
        var model = channel > 0 ? 1 : 0;
        var result = context.CbpState[model] switch
        {
            CbpPlain => cbp,
            CbpInverted => cbp ^ 0xffff,
            _ => predicted ^ cbp,
        };
        JpegXrPlane.UpdateCbpModel(context, model, Numerics.BitOperations.PopCount((uint)cbp & 0xffff));
        return result;
    }

    /// <summary>Returns the coded difference of a subsampled chroma pattern and updates the pattern model.</summary>
    /// <param name="context">The coding context.</param>
    /// <param name="cbp">The pattern.</param>
    /// <param name="channel">The channel.</param>
    /// <param name="yuv420">Whether the format is 4:2:0.</param>
    /// <returns>The coded difference.</returns>
    private int DifferenceChroma(JpegXrCodingContext context, int cbp, int channel, bool yuv420)
    {
        var predicted = NeighborBit(channel, yuv420 ? Chroma420TopBit : Chroma422TopBit, ChromaLeftBit);
        predicted |= (cbp & 0x1) << 1;
        predicted |= (cbp & 0x3) << 2;
        if (!yuv420)
        {
            predicted |= (cbp & 0xc) << 2;
            predicted |= (cbp & 0x30) << 2;
        }

        var result = context.CbpState[1] switch
        {
            CbpPlain => cbp,
            CbpInverted => cbp ^ (yuv420 ? 0xf : 0xff),
            _ => predicted ^ cbp,
        };
        var ones = Numerics.BitOperations.PopCount((uint)cbp) * (yuv420 ? Chroma420CountScale : Chroma422CountScale);
        JpegXrPlane.UpdateCbpModel(context, 1, ones);
        return result;
    }
}

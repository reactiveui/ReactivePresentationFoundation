// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Ported from jxrlib (image/decode/segdec.c),
// Copyright (c) Microsoft Corporation, BSD-2-Clause; see third-party/jxrlib/LICENSE.
namespace System.Windows.Media.Imaging;

/// <summary>Decodes the DC and lowpass bands of a JPEG XR macroblock.</summary>
internal sealed partial class JpegXrPlane
{
    /// <summary>The code of the joint luma and chroma DC flags.</summary>
    private const int DcJointCode = 2;

    /// <summary>The code of the luma DC level.</summary>
    private const int DcLumaCode = 3;

    /// <summary>The code of the chroma DC level.</summary>
    private const int DcChromaCode = 4;

    /// <summary>The first code of the lowpass band.</summary>
    private const int LowpassCodes = 5;

    /// <summary>The offset from the index codes to the level codes of a band.</summary>
    private const int LevelCodes = 6;

    /// <summary>The largest scan location of a block.</summary>
    private const int LastLocation = 15;

    /// <summary>The scan total of the first location after a reset.</summary>
    private const int MaximumTotal = 32_767;

    /// <summary>The highest coded block pattern count.</summary>
    private const int CountLimit = 7;

    /// <summary>The lowest coded block pattern count.</summary>
    private const int CountFloor = -8;

    /// <summary>The number of lowpass coefficients of a 4:2:0 chroma pair.</summary>
    private const int Chroma420Pairs = 6;

    /// <summary>The number of lowpass coefficients of a 4:2:2 chroma pair.</summary>
    private const int Chroma422Pairs = 14;

    /// <summary>The number of lowpass coefficients per 4:2:0 chroma channel.</summary>
    private const int Chroma420Coefficients = 4;

    /// <summary>The number of lowpass coefficients per 4:2:2 chroma channel.</summary>
    private const int Chroma422Coefficients = 8;

    /// <summary>The starting location of the first 4:2:0 chroma lowpass block.</summary>
    private const int Chroma420Location = 10;

    /// <summary>The starting location of the first 4:2:2 chroma lowpass block.</summary>
    private const int Chroma422Location = 2;

    /// <summary>The fixed length that escapes to a longer length.</summary>
    private const int EscapeLength = 19;

    /// <summary>The fixed length that escapes to the longest lengths.</summary>
    private const int SecondEscapeLength = 22;

    /// <summary>The width of the second length escape.</summary>
    private const int LengthEscapeBits = 3;

    /// <summary>The widest read the 16-bit reader supports.</summary>
    private const int ShortReadLimit = 16;

    /// <summary>The smallest magnitude of a level symbol of a significant coefficient, which is also the number of levels coded by the symbol alone.</summary>
    private const int MinimumLevel = 2;

    /// <summary>The width of the first extension of an escaped level length.</summary>
    private const int EscapeExtensionBits = 2;

    /// <summary>The weight difference between two initial scan totals.</summary>
    private const int TotalStep = 2;

    /// <summary>The last chroma channel.</summary>
    private const int LastChroma = 2;

    /// <summary>The number of lowpass planes coded when the chroma is subsampled, luma and the joint chroma plane.</summary>
    private const int SubsampledPlanes = 2;

    /// <summary>The amount a coded block pattern count drops when its pattern occurs.</summary>
    private const int CountPenalty = 4;

    /// <summary>The level of each significant level index.</summary>
    private static readonly int[] LevelRemap = [2, 3, 4, 6, 10, 14];

    /// <summary>The fixed bits that follow each significant level index.</summary>
    private static readonly int[] LevelFixedBits = [0, 0, 1, 2, 2, 2];

    /// <summary>The order of the subsampled chroma lowpass coefficients.</summary>
    private static readonly int[] ChromaRemap = [4, 1, 2, 3, 5, 6, 7];

    /// <summary>Resets the adaptive scan totals.</summary>
    /// <param name="totals">The totals.</param>
    internal static void ResetTotals(int[] totals)
    {
        totals[0] = MaximumTotal;
        var weight = TotalStep * JpegXrCodingContext.BlockLength;
        for (var k = 1; k < JpegXrCodingContext.BlockLength; k++)
        {
            totals[k] = weight;
            weight -= TotalStep;
        }
    }

    /// <summary>Decodes a quantizer selector.</summary>
    /// <param name="reader">The reader.</param>
    /// <param name="bits">The width of the selector.</param>
    /// <returns>The selector.</returns>
    private static int ReadQuantizerIndex(JpegXrBitReader reader, int bits) => reader.ReadBit() ? reader.Read(bits) + 1 : 0;

    /// <summary>Decodes the magnitude of a significant level.</summary>
    /// <param name="code">The adaptive code of the level.</param>
    /// <param name="reader">The reader.</param>
    /// <returns>The magnitude.</returns>
    private static int ReadSignificantLevel(JpegXrAdaptiveHuffman code, JpegXrBitReader reader)
    {
        var index = reader.ReadHuffman(code.Table);
        code.Update(index);
        if (index < MinimumLevel)
        {
            return index + MinimumLevel;
        }

        if (index < LevelRemap.Length)
        {
            return LevelRemap[index] + reader.Read(LevelFixedBits[index]);
        }

        var fixedBits = reader.Read(CountBits) + CountBits;
        if (fixedBits == EscapeLength)
        {
            fixedBits += reader.Read(EscapeExtensionBits);
            if (fixedBits == SecondEscapeLength)
            {
                fixedBits += reader.Read(LengthEscapeBits);
            }
        }

        return MinimumLevel + (1 << fixedBits) + (int)reader.ReadLong(fixedBits);
    }

    /// <summary>Reads a value of a number of bits that may be wider than the short reader allows.</summary>
    /// <param name="reader">The reader.</param>
    /// <param name="bits">The number of bits.</param>
    /// <returns>The value.</returns>
    private static int ReadBits(JpegXrBitReader reader, int bits) =>
        bits <= ShortReadLimit ? reader.Read(bits) : (int)reader.ReadLong(bits);

    /// <summary>Refines a coefficient with flexbits.</summary>
    /// <param name="value">The coefficient.</param>
    /// <param name="bits">The number of refinement bits.</param>
    /// <param name="reader">The reader.</param>
    /// <returns>The refined coefficient.</returns>
    private static int Refine(int value, int bits, JpegXrBitReader reader)
    {
        if (value > 0)
        {
            return (value << bits) + ReadBits(reader, bits);
        }

        return value < 0 ? (value << bits) - ReadBits(reader, bits) : reader.ReadSigned(bits);
    }

    /// <summary>Adds the refinement bits and the sign to a DC level.</summary>
    /// <param name="value">The level magnitude.</param>
    /// <param name="bits">The number of refinement bits.</param>
    /// <param name="reader">The DC reader.</param>
    /// <returns>The DC coefficient.</returns>
    private static int FinishDc(int value, int bits, JpegXrBitReader reader)
    {
        if (bits != 0)
        {
            value = (value << bits) | ReadBits(reader, bits);
        }

        return value != 0 && reader.ReadBit() ? -value : value;
    }

    /// <summary>Refines a subsampled chroma lowpass coefficient.</summary>
    /// <param name="value">The coefficient.</param>
    /// <param name="bits">The number of refinement bits.</param>
    /// <param name="reader">The reader.</param>
    /// <returns>The refined coefficient.</returns>
    private static int RefineChroma(int value, int bits, JpegXrBitReader reader)
    {
        if (value != 0)
        {
            return Refine(value, bits, reader);
        }

        value = ReadBits(reader, bits);
        return value != 0 && reader.ReadBit() ? -value : value;
    }

    /// <summary>Counts a coefficient at a scan location and moves the location forward when it becomes more frequent.</summary>
    /// <param name="scan">The scan order.</param>
    /// <param name="totals">The scan totals.</param>
    /// <param name="location">The scan location.</param>
    private static void UpdateScan(int[] scan, int[] totals, int location)
    {
        totals[location]++;
        if (location > 0 && totals[location] > totals[location - 1])
        {
            (totals[location], totals[location - 1]) = (totals[location - 1], totals[location]);
            (scan[location], scan[location - 1]) = (scan[location - 1], scan[location]);
        }
    }

    /// <summary>Reads a lowpass coded block pattern of one bit per channel.</summary>
    /// <param name="reader">The lowpass reader.</param>
    /// <param name="channels">The number of channels.</param>
    /// <returns>The pattern.</returns>
    private static int ReadPlainCbp(JpegXrBitReader reader, int channels)
    {
        var pattern = 0;
        for (var ch = 0; ch < channels; ch++)
        {
            pattern |= reader.Read(1) << ch;
        }

        return pattern;
    }

    /// <summary>Reads a variable-length lowpass coded block pattern.</summary>
    /// <param name="reader">The lowpass reader.</param>
    /// <param name="planes">The number of coded planes.</param>
    /// <param name="max">The pattern with every plane coded.</param>
    /// <param name="inverted">Whether the code counts from the full pattern.</param>
    /// <returns>The pattern.</returns>
    private static int ReadVariableCbp(JpegXrBitReader reader, int planes, int max, bool inverted)
    {
        var cbp = 0;
        if (reader.ReadBit())
        {
            cbp = 1;
            var k = reader.Read(planes - 1);
            if (k != 0)
            {
                cbp = (k << 1) + reader.Read(1);
            }
        }

        return inverted ? max - cbp : cbp;
    }

    /// <summary>Decodes the DC band of the macroblock.</summary>
    /// <param name="context">The coding context.</param>
    private void DecodeDc(JpegXrCodingContext context)
    {
        var reader = context.Dc!;
        var tile = _tiles[_tileColumn];
        Array.Clear(_blockDc);
        ReadSpatialQuantizerIndices(reader, tile);

        Span<int> means = stackalloc int[2];
        if (ColorFormat is JpegXrColorFormat.YOnly or JpegXrColorFormat.Cmyk or JpegXrColorFormat.NComponent)
        {
            DecodeIndependentDc(context, reader, means);
        }
        else
        {
            DecodeJointDc(context, reader, means);
        }

        context.ModelDc.Update(ColorFormat, ChannelCount, means[0], means[1]);
        if (_header.Subband == JpegXrSubband.DcOnly && _resetContext)
        {
            context.Codes[DcJointCode].Adapt();
            context.Codes[DcLumaCode].Adapt();
            context.Codes[DcChromaCode].Adapt();
        }
    }

    /// <summary>Reads the quantizer selectors of the macroblock that the spatial order codes in the DC band.</summary>
    /// <param name="reader">The DC reader.</param>
    /// <param name="tile">The quantizers of the tile.</param>
    private void ReadSpatialQuantizerIndices(JpegXrBitReader reader, JpegXrQuantizers tile)
    {
        _lowpassIndex = 0;
        _highpassIndex = 0;
        if (!_image.FrequencyOrder && _header.Subband != JpegXrSubband.DcOnly)
        {
            if (tile.LowpassBits > 0)
            {
                _lowpassIndex = ReadQuantizerIndex(reader, tile.LowpassBits);
            }

            if (_header.Subband != JpegXrSubband.NoHighpass && tile.HighpassBits > 0)
            {
                _highpassIndex = ReadQuantizerIndex(reader, tile.HighpassBits);
            }
        }

        if (tile.HighpassBits == 0 && tile.HighpassCount > 1)
        {
            _highpassIndex = _lowpassIndex;
        }

        if (_lowpassIndex >= tile.LowpassCount || _highpassIndex >= tile.HighpassCount)
        {
            throw JpegXrImageHeader.Invalid();
        }
    }

    /// <summary>Decodes the DC of each channel separately.</summary>
    /// <param name="context">The coding context.</param>
    /// <param name="reader">The DC reader.</param>
    /// <param name="means">The significant level counts of luma and chroma.</param>
    private void DecodeIndependentDc(JpegXrCodingContext context, JpegXrBitReader reader, Span<int> means)
    {
        var bits = context.ModelDc.Bits[0];
        var mean = 0;
        for (var ch = 0; ch < ChannelCount; ch++)
        {
            var value = 0;
            if (reader.ReadBit())
            {
                value = ReadSignificantLevel(context.Codes[DcLumaCode], reader) - 1;
                means[mean]++;
            }

            _blockDc[ch * JpegXrCodingContext.BlockLength] = FinishDc(value, bits, reader);
            mean = 1;
            bits = context.ModelDc.Bits[1];
        }
    }

    /// <summary>Decodes the DC of a luma and two chroma channels with a joint flag code.</summary>
    /// <param name="context">The coding context.</param>
    /// <param name="reader">The DC reader.</param>
    /// <param name="means">The significant level counts of luma and chroma.</param>
    private void DecodeJointDc(JpegXrCodingContext context, JpegXrBitReader reader, Span<int> means)
    {
        var index = reader.ReadHuffman(context.Codes[DcJointCode].Table);
        var value = 0;
        if ((index >> 2) != 0)
        {
            value = ReadSignificantLevel(context.Codes[DcLumaCode], reader) - 1;
            means[0]++;
        }

        _blockDc[0] = FinishDc(value, context.ModelDc.Bits[0], reader);
        var bits = context.ModelDc.Bits[1];
        for (var ch = 1; ch <= LastChroma; ch++)
        {
            value = 0;
            if (((index >> (LastChroma - ch)) & 1) != 0)
            {
                value = ReadSignificantLevel(context.Codes[DcChromaCode], reader) - 1;
                means[1]++;
            }

            _blockDc[ch * JpegXrCodingContext.BlockLength] = FinishDc(value, bits, reader);
        }
    }

    /// <summary>Decodes the lowpass band of the macroblock.</summary>
    /// <param name="context">The coding context.</param>
    private void DecodeLowpass(JpegXrCodingContext context)
    {
        var reader = context.Lowpass!;
        var tile = _tiles[_tileColumn];
        if (_image.FrequencyOrder && tile.LowpassBits > 0)
        {
            _lowpassIndex = ReadQuantizerIndex(reader, tile.LowpassBits);
        }

        if (_resetTotals)
        {
            ResetTotals(context.TotalLowpass);
        }

        var format = ColorFormat;
        var subsampled = format is JpegXrColorFormat.Yuv420 or JpegXrColorFormat.Yuv422;
        var planes = subsampled ? SubsampledPlanes : ChannelCount;
        var cbp = ReadLowpassCbp(context, reader, planes);
        Span<int> means = stackalloc int[2];
        var bits = context.ModelLp.Bits[0];
        var mean = 0;
        for (var ch = 0; ch < planes; ch++)
        {
            if ((cbp & 1) != 0)
            {
                means[mean] += DecodeLowpassBlock(context, reader, ch);
            }

            if (bits != 0)
            {
                RefineLowpass(reader, ch, bits, subsampled);
            }

            mean = 1;
            bits = context.ModelLp.Bits[1];
            cbp >>= 1;
        }

        context.ModelLp.Update(format, ChannelCount, means[0], means[1]);
        if (_resetContext)
        {
            context.AdaptLowpass();
        }
    }

    /// <summary>Reads the lowpass coded block pattern.</summary>
    /// <param name="context">The coding context.</param>
    /// <param name="reader">The lowpass reader.</param>
    /// <param name="planes">The number of coded planes.</param>
    /// <returns>The pattern, one bit per plane.</returns>
    private int ReadLowpassCbp(JpegXrCodingContext context, JpegXrBitReader reader, int planes)
    {
        if (ColorFormat is not (JpegXrColorFormat.Yuv420 or JpegXrColorFormat.Yuv422 or JpegXrColorFormat.Yuv444))
        {
            return ReadPlainCbp(reader, ChannelCount);
        }

        var countMax = context.CbpCountMax;
        var countZero = context.CbpCountZero;
        var max = (1 << planes) - 1;
        var cbp = countZero <= 0 || countMax < 0
            ? ReadVariableCbp(reader, planes, max, countMax < countZero)
            : reader.Read(planes);
        context.CbpCountMax = Math.Clamp(countMax + 1 - (cbp == max ? CountPenalty : 0), CountFloor, CountLimit);
        context.CbpCountZero = Math.Clamp(countZero + 1 - (cbp == 0 ? CountPenalty : 0), CountFloor, CountLimit);
        return cbp;
    }

    /// <summary>Decodes the lowpass coefficients of one plane.</summary>
    /// <param name="context">The coding context.</param>
    /// <param name="reader">The lowpass reader.</param>
    /// <param name="plane">The plane.</param>
    /// <returns>The number of nonzero coefficients.</returns>
    private int DecodeLowpassBlock(JpegXrCodingContext context, JpegXrBitReader reader, int plane)
    {
        var format = ColorFormat;
        var location = 1;
        if (plane == 1 && format == JpegXrColorFormat.Yuv420)
        {
            location = Chroma420Location;
        }
        else if (plane == 1 && format == JpegXrColorFormat.Yuv422)
        {
            location = Chroma422Location;
        }

        var runLevels = _runLevels;
        var count = DecodeBlock(plane > 0, runLevels, context, reader, location);
        if (plane > 0 && format is JpegXrColorFormat.Yuv420 or JpegXrColorFormat.Yuv422)
        {
            ScatterChroma(runLevels, count, format == JpegXrColorFormat.Yuv420);
            return count;
        }

        var coefficients = _blockDc.AsSpan(plane * JpegXrCodingContext.BlockLength, JpegXrCodingContext.BlockLength);
        var scan = context.ScanLowpass;
        var totals = context.TotalLowpass;
        var index = 1;
        for (var k = 0; k < count; k++)
        {
            index += runLevels[k << 1];
            coefficients[scan[index & LastLocation]] = runLevels[(k << 1) + 1];
            UpdateScan(scan, totals, index & LastLocation);
            index++;
        }

        return count;
    }

    /// <summary>Places the lowpass coefficients of a subsampled chroma pair.</summary>
    /// <param name="runLevels">The run and level pairs.</param>
    /// <param name="count">The number of pairs.</param>
    /// <param name="yuv420">Whether the format is 4:2:0.</param>
    private void ScatterChroma(int[] runLevels, int count, bool yuv420)
    {
        var temp = _chromaTemp;
        Array.Clear(temp);
        var index = 0;
        for (var k = 0; k < count; k++)
        {
            index += runLevels[k << 1];
            temp[index & LastLocation] = runLevels[(k << 1) + 1];
            index++;
        }

        var offset = yuv420 ? 1 : 0;
        var pairs = yuv420 ? Chroma420Pairs : Chroma422Pairs;
        for (var k = 0; k < pairs; k++)
        {
            var channel = (k & 1) + 1;
            _blockDc[(channel * JpegXrCodingContext.BlockLength) + ChromaRemap[(k >> 1) + offset]] = temp[k];
        }
    }

    /// <summary>Adds the lowpass refinement bits of one plane.</summary>
    /// <param name="reader">The lowpass reader.</param>
    /// <param name="plane">The plane.</param>
    /// <param name="bits">The number of refinement bits.</param>
    /// <param name="subsampled">Whether the chroma is subsampled.</param>
    private void RefineLowpass(JpegXrBitReader reader, int plane, int bits, bool subsampled)
    {
        var dc = _blockDc;
        if (subsampled && plane > 0)
        {
            var end = ColorFormat == JpegXrColorFormat.Yuv420 ? Chroma420Coefficients : Chroma422Coefficients;
            for (var k = 1; k < end; k++)
            {
                var u = JpegXrCodingContext.BlockLength + k;
                dc[u] = RefineChroma(dc[u], bits, reader);
                var v = u + JpegXrCodingContext.BlockLength;
                dc[v] = RefineChroma(dc[v], bits, reader);
            }

            return;
        }

        var start = plane * JpegXrCodingContext.BlockLength;
        for (var k = 1; k < JpegXrCodingContext.BlockLength; k++)
        {
            dc[start + k] = Refine(dc[start + k], bits, reader);
        }
    }
}

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Ported from jxrlib (image/encode/segenc.c),
// Copyright (c) Microsoft Corporation, BSD-2-Clause; see third-party/jxrlib/LICENSE.
namespace System.Windows.Media.Imaging;

/// <summary>Writes the JPEG XR DC, lowpass and highpass entropy codes of a macroblock.</summary>
internal sealed partial class JpegXrEncoderPlane
{
    /// <summary>The code of the joint YUV DC significance.</summary>
    private const int DcJointCode = 2;

    /// <summary>The code of the luma DC levels.</summary>
    private const int DcLumaCode = 3;

    /// <summary>The code of the chroma DC levels.</summary>
    private const int DcChromaCode = 4;

    /// <summary>The first code of the lowpass band.</summary>
    private const int LowpassCodes = JpegXrCodingContext.DcCodes;

    /// <summary>The first code of the highpass band.</summary>
    private const int HighpassCodes = JpegXrCodingContext.DcCodes + JpegXrCodingContext.BandCodes;

    /// <summary>The offset of the level codes inside a band.</summary>
    private const int LevelCodes = 6;

    /// <summary>The offset of the chroma first-symbol code inside a band.</summary>
    private const int ChromaFirstCode = 3;

    /// <summary>The symbol of a level of sixteen or more.</summary>
    private const int LargeLevelSymbol = 6;

    /// <summary>The smallest level coded with the escape symbol.</summary>
    private const int LargeLevel = 16;

    /// <summary>The number of bits of the escape length field.</summary>
    private const int EscapeLengthBits = 4;

    /// <summary>The escape length field value that announces a longer length.</summary>
    private const int EscapeLengthMarker = 15;

    /// <summary>The first fixed length that needs the escape length marker.</summary>
    private const int EscapeLength = 19;

    /// <summary>The first fixed length that needs the second escape.</summary>
    private const int SecondEscapeLength = 22;

    /// <summary>The second escape value.</summary>
    private const int SecondEscape = 3;

    /// <summary>The number of bits of the second escape length.</summary>
    private const int SecondEscapeBits = 3;

    /// <summary>The smallest fixed length of a large level.</summary>
    private const int LargeLevelBits = 4;

    /// <summary>The shift that finds the leading bit of a large level.</summary>
    private const int LargeLevelShift = 5;

    /// <summary>The largest run with a fixed-length code.</summary>
    private const int ShortRunLimit = 5;

    /// <summary>The number of run symbols of each run bin.</summary>
    private const int RunSymbols = 5;

    /// <summary>The number of run index entries of each run bin.</summary>
    private const int RunBinLength = 14;

    /// <summary>The last coefficient location of a block.</summary>
    private const int LastLocation = 15;

    /// <summary>The first lowpass coefficient location of a 4:2:0 chroma block.</summary>
    private const int Chroma420Location = 10;

    /// <summary>The first lowpass coefficient location of a 4:2:2 chroma block.</summary>
    private const int Chroma422Location = 2;

    /// <summary>The number of interleaved 4:2:0 chroma lowpass coefficients.</summary>
    private const int Chroma420Pairs = 6;

    /// <summary>The number of interleaved 4:2:2 chroma lowpass coefficients.</summary>
    private const int Chroma422Pairs = 14;

    /// <summary>The number of lowpass coefficients of a 4:2:0 chroma macroblock.</summary>
    private const int Chroma420Coefficients = 4;

    /// <summary>The number of lowpass coefficients of a 4:2:2 chroma macroblock.</summary>
    private const int Chroma422Coefficients = 8;

    /// <summary>The bound of the lowpass pattern counters.</summary>
    private const int CountLimit = 7;

    /// <summary>The floor of the lowpass pattern counters.</summary>
    private const int CountFloor = -8;

    /// <summary>The penalty of a lowpass pattern counter on a match.</summary>
    private const int CountPenalty = 4;

    /// <summary>The number of 4x4 blocks of a quarter macroblock.</summary>
    private const int QuarterBlocks = 4;

    /// <summary>The number of blocks of a 4:2:0 macroblock, counting each chroma channel as one.</summary>
    private const int Blocks420 = 6;

    /// <summary>The number of blocks of a 4:2:2 macroblock, counting each chroma pair as one.</summary>
    private const int Blocks422 = 8;

    /// <summary>The first bit of the U pattern in the joint pattern.</summary>
    private const int ShiftU = 16;

    /// <summary>The first bit of the V pattern in a 4:2:0 joint pattern.</summary>
    private const int Shift420V = 20;

    /// <summary>The first bit of the V pattern in a 4:2:2 joint pattern.</summary>
    private const int Shift422V = 24;

    /// <summary>The flag of a quarter with coded blocks in the quarter pattern.</summary>
    private const int QuarterFlag = 0x10;

    /// <summary>The symbol of the pattern code that announces chroma blocks.</summary>
    private const int ChromaSymbol = 6;

    /// <summary>The symbol of the pattern code that escapes a large block count.</summary>
    private const int EscapeSymbol = 8;

    /// <summary>The number of levels from minus one to one, less one; a level whose offset by one is above it has a magnitude above one.</summary>
    private const uint SmallLevelRange = 2;

    /// <summary>The symbol index of a level-one coefficient in the level table.</summary>
    private static readonly int[] LevelIndex = [0, 1, 2, 2, 3, 3, 3, 3, 4, 4, 4, 4, 5, 5, 5, 5];

    /// <summary>The fixed-length bits of each level symbol.</summary>
    private static readonly int[] LevelFixedBits = [0, 0, 1, 2, 2, 2];

    /// <summary>The run symbol of each run and run bin.</summary>
    private static readonly int[] RunIndex =
    [
        0, 1, 2, 2, 3, 3, 4, 4, 4, 4, 4, 4, 4, 4,
        0, 1, 2, 2, 3, 3, 4, 4, 4, 4, 0, 0, 0, 0,
        0, 1, 2, 3, 4, 4,
    ];

    /// <summary>The run bin of each largest run.</summary>
    private static readonly int[] RunBin = [-1, -1, -1, -1, 2, 2, 2, 1, 1, 1, 1, 0, 0, 0, 0];

    /// <summary>The fixed-length bits of each run symbol and bin.</summary>
    private static readonly int[] RunFixedBits = [0, 0, 1, 1, 3, 0, 0, 1, 1, 2, 0, 0, 0, 0, 1];

    /// <summary>The code lengths of the short runs.</summary>
    private static readonly int[] ShortRunLengths = [3, 3, 2, 1];

    /// <summary>The codes of the symbols at the last location but one.</summary>
    private static readonly int[] LastIndexCodes = [0, 6, 2, 7];

    /// <summary>The code lengths of the symbols at the last location but one.</summary>
    private static readonly int[] LastIndexLengths = [1, 3, 2, 3];

    /// <summary>The lowpass positions of the interleaved chroma coefficients.</summary>
    private static readonly int[] ChromaRemap = [4, 1, 2, 3, 5, 6, 7];

    /// <summary>The fixed-length bits of the quarter pattern for each pattern.</summary>
    private static readonly int[] PatternLengths = [0, 2, 2, 2, 2, 2, 3, 2, 2, 3, 3, 2, 3, 2, 2, 0];

    /// <summary>The fixed-length codes of the quarter pattern for each pattern.</summary>
    private static readonly int[] PatternCodes = [0, 0, 1, 0, 2, 1, 4, 3, 3, 5, 6, 2, 7, 1, 0, 0];

    /// <summary>The block-count class of each four-block pattern.</summary>
    private static readonly int[] BlockClass = [0, 1, 1, 2, 1, 3, 3, 4, 1, 3, 3, 4, 2, 4, 4, 5];

    /// <summary>The fixed-length bits of each four-block pattern.</summary>
    private static readonly int[] BlockFixedLengths = [0, 2, 2, 1, 2, 2, 2, 2, 2, 2, 2, 2, 1, 2, 2, 0];

    /// <summary>The fixed-length codes of each four-block pattern.</summary>
    private static readonly int[] BlockFixedCodes = [0, 0, 1, 0, 2, 0, 1, 0, 3, 2, 3, 1, 1, 2, 3, 0];

    /// <summary>The position of each highpass coefficient in coding order.</summary>
    private static readonly int[] TransformOrder = [0, 5, 1, 6, 10, 12, 8, 14, 2, 4, 3, 7, 9, 13, 11, 15];

    /// <summary>Writes a level of at least one.</summary>
    /// <param name="level">The level, at least one.</param>
    /// <param name="code">The adaptive code.</param>
    /// <param name="writer">The stream.</param>
    private static void WriteSignificantLevel(int level, JpegXrAdaptiveHuffman code, JpegXrBitWriter writer)
    {
        level--;
        if (level < LargeLevel)
        {
            var index = LevelIndex[level];
            code.Update(index);
            writer.Write(code.Code(index), code.CodeLength(index));
            writer.Write(level, LevelFixedBits[index]);
            return;
        }

        var fixedBits = LargeLevelBits;
        for (var i = level >> LargeLevelShift; i != 0; i >>= 1)
        {
            fixedBits++;
        }

        code.Update(LargeLevelSymbol);
        writer.Write(code.Code(LargeLevelSymbol), code.CodeLength(LargeLevelSymbol));
        if (fixedBits < EscapeLength)
        {
            writer.Write(fixedBits - LargeLevelBits, EscapeLengthBits);
        }
        else
        {
            writer.Write(EscapeLengthMarker, EscapeLengthBits);
            if (fixedBits < SecondEscapeLength)
            {
                writer.Write(fixedBits - EscapeLength, Number2);
            }
            else
            {
                writer.Write(SecondEscape, Number2);
                writer.Write(fixedBits - SecondEscapeLength, SecondEscapeBits);
            }
        }

        writer.Write(level, fixedBits);
    }

    /// <summary>Writes a run before a significant coefficient.</summary>
    /// <param name="run">The run.</param>
    /// <param name="maximum">The largest possible run.</param>
    /// <param name="code">The run code.</param>
    /// <param name="writer">The stream.</param>
    private static void WriteRun(int run, int maximum, JpegXrAdaptiveHuffman code, JpegXrBitWriter writer)
    {
        if (maximum < ShortRunLimit)
        {
            if (maximum > 1)
            {
                writer.Write(maximum != run ? 1 : 0, ShortRunLengths[maximum - run] - (QuarterBlocks - maximum));
            }

            return;
        }

        var bin = RunBin[maximum];
        var index = RunIndex[run + (bin * RunBinLength) - 1];
        writer.Write(code.Code(index), code.CodeLength(index));
        writer.Write(run + 1, RunFixedBits[index + (bin * RunSymbols)]);
    }

    /// <summary>Writes the run and level pairs of a block.</summary>
    /// <param name="coder">The codes and the stream.</param>
    /// <param name="pairs">The run and level pairs.</param>
    /// <param name="count">The number of pairs.</param>
    /// <param name="location">The location of the first coefficient.</param>
    private static void WriteBlock(in JpegXrBlockCoder coder, ReadOnlySpan<int> pairs, int count, int location)
    {
        var srn = NextRunState(pairs, 0, count);
        var context = WriteFirstPair(coder, pairs, srn, location);
        location += pairs[0] + 1;
        for (var k = 1; k < count; k++)
        {
            if (srn == Number2)
            {
                WriteRun(pairs[k * Number2], LastLocation - location, coder.Codes[0], coder.Writer);
            }

            location += pairs[k * Number2] + 1;
            srn = NextRunState(pairs, k, count);
            var level = pairs[(k * Number2) + 1];
            var sl = LargeFlag(level);
            WriteIndex(coder, location, context, (srn * Number2) + sl, level < 0 ? 1 : 0);
            context &= srn;
            if (sl != 0)
            {
                WriteSignificantLevel(Math.Abs(level) - 1, coder.Codes[LevelCodes + coder.Offset + context], coder.Writer);
            }
        }
    }

    /// <summary>Writes the first run and level pair of a block.</summary>
    /// <param name="coder">The codes and the stream.</param>
    /// <param name="pairs">The run and level pairs.</param>
    /// <param name="srn">The run state after the first pair.</param>
    /// <param name="location">The location of the first coefficient.</param>
    /// <returns>The context of the next pair.</returns>
    private static int WriteFirstPair(in JpegXrBlockCoder coder, ReadOnlySpan<int> pairs, int srn, int location)
    {
        var writer = coder.Writer;
        var level = pairs[1];
        var sr = pairs[0] == 0 ? 1 : 0;
        var sl = LargeFlag(level);
        var index = (srn * Number4) + (sl * Number2) + sr;
        var first = coder.Codes[coder.Offset + (coder.Chroma ? ChromaFirstCode : 0)];
        first.UpdateBoth(index);
        writer.Write((first.Code(index) * Number2) + (level < 0 ? 1 : 0), first.CodeLength(index) + 1);
        var context = sr & srn;
        if (sl != 0)
        {
            WriteSignificantLevel(Math.Abs(level) - 1, coder.Codes[LevelCodes + coder.Offset + context], writer);
        }

        if (sr == 0)
        {
            WriteRun(pairs[0], LastLocation - location, coder.Codes[0], writer);
        }

        return context;
    }

    /// <summary>Returns one when a level's magnitude is above one.</summary>
    /// <param name="level">The level.</param>
    /// <returns>One or zero.</returns>
    private static int LargeFlag(int level) => (uint)(level + 1) > SmallLevelRange ? 1 : 0;

    /// <summary>Returns the run state after a pair: zero for the last pair, two before a nonzero run, one otherwise.</summary>
    /// <param name="pairs">The run and level pairs.</param>
    /// <param name="k">The pair.</param>
    /// <param name="count">The number of pairs.</param>
    /// <returns>The run state.</returns>
    private static int NextRunState(ReadOnlySpan<int> pairs, int k, int count)
    {
        if (k == count - 1)
        {
            return 0;
        }

        return pairs[(k * Number2) + Number2] > 0 ? Number2 : 1;
    }

    /// <summary>Writes the symbol of a coefficient after the first.</summary>
    /// <param name="coder">The codes and the stream.</param>
    /// <param name="location">The location of the coefficient.</param>
    /// <param name="context">The context.</param>
    /// <param name="index">The symbol.</param>
    /// <param name="sign">The sign bit.</param>
    private static void WriteIndex(in JpegXrBlockCoder coder, int location, int context, int index, int sign)
    {
        var writer = coder.Writer;
        if (location < LastLocation)
        {
            var code = coder.Codes[coder.Offset + context + 1 + (coder.Chroma ? ChromaFirstCode : 0)];
            code.UpdateBoth(index);
            writer.Write((code.Code(index) * Number2) + sign, code.CodeLength(index) + 1);
        }
        else if (location == LastLocation)
        {
            writer.Write((LastIndexCodes[index] * Number2) + sign, LastIndexLengths[index] + 1);
        }
        else
        {
            writer.Write((index * Number2) + sign, Number2);
        }
    }

    /// <summary>Scans a 4x4 block in the adaptive order into run and level pairs and flexible-bit residuals.</summary>
    /// <param name="coefficients">The block's coefficients.</param>
    /// <param name="residuals">The residual of each position.</param>
    /// <param name="scan">The adaptive scan order.</param>
    /// <param name="totals">The adaptive scan totals.</param>
    /// <param name="modelBits">The number of flexible bits.</param>
    /// <param name="pairs">The run and level pairs.</param>
    /// <returns>The number of pairs.</returns>
    private static int AdaptiveScan(ReadOnlySpan<int> coefficients, Span<int> residuals, int[] scan, int[] totals, int modelBits, Span<int> pairs)
    {
        var threshold = (1 << modelBits) - 1;
        var range = (uint)((threshold * Number2) + 1);
        var run = 0;
        var count = 0;
        for (var k = 1; k < BlockLength; k++)
        {
            var position = scan[k];
            var level = coefficients[position];
            var magnitude = Math.Abs(level);
            if ((uint)(level + threshold) < range)
            {
                run++;
                residuals[position] = level == 0 ? 0 : (magnitude * Number4) + (level < 0 ? Number2 : 0) + 1;
                continue;
            }

            residuals[position] = (magnitude & threshold) * Number2;
            totals[k]++;
            if (k > 1 && totals[k] > totals[k - 1])
            {
                (scan[k], scan[k - 1]) = (scan[k - 1], scan[k]);
                (totals[k], totals[k - 1]) = (totals[k - 1], totals[k]);
            }

            var quotient = magnitude >> modelBits;
            pairs[count * Number2] = run;
            pairs[(count * Number2) + 1] = level < 0 ? -quotient : quotient;
            count++;
            run = 0;
        }

        return count;
    }

    /// <summary>Writes a flexible-bit residual.</summary>
    /// <param name="writer">The stream.</param>
    /// <param name="residual">The residual.</param>
    /// <param name="modelBits">The number of flexible bits.</param>
    private static void WriteResidual(JpegXrBitWriter writer, int residual, int modelBits) =>
        writer.Write(residual >> 1, modelBits + (residual & 1));

    /// <summary>Writes a lowpass coded channel pattern with the variable-length code.</summary>
    /// <param name="writer">The stream.</param>
    /// <param name="value">The pattern, inverted when full patterns are more likely.</param>
    /// <param name="full">The number of coded lowpass channels.</param>
    /// <param name="maximum">The largest pattern code.</param>
    private static void WriteLowpassPatternCode(JpegXrBitWriter writer, int value, int full, int maximum)
    {
        if (value == 0)
        {
            writer.Write(0, 1);
        }
        else if (value == 1)
        {
            writer.Write((full + 1) & 0x6, full);
        }
        else
        {
            writer.Write(value + maximum + 1, full + 1);
        }
    }

    /// <summary>Updates the counters that choose the lowpass pattern code.</summary>
    /// <param name="context">The coding context.</param>
    /// <param name="cbp">The pattern.</param>
    /// <param name="maximum">The full pattern.</param>
    private static void UpdateLowpassCounts(JpegXrCodingContext context, int cbp, int maximum)
    {
        var countMax = context.CbpCountMax + 1 - (cbp == maximum ? CountPenalty : 0);
        var countZero = context.CbpCountZero + 1 - (cbp == 0 ? CountPenalty : 0);
        context.CbpCountMax = Math.Clamp(countMax, CountFloor, CountLimit);
        context.CbpCountZero = Math.Clamp(countZero, CountFloor, CountLimit);
    }

    /// <summary>Writes the flexible bits and the sign of a DC.</summary>
    /// <param name="writer">The stream.</param>
    /// <param name="dc">The DC.</param>
    /// <param name="modelBits">The number of flexible bits.</param>
    private static void WriteDcRemainder(JpegXrBitWriter writer, int dc, int modelBits)
    {
        writer.Write(Math.Abs(dc), modelBits);
        if (dc != 0)
        {
            writer.WriteBit(dc < 0);
        }
    }

    /// <summary>Quantizes, predicts and writes the DC band of the macroblock.</summary>
    /// <param name="context">The coding context.</param>
    private void EncodeDc(JpegXrCodingContext context)
    {
        var writer = _streams.Writer(_tileColumn, JpegXrEncoderStreams.DcBand);
        QuantizeMacroblock();
        PredictMacroblock();
        var format = _settings.ColorFormat;
        Span<int> means = stackalloc int[2];
        if (format is JpegXrColorFormat.YOnly or JpegXrColorFormat.Cmyk or JpegXrColorFormat.NComponent)
        {
            WriteDcChannels(context, writer, means);
        }
        else
        {
            WriteDcYuv(context, writer, means);
        }

        context.ModelDc.Update(format, _settings.Channels, means[0], means[1]);
        if (_resetContext && _settings.Subband == JpegXrSubband.DcOnly)
        {
            context.Codes[DcJointCode].Adapt();
            context.Codes[DcLumaCode].Adapt();
            context.Codes[DcChromaCode].Adapt();
        }
    }

    /// <summary>Writes the DC of each channel separately.</summary>
    /// <param name="context">The coding context.</param>
    /// <param name="writer">The stream.</param>
    /// <param name="means">The luma and chroma significance counts.</param>
    private void WriteDcChannels(JpegXrCodingContext context, JpegXrBitWriter writer, Span<int> means)
    {
        var modelBits = context.ModelDc.Bits[0];
        var channels = _settings.Channels;
        for (var j = 0; j < channels; j++)
        {
            var dc = _blockDc[j * BlockLength];
            var magnitude = Math.Abs(dc);
            var quotient = magnitude >> modelBits;
            writer.WriteBit(quotient != 0);
            if (quotient != 0)
            {
                WriteSignificantLevel(quotient, context.Codes[DcLumaCode], writer);
                means[j == 0 ? 0 : 1]++;
            }

            WriteDcRemainder(writer, dc, modelBits);
            modelBits = context.ModelDc.Bits[1];
        }
    }

    /// <summary>Writes the joint DC of the luma and two chroma channels.</summary>
    /// <param name="context">The coding context.</param>
    /// <param name="writer">The stream.</param>
    /// <param name="means">The luma and chroma significance counts.</param>
    private void WriteDcYuv(JpegXrCodingContext context, JpegXrBitWriter writer, Span<int> means)
    {
        var lumaBits = context.ModelDc.Bits[0];
        var chromaBits = context.ModelDc.Bits[1];
        var y = _blockDc[0];
        var u = _blockDc[BlockLength];
        var v = _blockDc[BlockLength * Number2];
        var qy = Math.Abs(y) >> lumaBits;
        var qu = Math.Abs(u) >> chromaBits;
        var qv = Math.Abs(v) >> chromaBits;
        var index = (qy != 0 ? Number4 : 0) + (qu != 0 ? Number2 : 0) + (qv != 0 ? 1 : 0);
        var joint = context.Codes[DcJointCode];
        writer.Write(joint.Code(index), joint.CodeLength(index));
        if (qy != 0)
        {
            WriteSignificantLevel(qy, context.Codes[DcLumaCode], writer);
            means[0]++;
        }

        WriteDcRemainder(writer, y, lumaBits);
        if (qu != 0)
        {
            WriteSignificantLevel(qu, context.Codes[DcChromaCode], writer);
            means[1]++;
        }

        WriteDcRemainder(writer, u, chromaBits);
        if (qv != 0)
        {
            WriteSignificantLevel(qv, context.Codes[DcChromaCode], writer);
            means[1]++;
        }

        WriteDcRemainder(writer, v, chromaBits);
    }

    /// <summary>Writes the lowpass band of the macroblock.</summary>
    /// <param name="context">The coding context.</param>
    private void EncodeLowpass(JpegXrCodingContext context)
    {
        var writer = _streams.Writer(_tileColumn, JpegXrEncoderStreams.LowpassBand);
        if (_resetTotals)
        {
            JpegXrPlane.ResetTotals(context.TotalLowpass);
        }

        var format = _settings.ColorFormat;
        var subsampled = _settings.Subsampled;
        var full = subsampled ? 1 : _settings.Channels;
        var modelBits = context.ModelLp.Bits[0];
        for (var ch = 0; ch < full; ch++)
        {
            _nonzero[ch] = AdaptiveScan(
                _blockDc.AsSpan(ch * BlockLength, BlockLength),
                _residuals.AsSpan(ch * BlockLength, BlockLength),
                context.ScanLowpass,
                context.TotalLowpass,
                modelBits,
                _runLevels.AsSpan(ch * Number2 * BlockLength, Number2 * BlockLength));
            modelBits = context.ModelLp.Bits[1];
        }

        if (subsampled)
        {
            ScanChromaLowpass(context.ModelLp.Bits[1], format == JpegXrColorFormat.Yuv420);
            full = Number2;
        }

        WriteLowpassPattern(context, writer, full);
        Span<int> means = stackalloc int[2];
        WriteLowpassBlocks(context, writer, full, means);
        context.ModelLp.Update(format, _settings.Channels, means[0], means[1]);
        if (_resetContext)
        {
            context.AdaptLowpass();
        }
    }

    /// <summary>Interleaves the U and V lowpass coefficients of a subsampled macroblock into run and level pairs.</summary>
    /// <param name="modelBits">The number of chroma flexible bits.</param>
    /// <param name="yuv420">Whether the format is 4:2:0.</param>
    private void ScanChromaLowpass(int modelBits, bool yuv420)
    {
        var remap = yuv420 ? 1 : 0;
        var count = yuv420 ? Chroma420Pairs : Chroma422Pairs;
        var pairs = _runLevels.AsSpan(Number2 * BlockLength, Number2 * BlockLength);
        var run = 0;
        var coefficients = 0;
        for (var k = 0; k < count; k++)
        {
            var index = ChromaRemap[remap + (k >> 1)];
            var dc = _blockDc[(((k & 1) + 1) * BlockLength) + index];
            var magnitude = Math.Abs(dc) >> modelBits;
            _chromaMagnitudes[((k & 1) * BlockLength) + index] = magnitude;
            if (magnitude == 0)
            {
                run++;
                continue;
            }

            pairs[coefficients * Number2] = run;
            pairs[(coefficients * Number2) + 1] = dc < 0 ? -magnitude : magnitude;
            coefficients++;
            run = 0;
        }

        _nonzero[1] = coefficients;
    }

    /// <summary>Writes which channels have lowpass coefficients.</summary>
    /// <param name="context">The coding context.</param>
    /// <param name="writer">The stream.</param>
    /// <param name="full">The number of coded lowpass channels.</param>
    private void WriteLowpassPattern(JpegXrCodingContext context, JpegXrBitWriter writer, int full)
    {
        if (_settings.ColorFormat is not (JpegXrColorFormat.Yuv420 or JpegXrColorFormat.Yuv422 or JpegXrColorFormat.Yuv444))
        {
            var channels = _settings.Channels;
            for (var ch = 0; ch < channels; ch++)
            {
                writer.WriteBit(_nonzero[ch] > 0);
            }

            return;
        }

        var maximum = (full * Number4) - Number5;
        var cbp = LowpassPattern(full);
        var countMax = context.CbpCountMax;
        var countZero = context.CbpCountZero;
        if (countZero <= 0 || countMax < 0)
        {
            WriteLowpassPatternCode(writer, countMax < countZero ? maximum - cbp : cbp, full, maximum);
        }
        else
        {
            writer.Write(cbp, full);
        }

        UpdateLowpassCounts(context, cbp, maximum);
    }

    /// <summary>Returns the lowpass coded channel pattern of a YUV macroblock.</summary>
    /// <param name="full">The number of coded lowpass channels.</param>
    /// <returns>One bit per channel.</returns>
    private int LowpassPattern(int full)
    {
        var cbp = _nonzero[0] > 0 ? 1 : 0;
        if (_nonzero[1] > 0)
        {
            cbp += Number2;
        }

        if (full == Number3 && _nonzero[2] > 0)
        {
            cbp += Number4;
        }

        return cbp;
    }

    /// <summary>Writes the lowpass run and level pairs and the flexible bits of each coded channel.</summary>
    /// <param name="context">The coding context.</param>
    /// <param name="writer">The stream.</param>
    /// <param name="full">The number of coded lowpass channels.</param>
    /// <param name="means">The luma and chroma coefficient counts.</param>
    private void WriteLowpassBlocks(JpegXrCodingContext context, JpegXrBitWriter writer, int full, Span<int> means)
    {
        var modelBits = context.ModelLp.Bits[0];
        for (var ch = 0; ch < full; ch++)
        {
            var count = _nonzero[ch];
            if (count != 0)
            {
                means[ch == 0 ? 0 : 1] += count;
                WriteBlock(new(context.Codes, LowpassCodes, ch > 0, writer), _runLevels.AsSpan(ch * Number2 * BlockLength, Number2 * BlockLength), count, LowpassLocation(ch));
            }

            if (modelBits != 0)
            {
                WriteLowpassBits(writer, ch, modelBits);
            }

            modelBits = context.ModelLp.Bits[1];
        }
    }

    /// <summary>Returns the location of the first lowpass coefficient of a channel.</summary>
    /// <param name="ch">The channel.</param>
    /// <returns>The location.</returns>
    private int LowpassLocation(int ch) => ch != 1 ? 1 : _settings.ColorFormat switch
    {
        JpegXrColorFormat.Yuv420 => Chroma420Location,
        JpegXrColorFormat.Yuv422 => Chroma422Location,
        _ => 1,
    };

    /// <summary>Writes the lowpass flexible bits of a channel.</summary>
    /// <param name="writer">The stream.</param>
    /// <param name="ch">The channel.</param>
    /// <param name="modelBits">The number of flexible bits.</param>
    private void WriteLowpassBits(JpegXrBitWriter writer, int ch, int modelBits)
    {
        if (_settings.Subsampled && ch != 0)
        {
            WriteChromaLowpassBits(writer, modelBits, _settings.ColorFormat == JpegXrColorFormat.Yuv420);
            return;
        }

        var residuals = _residuals.AsSpan(ch * BlockLength, BlockLength);
        for (var k = 1; k < BlockLength; k++)
        {
            WriteResidual(writer, residuals[k], modelBits);
        }
    }

    /// <summary>Writes the flexible bits of the interleaved subsampled chroma lowpass coefficients.</summary>
    /// <param name="writer">The stream.</param>
    /// <param name="modelBits">The number of flexible bits.</param>
    /// <param name="yuv420">Whether the format is 4:2:0.</param>
    private void WriteChromaLowpassBits(JpegXrBitWriter writer, int modelBits, bool yuv420)
    {
        var count = yuv420 ? Chroma420Coefficients : Chroma422Coefficients;
        for (var k = 1; k < count; k++)
        {
            for (var c = 0; c < Number2; c++)
            {
                var dc = _blockDc[((c + 1) * BlockLength) + k];
                writer.Write(Math.Abs(dc), modelBits);
                if (_chromaMagnitudes[(c * BlockLength) + k] == 0 && dc != 0)
                {
                    writer.WriteBit(dc < 0);
                }
            }
        }
    }

    /// <summary>Writes the highpass band and its flexible bits.</summary>
    /// <param name="context">The coding context.</param>
    private void EncodeHighpass(JpegXrCodingContext context)
    {
        if (_resetTotals)
        {
            JpegXrPlane.ResetTotals(context.TotalHorizontal);
            JpegXrPlane.ResetTotals(context.TotalVertical);
        }

        PredictCbp(context);
        WritePattern(context, _streams.Writer(_tileColumn, JpegXrEncoderStreams.HighpassBand));
        WriteCoefficients(context);
        if (_resetContext)
        {
            context.AdaptHighpass();
        }
    }
}

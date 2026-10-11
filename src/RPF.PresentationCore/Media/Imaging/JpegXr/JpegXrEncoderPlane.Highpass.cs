// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Ported from jxrlib (image/encode/segenc.c),
// Copyright (c) Microsoft Corporation, BSD-2-Clause; see third-party/jxrlib/LICENSE.
namespace System.Windows.Media.Imaging;

/// <summary>Writes the JPEG XR coded block patterns and highpass coefficients of a macroblock.</summary>
internal sealed partial class JpegXrEncoderPlane
{
    /// <summary>The code of the full-resolution chroma block patterns.</summary>
    private const int ChromaPatternCode = 1;

    /// <summary>Interleaves the 4:2:0 chroma pattern bits after each luma quarter.</summary>
    /// <param name="y">The luma pattern.</param>
    /// <param name="u">The U pattern.</param>
    /// <param name="v">The V pattern.</param>
    /// <returns>The joint pattern of six bits per quarter.</returns>
    private static int Pack420(int y, int u, int v) =>
        (y & 0xf) + ((u & 1) << 4) + ((v & 1) << 5)
        + ((y & 0x00f0) << 2) + ((u & Number2) << 9) + ((v & Number2) << 10)
        + ((y & 0x0f00) << 4) + ((u & Number4) << 14) + ((v & Number4) << 15)
        + ((y & 0xf000) << 6) + ((u & Number8) << 19) + ((v & Number8) << 20);

    /// <summary>Interleaves the 4:2:2 chroma pattern bits after each luma quarter.</summary>
    /// <param name="y">The luma pattern.</param>
    /// <param name="u">The U pattern.</param>
    /// <param name="v">The V pattern.</param>
    /// <returns>The joint pattern of eight bits per quarter.</returns>
    private static int Pack422(int y, int u, int v) =>
        (y & 0xf) + ((u & 1) << 4) + ((u & Number4) << 3) + ((v & 1) << 6) + ((v & Number4) << 5)
        + ((y & 0x00f0) << 4) + ((u & Number2) << 11) + ((u & Number8) << 10) + ((v & Number2) << 13) + ((v & Number8) << 12)
        + ((y & 0x0f00) << 8) + ((u & Number16) << 16) + ((u & Number64) << 15) + ((v & Number16) << 18) + ((v & Number64) << 17)
        + ((y & 0xf000) << 12) + ((u & Number32) << 23) + ((u & Number128) << 22) + ((v & Number32) << 25) + ((v & Number128) << 24);

    /// <summary>Writes a nonzero two-bit chroma pattern; writes nothing for zero.</summary>
    /// <param name="writer">The stream.</param>
    /// <param name="flags">The pattern, from zero to three.</param>
    private static void WriteChromaFlags(JpegXrBitWriter writer, int flags)
    {
        if (flags == 1)
        {
            writer.Write(1, 1);
        }
        else if (flags != 0)
        {
            writer.Write(Number3 - flags, Number2);
        }
    }

    /// <summary>Writes the block pattern of one 4:4:4 chroma quarter; writes nothing for an empty quarter.</summary>
    /// <param name="code">The chroma pattern code.</param>
    /// <param name="writer">The stream.</param>
    /// <param name="pattern">The quarter's pattern.</param>
    private static void WriteChromaQuarter(JpegXrAdaptiveHuffman code, JpegXrBitWriter writer, int pattern)
    {
        if (pattern == 0)
        {
            return;
        }

        var count = Numerics.BitOperations.PopCount((uint)pattern) - 1;
        writer.Write(code.Code(count), code.CodeLength(count));
        if (PatternLengths[pattern] != 0)
        {
            writer.Write(PatternCodes[pattern], PatternLengths[pattern]);
        }
    }

    /// <summary>Writes the flexible bits of a block without significant coefficients.</summary>
    /// <param name="writer">The flexible-bit stream.</param>
    /// <param name="coefficients">The block's coefficients.</param>
    /// <param name="flex">The number of flexible bits; zero writes nothing.</param>
    private static void WriteUncodedBlock(JpegXrBitWriter writer, ReadOnlySpan<int> coefficients, int flex)
    {
        if (flex == 0)
        {
            return;
        }

        var mask = (1 << flex) - 1;
        for (var k = 1; k < BlockLength; k++)
        {
            var data = coefficients[TransformOrder[k]];
            var magnitude = Math.Abs(data);
            var word = magnitude & mask;
            var length = flex;
            if (magnitude != 0)
            {
                word = (word * Number2) + (data < 0 ? 1 : 0);
                length++;
            }

            writer.Write(word, length);
        }
    }

    /// <summary>Returns the pattern symbol of a quarter with chroma blocks.</summary>
    /// <param name="blockClass">The class of the quarter's luma pattern.</param>
    /// <returns>The symbol.</returns>
    private static int ChromaSymbolOf(int blockClass) => blockClass > Number2 ? EscapeSymbol : blockClass + ChromaSymbol - 1;

    /// <summary>Writes the class of a luma pattern that the escape symbol coded.</summary>
    /// <param name="writer">The stream.</param>
    /// <param name="blockClass">The class.</param>
    private static void WriteBlockClassEscape(JpegXrBitWriter writer, int blockClass)
    {
        if (blockClass == Number3)
        {
            writer.Write(1, 1);
        }
        else
        {
            writer.Write(Number5 - blockClass, Number2);
        }
    }

    /// <summary>Writes the coded block pattern of each coded plane.</summary>
    /// <param name="context">The coding context.</param>
    /// <param name="writer">The stream.</param>
    private void WritePattern(JpegXrCodingContext context, JpegXrBitWriter writer)
    {
        var format = _settings.ColorFormat;
        var planes = format is JpegXrColorFormat.NComponent or JpegXrColorFormat.Cmyk ? _settings.Channels : 1;
        var u = _diffCbp[1];
        var v = _diffCbp[2];
        for (var i = 0; i < planes; i++)
        {
            var y = format switch
            {
                JpegXrColorFormat.Yuv420 => Pack420(_diffCbp[i], u, v),
                JpegXrColorFormat.Yuv422 => Pack422(_diffCbp[i], u, v),
                _ => _diffCbp[i],
            };
            WriteQuarterPattern(context, writer, format == JpegXrColorFormat.Yuv444 ? y | u | v : y);
            WriteQuarters(context, writer, y, u, v);
        }
    }

    /// <summary>Writes which quarters of the macroblock have coded blocks.</summary>
    /// <param name="context">The coding context.</param>
    /// <param name="writer">The stream.</param>
    /// <param name="joint">The joint pattern.</param>
    private void WriteQuarterPattern(JpegXrCodingContext context, JpegXrBitWriter writer, int joint)
    {
        var (mask, shift) = QuarterMask();
        var pattern = 0;
        for (var block = 0; block < QuarterBlocks; block++)
        {
            pattern |= (joint & mask) != 0 ? QuarterFlag : 0;
            joint >>= shift;
            pattern >>= 1;
        }

        var code = context.CbpY1;
        var count = Numerics.BitOperations.PopCount((uint)pattern);
        writer.Write(code.Code(count), code.CodeLength(count));
        code.Update(count);
        if (PatternLengths[pattern] != 0)
        {
            writer.Write(PatternCodes[pattern], PatternLengths[pattern]);
        }
    }

    /// <summary>Returns the mask and the width of one quarter of the joint pattern.</summary>
    /// <returns>The mask and the number of bits.</returns>
    private (int Mask, int Shift) QuarterMask() => _settings.ColorFormat switch
    {
        JpegXrColorFormat.Yuv422 => (0xff, Number8),
        JpegXrColorFormat.Yuv420 => (0x3f, Blocks420),
        _ => (0xf, Number4),
    };

    /// <summary>Writes the block pattern of each quarter of the macroblock.</summary>
    /// <param name="context">The coding context.</param>
    /// <param name="writer">The stream.</param>
    /// <param name="joint">The joint pattern.</param>
    /// <param name="u">The U pattern of a 4:4:4 macroblock.</param>
    /// <param name="v">The V pattern of a 4:4:4 macroblock.</param>
    private void WriteQuarters(JpegXrCodingContext context, JpegXrBitWriter writer, int joint, int u, int v)
    {
        var yuv444 = _settings.ColorFormat == JpegXrColorFormat.Yuv444;
        var (mask, shift) = QuarterMask();
        for (var block = 0; block < QuarterBlocks; block++)
        {
            var code = joint & mask;
            joint >>= shift;
            var codeU = 0;
            var codeV = 0;
            if (yuv444)
            {
                codeU = u & 0xf;
                codeV = v & 0xf;
                code |= (codeU != 0 ? 1 : 0) << 4;
                code |= (codeV != 0 ? 1 : 0) << 5;
                u >>= 4;
                v >>= 4;
            }

            if (code != 0)
            {
                WriteQuarter(context, writer, code, codeU, codeV);
            }
        }
    }

    /// <summary>Writes the block pattern of one quarter.</summary>
    /// <param name="context">The coding context.</param>
    /// <param name="writer">The stream.</param>
    /// <param name="code">The quarter's luma pattern with the chroma flags above it.</param>
    /// <param name="codeU">The U pattern of a 4:4:4 quarter.</param>
    /// <param name="codeV">The V pattern of a 4:4:4 quarter.</param>
    private void WriteQuarter(JpegXrCodingContext context, JpegXrBitWriter writer, int code, int codeU, int codeV)
    {
        var chroma = code >> 4;
        code &= 0xf;
        if (_settings.ColorFormat == JpegXrColorFormat.Yuv422)
        {
            codeU = chroma & Number3;
            codeV = (chroma >> 2) & Number3;
            chroma = (codeU == 0 ? 0 : 1) + (codeV != 0 ? Number2 : 0);
        }

        var blockClass = BlockClass[code];
        var value = chroma != 0 ? ChromaSymbolOf(blockClass) : blockClass - 1;
        var cbp = context.CbpY;
        writer.Write(cbp.Code(value), cbp.CodeLength(value));
        cbp.Update(value);
        if (chroma != 0)
        {
            WriteChromaFlags(writer, chroma);
        }

        if (value == EscapeSymbol)
        {
            WriteBlockClassEscape(writer, blockClass);
        }

        if (BlockFixedLengths[code] != 0)
        {
            writer.Write(BlockFixedCodes[code], BlockFixedLengths[code]);
        }

        WriteQuarterChroma(context, writer, codeU, codeV);
    }

    /// <summary>Writes the chroma block patterns of one quarter.</summary>
    /// <param name="context">The coding context.</param>
    /// <param name="writer">The stream.</param>
    /// <param name="codeU">The U pattern.</param>
    /// <param name="codeV">The V pattern.</param>
    private void WriteQuarterChroma(JpegXrCodingContext context, JpegXrBitWriter writer, int codeU, int codeV)
    {
        var format = _settings.ColorFormat;
        if (format == JpegXrColorFormat.Yuv444)
        {
            WriteChromaQuarter(context.Codes[ChromaPatternCode], writer, codeU);
            WriteChromaQuarter(context.Codes[ChromaPatternCode], writer, codeV);
        }
        else if (format == JpegXrColorFormat.Yuv422)
        {
            WriteChromaFlags(writer, codeU);
            WriteChromaFlags(writer, codeV);
        }
    }

    /// <summary>Writes the highpass coefficients of every coded block and the flexible bits of every block.</summary>
    /// <param name="context">The coding context.</param>
    private void WriteCoefficients(JpegXrCodingContext context)
    {
        var settings = _settings;
        var format = settings.ColorFormat;
        var flexible = settings.Subband != JpegXrSubband.NoFlexbits;
        var writer = _streams.Writer(_tileColumn, JpegXrEncoderStreams.HighpassBand);
        var vertical = _orientation == 1;
        var target = new HighpassTarget(
            writer,
            flexible ? _streams.Writer(_tileColumn, JpegXrEncoderStreams.FlexbitsBand) : writer,
            vertical ? context.ScanVertical : context.ScanHorizontal,
            vertical ? context.TotalVertical : context.TotalHorizontal,
            flexible);
        var planes = settings.Subsampled ? 1 : settings.Channels;
        var blocks = format switch
        {
            JpegXrColorFormat.Yuv420 => Blocks420,
            JpegXrColorFormat.Yuv422 => Blocks422,
            _ => QuarterBlocks,
        };
        var luma = 0;
        var chroma = 0;
        for (var i = 0; i < planes; i++)
        {
            var pattern = HighpassPattern(i);
            for (var block = 0; block < blocks; block++)
            {
                var count = WriteGroup(context, target, (i, block), pattern >> (block * QuarterBlocks));
                if (i == 0 && block < QuarterBlocks)
                {
                    luma += count;
                }
                else
                {
                    chroma += count;
                }
            }
        }

        context.ModelAc.Update(format, settings.Channels, luma, chroma);
    }

    /// <summary>Returns the coded block pattern of a plane, with the subsampled chroma patterns above the luma pattern.</summary>
    /// <param name="plane">The coded plane.</param>
    /// <returns>One bit per block in coding order.</returns>
    private int HighpassPattern(int plane) => _settings.ColorFormat switch
    {
        JpegXrColorFormat.Yuv420 => _cbp[plane] + (_cbp[1] << ShiftU) + (_cbp[2] << Shift420V),
        JpegXrColorFormat.Yuv422 => _cbp[plane] + (_cbp[1] << ShiftU) + (_cbp[2] << Shift422V),
        _ => _cbp[plane],
    };

    /// <summary>Writes the four blocks of a quarter or a subsampled chroma group.</summary>
    /// <param name="context">The coding context.</param>
    /// <param name="target">The streams and the adaptive scan.</param>
    /// <param name="group">The coded plane and the quarter or subsampled chroma group.</param>
    /// <param name="pattern">The coded block pattern, starting at the group's first block.</param>
    /// <returns>The number of significant coefficients.</returns>
    private int WriteGroup(JpegXrCodingContext context, in HighpassTarget target, (int Plane, int Block) group, int pattern)
    {
        var chroma = group.Plane != 0 || group.Block >= QuarterBlocks;
        var modelBits = context.ModelAc.Bits[chroma ? 1 : 0];
        var flex = target.Flexible ? modelBits : 0;
        var total = 0;
        for (var sub = 0; sub < QuarterBlocks; sub++)
        {
            var (channel, offset) = BlockPosition(group.Plane, group.Block, sub, (group.Block * QuarterBlocks) + sub);
            var coefficients = Row0[channel].AsSpan(MacroblockStart(channel) + offset, BlockLength);
            if (((pattern >> sub) & 1) == 0)
            {
                WriteUncodedBlock(target.FlexWriter, coefficients, flex);
                continue;
            }

            var residuals = _residuals.AsSpan(0, BlockLength);
            var count = AdaptiveScan(coefficients, residuals, target.Scan, target.Totals, modelBits, _blockRunLevels);
            total += count;
            WriteBlock(new(context.Codes, HighpassCodes, chroma, target.Writer), _blockRunLevels, count, 1);
            for (var k = 1; k < BlockLength && flex != 0; k++)
            {
                WriteResidual(target.FlexWriter, residuals[TransformOrder[k]], flex);
            }
        }

        return total;
    }

    /// <summary>Returns the channel and the position of a 4x4 block in coding order.</summary>
    /// <param name="plane">The coded plane.</param>
    /// <param name="block">The quarter or subsampled chroma group.</param>
    /// <param name="sub">The block inside the group.</param>
    /// <param name="index">The block index of a full-resolution plane.</param>
    /// <returns>The channel and the offset inside its macroblock.</returns>
    private (int Channel, int Offset) BlockPosition(int plane, int block, int sub, int index)
    {
        if (block < QuarterBlocks)
        {
            return (plane, BlockOffsets[index]);
        }

        return _settings.ColorFormat == JpegXrColorFormat.Yuv420
            ? (block - QuarterBlocks + 1, BlockOffsets420[sub])
            : (1 + ((block - QuarterBlocks) >> 1), BlockOffsets422[((block & 1) * QuarterBlocks) + sub]);
    }

    /// <summary>Holds the streams and the adaptive scan of the highpass coefficients of a macroblock.</summary>
    /// <param name="Writer">The highpass stream.</param>
    /// <param name="FlexWriter">The flexible-bit stream, which is the highpass stream when the codestream keeps no separate flexbits band.</param>
    /// <param name="Scan">The adaptive scan order.</param>
    /// <param name="Totals">The adaptive scan totals.</param>
    /// <param name="Flexible">Whether the codestream keeps the flexible bits.</param>
    private readonly record struct HighpassTarget(JpegXrBitWriter Writer, JpegXrBitWriter FlexWriter, int[] Scan, int[] Totals, bool Flexible);
}

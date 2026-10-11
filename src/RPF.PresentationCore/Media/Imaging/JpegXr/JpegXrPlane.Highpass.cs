// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Ported from jxrlib (image/decode/segdec.c),
// Copyright (c) Microsoft Corporation, BSD-2-Clause; see third-party/jxrlib/LICENSE.
namespace System.Windows.Media.Imaging;

/// <summary>Decodes the highpass band of a JPEG XR macroblock.</summary>
internal sealed partial class JpegXrPlane
{
    /// <summary>The coded block pattern with every block present.</summary>
    private const int AllBlocks = 0xf;

    /// <summary>The number of luma blocks of a macroblock.</summary>
    private const int LumaBlocks = 4;

    /// <summary>The number of blocks of a 4:2:0 macroblock.</summary>
    private const int Blocks420 = 6;

    /// <summary>The number of blocks of a 4:2:2 macroblock.</summary>
    private const int Blocks422 = 8;

    /// <summary>The block symbol value from which chroma is present.</summary>
    private const int ChromaSymbol = 6;

    /// <summary>The block symbol value that has an escape.</summary>
    private const int EscapeSymbol = 9;

    /// <summary>The last block pattern symbol, reached through the escape symbol.</summary>
    private const int LastSymbol = EscapeSymbol + 2;

    /// <summary>The pattern symbol of one coded 4x4 block.</summary>
    private const int OneBlockSymbol = 0;

    /// <summary>The pattern symbol of two coded 4x4 blocks.</summary>
    private const int TwoBlocksSymbol = 1;

    /// <summary>The pattern symbol of three coded 4x4 blocks.</summary>
    private const int ThreeBlocksSymbol = 2;

    /// <summary>The pattern symbol of four coded 4x4 blocks.</summary>
    private const int AllBlocksSymbol = 3;

    /// <summary>The width of the field that selects a block of a pattern.</summary>
    private const int PatternBits = 2;

    /// <summary>The first field value of a two-block pattern that is followed by one more bit.</summary>
    private const int PairEscape = 2;

    /// <summary>The position of the U pattern of a 4:2:0 macroblock.</summary>
    private const int Shift420U = 16;

    /// <summary>The position of the V pattern of a 4:2:0 macroblock.</summary>
    private const int Shift420V = 20;

    /// <summary>The position of the V pattern of a 4:2:2 macroblock.</summary>
    private const int Shift422V = 24;

    /// <summary>The distance between two 4:2:2 chroma blocks of a macroblock row.</summary>
    private const int Chroma422Half = 32;

    /// <summary>The code of the chroma patterns of 4:4:4.</summary>
    private const int ChromaCbpCode = 1;

    /// <summary>The patterns of the two-block pattern symbol.</summary>
    private static readonly int[] PairPatterns = [3, 5, 6, 9, 10, 12];

    /// <summary>The fixed bits of each block symbol.</summary>
    private static readonly int[] BlockFixedBits = [0, 2, 1, 2, 2, 0];

    /// <summary>The first code of each block symbol.</summary>
    private static readonly int[] BlockOffsets = [0, 4, 2, 8, 12, 1];

    /// <summary>The pattern of each block code.</summary>
    private static readonly int[] BlockPatterns = [0, 15, 3, 12, 1, 2, 4, 8, 5, 6, 9, 10, 7, 11, 13, 14];

    /// <summary>The position of the 4:2:2 chroma pattern of each block.</summary>
    private static readonly int[] Shift422 = [0, 1, 4, 5];

    /// <summary>The offset of each 4x4 block of a macroblock.</summary>
    private static readonly int[] BlockOffset = [0, 64, 16, 80, 128, 192, 144, 208, 32, 96, 48, 112, 160, 224, 176, 240];

    /// <summary>The offset of each 4x4 block of a 4:2:0 chroma macroblock.</summary>
    private static readonly int[] BlockOffset420 = [0, 32, 16, 48];

    /// <summary>The offset of each 4x4 block of a 4:2:2 chroma macroblock.</summary>
    private static readonly int[] BlockOffset422 = [0, 64, 16, 80, 32, 96, 48, 112];

    /// <summary>The position of each coefficient of a block.</summary>
    private static readonly int[] CoefficientOrder = [0, 5, 1, 6, 10, 12, 8, 14, 2, 4, 3, 7, 9, 13, 11, 15];

    /// <summary>Decodes a four-bit pattern symbol.</summary>
    /// <param name="symbol">The symbol.</param>
    /// <param name="reader">The reader.</param>
    /// <returns>The pattern.</returns>
    private static int ReadPattern(int symbol, JpegXrBitReader reader)
    {
        switch (symbol)
        {
            case OneBlockSymbol:
                return 1 << reader.Read(PatternBits);
            case TwoBlocksSymbol:
            {
                var value = reader.Read(PatternBits);
                return value < PairEscape ? PairPatterns[value] : PairPatterns[(value << 1) + reader.Read(1) - PairEscape];
            }

            case ThreeBlocksSymbol:
                return AllBlocks ^ (1 << reader.Read(PatternBits));
            case AllBlocksSymbol:
                return AllBlocks;
            default:
                return 0;
        }
    }

    /// <summary>Decodes the pattern of one 8x8 luma block with its chroma flags.</summary>
    /// <param name="context">The coding context.</param>
    /// <param name="reader">The reader.</param>
    /// <returns>The pattern; bits 4 and 5 flag chroma.</returns>
    private static int ReadBlockPattern(JpegXrCodingContext context, JpegXrBitReader reader)
    {
        var symbol = reader.ReadHuffman(context.CbpY.Table);
        context.CbpY.Update(symbol);
        var value = symbol + 1;
        var pattern = 0;
        if (value >= ChromaSymbol)
        {
            pattern = 0x10;
            if (!reader.ReadBit())
            {
                pattern = reader.ReadBit() ? 0x20 : 0x30;
            }

            if (value == EscapeSymbol && !reader.ReadBit())
            {
                value = reader.ReadBit() ? EscapeSymbol + 1 : LastSymbol;
            }

            value -= ChromaSymbol;
        }

        var code = BlockOffsets[value];
        var bits = BlockFixedBits[value];
        if (bits != 0)
        {
            code += reader.Read(bits);
        }

        return pattern + BlockPatterns[code];
    }

    /// <summary>Decodes the pattern of one 4:2:2 chroma block pair.</summary>
    /// <param name="reader">The reader.</param>
    /// <returns>The pattern.</returns>
    private static int Read422Pattern(JpegXrBitReader reader)
    {
        if (reader.ReadBit())
        {
            return 1;
        }

        return reader.ReadBit() ? LumaBlocks : LowpassCodes;
    }

    /// <summary>Returns the quantizer channel of a block of a subsampled macroblock.</summary>
    /// <param name="block">The block.</param>
    /// <param name="format">The color format.</param>
    /// <returns>The quantizer channel.</returns>
    private static int QuantizerChannel(int block, JpegXrColorFormat format)
    {
        if (block < LumaBlocks)
        {
            return 0;
        }

        return format == JpegXrColorFormat.Yuv420 ? block - (LumaBlocks - 1) : (block >> 1) - 1;
    }

    /// <summary>Decodes the pattern of the chroma blocks under one 8x8 luma block, placed at their bit positions.</summary>
    /// <param name="context">The coding context.</param>
    /// <param name="reader">The reader.</param>
    /// <param name="format">The internal color format, 4:4:4 or 4:2:2.</param>
    /// <param name="block">The 8x8 block.</param>
    /// <returns>The pattern bits.</returns>
    private static int ReadChromaBlockPattern(JpegXrCodingContext context, JpegXrBitReader reader, JpegXrColorFormat format, int block) =>
        format == JpegXrColorFormat.Yuv444
            ? ReadPattern(reader.ReadHuffmanShort(context.Codes[ChromaCbpCode].Table), reader) << (block << 2)
            : Read422Pattern(reader) << Shift422[block];

    /// <summary>Decodes the highpass band of the macroblock.</summary>
    /// <param name="context">The coding context.</param>
    private void DecodeHighpass(JpegXrCodingContext context)
    {
        if (_resetTotals)
        {
            ResetTotals(context.TotalHorizontal);
            ResetTotals(context.TotalVertical);
        }

        var tile = _tiles[_tileColumn];
        if (_image.FrequencyOrder && tile.HighpassBits > 0)
        {
            _highpassIndex = ReadQuantizerIndex(context.Highpass!, tile.HighpassBits);
            if (_highpassIndex >= tile.HighpassCount)
            {
                throw JpegXrImageHeader.Invalid();
            }
        }
        else if (tile.HighpassBits == 0 && tile.HighpassCount > 1)
        {
            _highpassIndex = _lowpassIndex;
        }

        DecodeCbp(context);
        PredictCbp(context);
        DecodeCoefficients(context);
        if (_resetContext)
        {
            context.AdaptHighpass();
        }
    }

    /// <summary>Decodes the coded block patterns of the macroblock.</summary>
    /// <param name="context">The coding context.</param>
    private void DecodeCbp(JpegXrCodingContext context)
    {
        var reader = context.Highpass!;
        var format = ColorFormat;
        var yuv = format is JpegXrColorFormat.Yuv444 or JpegXrColorFormat.Yuv420 or JpegXrColorFormat.Yuv422;
        var channels = format is JpegXrColorFormat.NComponent or JpegXrColorFormat.Cmyk ? ChannelCount : 1;
        for (var i = 0; i < channels; i++)
        {
            DecodeChannelCbp(context, reader, i, yuv);
        }
    }

    /// <summary>Decodes the coded block pattern of one channel, and of the chroma with the luma of a YUV format.</summary>
    /// <param name="context">The coding context.</param>
    /// <param name="reader">The highpass reader.</param>
    /// <param name="channel">The channel.</param>
    /// <param name="yuv">Whether the internal color format is a YUV format.</param>
    private void DecodeChannelCbp(JpegXrCodingContext context, JpegXrBitReader reader, int channel, bool yuv)
    {
        var symbol = reader.ReadHuffmanShort(context.CbpY1.Table);
        context.CbpY1.Update(symbol);
        var blocks = ReadPattern(symbol - 1, reader);
        var y = 0;
        var u = 0;
        var v = 0;
        for (var block = 0; block < LumaBlocks; block++)
        {
            if ((blocks & (1 << block)) != 0)
            {
                var pattern = ReadBlockPattern(context, reader);
                y |= (yuv ? pattern & AllBlocks : pattern) << (block << 2);
                ReadChromaPattern(context, reader, pattern, block, ref u, ref v);
            }
        }

        _differentialCbp[channel] = y;
        if (yuv)
        {
            _differentialCbp[1] = u;
            _differentialCbp[2] = v;
        }
    }

    /// <summary>Decodes the chroma patterns of one 8x8 luma block.</summary>
    /// <param name="context">The coding context.</param>
    /// <param name="reader">The reader.</param>
    /// <param name="pattern">The block pattern with its chroma flags.</param>
    /// <param name="block">The 8x8 block.</param>
    /// <param name="u">The U pattern.</param>
    /// <param name="v">The V pattern.</param>
    private void ReadChromaPattern(JpegXrCodingContext context, JpegXrBitReader reader, int pattern, int block, ref int u, ref int v)
    {
        var format = ColorFormat;
        if (format == JpegXrColorFormat.Yuv420)
        {
            u |= ((pattern >> 4) & 1) << block;
            v |= ((pattern >> 5) & 1) << block;
            return;
        }

        if (format is not (JpegXrColorFormat.Yuv444 or JpegXrColorFormat.Yuv422))
        {
            return;
        }

        if ((pattern & 0x10) != 0)
        {
            u |= ReadChromaBlockPattern(context, reader, format, block);
        }

        if ((pattern & 0x20) != 0)
        {
            v |= ReadChromaBlockPattern(context, reader, format, block);
        }
    }

    /// <summary>Decodes the highpass coefficients of every block of the macroblock.</summary>
    /// <param name="context">The coding context.</param>
    private void DecodeCoefficients(JpegXrCodingContext context)
    {
        var format = ColorFormat;
        var planes = format is JpegXrColorFormat.Yuv420 or JpegXrColorFormat.Yuv422 ? 1 : ChannelCount;
        var blocks = format switch
        {
            JpegXrColorFormat.Yuv420 => Blocks420,
            JpegXrColorFormat.Yuv422 => Blocks422,
            _ => LumaBlocks,
        };
        var cbp = CombinedCbp(format);
        Span<int> means = stackalloc int[2];
        BlockState state = new(context.ModelAc.Bits[0], 0, false);
        for (var i = 0; i < planes; i++)
        {
            state = DecodePlaneCoefficients(context, i, planes, blocks, cbp, state, means);
            cbp = _cbp[(i + 1) & (JpegXrPlaneHeader.MaximumChannels - 1)];
        }

        context.ModelAc.Update(format, ChannelCount, means[0], means[1]);
    }

    /// <summary>Returns the coded block pattern of the first plane, with the subsampled chroma patterns above the luma pattern.</summary>
    /// <param name="format">The internal color format.</param>
    /// <returns>The pattern.</returns>
    private int CombinedCbp(JpegXrColorFormat format)
    {
        var cbp = _cbp[0];
        if (format == JpegXrColorFormat.Yuv420)
        {
            cbp += (_cbp[1] << Shift420U) + (_cbp[2] << Shift420V);
        }
        else if (format == JpegXrColorFormat.Yuv422)
        {
            cbp += (_cbp[1] << Shift420U) + (_cbp[2] << Shift422V);
        }

        return cbp;
    }

    /// <summary>Decodes the highpass coefficients of the blocks of one plane.</summary>
    /// <param name="context">The coding context.</param>
    /// <param name="plane">The plane.</param>
    /// <param name="planes">The number of planes.</param>
    /// <param name="blocks">The number of 8x8 blocks of the plane.</param>
    /// <param name="cbp">The coded block pattern of the plane.</param>
    /// <param name="state">The block coding state.</param>
    /// <param name="means">The coefficient counts of luma and chroma.</param>
    /// <returns>The block coding state after the plane.</returns>
    private BlockState DecodePlaneCoefficients(JpegXrCodingContext context, int plane, int planes, int blocks, int cbp, BlockState state, Span<int> means)
    {
        var format = ColorFormat;
        var tile = _tiles[_tileColumn];
        var index = 0;
        for (var block = 0; block < blocks; block++)
        {
            var channel = planes > 1 ? plane : QuantizerChannel(block, format);
            var quantizer = tile.Highpass[(channel * JpegXrQuantizers.MaximumCount) + _highpassIndex];
            for (var sub = 0; sub < LumaBlocks; sub++, index++, cbp >>= 1)
            {
                var coefficients = BlockCoefficients(plane, block, sub, index, format);
                var count = DecodeAdaptiveBlock((cbp & 1) != 0, state, context, quantizer, coefficients);
                if (count > BlockLength)
                {
                    throw JpegXrImageHeader.Invalid();
                }

                means[state.Mean] += count;
            }

            if (block == LumaBlocks - 1)
            {
                state = new(context.ModelAc.Bits[1], 1, true);
            }
        }

        return state;
    }

    /// <summary>Returns the coefficients of a 4x4 block.</summary>
    /// <param name="plane">The plane.</param>
    /// <param name="block">The 8x8 block.</param>
    /// <param name="sub">The 4x4 block inside the 8x8 block.</param>
    /// <param name="index">The 4x4 block index.</param>
    /// <param name="format">The color format.</param>
    /// <returns>The coefficients.</returns>
    private Span<int> BlockCoefficients(int plane, int block, int sub, int index, JpegXrColorFormat format)
    {
        const int guard = JpegXrInverseTransform.Guard;
        if (block < LumaBlocks)
        {
            return Row1[plane].AsSpan(guard + (Column * JpegXrBlockTransform.MacroblockLength) + BlockOffset[index & LastLocation], BlockLength);
        }

        if (format == JpegXrColorFormat.Yuv420)
        {
            return Row1[block - (LumaBlocks - 1)].AsSpan(guard + (Column * Chroma420Length) + BlockOffset420[sub], BlockLength);
        }

        var channel = 1 + (1 & (block >> 1));
        var offset = ((block & 1) * Chroma422Half) + BlockOffset422[sub];
        return Row1[channel].AsSpan(guard + (Column * Chroma422Length) + offset, BlockLength);
    }

    /// <summary>Decodes the highpass coefficients and the flexbits of a 4x4 block.</summary>
    /// <param name="present">Whether the block has coded coefficients.</param>
    /// <param name="state">The model state of the block.</param>
    /// <param name="context">The coding context.</param>
    /// <param name="quantizer">The quantizer.</param>
    /// <param name="coefficients">The coefficients of the block.</param>
    /// <returns>The number of nonzero coefficients.</returns>
    private int DecodeAdaptiveBlock(bool present, BlockState state, JpegXrCodingContext context, int quantizer, Span<int> coefficients)
    {
        var bits = state.Bits;
        var trim = context.TrimFlexBits;
        var flex = bits - trim;
        if (flex < 0 || DecodeSubband == JpegXrSubband.NoFlexbits)
        {
            flex = 0;
        }

        var count = 0;
        if (present)
        {
            count = DecodeHighpassBlock(state.Chroma, context, context.Highpass!, quantizer << bits, coefficients, _orientation == 1);
        }

        if (flex != 0)
        {
            var step = quantizer + trim == 1 ? 1 : quantizer << trim;
            var reader = context.Flexbits!;
            for (var k = 1; k < BlockLength; k++)
            {
                var position = CoefficientOrder[k];
                var value = coefficients[position];
                coefficients[position] = value switch
                {
                    < 0 => value - (step * reader.Read(flex)),
                    > 0 => value + (step * reader.Read(flex)),
                    _ => step * reader.ReadSigned(flex),
                };
            }
        }

        return count;
    }

    /// <summary>The model bits, the statistics slot and the chroma flag of a block.</summary>
    /// <param name="Bits">The model bits.</param>
    /// <param name="Mean">The statistics slot: zero for luma, one for chroma.</param>
    /// <param name="Chroma">Whether the block uses the chroma codes.</param>
    private readonly record struct BlockState(int Bits, int Mean, bool Chroma);
}

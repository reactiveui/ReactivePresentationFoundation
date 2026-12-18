// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Ported from jxrlib (image/decode/segdec.c),
// Copyright (c) Microsoft Corporation, BSD-2-Clause; see third-party/jxrlib/LICENSE.
namespace System.Windows.Media.Imaging;

/// <summary>Decodes the run and level symbols of JPEG XR blocks.</summary>
internal sealed partial class JpegXrPlane
{
    /// <summary>The first code of the highpass band.</summary>
    private const int HighpassCodes = 13;

    /// <summary>The number of codes of each luma or chroma index set.</summary>
    private const int IndexCodes = 3;

    /// <summary>The longest run decoded without the run code.</summary>
    private const int ShortRunLimit = 5;

    /// <summary>The number of run symbols of each run class.</summary>
    private const int RunSymbols = 5;

    /// <summary>The number of coefficients of a block.</summary>
    private const int BlockLength = JpegXrCodingContext.BlockLength;

    /// <summary>The bit of an index symbol that marks a level above one.</summary>
    private const int LevelFlag = 2;

    /// <summary>The run class of each largest run.</summary>
    private static readonly int[] RunBin = [-1, -1, -1, -1, 2, 2, 2, 1, 1, 1, 1, 0, 0, 0, 0];

    /// <summary>The fixed bits that follow each run symbol.</summary>
    private static readonly int[] RunFixedBits = [0, 0, 1, 1, 3, 0, 0, 1, 1, 2, 0, 0, 0, 0, 1];

    /// <summary>The run of each run symbol.</summary>
    private static readonly int[] RunRemap = [1, 2, 3, 5, 7, 1, 2, 3, 5, 7, 1, 2, 3, 4, 5];

    /// <summary>Decodes a run of zero coefficients before a significant one.</summary>
    /// <param name="maximum">The longest run possible.</param>
    /// <param name="code">The run code.</param>
    /// <param name="reader">The reader.</param>
    /// <returns>The run.</returns>
    private static int ReadRun(int maximum, JpegXrAdaptiveHuffman code, JpegXrBitReader reader)
    {
        if (maximum < ShortRunLimit)
        {
            return ReadShortRun(maximum, reader);
        }

        if (maximum >= RunBin.Length)
        {
            throw JpegXrImageHeader.Invalid();
        }

        var index = reader.ReadHuffmanShort(code.Table) + (RunBin[maximum] * RunSymbols);
        var bits = RunFixedBits[index];
        return bits != 0 ? RunRemap[index] + reader.Read(bits) : RunRemap[index];
    }

    /// <summary>Decodes a run when at most four coefficients remain.</summary>
    /// <param name="maximum">The longest run possible.</param>
    /// <param name="reader">The reader.</param>
    /// <returns>The run.</returns>
    private static int ReadShortRun(int maximum, JpegXrBitReader reader)
    {
        for (var run = 1; run < ShortRunLimit - 1; run++)
        {
            if (maximum == run || reader.ReadBit())
            {
                return run;
            }
        }

        return ShortRunLimit - 1;
    }

    /// <summary>Decodes the index symbol of a coefficient after the first.</summary>
    /// <param name="location">The scan location of the coefficient.</param>
    /// <param name="code">The index code.</param>
    /// <param name="reader">The reader.</param>
    /// <returns>The index symbol.</returns>
    private static int ReadIndex(int location, JpegXrAdaptiveHuffman code, JpegXrBitReader reader)
    {
        if (location < LastLocation)
        {
            var index = reader.ReadHuffmanShort(code.Table);
            code.UpdateBoth(index);
            return index;
        }

        if (location > LastLocation)
        {
            return reader.Read(1);
        }

        if (!reader.ReadBit())
        {
            return 0;
        }

        return reader.ReadBit() ? 1 + (reader.Read(1) << 1) : LevelFlag;
    }

    /// <summary>Decodes the run and level pairs of a lowpass block.</summary>
    /// <param name="chroma">Whether the block is a chroma block.</param>
    /// <param name="runLevels">Receives the run and level pairs.</param>
    /// <param name="context">The coding context.</param>
    /// <param name="reader">The reader.</param>
    /// <param name="location">The scan location of the first coefficient.</param>
    /// <returns>The number of pairs.</returns>
    private static int DecodeBlock(bool chroma, int[] runLevels, JpegXrCodingContext context, JpegXrBitReader reader, int location)
    {
        var codes = context.Codes;
        var first = LowpassCodes + (chroma ? IndexCodes : 0);
        var index = reader.ReadHuffman(codes[first].Table);
        codes[first].UpdateBoth(index);
        var significantRun = index & 1;
        var next = index >> 2;
        var continuation = significantRun & next;
        var sign = reader.ReadSign();
        runLevels[1] = (index & LevelFlag) != 0
            ? (ReadSignificantLevel(codes[LevelCodes + LowpassCodes + continuation], reader) ^ sign) - sign
            : 1 | sign;
        runLevels[0] = significantRun == 0 ? ReadRun(LastLocation - location, codes[0], reader) : 0;
        location += runLevels[0] + 1;
        var count = 1;
        while (next != 0)
        {
            var run = (next & 1) == 0 ? ReadRun(LastLocation - location, codes[0], reader) : 0;
            runLevels[count << 1] = run;
            location += run + 1;
            index = ReadIndex(location, codes[first + continuation + 1], reader);
            next = index >> 1;
            continuation &= next;
            sign = reader.ReadSign();
            runLevels[(count << 1) + 1] = (index & 1) != 0
                ? (ReadSignificantLevel(codes[LevelCodes + LowpassCodes + continuation], reader) ^ sign) - sign
                : 1 | sign;
            count++;
            if (count >= BlockLength)
            {
                throw JpegXrImageHeader.Invalid();
            }
        }

        return count;
    }

    /// <summary>Decodes the highpass coefficients of a block.</summary>
    /// <param name="chroma">Whether the block is a chroma block.</param>
    /// <param name="context">The coding context.</param>
    /// <param name="reader">The highpass reader.</param>
    /// <param name="quantizer">The quantizer, shifted by the model bits.</param>
    /// <param name="coefficients">The coefficients of the block.</param>
    /// <param name="vertical">Whether the vertical scan is used.</param>
    /// <returns>The number of nonzero coefficients, or more than 16 for a corrupt block.</returns>
    private static int DecodeHighpassBlock(bool chroma, JpegXrCodingContext context, JpegXrBitReader reader, int quantizer, Span<int> coefficients, bool vertical)
    {
        var codes = context.Codes;
        var scan = vertical ? context.ScanVertical : context.ScanHorizontal;
        var totals = vertical ? context.TotalVertical : context.TotalHorizontal;
        var first = HighpassCodes + (chroma ? IndexCodes : 0);
        var index = reader.ReadHuffman(codes[first].Table);
        codes[first].UpdateBoth(index);
        var next = index >> 2;
        var continuation = index & 1 & next;
        var location = 1;
        var level = HighpassLevel(index & LevelFlag, quantizer, codes[LevelCodes + HighpassCodes + continuation], reader);
        if ((index & 1) == 0)
        {
            location += ReadRun(LastLocation - location, codes[0], reader);
        }

        location &= LastLocation;
        coefficients[scan[location]] = level;
        UpdateScan(scan, totals, location);
        location = (location + 1) & LastLocation;
        var count = 1;
        while (next != 0)
        {
            if ((next & 1) == 0)
            {
                location += ReadRun(LastLocation - location, codes[0], reader);
                if (location >= BlockLength)
                {
                    return BlockLength;
                }
            }

            index = ReadIndex(location + 1, codes[first + continuation + 1], reader);
            next = index >> 1;
            continuation &= next;
            level = HighpassLevel(index & 1, quantizer, codes[LevelCodes + HighpassCodes + continuation], reader);
            coefficients[scan[location]] = level;
            UpdateScan(scan, totals, location);
            location = (location + 1) & LastLocation;
            count++;
            if (count > BlockLength)
            {
                return count;
            }
        }

        return count;
    }

    /// <summary>Decodes the sign and level of a highpass coefficient.</summary>
    /// <param name="significant">Nonzero when the level is larger than one.</param>
    /// <param name="quantizer">The quantizer.</param>
    /// <param name="code">The level code.</param>
    /// <param name="reader">The reader.</param>
    /// <returns>The dequantized coefficient.</returns>
    private static int HighpassLevel(int significant, int quantizer, JpegXrAdaptiveHuffman code, JpegXrBitReader reader)
    {
        var sign = reader.ReadSign();
        var level = (quantizer ^ sign) - sign;
        return significant != 0 ? level * ReadSignificantLevel(code, reader) : level;
    }
}

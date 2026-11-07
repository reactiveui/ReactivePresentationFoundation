// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers.Binary;
using System.IO;
using RPF.FontOracle;
using static RPF.FontOracle.ControlledTrueTypeFont;

namespace RPF.Media.Tests;

/// <summary>Checks that bounded CFF1 decoding fails locally when a requested glyph cannot be decoded.</summary>
public sealed class GlyphTypefaceCffValidationTests
{
    /// <summary>The glyph with an intentionally malformed program.</summary>
    private const ushort FaultyGlyph = 1;

    /// <summary>The glyph with independent valid drawing data.</summary>
    private const ushort ControlGlyph = 2;

    /// <summary>The independently known control glyph left side bearing.</summary>
    private const double ControlBearing = 0.05;

    /// <summary>Retains CFF1 Top DICT validation when high design units suppress the outline.</summary>
    /// <param name="hex">The unsupported CFF DICT operator and operands.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("8C0C06")] // CharstringType 1.
    [Arguments("8C8B8B8C8B8B0C07")] // Nonreciprocal FontMatrix.
    public async Task UnsupportedTopDictionaryStillFailsInHighDesignUnitsFallback(string hex)
    {
        const int unitsPerEm = 13_108;
        var face = GlyphTypefaceCffContractTests.CreateFace(CreateCff(
            GlyphTypefaceCffContractTests.MixedOutline(),
            topDictionary: Convert.FromHexString(hex),
            unitsPerEm: unitsPerEm));

        await Assert.That(face.GlyphCount).IsEqualTo(GlyphCount);
        await Assert.That(() => face.AdvanceWidths[FaultyGlyph]).ThrowsExactly<NotSupportedException>();
        await Assert.That(() => face.GetGlyphOutline(FaultyGlyph, unitsPerEm, 0)).ThrowsExactly<NotSupportedException>();
    }

    /// <summary>Retains RPF's rendering size limits when the CFF1 outline is empty.</summary>
    /// <param name="size">The rendering size outside the supported single-precision scale range.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(double.PositiveInfinity)]
    [Arguments((double)float.Epsilon)]
    public async Task OutlineRenderingScaleLimitsStillApplyInHighDesignUnitsFallback(double size)
    {
        const int unitsPerEm = 13_108;
        var face = GlyphTypefaceCffContractTests.CreateFace(CreateCff(GlyphTypefaceCffContractTests.MixedOutline(), unitsPerEm: unitsPerEm));

        await Assert.That(() => face.GetGlyphOutline(FaultyGlyph, size, 0)).ThrowsExactly<NotSupportedException>();
    }

    /// <summary>Rejects matrices with a diagonal operand that differs from the reciprocal of the design scale.</summary>
    /// <param name="differentX">Whether the horizontal scale differs from the reciprocal.</param>
    /// <param name="differentY">Whether the vertical scale differs from the reciprocal.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false, true)]
    [Arguments(true, false)]
    [Arguments(true, true)]
    public async Task NearReciprocalFontMatrixFailsAtFirstCffUse(bool differentX, bool differentY)
    {
        const int unitsPerEm = 777;
        const double reciprocal = 1D / unitsPerEm;
        var nearby = Math.BitIncrement(reciprocal);
        var topDictionary = CffFontMatrix(differentX ? nearby : reciprocal, differentY ? nearby : reciprocal);
        var face = GlyphTypefaceCffContractTests.CreateFace(CreateCff(
            GlyphTypefaceCffContractTests.MixedOutline(),
            topDictionary: topDictionary,
            unitsPerEm: unitsPerEm));

        await Assert.That(face.GlyphCount).IsEqualTo(GlyphCount);
        await Assert.That(() => face.AdvanceWidths[FaultyGlyph]).ThrowsExactly<NotSupportedException>();
        await Assert.That(() => face.GetGlyphOutline(FaultyGlyph, unitsPerEm, 0)).ThrowsExactly<NotSupportedException>();
    }

    /// <summary>A malformed glyph leaves the face, its cmap and an independent glyph usable.</summary>
    /// <param name="hex">The malformed Type 2 program.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("FF0102")] // Truncated 16.16 operand.
    [Arguments("8B8B158B050E")] // Line with an odd operand count.
    [Arguments("8B8B158B8B05")] // Missing endchar.
    [Arguments("200A0E")] // No local subroutines.
    [Arguments("8B9512")] // Missing endchar after a stem.
    [Arguments("8B951213")] // Truncated hintmask.
    [Arguments("0B")] // Return outside a subroutine.
    [Arguments("0C090E")] // abs without an operand.
    [Arguments("8B0C0A0E")] // add with only one operand.
    [Arguments("8B0C0B0E")] // sub with only one operand.
    [Arguments("0C0E0E")] // neg without an operand.
    [Arguments("0C0C0E")] // div without operands.
    [Arguments("8C0C0C0E")] // div with only one operand.
    [Arguments("0C180E")] // mul without operands.
    [Arguments("8C0C180E")] // mul with only one operand.
    [Arguments("0C1A0E")] // sqrt without an operand.
    [Arguments("0C120E")] // drop without an operand.
    [Arguments("0C1B0E")] // dup without an operand.
    [Arguments("8B0C1C0E")] // exch with only one operand.
    [Arguments("8B0C030E")] // and with only one operand.
    [Arguments("8B0C040E")] // or with only one operand.
    [Arguments("0C050E")] // not without an operand.
    [Arguments("8B0C0F0E")] // eq with only one operand.
    [Arguments("8B8B8B0C160E")] // ifelse with only three operands.
    [Arguments("0C140E")] // put without operands.
    [Arguments("8B0C140E")] // put without an index.
    [Arguments("0C150E")] // get without an index.
    [Arguments("A9B315EFFFFFFFFFFF0C14EF8B050E")] // put at -1 tick, which floors to -1.
    [Arguments("A9B315EFAB0C14EF8B050E")] // put at index 32.
    [Arguments("A9B315FFFFFFFFFF0C150C12EF8B050E")] // get at -1 tick.
    [Arguments("A9B315AB0C150C12EF8B050E")] // get at index 32.
    [Arguments("0C1D0E")] // index without a depth operand.
    [Arguments("8B0C1D0E")] // index without an operand to copy.
    [Arguments("A9B315A9B38D0C1D0C12050E")] // Index depth equals the available count. Dropping a copy would leave a valid line.
    [Arguments("A9B315A9B3FF7FFFFFFF0C1D0C12050E")] // Index depth at the maximum signed 16.16 value.
    [Arguments("0C1E0E")] // roll without arguments.
    [Arguments("8B0C1E0E")] // roll without a shift.
    [Arguments("A9B315A9B3FFFFFFFFFF8B0C1E050E")] // A count of -1 tick floors to -1, even with a zero shift.
    [Arguments("A9B315A9B38E8B0C1E050E")] // Roll count above the available operand count, even with a zero shift.
    public async Task MalformedCharStringFailsOnlyWhenItsGlyphIsRequested(string hex)
    {
        var face = GlyphTypefaceCffContractTests.CreateFace(CreateCff(Convert.FromHexString(hex)));

        await Assert.That(face.GlyphCount).IsEqualTo(GlyphCount);
        await Assert.That(face.CharacterToGlyphMap['A']).IsEqualTo(FaultyGlyph);
        await Assert.That(face.LeftSideBearings[ControlGlyph]).IsEqualTo(ControlBearing);
        await Assert.That(() => face.AdvanceWidths[FaultyGlyph]).ThrowsExactly<InvalidDataException>();
        await Assert.That(() => face.GetGlyphOutline(FaultyGlyph, UnitsPerEm, 0)).ThrowsExactly<InvalidDataException>();
        const int controlLeft = 50;
        const int controlTop = -100;
        const int controlSize = 100;
        await Assert.That(face.GetGlyphOutline(ControlGlyph, UnitsPerEm, 0).Bounds).IsEqualTo(new(controlLeft, controlTop, controlSize, controlSize));
    }

    /// <summary>An unsupported glyph program has a distinct failure from malformed data.</summary>
    /// <param name="hex">The unsupported Type 2 program.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("8B8B8B8B0E")] // Legacy seac endchar.
    [Arguments("0C170E")] // Random operator.
    public async Task UnsupportedCharStringFailsOnlyWhenItsGlyphIsRequested(string hex)
    {
        var face = GlyphTypefaceCffContractTests.CreateFace(CreateCff(Convert.FromHexString(hex)));

        await Assert.That(face.GlyphCount).IsEqualTo(GlyphCount);
        await Assert.That(() => face.AdvanceWidths[FaultyGlyph]).ThrowsExactly<NotSupportedException>();
        await Assert.That(() => face.GetGlyphOutline(FaultyGlyph, UnitsPerEm, 0)).ThrowsExactly<NotSupportedException>();
        await Assert.That(face.LeftSideBearings[ControlGlyph]).IsEqualTo(ControlBearing);
    }

    /// <summary>A recursive subroutine fails at the nesting budget and an oversized stack fails at the operand budget.</summary>
    /// <param name="recursive">Whether to exercise recursion or the operand stack.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task GlyphDecodingRejectsUnboundedPrograms(bool recursive)
    {
        const int firstSubroutine = 32;
        const int callSubroutine = 10;
        const int returnOperator = 11;
        const int endChar = 14;
        const int operandLimit = 48;
        const byte zeroOperand = 139;
        const byte escape = 12;
        const byte put = 20;
        const byte get = 21;
        var font = recursive
            ? CreateCff(
                [firstSubroutine, callSubroutine, endChar],
                localSubroutines: [[zeroOperand, escape, get, zeroOperand, escape, put, firstSubroutine, callSubroutine, returnOperator]])
            : CreateCff([.. Enumerable.Repeat(zeroOperand, operandLimit + 1), endChar]);
        var face = GlyphTypefaceCffContractTests.CreateFace(font);

        await Assert.That(() => face.GetGlyphOutline(FaultyGlyph, UnitsPerEm, 0)).ThrowsExactly<InvalidDataException>();
        await Assert.That(face.AdvanceWidths[ControlGlyph]).IsEqualTo(0D);
    }

    /// <summary>Duplicating the top entry must fit within the shared operand stack.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DuplicateAtOperandLimitRejectsOverflow()
    {
        const int operandLimit = 48;
        const byte zero = 139;
        const byte escape = 12;
        const byte duplicate = 27;
        const byte drop = 18;
        const byte endChar = 14;
        var drops = RepeatBytes([escape, drop], operandLimit - 1);
        byte[] program = [.. Enumerable.Repeat(zero, operandLimit - 1), escape, duplicate, .. drops, endChar];
        var atLimit = GlyphTypefaceCffContractTests.CreateFace(CreateCff(program));
        var aboveLimit = GlyphTypefaceCffContractTests.CreateFace(CreateCff([zero, .. program.AsSpan(0, program.Length - 1), escape, drop, endChar]));

        await Assert.That(atLimit.AdvanceWidths[FaultyGlyph]).IsEqualTo(0D);
        await Assert.That(() => aboveLimit.AdvanceWidths[FaultyGlyph]).ThrowsExactly<InvalidDataException>();
        await Assert.That(() => aboveLimit.GetGlyphOutline(FaultyGlyph, UnitsPerEm, 0)).ThrowsExactly<InvalidDataException>();
        await Assert.That(aboveLimit.LeftSideBearings[ControlGlyph]).IsEqualTo(ControlBearing);
    }

    /// <summary>Reducing four operands to one frees three entries at the operand limit.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task IfElseAtOperandLimitReleasesThreeEntries()
    {
        const int operandLimit = 48;
        const int selectionOperands = 4;
        const byte zero = 139;
        const byte one = 140;
        const byte escape = 12;
        const byte ifElse = 22;
        const byte drop = 18;
        const byte endChar = 14;
        var prefix = Enumerable.Repeat(zero, operandLimit - selectionOperands);
        var drops = RepeatBytes([escape, drop], operandLimit - 1);
        byte[] filledStack = [.. prefix, zero, one, zero, zero, escape, ifElse, zero, zero, zero];
        var atLimit = GlyphTypefaceCffContractTests.CreateFace(CreateCff([.. filledStack, .. drops, endChar]));
        var aboveLimit = GlyphTypefaceCffContractTests.CreateFace(CreateCff([.. filledStack, zero, .. drops, escape, drop, endChar]));

        await Assert.That(atLimit.AdvanceWidths[FaultyGlyph]).IsEqualTo(0D);
        await Assert.That(() => aboveLimit.AdvanceWidths[FaultyGlyph]).ThrowsExactly<InvalidDataException>();
        await Assert.That(aboveLimit.LeftSideBearings[ControlGlyph]).IsEqualTo(ControlBearing);
    }

    /// <summary>Repeated calls to shared subroutines use a separate per-glyph budget.</summary>
    /// <param name="levels">The number of subroutines that each call the preceding one four times.</param>
    /// <param name="storage">Whether the leaf subroutine reads and writes transient storage.</param>
    /// <param name="exceedsBudget">Whether the expanded subroutine tokens exceed the budget.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(5, false, false)] // 4,093 subroutine tokens.
    [Arguments(6, false, true)] // 16,381 subroutine tokens.
    [Arguments(4, true, false)] // 2,045 subroutine tokens.
    [Arguments(5, true, true)] // 8,189 subroutine tokens.
    public async Task GlyphDecodingBoundsExpandedSubroutineTokens(int levels, bool storage, bool exceedsBudget)
    {
        const byte firstSubroutine = 32;
        const byte callGlobal = 29;
        const byte returnOperator = 11;
        const byte endChar = 14;
        const byte relativeMove = 21;
        const byte relativeLine = 5;
        const byte zero = 139;
        const byte hundred = 239;
        const byte escape = 12;
        const byte put = 20;
        const byte get = 21;
        var subroutines = new byte[levels + 1][];
        subroutines[0] = storage ? [zero, escape, get, zero, escape, put, returnOperator] : [returnOperator];
        for (var level = 1; level < subroutines.Length; level++)
        {
            var target = (byte)(firstSubroutine + level - 1);
            subroutines[level] = [target, callGlobal, target, callGlobal, target, callGlobal, target, callGlobal, returnOperator];
        }

        var face = GlyphTypefaceCffContractTests.CreateFace(CreateCff(
            [(byte)(firstSubroutine + levels), callGlobal, zero, zero, relativeMove, hundred, hundred, relativeLine, endChar],
            globalSubroutines: subroutines));

        if (exceedsBudget)
        {
            await Assert.That(() => face.AdvanceWidths[FaultyGlyph]).ThrowsExactly<InvalidDataException>();
            await Assert.That(() => face.GetGlyphOutline(FaultyGlyph, UnitsPerEm, 0)).ThrowsExactly<InvalidDataException>();
        }
        else
        {
            const int size = 100;
            await Assert.That(face.AdvanceWidths[FaultyGlyph]).IsEqualTo(0D);
            await Assert.That(face.GetGlyphOutline(FaultyGlyph, UnitsPerEm, 0).Bounds).IsEqualTo(new(0, -size, size, size));
        }

        await Assert.That(face.LeftSideBearings[ControlGlyph]).IsEqualTo(ControlBearing);
    }

    /// <summary>Glyph-wide limits apply even when a program has a small operand stack.</summary>
    /// <param name="draw">Whether the program spends its budget on lines or move operators.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task GlyphDecodingRejectsExcessiveDrawingOrInstructionCount(bool draw)
    {
        const byte move = 21;
        const byte line = 5;
        const byte zero = 139;
        const byte endChar = 14;
        const int segmentBudget = 16_384;
        const int tokenBudget = 65_536;
        const int tokensPerCommand = 3;
        var commandCount = draw ? segmentBudget + 1 : (tokenBudget / tokensPerCommand) + 1;
        var program = new byte[(tokensPerCommand * (commandCount + 1)) + 1];
        program[0] = zero;
        program[1] = zero;
        program[tokensPerCommand - 1] = move;
        for (var index = tokensPerCommand; index < program.Length - 1; index += tokensPerCommand)
        {
            program[index] = zero;
            program[index + 1] = zero;
            program[index + tokensPerCommand - 1] = draw ? line : move;
        }

        program[^1] = endChar;
        var face = GlyphTypefaceCffContractTests.CreateFace(CreateCff(program));

        await Assert.That(() => face.AdvanceWidths[FaultyGlyph]).ThrowsExactly<InvalidDataException>();
        await Assert.That(() => face.GetGlyphOutline(FaultyGlyph, UnitsPerEm, 0)).ThrowsExactly<InvalidDataException>();
        await Assert.That(face.LeftSideBearings[ControlGlyph]).IsEqualTo(ControlBearing);
    }

    /// <summary>Each escaped operator consumes one token from the glyph-wide budget.</summary>
    /// <param name="pair">A pair of escaped operators that preserves the operand and stack depth.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("0C1B0C12")] // dup, drop.
    [Arguments("0C050C05")] // not, not.
    public async Task EscapedOperatorsConsumeGlyphInstructionBudget(string pair)
    {
        const int tokenBudget = 65_536;
        const int fixedTokens = 2;
        const int tokensPerPair = 2;
        const byte zero = 139;
        const byte escape = 12;
        const byte abs = 9;
        const byte endChar = 14;
        var pairs = RepeatBytes(Convert.FromHexString(pair), (tokenBudget - fixedTokens) / tokensPerPair);
        byte[] program = [zero, .. pairs, endChar];
        var atLimit = GlyphTypefaceCffContractTests.CreateFace(CreateCff(program));
        var aboveLimit = GlyphTypefaceCffContractTests.CreateFace(CreateCff([.. program.AsSpan(0, program.Length - 1), escape, abs, endChar]));

        await Assert.That(atLimit.AdvanceWidths[FaultyGlyph]).IsEqualTo(0D);
        await Assert.That(() => aboveLimit.AdvanceWidths[FaultyGlyph]).ThrowsExactly<InvalidDataException>();
        await Assert.That(() => aboveLimit.GetGlyphOutline(FaultyGlyph, UnitsPerEm, 0)).ThrowsExactly<InvalidDataException>();
        await Assert.That(aboveLimit.LeftSideBearings[ControlGlyph]).IsEqualTo(ControlBearing);
    }

    /// <summary>Unsupported Top DICT features fail when first requesting CFF metrics or outlines.</summary>
    /// <param name="hex">The unsupported CFF DICT operator and operands.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("8B8B8B0C1E")] // CID-keyed ROS.
    [Arguments("8C8B8B8C8B8B0C07")] // Nondefault FontMatrix.
    public async Task UnsupportedTopDictionaryFailsAtFirstCffUse(string hex)
    {
        const int endChar = 14;
        var face = GlyphTypefaceCffContractTests.CreateFace(CreateCff([endChar], topDictionary: Convert.FromHexString(hex)));

        await Assert.That(face.GlyphCount).IsEqualTo(GlyphCount);
        await Assert.That(face.CharacterToGlyphMap['A']).IsEqualTo(FaultyGlyph);
        await Assert.That(() => face.LeftSideBearings[ControlGlyph]).ThrowsExactly<NotSupportedException>();
        await Assert.That(() => face.GetGlyphOutline(ControlGlyph, UnitsPerEm, 0)).ThrowsExactly<NotSupportedException>();
    }

    /// <summary>RPF rejects a CFF1 paint metadata operator without exactly one operand.</summary>
    /// <param name="hex">The malformed CFF DICT entry.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("0C05")] // Missing PaintType operand.
    [Arguments("8B8D0C05")] // Excess PaintType operand.
    [Arguments("0C08")] // Missing StrokeWidth operand.
    [Arguments("8BBD0C08")] // Excess StrokeWidth operand.
    public async Task InvalidPaintMetadataArityFailsAtFirstCffUse(string hex)
    {
        const int endChar = 14;
        var face = GlyphTypefaceCffContractTests.CreateFace(CreateCff([endChar], topDictionary: Convert.FromHexString(hex)));

        await Assert.That(face.GlyphCount).IsEqualTo(GlyphCount);
        await Assert.That(() => face.AdvanceWidths[ControlGlyph]).ThrowsExactly<InvalidDataException>();
        await Assert.That(() => face.GetGlyphOutline(ControlGlyph, UnitsPerEm, 0)).ThrowsExactly<InvalidDataException>();
    }

    /// <summary>CFF2 preserves horizontal-table metrics and rejects operations that require an outline.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task Cff2PreservesHorizontalTableMetrics()
    {
        const int endChar = 14;
        const uint cff2Tag = 0x43464632;
        const double expectedAdvance = 0.6;
        const double expectedLeft = 0.12;
        var font = CreateCff([endChar]);
        BinaryPrimitives.WriteUInt32BigEndian(font.AsSpan(FindCffRecord(font)), cff2Tag);
        var face = GlyphTypefaceCffContractTests.CreateFace(font);

        await Assert.That(face.GlyphCount).IsEqualTo(GlyphCount);
        await Assert.That(face.CharacterToGlyphMap['A']).IsEqualTo(FaultyGlyph);
        await Assert.That(face.AdvanceWidths[FaultyGlyph]).IsEqualTo(expectedAdvance);
        await Assert.That(face.LeftSideBearings[FaultyGlyph]).IsEqualTo(expectedLeft);
        await Assert.That(() => face.RightSideBearings[FaultyGlyph]).ThrowsExactly<NotSupportedException>();
        await Assert.That(() => face.GetGlyphOutline(ControlGlyph, UnitsPerEm, 0)).ThrowsExactly<NotSupportedException>();
    }

    /// <summary>A malformed INDEX is detected when first requesting CFF metrics or an outline.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task InvalidIndexFailsAtFirstCffUse()
    {
        const int nameIndexOffsetSize = 6;
        const int endChar = 14;
        const int tableOffsetField = 8;
        var font = CreateCff([endChar]);
        var record = FindCffRecord(font);
        var table = checked((int)BinaryPrimitives.ReadUInt32BigEndian(font.AsSpan(record + tableOffsetField)));
        font[table + nameIndexOffsetSize] = 0;
        var face = GlyphTypefaceCffContractTests.CreateFace(font);

        await Assert.That(face.GlyphCount).IsEqualTo(GlyphCount);
        await Assert.That(face.CharacterToGlyphMap['A']).IsEqualTo(FaultyGlyph);
        await Assert.That(() => face.LeftSideBearings[ControlGlyph]).ThrowsExactly<InvalidDataException>();
        await Assert.That(() => face.GetGlyphOutline(ControlGlyph, UnitsPerEm, 0)).ThrowsExactly<InvalidDataException>();
    }

    /// <summary>Locates the CFF table record in the fixture SFNT directory.</summary>
    /// <param name="font">The complete independent SFNT bytes.</param>
    /// <returns>The byte offset of the CFF directory record.</returns>
    private static int FindCffRecord(byte[] font)
    {
        const uint cffTag = 0x43464620;
        const int tableCountOffset = 4;
        const int directoryStart = 12;
        const int recordLength = 16;
        var tableCount = BinaryPrimitives.ReadUInt16BigEndian(font.AsSpan(tableCountOffset));
        for (var index = 0; index < tableCount; index++)
        {
            var record = directoryStart + (index * recordLength);
            if (BinaryPrimitives.ReadUInt32BigEndian(font.AsSpan(record)) == cffTag)
            {
                return record;
            }
        }

        throw new InvalidOperationException("The controlled fixture has no CFF table.");
    }

    /// <summary>Repeats a sequence of charstring bytes.</summary>
    /// <param name="sequence">The byte sequence to repeat.</param>
    /// <param name="count">The number of repetitions.</param>
    /// <returns>The concatenated sequences.</returns>
    private static byte[] RepeatBytes(ReadOnlySpan<byte> sequence, int count)
    {
        var bytes = new byte[sequence.Length * count];
        for (var offset = 0; offset < bytes.Length; offset += sequence.Length)
        {
            sequence.CopyTo(bytes.AsSpan(offset));
        }

        return bytes;
    }
}

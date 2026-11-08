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

    /// <summary>The hexadecimal Type 2 instruction for a zero-length relative line.</summary>
    private const string ZeroLengthRelativeLine = "8B8B05";

    /// <summary>Retains CFF1 Top DICT validation when high design units suppress the outline.</summary>
    /// <param name="hex">The unsupported CFF DICT operator and operands.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("8C0C06")] // CharstringType 1.
    [Arguments("8C8B8B8C8B8B0C07")] // Out-of-range FontMatrix scale.
    public async Task UnsupportedTopDictionaryStillFailsInHighDesignUnitsFallback(string hex)
    {
        const int unitsPerEm = 13_108;
        var face = GlyphTypefaceCffContractTests.CreateFace(CreateCff(
            GlyphTypefaceCffContractTests.MixedOutline(),
            topDictionary: Convert.FromHexString(hex),
            unitsPerEm: unitsPerEm));

        await Assert.That(face.GlyphCount).IsEqualTo(GlyphCount);
        await Assert.That(() => face.GetGlyphOutline(FaultyGlyph, 0, 0)).ThrowsExactly<ArgumentException>();
        await Assert.That(() => face.GetGlyphOutline(FaultyGlyph, double.PositiveInfinity, 0)).ThrowsExactly<NotSupportedException>();
        await Assert.That(() => face.AdvanceWidths[FaultyGlyph]).ThrowsExactly<NotSupportedException>();
        await Assert.That(() => face.GetGlyphOutline(FaultyGlyph, unitsPerEm, 0)).ThrowsExactly<NotSupportedException>();
    }

    /// <summary>Rejects high-design-scale name-keyed matrices outside the supported expansion profiles.</summary>
    /// <param name="factor">The horizontal multiplier of the reciprocal design scale.</param>
    /// <param name="nearSupportedScale">Whether to use a horizontal diagonal one representable value from the requested scale.</param>
    /// <param name="nonuniform">Whether to use a different vertical multiplier.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(3D, false, false)]
    [Arguments(2D, true, false)]
    [Arguments(2D, false, true)]
    public async Task UnsupportedWideningFontMatrixFailsAtHighDesignUnits(double factor, bool nearSupportedScale, bool nonuniform)
    {
        const int unitsPerEm = 13_108;
        const double nonuniformVerticalFactor = 1.5;
        var scale = factor / unitsPerEm;
        var horizontal = nearSupportedScale ? Math.BitIncrement(scale) : scale;
        var vertical = nonuniform ? nonuniformVerticalFactor / unitsPerEm : horizontal;
        var face = GlyphTypefaceCffContractTests.CreateFace(CreateCff(
            GlyphTypefaceCffContractTests.MixedOutline(),
            topDictionary: CffFontMatrix(horizontal, vertical),
            unitsPerEm: unitsPerEm));

        await Assert.That(face.GlyphCount).IsEqualTo(GlyphCount);
        await Assert.That(() => face.AdvanceWidths[FaultyGlyph]).ThrowsExactly<NotSupportedException>();
        await Assert.That(() => face.GetGlyphOutline(FaultyGlyph, unitsPerEm, 0)).ThrowsExactly<NotSupportedException>();
        await Assert.That(() => face.GetGlyphOutline(FaultyGlyph, float.Epsilon, 0)).ThrowsExactly<NotSupportedException>();
    }

    /// <summary>Rejects sizes that are infinite after conversion to single precision.</summary>
    /// <param name="size">The rendering size supplied to the outline API.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(double.PositiveInfinity)]
    [Arguments(double.MaxValue)]
    public async Task NonfallbackCff1OutlineRejectsNonfiniteRenderingSizes(double size)
    {
        const int unitsPerEm = 13_107;
        var face = GlyphTypefaceCffContractTests.CreateFace(CreateCff(GlyphTypefaceCffContractTests.MixedOutline(), unitsPerEm: unitsPerEm));

        await Assert.That(() => face.GetGlyphOutline(FaultyGlyph, size, 0)).ThrowsExactly<NotSupportedException>();
    }

    /// <summary>Rejects rendering sizes that become infinite for high-design-scale CFF1 shrink matrices.</summary>
    /// <param name="size">The rendering size supplied to the outline API.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(double.PositiveInfinity)]
    [Arguments(double.MaxValue)]
    public async Task HighDesignScaleShrinkMatrixRejectsNonfiniteRenderingSizes(double size)
    {
        const int unitsPerEm = 13_108;
        const double factor = .5;
        var face = GlyphTypefaceCffContractTests.CreateFace(CreateCffUniformMatrixFace(unitsPerEm, factor, 1));

        await Assert.That(() => face.GetGlyphOutline(FaultyGlyph, size, 0)).ThrowsExactly<NotSupportedException>();
    }

    /// <summary>Rejects an outline whose projected coordinates overflow at a finite rendering size.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NonfallbackCff1OutlineRejectsCoordinateOverflow()
    {
        // Move to (3000, -3000) and draw a line to the origin.
        var face = GlyphTypefaceCffContractTests.CreateFace(CreateCff(Convert.FromHexString("1C0BB81CF448151CF4481C0BB8050E")));

        await Assert.That(() => face.GetGlyphOutline(FaultyGlyph, float.MaxValue, 0)).ThrowsExactly<InvalidDataException>();
    }

    /// <summary>TrueType retains its existing minimum outline scale.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TrueTypeOutlineRejectsTinyRenderingSize()
    {
        var face = new GlyphTypeface(new GlyphTypefaceContractTests.FontFixture(Create()).Uri);

        await Assert.That(() => face.GetGlyphOutline(FaultyGlyph, float.Epsilon, 0)).ThrowsExactly<NotSupportedException>();
    }

    /// <summary>Rejects matrices with a diagonal operand that differs from a supported uniform scale.</summary>
    /// <param name="factor">The supported factor used to derive the diagonal operands.</param>
    /// <param name="differentX">Whether the horizontal operand differs from the supported scale.</param>
    /// <param name="differentY">Whether the vertical operand differs from the supported scale.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(1, false, true)]
    [Arguments(1, true, false)]
    [Arguments(1, true, true)]
    [Arguments(.75, false, true)]
    [Arguments(.75, true, true)]
    public async Task NearSupportedFontMatrixFailsAtFirstCffUse(double factor, bool differentX, bool differentY)
    {
        const int unitsPerEm = 777;
        var diagonal = factor / unitsPerEm;
        var nearby = Math.BitIncrement(diagonal);
        var topDictionary = CffFontMatrix(differentX ? nearby : diagonal, differentY ? nearby : diagonal);
        var face = GlyphTypefaceCffContractTests.CreateFace(CreateCff(
            GlyphTypefaceCffContractTests.MixedOutline(),
            topDictionary: topDictionary,
            unitsPerEm: unitsPerEm));

        await Assert.That(face.GlyphCount).IsEqualTo(GlyphCount);
        await Assert.That(() => face.AdvanceWidths[FaultyGlyph]).ThrowsExactly<NotSupportedException>();
        await Assert.That(() => face.GetGlyphOutline(FaultyGlyph, unitsPerEm, 0)).ThrowsExactly<NotSupportedException>();
    }

    /// <summary>Both endchar components draw from the same subroutine token budget.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EndCharComponentsShareSubroutineTokenBudget()
    {
        const byte endChar = 14;
        const byte returnOperator = 11;
        const int sharedLimit = 4_096;
        const int componentCount = 2;
        const ushort accentGlyph = 3;
        const ushort independentGlyph = 4;
        const double defaultAdvance = 0.5;
        var dotSection = Convert.FromHexString("0C00");
        var composite = Convert.FromHexString("A9B3CCF7560E"); // Offset (30, 40), codes A and acute.
        var component = Convert.FromHexString("201DA9B315EF8B8BEF050E"); // Call global subroutine zero, then draw.
        var independent = Convert.FromHexString("BD8B15EF8B8BEF050E");
        var charset = Convert.FromHexString("0000AB0022007D0024007F0003");
        var atLimit = CreateFace((sharedLimit / componentCount) - 1);
        var aboveLimit = CreateFace(sharedLimit / componentCount);

        await Assert.That(atLimit.AdvanceWidths[FaultyGlyph]).IsEqualTo(defaultAdvance);
        await Assert.That(atLimit.GetGlyphOutline(FaultyGlyph, UnitsPerEm, 0).IsEmpty()).IsFalse();
        await Assert.That(aboveLimit.AdvanceWidths[ControlGlyph]).IsEqualTo(defaultAdvance);
        await Assert.That(aboveLimit.AdvanceWidths[accentGlyph]).IsEqualTo(defaultAdvance);
        await Assert.That(() => aboveLimit.AdvanceWidths[FaultyGlyph]).ThrowsExactly<InvalidDataException>();
        await Assert.That(() => aboveLimit.GetGlyphOutline(FaultyGlyph, UnitsPerEm, 0)).ThrowsExactly<InvalidDataException>();
        await Assert.That(aboveLimit.LeftSideBearings[independentGlyph]).IsEqualTo(ControlBearing);

        GlyphTypeface CreateFace(int dotSectionCount) => GlyphTypefaceCffContractTests.CreateFace(CreateCffWithCharset(
            [[endChar], composite, component, component, independent, [endChar], [endChar]],
            (charset, 0),
            encoding: [],
            predefinedEncoding: 0,
            localSubroutines: null,
            globalSubroutines: [[.. RepeatBytes(dotSection, dotSectionCount), returnOperator]]));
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

    /// <summary>Explicit and implicit stems share the cumulative limit even after masks and drawing.</summary>
    /// <param name="implicitStems">Whether the final pairs are supplied directly to the mask.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task MasksAndDrawingPreserveCumulativeStemLimit(bool implicitStems)
    {
        const byte horizontalStem = 1;
        const byte hintMask = 19;
        const byte endChar = 14;
        const int pairsPerBatch = 24;
        const int fullBatches = 3;
        const int maskBytesAtLimit = 12;
        const int left = 30;
        const int top = -140;
        const int size = 100;
        byte[] pair = [139, 149];
        byte[] draw = [169, 179, 21, 239, 139, 139, 239, 5];
        byte[] fullBatch = [.. RepeatBytes(pair, pairsPerBatch), horizontalStem];
        byte[] stemOperator = implicitStems ? [] : [horizontalStem];
        byte[] atLimit = [.. RepeatBytes(pair, pairsPerBatch - 1), .. stemOperator, hintMask, .. Enumerable.Repeat(endChar, maskBytesAtLimit), endChar];
        byte[] aboveLimit = [.. pair, .. atLimit, endChar];
        byte[] prefix = [.. draw, .. pair, horizontalStem, hintMask, endChar, .. RepeatBytes(fullBatch, fullBatches)];
        var accepted = GlyphTypefaceCffContractTests.CreateFace(CreateCff([.. prefix, .. atLimit]));
        var rejected = GlyphTypefaceCffContractTests.CreateFace(CreateCff([.. prefix, .. aboveLimit]));

        await Assert.That(accepted.GetGlyphOutline(FaultyGlyph, UnitsPerEm, 0).Bounds).IsEqualTo(new(left, top, size, size));
        await Assert.That(() => rejected.AdvanceWidths[FaultyGlyph]).ThrowsExactly<InvalidDataException>();
        await Assert.That(() => rejected.GetGlyphOutline(FaultyGlyph, UnitsPerEm, 0)).ThrowsExactly<InvalidDataException>();
        await Assert.That(rejected.LeftSideBearings[ControlGlyph]).IsEqualTo(ControlBearing);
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

    /// <summary>Random pushes exactly one operand and must fit within the 48-entry stack.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RandomAtOperandLimitRejectsOverflow()
    {
        const int operandLimit = 48;
        const byte zero = 139;
        const byte escape = 12;
        const byte random = 23;
        const byte drop = 18;
        const byte endChar = 14;
        var prefix = Enumerable.Repeat(zero, operandLimit - 1);
        var drops = RepeatBytes([escape, drop], operandLimit);
        var atLimit = GlyphTypefaceCffContractTests.CreateFace(CreateCff([.. prefix, escape, random, .. drops, endChar]));
        var aboveLimit = GlyphTypefaceCffContractTests.CreateFace(CreateCff([zero, .. prefix, escape, random, .. drops, escape, drop, endChar]));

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

    /// <summary>Repeated fractional calls to shared subroutines use a separate per-glyph budget.</summary>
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
            const int bias = 107;
            const double fraction = 0.5;
            var target = CffFixed(level - 1 - bias + fraction);
            subroutines[level] = [.. target, callGlobal, .. target, callGlobal, .. target, callGlobal, .. target, callGlobal, returnOperator];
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

    /// <summary>A trailing operand consumes a token even when a relative curve discards it.</summary>
    /// <param name="operation">The relative curve opcode in hexadecimal.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("08")]
    [Arguments("18")]
    public async Task RelativeCurveDiscardedOperandConsumesGlyphInstructionBudget(string operation)
    {
        const int tokenBudget = 65_536;
        const int fixedTokens = 12; // Width and move, six curve operands, curve, endchar.
        const double advance = 0.46;
        var move = Convert.FromHexString("C7A9B315");
        var padding = RepeatBytes(Convert.FromHexString("0C00"), tokenBudget - fixedTokens);
        var curve = Convert.FromHexString($"95969798999A{operation}0E");
        var curveWithRemainder = Convert.FromHexString($"95969798999A9B{operation}0E");
        var atLimit = GlyphTypefaceCffContractTests.CreateFace(CreateCff([.. move, .. padding, .. curve], GlyphTypefaceCffContractTests.Widths()));
        var aboveLimit = GlyphTypefaceCffContractTests.CreateFace(CreateCff([.. move, .. padding, .. curveWithRemainder], GlyphTypefaceCffContractTests.Widths()));

        await Assert.That(atLimit.AdvanceWidths[FaultyGlyph]).IsEqualTo(advance);
        await Assert.That(atLimit.GetGlyphOutline(FaultyGlyph, UnitsPerEm, 0).IsEmpty()).IsFalse();
        await Assert.That(() => aboveLimit.AdvanceWidths[FaultyGlyph]).ThrowsExactly<InvalidDataException>();
        await Assert.That(() => aboveLimit.GetGlyphOutline(FaultyGlyph, UnitsPerEm, 0)).ThrowsExactly<InvalidDataException>();
        await Assert.That(aboveLimit.LeftSideBearings[ControlGlyph]).IsEqualTo(ControlBearing);
    }

    /// <summary>Each cubic and trailing line consumes one segment from the glyph-wide budget.</summary>
    /// <param name="operation">The relative curve opcode in hexadecimal.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("08")]
    [Arguments("18")]
    public async Task RelativeCurveTrailingLineConsumesGlyphSegmentBudget(string operation)
    {
        const int segmentBudget = 16_384;
        const double advance = 0.5;
        var move = Convert.FromHexString("A9B315");
        var lines = RepeatBytes(Convert.FromHexString(ZeroLengthRelativeLine), segmentBudget - 1);
        var curve = Convert.FromHexString($"95969798999A{operation}0E");
        var curveAndLine = Convert.FromHexString($"95969798999A9B9C{operation}0E");
        var atLimit = GlyphTypefaceCffContractTests.CreateFace(CreateCff([.. move, .. lines, .. curve], GlyphTypefaceCffContractTests.Widths()));
        var aboveLimit = GlyphTypefaceCffContractTests.CreateFace(CreateCff([.. move, .. lines, .. curveAndLine], GlyphTypefaceCffContractTests.Widths()));

        await Assert.That(atLimit.AdvanceWidths[FaultyGlyph]).IsEqualTo(advance);
        await Assert.That(atLimit.GetGlyphOutline(FaultyGlyph, UnitsPerEm, 0).IsEmpty()).IsFalse();
        await Assert.That(() => aboveLimit.AdvanceWidths[FaultyGlyph]).ThrowsExactly<InvalidDataException>();
        await Assert.That(() => aboveLimit.GetGlyphOutline(FaultyGlyph, UnitsPerEm, 0)).ThrowsExactly<InvalidDataException>();
        await Assert.That(aboveLimit.LeftSideBearings[ControlGlyph]).IsEqualTo(ControlBearing);
    }

    /// <summary>Even discarded operands count toward the instruction limit for alternating curves.</summary>
    /// <param name="operation">The alternating curve opcode in hexadecimal.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("1E")]
    [Arguments("1F")]
    public async Task AlternatingCurveDiscardedOperandsConsumeGlyphInstructionBudget(string operation)
    {
        const int tokenBudget = 65_536;
        const int fixedTokens = 12; // Width, move, six operands, curve and endchar.
        const double advance = 0.46;
        var move = Convert.FromHexString("C7A9B315");
        var padding = RepeatBytes(Convert.FromHexString("0C00"), tokenBudget - fixedTokens);
        var curve = Convert.FromHexString($"959697989C78{operation}0E");
        var curveWithThirdDiscardedOperand = Convert.FromHexString($"959697989C78A0{operation}0E");
        var atLimit = GlyphTypefaceCffContractTests.CreateFace(CreateCff([.. move, .. padding, .. curve], GlyphTypefaceCffContractTests.Widths()));
        var aboveLimit = GlyphTypefaceCffContractTests.CreateFace(CreateCff([.. move, .. padding, .. curveWithThirdDiscardedOperand], GlyphTypefaceCffContractTests.Widths()));

        await Assert.That(atLimit.AdvanceWidths[FaultyGlyph]).IsEqualTo(advance);
        await Assert.That(atLimit.GetGlyphOutline(FaultyGlyph, UnitsPerEm, 0).IsEmpty()).IsFalse();
        await Assert.That(() => aboveLimit.AdvanceWidths[FaultyGlyph]).ThrowsExactly<InvalidDataException>();
        await Assert.That(() => aboveLimit.GetGlyphOutline(FaultyGlyph, UnitsPerEm, 0)).ThrowsExactly<InvalidDataException>();
        await Assert.That(aboveLimit.LeftSideBearings[ControlGlyph]).IsEqualTo(ControlBearing);
    }

    /// <summary>Each complete alternating cubic counts as one segment while the remainder adds none.</summary>
    /// <param name="operation">The alternating curve opcode in hexadecimal.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("1E")]
    [Arguments("1F")]
    public async Task AlternatingCurveCountsEachCubicTowardGlyphSegmentBudget(string operation)
    {
        const int segmentBudget = 16_384;
        const int curvesAtLimit = 2;
        const double advance = 0.5;
        var move = Convert.FromHexString("A9B315");
        var lines = RepeatBytes(Convert.FromHexString(ZeroLengthRelativeLine), segmentBudget - curvesAtLimit);
        var twoCurves = Convert.FromHexString($"95969798959697989C78{operation}0E");
        var threeCurves = Convert.FromHexString($"959697989596979895969798{operation}0E");
        var atLimit = GlyphTypefaceCffContractTests.CreateFace(CreateCff([.. move, .. lines, .. twoCurves], GlyphTypefaceCffContractTests.Widths()));
        var aboveLimit = GlyphTypefaceCffContractTests.CreateFace(CreateCff([.. move, .. lines, .. threeCurves], GlyphTypefaceCffContractTests.Widths()));

        await Assert.That(atLimit.AdvanceWidths[FaultyGlyph]).IsEqualTo(advance);
        await Assert.That(atLimit.GetGlyphOutline(FaultyGlyph, UnitsPerEm, 0).IsEmpty()).IsFalse();
        await Assert.That(() => aboveLimit.AdvanceWidths[FaultyGlyph]).ThrowsExactly<InvalidDataException>();
        await Assert.That(() => aboveLimit.GetGlyphOutline(FaultyGlyph, UnitsPerEm, 0)).ThrowsExactly<InvalidDataException>();
        await Assert.That(aboveLimit.LeftSideBearings[ControlGlyph]).IsEqualTo(ControlBearing);
    }

    /// <summary>Checks token and segment limits when a drawing operator starts at the implicit origin.</summary>
    /// <param name="instruction">The drawing operands and opcode in hexadecimal.</param>
    /// <param name="operands">The number of numeric tokens in the instruction.</param>
    /// <param name="segments">The number of segments produced by the instruction.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("959605", 2, 1)] // rlineto
    [Arguments("95969706", 3, 3)] // hlineto
    [Arguments("95969707", 3, 3)] // vlineto
    [Arguments("95969798999A9B9C19", 8, 2)] // rlinecurve
    [Arguments("95969798999A9B9C9D1A", 9, 2)] // vvcurveto
    [Arguments("95969798999A9B9C9D1B", 9, 2)] // hhcurveto
    [Arguments("95969798999A9B0C22", 7, 2)] // hflex
    [Arguments("95969798999A9B9C9D9E9FA0A10C23", 13, 2)] // flex
    [Arguments("95969798999A9B9C9D0C24", 9, 2)] // hflex1
    [Arguments("95969798999A9B9C9D9E9F0C25", 11, 2)] // flex1
    public async Task ImplicitOriginDrawingCountsGlyphTokensAndSegments(string instruction, int operands, int segments)
    {
        const int tokenBudget = 65_536;
        const int segmentBudget = 16_384;
        const int fixedTokens = 5; // Two stem operands, hstem, the drawing opcode and endchar.
        const byte endChar = 14;
        var stem = Convert.FromHexString("8B9501");
        var drawing = Convert.FromHexString(instruction);
        var dotSection = Convert.FromHexString("0C00");
        var line = Convert.FromHexString(ZeroLengthRelativeLine);
        var tokenPadding = RepeatBytes(dotSection, tokenBudget - fixedTokens - operands);
        var segmentPadding = RepeatBytes(line, segmentBudget - segments);

        await AssertDrawingBudget([.. stem, .. tokenPadding, .. drawing, endChar], [.. stem, .. tokenPadding, .. dotSection, .. drawing, endChar]);
        await AssertDrawingBudget([.. stem, .. drawing, .. segmentPadding, endChar], [.. stem, .. drawing, .. segmentPadding, .. line, endChar]);
    }

    /// <summary>Unsupported Top DICT features fail when first requesting CFF metrics or outlines.</summary>
    /// <param name="hex">The unsupported CFF DICT operator and operands.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("8B8B8B0C1E")] // CID-keyed ROS.
    [Arguments("8C8B8B8C8B8B0C07")] // Out-of-range FontMatrix scale.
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

    /// <summary>CFF2 preserves horizontal-table metrics and rejects operations that require an outline at all tested design scales.</summary>
    /// <param name="unitsPerEm">The face's design scale.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(UnitsPerEm)]
    [Arguments(13_108)]
    public async Task Cff2PreservesHorizontalTableMetrics(int unitsPerEm)
    {
        const int endChar = 14;
        const uint cff2Tag = 0x43464632;
        const double advance = 600;
        const double left = 120;
        var font = CreateCff([endChar], unitsPerEm: unitsPerEm);
        BinaryPrimitives.WriteUInt32BigEndian(font.AsSpan(FindCffRecord(font)), cff2Tag);
        var face = GlyphTypefaceCffContractTests.CreateFace(font);

        await Assert.That(face.GlyphCount).IsEqualTo(GlyphCount);
        await Assert.That(face.CharacterToGlyphMap['A']).IsEqualTo(FaultyGlyph);
        await Assert.That(face.AdvanceWidths[FaultyGlyph]).IsEqualTo(advance / unitsPerEm);
        await Assert.That(face.LeftSideBearings[FaultyGlyph]).IsEqualTo(left / unitsPerEm);
        await Assert.That(() => face.RightSideBearings[FaultyGlyph]).ThrowsExactly<NotSupportedException>();
        await Assert.That(() => face.GetGlyphOutline(ControlGlyph, unitsPerEm, 0)).ThrowsExactly<NotSupportedException>();
        await Assert.That(() => face.GetGlyphOutline(ControlGlyph, float.Epsilon, 0)).ThrowsExactly<NotSupportedException>();
        await Assert.That(() => face.GetGlyphOutline(ControlGlyph, double.PositiveInfinity, 0)).ThrowsExactly<NotSupportedException>();
    }

    /// <summary>A malformed INDEX is detected when first requesting CFF metrics or an outline.</summary>
    /// <param name="unitsPerEm">The face's design scale.</param>
    /// <param name="size">The rendering size used to request an outline.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(UnitsPerEm, (double)UnitsPerEm)]
    [Arguments(UnitsPerEm, (double)float.Epsilon)]
    [Arguments(13_108, double.PositiveInfinity)]
    public async Task InvalidIndexFailsAtFirstCffUse(int unitsPerEm, double size)
    {
        const int nameIndexOffsetSize = 6;
        const int endChar = 14;
        const int tableOffsetField = 8;
        var font = CreateCff([endChar], unitsPerEm: unitsPerEm);
        var record = FindCffRecord(font);
        var table = checked((int)BinaryPrimitives.ReadUInt32BigEndian(font.AsSpan(record + tableOffsetField)));
        font[table + nameIndexOffsetSize] = 0;
        var face = GlyphTypefaceCffContractTests.CreateFace(font);

        await Assert.That(face.GlyphCount).IsEqualTo(GlyphCount);
        await Assert.That(face.CharacterToGlyphMap['A']).IsEqualTo(FaultyGlyph);
        await Assert.That(() => face.GetGlyphOutline(ControlGlyph, double.NaN, 0)).ThrowsExactly<ArgumentException>();
        await Assert.That(() => face.GetGlyphOutline(ControlGlyph, size, 0)).ThrowsExactly<InvalidDataException>();
        await Assert.That(() => face.LeftSideBearings[ControlGlyph]).ThrowsExactly<InvalidDataException>();
    }

    /// <summary>Checks the glyph at the budget and the failure when its program exceeds the budget.</summary>
    /// <param name="atLimitProgram">The charstring that uses exactly the available budget.</param>
    /// <param name="aboveLimitProgram">The charstring that exceeds the available budget.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task AssertDrawingBudget(byte[] atLimitProgram, byte[] aboveLimitProgram)
    {
        const double advance = 0.5;
        var atLimit = GlyphTypefaceCffContractTests.CreateFace(CreateCff(atLimitProgram, GlyphTypefaceCffContractTests.Widths()));
        var aboveLimit = GlyphTypefaceCffContractTests.CreateFace(CreateCff(aboveLimitProgram, GlyphTypefaceCffContractTests.Widths()));

        await Assert.That(atLimit.AdvanceWidths[FaultyGlyph]).IsEqualTo(advance);
        await Assert.That(atLimit.GetGlyphOutline(FaultyGlyph, UnitsPerEm, 0).IsEmpty()).IsFalse();
        await Assert.That(() => aboveLimit.AdvanceWidths[FaultyGlyph]).ThrowsExactly<InvalidDataException>();
        await Assert.That(() => aboveLimit.GetGlyphOutline(FaultyGlyph, UnitsPerEm, 0)).ThrowsExactly<InvalidDataException>();
        await Assert.That(aboveLimit.LeftSideBearings[ControlGlyph]).IsEqualTo(ControlBearing);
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

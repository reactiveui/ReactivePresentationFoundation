// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media;

/// <summary>Decodes Type 2 outlines and their design-unit metrics.</summary>
internal sealed partial class OpenTypeCffFont
{
    /// <summary>The number of fractional bits in Type 2 fixed-point operands.</summary>
    private const int FractionBits = 16;

    /// <summary>The fixed-point denominator for Type 2 fractional operands.</summary>
    private const int FractionScale = 1 << FractionBits;

    /// <summary>The half-unit adjustment used for native fixed-point rounding.</summary>
    private const double HalfUnit = 0.5;

    /// <summary>The number of transient storage slots in a Type 2 glyph program.</summary>
    private const int TransientSlotCount = 32;

    /// <summary>The CFF2 limit on the operand stack of a charstring.</summary>
    private const int MaximumCff2Operands = 513;

    /// <summary>The supported single-byte Type 2 opcodes.</summary>
    private enum Type2Operator
    {
        /// <summary>The reserved zero opcode.</summary>
        ReservedZero = 0,

        /// <summary>The hstem opcode.</summary>
        HorizontalStem = 1,

        /// <summary>Reserved single-byte instruction.</summary>
        ReservedTwo = 2,

        /// <summary>The vstem opcode.</summary>
        VerticalStem = 3,

        /// <summary>The vmoveto opcode.</summary>
        VerticalMove = 4,

        /// <summary>The rlineto opcode.</summary>
        RelativeLine = 5,

        /// <summary>The hlineto opcode.</summary>
        HorizontalLine = 6,

        /// <summary>The vlineto opcode.</summary>
        VerticalLine = 7,

        /// <summary>The rrcurveto opcode.</summary>
        RelativeCurve = 8,

        /// <summary>Reserved single-byte instruction.</summary>
        ReservedNine = 9,

        /// <summary>The callsubr opcode.</summary>
        CallLocal = 10,

        /// <summary>The return opcode.</summary>
        Return = 11,

        /// <summary>The operator escape opcode.</summary>
        Escape = 12,

        /// <summary>Reserved single-byte instruction.</summary>
        ReservedThirteen = 13,

        /// <summary>The endchar opcode.</summary>
        EndChar = 14,

        /// <summary>The CFF2 vsindex opcode.</summary>
        VariationIndex = 15,

        /// <summary>The CFF2 blend opcode.</summary>
        Blend = 16,

        /// <summary>Reserved single-byte instruction.</summary>
        ReservedSeventeen = 17,

        /// <summary>The hstemhm opcode.</summary>
        HorizontalStemMask = 18,

        /// <summary>The hintmask opcode.</summary>
        HintMask = 19,

        /// <summary>The cntrmask opcode.</summary>
        CounterMask = 20,

        /// <summary>The rmoveto opcode.</summary>
        RelativeMove = 21,

        /// <summary>The hmoveto opcode.</summary>
        HorizontalMove = 22,

        /// <summary>The vstemhm opcode.</summary>
        VerticalStemMask = 23,

        /// <summary>The rcurveline opcode.</summary>
        CurveLine = 24,

        /// <summary>The rlinecurve opcode.</summary>
        LineCurve = 25,

        /// <summary>The vvcurveto opcode.</summary>
        VerticalCurve = 26,

        /// <summary>The hhcurveto opcode.</summary>
        HorizontalCurve = 27,

        /// <summary>The callgsubr opcode.</summary>
        CallGlobal = 29,

        /// <summary>The vhcurveto opcode.</summary>
        VerticalHorizontalCurve = 30,

        /// <summary>The hvcurveto opcode.</summary>
        HorizontalVerticalCurve = 31,
    }

    /// <summary>The supported escaped Type 2 opcodes.</summary>
    private enum EscapedOperator
    {
        /// <summary>The obsolete dotsection opcode.</summary>
        DotSection = 0,

        /// <summary>The and opcode.</summary>
        And = 3,

        /// <summary>The or opcode.</summary>
        Or = 4,

        /// <summary>The not opcode.</summary>
        Not = 5,

        /// <summary>The abs opcode.</summary>
        Absolute = 9,

        /// <summary>The add opcode.</summary>
        Add = 10,

        /// <summary>The sub opcode.</summary>
        Subtract = 11,

        /// <summary>The div opcode.</summary>
        Divide = 12,

        /// <summary>The neg opcode.</summary>
        Negate = 14,

        /// <summary>The eq opcode.</summary>
        Equal = 15,

        /// <summary>The drop opcode.</summary>
        Drop = 18,

        /// <summary>The put opcode.</summary>
        Put = 20,

        /// <summary>The get opcode.</summary>
        Get = 21,

        /// <summary>The ifelse opcode.</summary>
        IfElse = 22,

        /// <summary>The random opcode.</summary>
        Random = 23,

        /// <summary>The mul opcode.</summary>
        Multiply = 24,

        /// <summary>The sqrt opcode.</summary>
        SquareRoot = 26,

        /// <summary>The dup opcode.</summary>
        Duplicate = 27,

        /// <summary>The exch opcode.</summary>
        Exchange = 28,

        /// <summary>The index opcode.</summary>
        Index = 29,

        /// <summary>The roll opcode.</summary>
        Roll = 30,

        /// <summary>The hflex opcode.</summary>
        HorizontalFlex = 34,

        /// <summary>The flex opcode.</summary>
        RelativeFlex = 35,

        /// <summary>The hflex1 opcode.</summary>
        HorizontalFlexWithEndpoint = 36,

        /// <summary>The flex1 opcode.</summary>
        AxisFlexWithEndpoint = 37,
    }

    /// <summary>Reads the WPF design-unit advance and rounded control bounds or fallback bearings.</summary>
    /// <param name="glyphId">The validated glyph index.</param>
    /// <param name="metrics">The retained SFNT metrics used when the native scaler falls back.</param>
    /// <returns>The effective design metrics.</returns>
    internal GlyphMetrics ReadGlyphMetrics(int glyphId, OpenTypeFontMetrics metrics)
    {
        if (!UsesGlyphFallback && Decode(glyphId, null, 0, italicSimulation: false) is { } decoded)
        {
            // A CFF2 charstring has no width; the advance is the one of the hmtx table.
            return _isCff2 ? decoded with { Advance = metrics.GetAdvanceWidth(glyphId) } : decoded;
        }

        // The native fallback uses hmtx with a zero-width, zero-height glyph box.
        var leftBearing = metrics.GetLeftSideBearing(glyphId);
        return new(metrics.GetAdvanceWidth(glyphId), leftBearing, 0, leftBearing, 0);
    }

    /// <summary>Creates a frozen, unhinted outline at the font's design scale.</summary>
    /// <param name="glyphId">The validated glyph index.</param>
    /// <param name="renderingEmSize">The positive rendering size, which may be infinite.</param>
    /// <param name="italicSimulation">Whether to shear the outline after the design matrix.</param>
    /// <returns>The complete geometry in rendering coordinates.</returns>
    internal StreamGeometry ReadGlyphGeometry(int glyphId, float renderingEmSize, bool italicSimulation)
    {
        StreamGeometry? geometry = null;
        if (!UsesGlyphFallback)
        {
            // The native outline retains its contours with zero, infinite or NaN projected coordinates.
            var fixedScale = renderingEmSize / FractionScale / _unitsPerEm;
            var candidate = new StreamGeometry { FillRule = FillRule.Nonzero };
            using var context = candidate.Open();
            if (Decode(glyphId, context, fixedScale, italicSimulation) is not null)
            {
                geometry = candidate;
            }
        }

        geometry ??= new StreamGeometry { FillRule = FillRule.Nonzero };
        geometry.Freeze();
        return geometry;
    }

    /// <summary>Executes the indexed glyph program with its own operand stack and transient storage.</summary>
    /// <param name="glyphId">The validated glyph index.</param>
    /// <param name="context">The geometry writer, when rendering.</param>
    /// <param name="fixedScale">The rendering scale for 16.16 coordinates.</param>
    /// <param name="italicSimulation">Whether to shear rendered outline points.</param>
    /// <returns>The decoded design metrics, or null when the glyph requires fallback.</returns>
    private GlyphMetrics? Decode(int glyphId, StreamGeometryContext? context, float fixedScale, bool italicSimulation)
    {
        Span<double> operands = stackalloc double[MaximumCff2Operands];
        Span<double> transientValues = stackalloc double[TransientSlotCount];
        transientValues.Clear();
        var decoder = new Decoder(this, GetGlyphDictionary(glyphId), operands[..(_isCff2 ? MaximumCff2Operands : MaximumOperands)], transientValues, context, fixedScale, italicSimulation);
        try
        {
            _ = decoder.Execute(_charStrings.Get(_data.Span, glyphId), 0);
            decoder.ExecuteComposite(glyphId);
        }
        catch (InvalidDataException) when (decoder.RequiresFallback)
        {
            return null;
        }

        return decoder.GetMetrics();
    }

    /// <summary>The effective CFF1 design metrics.</summary>
    /// <param name="Advance">The glyph advance width.</param>
    /// <param name="XMin">The outward-rounded left control bound.</param>
    /// <param name="YMin">The outward-rounded bottom control bound.</param>
    /// <param name="XMax">The outward-rounded right control bound.</param>
    /// <param name="YMax">The outward-rounded top control bound.</param>
    internal readonly record struct GlyphMetrics(int Advance, int XMin, int YMin, int XMax, int YMax);

    /// <summary>The two StandardEncoding codes and the accent origin from a composite endchar.</summary>
    /// <param name="BaseCode">The StandardEncoding code of the base.</param>
    /// <param name="AccentCode">The StandardEncoding code of the accent.</param>
    /// <param name="AccentOrigin">The accent offset in charstring coordinates.</param>
    private readonly record struct CompositeEndChar(double BaseCode, double AccentCode, Point AccentOrigin);

    /// <summary>Executes a Type 2 charstring without hinting and accumulates its control bounds.</summary>
    /// <param name="font">The immutable CFF table and its validated indexes.</param>
    /// <param name="dictionary">The dictionary settings selected for this glyph.</param>
    /// <param name="stack">The Type 2 operand stack.</param>
    /// <param name="transientValues">The transient storage shared by the glyph and its subroutines.</param>
    /// <param name="context">The optional geometry writer.</param>
    /// <param name="fixedScale">The single-precision rendering scale for 16.16 coordinates.</param>
    /// <param name="italicSimulation">Whether to shear rendered outline points.</param>
    private ref struct Decoder(
        OpenTypeCffFont font,
        GlyphDictionary dictionary,
        Span<double> stack,
        Span<double> transientValues,
        StreamGeometryContext? context,
        float fixedScale,
        bool italicSimulation)
    {
        /// <summary>The Type 2 limit on nested subroutine calls.</summary>
        private const int MaximumSubroutineDepth = 10;

        /// <summary>The Type 2 limit on stem hints in one glyph program.</summary>
        private const int MaximumStems = 96;

        /// <summary>The maximum number of tokens executed across the glyph and its subroutines.</summary>
        private const int MaximumTokens = 65_536;

        /// <summary>The per-glyph limit on work expanded from shared subroutines.</summary>
        private const int MaximumSubroutineTokens = 4_096;

        /// <summary>The maximum number of geometry segments produced by a glyph.</summary>
        private const int MaximumSegments = 16_384;

        /// <summary>The token for a signed 16.16 Type 2 number.</summary>
        private const int FixedNumberToken = 255;

        /// <summary>The first compact integer token with a following byte.</summary>
        private const int FirstTwoByteNumberToken = 247;

        /// <summary>The diagnostic for an attempted push onto a full operand stack.</summary>
        private const string StackOverflowMessage = "CFF charstring operand stack overflow.";

        /// <summary>The diagnostic for an operation with too few operands on the stack.</summary>
        private const string StackUnderflowMessage = "CFF charstring operand stack underflow.";

        /// <summary>The x and y deltas in a relative line.</summary>
        private const int LineOperands = 2;

        /// <summary>The three pairs of deltas in a relative cubic.</summary>
        private const int CubicOperands = 6;

        /// <summary>The deltas per compact cubic with axis-aligned tangents.</summary>
        private const int CompactCubicOperands = 4;

        /// <summary>The deltas in a pair of relative cubics.</summary>
        private const int FlexOperands = CubicOperands * 2;

        /// <summary>The third relative coordinate slot.</summary>
        private const int Control2X = 2;

        /// <summary>The fourth relative coordinate slot.</summary>
        private const int Control2Y = 3;

        /// <summary>The fifth relative coordinate slot.</summary>
        private const int EndpointX = 4;

        /// <summary>The sixth relative coordinate slot.</summary>
        private const int EndpointY = 5;

        /// <summary>The fixed-size Type 2 operand stack.</summary>
        private readonly Span<double> _stack = stack;

        /// <summary>The fixed-size Type 2 transient storage.</summary>
        private readonly Span<double> _transientValues = transientValues;

        /// <summary>The number of occupied stack entries.</summary>
        private int _count;

        /// <summary>The number of stem hints used to compute mask lengths.</summary>
        private int _stems;

        /// <summary>The number of tokens executed across all calls.</summary>
        private int _tokens;

        /// <summary>The number of tokens executed inside local and global subroutines.</summary>
        private int _subroutineTokens;

        /// <summary>The number of drawn lines and curves.</summary>
        private int _segments;

        /// <summary>Whether the first width-bearing operator has run.</summary>
        private bool _readWidth = font._isCff2;

        /// <summary>The glyph's unrounded advance width.</summary>
        private double _advance = dictionary.Private.DefaultWidth;

        /// <summary>The random sequence state shared by the glyph, its subroutines and its components.</summary>
        private uint _randomState = dictionary.Private.InitialRandomSeed;

        /// <summary>The CFF2 item variation data whose regions the next blend operator uses.</summary>
        private int _variationIndex = dictionary.Private.VariationIndex;

        /// <summary>The root endchar request, retained while both components execute.</summary>
        private CompositeEndChar? _composite;

        /// <summary>Whether the current contour has emitted its first segment.</summary>
        private bool _startedContour;

        /// <summary>The current design-space point.</summary>
        private Point _current;

        /// <summary>The minimum control x coordinate.</summary>
        private double _minimumX = double.PositiveInfinity;

        /// <summary>The minimum control y coordinate.</summary>
        private double _minimumY = double.PositiveInfinity;

        /// <summary>The maximum control x coordinate.</summary>
        private double _maximumX = double.NegativeInfinity;

        /// <summary>The maximum control y coordinate.</summary>
        private double _maximumY = double.NegativeInfinity;

        /// <summary>Gets a value indicating whether decoding encountered invalid Type 2 program data.</summary>
        internal bool RequiresFallback { get; private set; }

        /// <summary>Returns the rounded advance and the outward-rounded control envelope.</summary>
        /// <returns>The design metrics, with zero bounds for a glyph without segments.</returns>
        internal GlyphMetrics GetMetrics()
        {
            var width = dictionary.Matrix is { } matrix ? RoundFixed(matrix.A * _advance) : TransformDesignValue(_advance);
            var advance = unchecked((ushort)(int)Math.Floor(width + HalfUnit));
            return _segments == 0
                ? new(advance, 0, 0, 0, 0)
                : new(advance, (int)Math.Floor(_minimumX), (int)Math.Floor(_minimumY), (int)Math.Ceiling(_maximumX), (int)Math.Ceiling(_maximumY));
        }

        /// <summary>Executes a glyph or subroutine, sharing all interpreter state.</summary>
        /// <param name="program">The bounded byte span for this invocation.</param>
        /// <param name="depth">The current subroutine nesting depth.</param>
        /// <returns>True if endchar finished the glyph, or false if a subroutine returned.</returns>
        internal bool Execute(ReadOnlySpan<byte> program, int depth)
        {
            while (!program.IsEmpty)
            {
                _tokens++;
                Require(_tokens <= MaximumTokens, "CFF charstring token limit exceeded.");
                if (depth > 0)
                {
                    _subroutineTokens++;
                    Require(_subroutineTokens <= MaximumSubroutineTokens, "CFF subroutine token limit exceeded.");
                }

                var token = ReadByte(ref program);
                if (token is ShortIntegerToken or >= FirstCompactIntegerToken)
                {
                    PushNumber(token, ref program);
                    continue;
                }

                var operation = (Type2Operator)token;
                if (IsTerminator(operation))
                {
                    return EndProgram(operation, depth);
                }

                if (ExecuteOperator(operation, ref program, depth))
                {
                    return true;
                }
            }

            if (font._isCff2)
            {
                // A CFF2 charstring ends with its data, and a subroutine returns when its data ends.
                if (depth > 0)
                {
                    return false;
                }

                Finish();
                return true;
            }

            throw MalformedGlyph("CFF charstring or subroutine has no terminator.");
        }

        /// <summary>Executes the two component charstrings after the root program and its subroutines have ended.</summary>
        /// <param name="glyphId">The glyph containing the composite endchar.</param>
        internal void ExecuteComposite(int glyphId)
        {
            if (_composite is not { } composite)
            {
                return;
            }

            var accentComponent = font.GetCompositeGlyph(composite.AccentCode);
            var baseComponent = font.GetCompositeGlyph(composite.BaseCode);
            if (accentComponent is not int accentGlyph || baseComponent is not int baseGlyph || accentGlyph == glyphId || baseGlyph == glyphId)
            {
                throw MalformedGlyph("Invalid CFF endchar composite component.");
            }

            // The native scaler emits the accent first and uses its width even when it draws no contour.
            ExecuteComponent(accentGlyph, composite.AccentOrigin);
            var advance = _advance;
            ExecuteComponent(baseGlyph, default);
            _advance = advance;
        }

        /// <summary>Determines whether the escaped opcode performs arithmetic.</summary>
        /// <param name="operation">The escaped opcode.</param>
        /// <returns>Whether the operation performs arithmetic.</returns>
        private static bool IsArithmeticOperator(EscapedOperator operation) =>
            operation is EscapedOperator.Absolute or EscapedOperator.Negate or EscapedOperator.SquareRoot
                or EscapedOperator.Add or EscapedOperator.Subtract or EscapedOperator.Multiply or EscapedOperator.Divide;

        /// <summary>Rounds a raw 16.16 result to the nearest integer, with ties away from zero, and clamps it to the signed range.</summary>
        /// <param name="numerator">The product of two signed operands, or the dividend scaled by the fixed-point denominator.</param>
        /// <param name="denominator">The fixed-point denominator for multiplication, or the raw divisor for division.</param>
        /// <returns>The rounded and saturated raw 16.16 result.</returns>
        private static int RoundAndSaturateFixedRatio(long numerator, int denominator)
        {
            if (denominator == 0)
            {
                return numerator < 0 ? int.MinValue : int.MaxValue;
            }

            const int midpointDivisor = 2;
            var divisorMagnitude = Math.Abs((long)denominator);
            var magnitude = (Math.Abs(numerator) + (divisorMagnitude / midpointDivisor)) / divisorMagnitude;
            var negative = (numerator < 0) != (denominator < 0);
            return (int)Math.Clamp(negative ? -magnitude : magnitude, int.MinValue, int.MaxValue);
        }

        /// <summary>Identifies the supported Boolean and conditional operators.</summary>
        /// <param name="operation">The escaped opcode.</param>
        /// <returns>Whether the operation is conditional.</returns>
        private static bool IsConditionalOperator(EscapedOperator operation) =>
            operation is EscapedOperator.And or EscapedOperator.Or or EscapedOperator.Not or EscapedOperator.Equal or EscapedOperator.IfElse;

        /// <summary>Wraps a sum of exact 16.16 values to the native signed range.</summary>
        /// <param name="value">The unwrapped sum in charstring units.</param>
        /// <returns>The wrapped sum.</returns>
        private static double WrapFixedSum(double value) => unchecked((int)(long)(value * FractionScale)) / (double)FractionScale;

        /// <summary>Rounds a design-space value to signed 16.16 precision, saturating at its limits.</summary>
        /// <param name="value">The design-space value.</param>
        /// <returns>The rounded value.</returns>
        private static double RoundFixed(double value) =>
            Math.Clamp(Math.Round(value * FractionScale, MidpointRounding.AwayFromZero), int.MinValue, int.MaxValue) / FractionScale;

        /// <summary>Offsets a charstring point, wrapping both signed 16.16 coordinates.</summary>
        /// <param name="point">The current charstring point.</param>
        /// <param name="dx">The relative horizontal displacement.</param>
        /// <param name="dy">The relative vertical displacement.</param>
        /// <returns>The new charstring point.</returns>
        private static Point Offset(Point point, double dx, double dy) =>
            new(WrapFixedSum(point.X + dx), WrapFixedSum(point.Y + dy));

        /// <summary>Checks Type 2 program data before using it.</summary>
        /// <param name="condition">Whether the program data is valid.</param>
        /// <param name="message">The diagnostic for the malformed glyph.</param>
        private void RequireGlyphData(bool condition, string message)
        {
            if (condition)
            {
                return;
            }

            throw MalformedGlyph(message);
        }

        /// <summary>Marks a decoding error for recovery at the glyph boundary.</summary>
        /// <param name="message">The diagnostic for the malformed glyph.</param>
        /// <returns>The exception to throw.</returns>
        private InvalidDataException MalformedGlyph(string message)
        {
            RequiresFallback = true;
            return new(message);
        }

        /// <summary>Ends a glyph or returns from a subroutine after validating its final token.</summary>
        /// <param name="operation">The terminating Type 2 opcode.</param>
        /// <param name="depth">The current subroutine nesting depth.</param>
        /// <returns>Whether the terminating operator ended the glyph.</returns>
        private bool EndProgram(Type2Operator operation, int depth)
        {
            if (operation == Type2Operator.Return)
            {
                RequireGlyphData(depth > 0, "Invalid CFF return outside a subroutine.");
                return false;
            }

            Finish();
            return true;
        }

        /// <summary>Reads and pushes one encoded Type 2 operand.</summary>
        /// <param name="token">The operand's leading byte.</param>
        /// <param name="program">The remaining program bytes.</param>
        private void PushNumber(byte token, ref ReadOnlySpan<byte> program)
        {
            Require(_count < _stack.Length, StackOverflowMessage);
            var remainingBytes = token switch
            {
                FixedNumberToken => sizeof(int),
                ShortIntegerToken => sizeof(short),
                >= FirstTwoByteNumberToken => 1,
                _ => 0,
            };
            RequireGlyphData(program.Length >= remainingBytes, "Truncated CFF charstring operand.");
            _stack[_count] = token == FixedNumberToken ? ReadInt32(ref program) / (double)FractionScale : ReadNumber(token, ref program);
            _count++;
        }

        /// <summary>Executes a nonterminating Type 2 operator.</summary>
        /// <param name="operation">The Type 2 opcode.</param>
        /// <param name="program">The remaining program bytes.</param>
        /// <param name="depth">The current subroutine nesting depth.</param>
        /// <returns>Whether a subroutine ended the glyph.</returns>
        private bool ExecuteOperator(Type2Operator operation, ref ReadOnlySpan<byte> program, int depth)
        {
            if (operation is Type2Operator.CallLocal or Type2Operator.CallGlobal)
            {
                var subroutines = operation == Type2Operator.CallGlobal ? font._globalSubroutines : dictionary.LocalSubroutines;
                return CallSubroutine(subroutines, depth);
            }

            if (operation is Type2Operator.HorizontalStem or Type2Operator.VerticalStem or Type2Operator.HorizontalStemMask or Type2Operator.VerticalStemMask)
            {
                ReadStems();
                return false;
            }

            if (operation is Type2Operator.HintMask or Type2Operator.CounterMask)
            {
                ReadMask(ref program);
                return false;
            }

            ExecutePathOperator(operation, ref program);
            return false;
        }

        /// <summary>Executes an escaped, move, or ordinary path operator.</summary>
        /// <param name="operation">The Type 2 opcode.</param>
        /// <param name="program">The remaining program bytes.</param>
        private void ExecutePathOperator(Type2Operator operation, ref ReadOnlySpan<byte> program)
        {
            if (font._isCff2 && operation is Type2Operator.VariationIndex or Type2Operator.Blend)
            {
                ExecuteVariationOperator(operation);
                return;
            }

            if (operation == Type2Operator.Escape)
            {
                ReadEscapedOperator(ref program);
                return;
            }

            if (IsReservedCff2(operation))
            {
                _count = 0;
                return;
            }

            if (operation is Type2Operator.HorizontalMove or Type2Operator.VerticalMove or Type2Operator.RelativeMove)
            {
                Move(operation);
                return;
            }

            Draw(operation);
        }

        /// <summary>Identifies explicit CFF1 program and subroutine terminators.</summary>
        /// <param name="operation">The single-byte instruction.</param>
        /// <returns>Whether the program ends at this instruction.</returns>
        private readonly bool IsTerminator(Type2Operator operation) =>
            !font._isCff2 && operation is Type2Operator.Return or Type2Operator.EndChar;

        /// <summary>Identifies CFF2 instructions that consume the operands but leave the path open.</summary>
        /// <param name="operation">The single-byte instruction.</param>
        /// <returns>Whether the instruction is reserved, including CFF1 terminators in CFF2.</returns>
        private readonly bool IsReservedCff2(Type2Operator operation) =>
            font._isCff2 && operation is Type2Operator.ReservedZero or Type2Operator.ReservedTwo or Type2Operator.ReservedNine
                or Type2Operator.Return or Type2Operator.ReservedThirteen or Type2Operator.EndChar or Type2Operator.ReservedSeventeen;

        /// <summary>Reads a two-byte operator. Only the four flex operators are defined in CFF2.</summary>
        /// <param name="program">The remaining program bytes.</param>
        private void ReadEscapedOperator(ref ReadOnlySpan<byte> program)
        {
            RequireGlyphData(!program.IsEmpty, "Truncated CFF escaped operator.");
            var operation = (EscapedOperator)ReadByte(ref program);
            if (font._isCff2 && operation is < EscapedOperator.HorizontalFlex or > EscapedOperator.AxisFlexWithEndpoint)
            {
                _count = 0;
                return;
            }

            if (operation == EscapedOperator.DotSection)
            {
                RequireGlyphData(_count == 0, "Invalid CFF dotsection operands.");
                return;
            }

            ExecuteEscapedOperator(operation);
        }

        /// <summary>Executes vsindex or blend: a blend adds the deltas of the active regions, weighted by the scalars of the instance, to the default values.</summary>
        /// <param name="operation">The CFF2 variation opcode.</param>
        private void ExecuteVariationOperator(Type2Operator operation)
        {
            if (operation == Type2Operator.VariationIndex)
            {
                RequireGlyphData(_count > 0 && _stack[_count - 1] >= 0 && double.IsInteger(_stack[_count - 1]), "Invalid CFF2 vsindex operand.");
                _variationIndex = (int)_stack[_count - 1];
                _count = 0;
                return;
            }

            RequireGlyphData(_count > 0, StackUnderflowMessage);
            var blended = _stack[_count - 1];
            RequireGlyphData(blended >= 0 && double.IsInteger(blended), "Invalid CFF2 blend operand count.");
            _count--;
            RequireGlyphData(font.TryGetRegionCount(_variationIndex, out var regions), "Invalid CFF2 vsindex.");
            var deltas = (long)blended * regions;
            RequireGlyphData(blended + deltas <= _count, "Truncated CFF2 blend operands.");
            var scalars = font.GetBlendScalars(_variationIndex);
            if (scalars.Length == regions)
            {
                var first = _count - (int)blended - (int)deltas;
                for (var value = 0; value < (int)blended; value++)
                {
                    for (var region = 0; region < regions; region++)
                    {
                        _stack[first + value] += scalars[region] * _stack[first + (int)blended + (value * regions) + region];
                    }
                }
            }

            _count -= (int)deltas;
        }

        /// <summary>Executes an escaped Type 2 operator.</summary>
        /// <param name="operation">The escaped opcode.</param>
        private void ExecuteEscapedOperator(EscapedOperator operation)
        {
            var top = _count - 1;
            if (IsArithmeticOperator(operation))
            {
                ExecuteArithmeticOperator(operation);
                return;
            }

            if (IsConditionalOperator(operation))
            {
                ExecuteConditionalOperator(operation);
                return;
            }

            if (operation is EscapedOperator.Put or EscapedOperator.Get)
            {
                ExecuteTransientStorageOperator(operation);
                return;
            }

            if (operation == EscapedOperator.Random)
            {
                PushRandom();
                return;
            }

            if (operation == EscapedOperator.Drop)
            {
                RequireGlyphData(top >= 0, StackUnderflowMessage);
                _count--;
                return;
            }

            if (operation == EscapedOperator.Duplicate)
            {
                RequireGlyphData(top >= 0, StackUnderflowMessage);
                Require(_count < _stack.Length, StackOverflowMessage);
                _stack[_count] = _stack[top];
                _count++;
                return;
            }

            if (operation == EscapedOperator.Exchange)
            {
                RequireGlyphData(top > 0, StackUnderflowMessage);
                (_stack[top - 1], _stack[top]) = (_stack[top], _stack[top - 1]);
                return;
            }

            if (TryExecuteIndexedStackOperator(operation))
            {
                return;
            }

            DrawFlex(operation);
        }

        /// <summary>Pushes the next native scaler random value in the interval (0, 1].</summary>
        private void PushRandom()
        {
            const uint multiplier = 1_103_515_245;
            const uint increment = 12_345;
            Require(_count < _stack.Length, StackOverflowMessage);
            _randomState = unchecked((_randomState * multiplier) + increment);
            _stack[_count] = ((_randomState >> FractionBits) + 1) / (double)FractionScale;
            _count++;
        }

        /// <summary>Stores or reads one value in the glyph's transient array.</summary>
        /// <param name="operation">The escaped storage opcode.</param>
        private void ExecuteTransientStorageOperator(EscapedOperator operation)
        {
            var isPut = operation == EscapedOperator.Put;
            var top = _count - 1;
            RequireGlyphData(top >= (isPut ? 1 : 0), StackUnderflowMessage);
            var index = (int)Math.Floor(_stack[top]);
            RequireGlyphData(index >= 0 && index < _transientValues.Length, "Invalid CFF transient storage index.");
            if (isPut)
            {
                _transientValues[index] = _stack[top - 1];
                _count = top - 1;
                return;
            }

            _stack[top] = _transientValues[index];
        }

        /// <summary>Executes the indexed Type 2 stack operators when selected.</summary>
        /// <param name="operation">The escaped opcode.</param>
        /// <returns>Whether the operation was handled.</returns>
        private bool TryExecuteIndexedStackOperator(EscapedOperator operation)
        {
            if (operation == EscapedOperator.Index)
            {
                var top = _count - 1;
                RequireGlyphData(top > 0, StackUnderflowMessage);
                var depth = Math.Max(0, (int)Math.Floor(_stack[top]));
                RequireGlyphData(depth < top, "Invalid CFF index operand.");
                _stack[top] = _stack[top - 1 - depth];
                return true;
            }

            if (operation != EscapedOperator.Roll)
            {
                return false;
            }

            RollOperands();
            return true;
        }

        /// <summary>Consumes the roll controls and rotates the selected operands in place.</summary>
        private void RollOperands()
        {
            const int controlOperands = 2;
            var remaining = _count - controlOperands;
            RequireGlyphData(remaining >= 0, StackUnderflowMessage);
            var count = (int)Math.Floor(_stack[remaining]);
            RequireGlyphData(count >= 0 && count <= remaining, "Invalid CFF roll operand count.");
            var shift = (int)Math.Floor(_stack[remaining + 1]);
            _count = remaining;
            if (count <= 1)
            {
                return;
            }

            var rotation = shift % count;
            if (rotation == 0)
            {
                return;
            }

            if (rotation < 0)
            {
                rotation += count;
            }

            var operands = _stack.Slice(remaining - count, count);
            operands.Reverse();
            operands[..rotation].Reverse();
            operands[rotation..].Reverse();
        }

        /// <summary>Executes arithmetic on the raw signed 16.16 operands.</summary>
        /// <param name="operation">The escaped arithmetic opcode.</param>
        private void ExecuteArithmeticOperator(EscapedOperator operation)
        {
            var top = _count - 1;
            RequireGlyphData(top >= 0, StackUnderflowMessage);
            var right = (int)(_stack[top] * FractionScale);
            if (operation is EscapedOperator.Absolute or EscapedOperator.Negate)
            {
                // The native scaler wraps even when negating the minimum signed value.
                var value = operation == EscapedOperator.Negate || right < 0 ? unchecked(-right) : right;
                _stack[top] = value / (double)FractionScale;
                return;
            }

            if (operation == EscapedOperator.SquareRoot)
            {
                // The native scaler biases the double-precision root by half a raw unit plus 1/256.
                const double roundingBias = HalfUnit + (1D / 256);
                var value = right > 0 ? (int)(Math.Sqrt((long)right * FractionScale) + roundingBias) : 0;
                _stack[top] = value / (double)FractionScale;
                return;
            }

            RequireGlyphData(top > 0, StackUnderflowMessage);
            var left = (int)(_stack[top - 1] * FractionScale);
            var result = operation switch
            {
                EscapedOperator.Add => unchecked(left + right),
                EscapedOperator.Subtract => unchecked(left - right),
                EscapedOperator.Multiply => RoundAndSaturateFixedRatio((long)left * right, FractionScale),
                EscapedOperator.Divide => RoundAndSaturateFixedRatio((long)left * FractionScale, right),
                _ => throw new ArgumentOutOfRangeException(nameof(operation)),
            };
            _stack[top - 1] = result / (double)FractionScale;
            _count--;
        }

        /// <summary>Evaluates a Type 2 Boolean operation or selects one of two stack operands.</summary>
        /// <param name="operation">The escaped conditional opcode.</param>
        private void ExecuteConditionalOperator(EscapedOperator operation)
        {
            var top = _count - 1;
            if (operation == EscapedOperator.IfElse)
            {
                const int selectionOperands = 4;
                var first = _count - selectionOperands;
                RequireGlyphData(first >= 0, StackUnderflowMessage);
                _stack[first] = _stack[top - 1] <= _stack[top] ? _stack[first] : _stack[first + 1];
                _count = first + 1;
                return;
            }

            if (operation == EscapedOperator.Not)
            {
                RequireGlyphData(top >= 0, StackUnderflowMessage);
                _stack[top] = _stack[top] == 0 ? 1 : 0;
                return;
            }

            RequireGlyphData(top > 0, StackUnderflowMessage);
            var left = (int)(_stack[top - 1] * FractionScale);
            var right = (int)(_stack[top] * FractionScale);
            var result = operation switch
            {
                EscapedOperator.And => left != 0 && right != 0,
                EscapedOperator.Or => left != 0 || right != 0,
                EscapedOperator.Equal => left == right,
                _ => throw new ArgumentOutOfRangeException(nameof(operation)),
            };
            _stack[top - 1] = result ? 1 : 0;
            _count--;
        }

        /// <summary>Consumes the optional first width operand.</summary>
        /// <param name="hasWidth">Whether the first operator received an explicit width.</param>
        /// <returns>The index of the first remaining operand.</returns>
        private int ReadWidth(bool hasWidth)
        {
            if (_readWidth)
            {
                return 0;
            }

            _readWidth = true;
            if (!hasWidth)
            {
                return 0;
            }

            _advance = WrapFixedSum(dictionary.Private.NominalWidth + _stack[0]);
            return 1;
        }

        /// <summary>Consumes stem pairs and tracks the total mask size.</summary>
        private void ReadStems()
        {
            var first = ReadWidth((_count & 1) != 0);
            var count = _count - first;
            RequireGlyphData(count > 0 && (count & 1) == 0, "Invalid CFF stem operands.");
            _stems += count / LineOperands;
            Require(_stems <= MaximumStems, "CFF stem hint limit exceeded.");
            _count = 0;
        }

        /// <summary>Consumes a hint or counter mask without applying hinting.</summary>
        /// <param name="program">The current subroutine or glyph program.</param>
        private void ReadMask(ref ReadOnlySpan<byte> program)
        {
            if (_count != 0)
            {
                ReadStems();
            }

            var length = (_stems + (BitsPerByte - 1)) / BitsPerByte;
            RequireGlyphData(program.Length >= length, "Truncated CFF hint mask.");
            program = program[length..];
        }

        /// <summary>Moves to the start of a new contour, closing the previous one implicitly.</summary>
        /// <param name="operation">The relative move opcode.</param>
        private void Move(Type2Operator operation)
        {
            var expected = operation == Type2Operator.RelativeMove ? LineOperands : 1;
            RequireGlyphData(_count >= expected && _count <= expected + 1, "Invalid CFF move operands.");
            _ = ReadWidth(_count == expected + 1);
            var first = _count - expected;
            var dx = operation == Type2Operator.VerticalMove ? 0 : _stack[first];
            var dy = operation == Type2Operator.HorizontalMove ? 0 : _stack[_count - 1];
            _current = Offset(_current, dx, dy);
            _startedContour = false;
            _count = 0;
        }

        /// <summary>Calls one local or global subroutine by its biased operand.</summary>
        /// <param name="subroutines">The subroutine INDEX.</param>
        /// <param name="depth">The current call depth.</param>
        /// <returns>Whether the called program ended the entire glyph.</returns>
        private bool CallSubroutine(Index subroutines, int depth)
        {
            Require(depth < MaximumSubroutineDepth, "Invalid CFF subroutine call or nesting limit exceeded.");
            RequireGlyphData(_count != 0, StackUnderflowMessage);
            const int firstBiasLimit = 1_240;
            const int secondBiasLimit = 33_900;
            const int firstBias = 107;
            const int secondBias = 1_131;
            const int thirdBias = 32_768;
            _count--;
            var operand = _stack[_count];
            var bias = subroutines.Count switch
            {
                < firstBiasLimit => firstBias,
                < secondBiasLimit => secondBias,
                _ => thirdBias,
            };
            var target = Math.Floor(operand) + bias;
            RequireGlyphData(target >= 0 && target < subroutines.Count, "Invalid CFF subroutine index.");
            return Execute(subroutines.Get(font._data.Span, (int)target), depth + 1);
        }

        /// <summary>Checks the final operands and captures an optional composite outline request.</summary>
        private void Finish()
        {
            if (font._isCff2)
            {
                _count = 0;
                return;
            }

            const int compositeOperands = 4;
            const int explicitCompositeOperands = compositeOperands + 1;
            if (_count is compositeOperands or explicitCompositeOperands)
            {
                // A move may precede the composite, but a drawn segment or nested endchar invalidates the glyph.
                RequireGlyphData(font._cidDictionaries is null && _segments == 0 && !_composite.HasValue, "Invalid CFF endchar composite outline.");
                var args = _stack.Slice(_count - compositeOperands, compositeOperands);
                _composite = new(args[Control2X], args[Control2Y], new(args[0], args[1]));
                return;
            }

            var first = ReadWidth(_count == 1);
            RequireGlyphData(_count == first, "Invalid CFF endchar operands.");
        }

        /// <summary>Runs one component with fresh interpreter state and the root's remaining work budget.</summary>
        /// <param name="glyphId">The component glyph.</param>
        /// <param name="origin">Its initial pen position.</param>
        private void ExecuteComponent(int glyphId, Point origin)
        {
            _count = 0;
            _transientValues.Clear();
            _stems = 0;
            _readWidth = font._isCff2;
            _advance = dictionary.Private.DefaultWidth;
            _startedContour = false;
            _current = origin;
            _ = Execute(font._charStrings.Get(font._data.Span, glyphId), 0);
        }

        /// <summary>Draws the lines or curves encoded by the current drawing operator.</summary>
        /// <param name="operation">The drawing opcode.</param>
        private void Draw(Type2Operator operation)
        {
            var args = _stack[.._count];
            if (operation == Type2Operator.RelativeLine)
            {
                RequireGlyphData(args.Length >= LineOperands && args.Length % LineOperands == 0, "Invalid CFF rlineto operands.");
                DrawLines(args);
            }
            else if (operation is Type2Operator.HorizontalLine or Type2Operator.VerticalLine)
            {
                DrawAlternatingLines(args, horizontal: operation == Type2Operator.HorizontalLine);
            }
            else if (operation is Type2Operator.RelativeCurve or Type2Operator.CurveLine)
            {
                RequireGlyphData(args.Length >= CubicOperands, "Invalid CFF relative curve operands.");

                // WPF handles both opcodes alike and draws a trailing line only for a remainder of two.
                var remainder = args.Length % CubicOperands;
                DrawCurves(args[..(args.Length - remainder)]);
                if (remainder == LineOperands)
                {
                    DrawLines(args[^LineOperands..]);
                }
            }
            else
            {
                DrawSpecializedCurves(operation, args);
            }

            _count = 0;
        }

        /// <summary>Draws mixed line and curve commands or cubics with axis-aligned tangents.</summary>
        /// <param name="operation">The specialized drawing opcode.</param>
        /// <param name="args">The encoded relative coordinate deltas.</param>
        private void DrawSpecializedCurves(Type2Operator operation, scoped ReadOnlySpan<double> args)
        {
            if (operation == Type2Operator.LineCurve)
            {
                RequireGlyphData(args.Length >= LineOperands + CubicOperands && (args.Length - CubicOperands) % LineOperands == 0, "Invalid CFF rlinecurve operands.");
                DrawLines(args[..^CubicOperands]);
                DrawCurves(args[^CubicOperands..]);
                return;
            }

            if (operation is Type2Operator.VerticalCurve or Type2Operator.HorizontalCurve)
            {
                DrawParallelCurves(args, horizontal: operation == Type2Operator.HorizontalCurve);
                return;
            }

            if (operation is Type2Operator.VerticalHorizontalCurve or Type2Operator.HorizontalVerticalCurve)
            {
                DrawAlternatingCurves(args, horizontal: operation == Type2Operator.HorizontalVerticalCurve);
                return;
            }

            RequireGlyphData(operation != Type2Operator.ReservedZero, "Invalid CFF Type 2 opcode 0.");
            throw MalformedGlyph("Unsupported CFF Type 2 operator.");
        }

        /// <summary>Draws consecutive lines with alternating horizontal and vertical displacements.</summary>
        /// <param name="args">The relative line displacements.</param>
        /// <param name="horizontal">Whether the first line follows the x axis.</param>
        private void DrawAlternatingLines(scoped ReadOnlySpan<double> args, bool horizontal)
        {
            RequireGlyphData(!args.IsEmpty, "Invalid CFF alternating line operands.");
            foreach (var distance in args)
            {
                Line(horizontal ? distance : 0, horizontal ? 0 : distance);
                horizontal = !horizontal;
            }
        }

        /// <summary>Draws relative line segments from paired offsets.</summary>
        /// <param name="args">Complete pairs of x/y deltas.</param>
        private void DrawLines(scoped ReadOnlySpan<double> args)
        {
            for (var i = 0; i < args.Length; i += LineOperands)
            {
                Line(args[i], args[i + 1]);
            }
        }

        /// <summary>Draws relative cubics from three pairs of offsets per segment.</summary>
        /// <param name="args">Complete groups of six coordinate deltas.</param>
        private void DrawCurves(scoped ReadOnlySpan<double> args)
        {
            for (var i = 0; i < args.Length; i += CubicOperands)
            {
                Curve(args[i], args[i + 1], args[i + Control2X], args[i + Control2Y], args[i + EndpointX], args[i + EndpointY]);
            }
        }

        /// <summary>Draws curves whose tangents follow the same axis.</summary>
        /// <param name="args">Curve deltas with an optional initial cross-axis delta.</param>
        /// <param name="horizontal">Whether the tangents follow the x axis.</param>
        private void DrawParallelCurves(scoped ReadOnlySpan<double> args, bool horizontal)
        {
            var extra = args.Length % CompactCubicOperands;
            RequireGlyphData(args.Length >= CompactCubicOperands && extra <= 1, "Invalid CFF parallel curve operands.");
            var firstCross = extra == 1 ? args[0] : 0;
            for (var i = extra; i < args.Length; i += CompactCubicOperands)
            {
                if (horizontal)
                {
                    Curve(args[i], firstCross, args[i + 1], args[i + Control2X], args[i + Control2Y], 0);
                }
                else
                {
                    Curve(firstCross, args[i], args[i + 1], args[i + Control2X], 0, args[i + Control2Y]);
                }

                firstCross = 0;
            }
        }

        /// <summary>Draws curves whose start and end tangents alternate between the axes.</summary>
        /// <param name="args">Curve deltas with an optional final cross-axis delta.</param>
        /// <param name="horizontal">Whether the first curve begins on the x axis.</param>
        private void DrawAlternatingCurves(scoped ReadOnlySpan<double> args, bool horizontal)
        {
            RequireGlyphData(args.Length >= CompactCubicOperands, "Invalid CFF alternating curve operands.");

            // WPF consumes one final cross-axis delta or ignores a larger remainder.
            var extra = args.Length % CompactCubicOperands;
            var end = args.Length - extra;
            for (var i = 0; i < end; i += CompactCubicOperands)
            {
                var lastCross = extra == 1 && i == end - CompactCubicOperands ? args[^1] : 0;
                if (horizontal)
                {
                    Curve(args[i], 0, args[i + 1], args[i + Control2X], lastCross, args[i + Control2Y]);
                }
                else
                {
                    Curve(0, args[i], args[i + 1], args[i + Control2X], args[i + Control2Y], lastCross);
                }

                horizontal = !horizontal;
            }
        }

        /// <summary>Draws an unhinted pair of cubics from an escaped flex operator.</summary>
        /// <param name="operation">The escaped opcode.</param>
        private void DrawFlex(EscapedOperator operation)
        {
            const int horizontalOperands = 7;
            const int horizontalWithEndpointOperands = 9;
            var a = _stack[.._count];
            if (operation == EscapedOperator.HorizontalFlex)
            {
                RequireGlyphData(a.Length == horizontalOperands, "Invalid CFF hflex operands.");
                Curve(a[0], 0, a[1], a[2], a[3], 0);
                Curve(a[4], 0, a[5], -a[2], a[6], 0);
            }
            else if (operation == EscapedOperator.RelativeFlex)
            {
                RequireGlyphData(a.Length == FlexOperands + 1, "Invalid CFF flex operands.");
                DrawCurves(a[..FlexOperands]);
            }
            else if (operation == EscapedOperator.HorizontalFlexWithEndpoint)
            {
                RequireGlyphData(a.Length == horizontalWithEndpointOperands, "Invalid CFF hflex1 operands.");
                Curve(a[0], a[1], a[2], a[3], a[4], 0);
                Curve(a[5], 0, a[6], a[7], a[8], -(a[1] + a[3] + a[7]));
            }
            else if (operation == EscapedOperator.AxisFlexWithEndpoint)
            {
                RequireGlyphData(a.Length == FlexOperands - 1, "Invalid CFF flex1 operands.");
                var dx = a[0] + a[2] + a[4] + a[6] + a[8];
                var dy = a[1] + a[3] + a[5] + a[7] + a[9];
                var horizontal = Math.Abs(dx) > Math.Abs(dy);
                Curve(a[0], a[1], a[2], a[3], a[4], a[5]);
                Curve(a[6], a[7], a[8], a[9], horizontal ? a[10] : -dx, horizontal ? -dy : a[10]);
            }
            else
            {
                throw MalformedGlyph("Unsupported escaped CFF Type 2 operator.");
            }

            _count = 0;
        }

        /// <summary>Emits one line and includes its endpoint in the control envelope.</summary>
        /// <param name="dx">The relative horizontal displacement.</param>
        /// <param name="dy">The relative vertical displacement.</param>
        private void Line(double dx, double dy)
        {
            BeginSegment();
            _current = Offset(_current, dx, dy);
            var endpoint = Include(_current);
            context?.LineTo(Scale(endpoint), true, false);
        }

        /// <summary>Emits one cubic and includes its controls and endpoint in the envelope.</summary>
        /// <param name="dx1">The first control's horizontal displacement.</param>
        /// <param name="dy1">The first control's vertical displacement.</param>
        /// <param name="dx2">The second control's horizontal displacement from the first.</param>
        /// <param name="dy2">The second control's vertical displacement from the first.</param>
        /// <param name="dx3">The endpoint's horizontal displacement from the second control.</param>
        /// <param name="dy3">The endpoint's vertical displacement from the second control.</param>
        private void Curve(double dx1, double dy1, double dx2, double dy2, double dx3, double dy3)
        {
            BeginSegment();
            var first = Offset(_current, dx1, dy1);
            var second = Offset(first, dx2, dy2);
            _current = Offset(second, dx3, dy3);
            var firstControl = Include(first);
            var secondControl = Include(second);
            var endpoint = Include(_current);
            context?.BezierTo(Scale(firstControl), Scale(secondControl), Scale(endpoint), true, false);
        }

        /// <summary>Counts a segment and opens the figure only when it contains a drawing command.</summary>
        private void BeginSegment()
        {
            // Valid stem or mask operands can resolve the width and allow drawing from the origin.
            RequireGlyphData(_readWidth, "CFF path data requires a resolved glyph width.");
            _segments++;
            Require(_segments <= MaximumSegments, "CFF charstring segment limit exceeded.");
            if (_startedContour)
            {
                return;
            }

            var start = Include(_current);
            context?.BeginFigure(Scale(start), true, true);
            _startedContour = true;
        }

        /// <summary>Transforms an emitted point and includes it in the unhinted control envelope.</summary>
        /// <param name="point">The absolute charstring point.</param>
        /// <returns>The transformed point shared by geometry and metrics.</returns>
        private Point Include(Point point)
        {
            if (dictionary.Matrix is { } matrix)
            {
                point = new(
                    RoundFixed((matrix.A * point.X) + (matrix.C * point.Y) + matrix.E),
                    RoundFixed((matrix.B * point.X) + (matrix.D * point.Y) + matrix.F));
            }
            else if (dictionary.DesignScale is not 1)
            {
                point = new(TransformDesignValue(point.X), TransformDesignValue(point.Y));
            }

            _minimumX = Math.Min(_minimumX, point.X);
            _minimumY = Math.Min(_minimumY, point.Y);
            _maximumX = Math.Max(_maximumX, point.X);
            _maximumY = Math.Max(_maximumY, point.Y);
            return point;
        }

        /// <summary>Applies the uniform matrix, rounding and saturating to signed 16.16 precision.</summary>
        /// <param name="value">The untransformed coordinate or advance.</param>
        /// <returns>The transformed design-space value.</returns>
        private double TransformDesignValue(double value) =>
            Math.Clamp(Math.Round(value * FractionScale * dictionary.DesignScale, MidpointRounding.AwayFromZero), int.MinValue, int.MaxValue) / FractionScale;

        /// <summary>Applies the rendering scale and inverts the baseline y axis.</summary>
        /// <param name="point">The design-space point.</param>
        /// <returns>The rendering-space point.</returns>
        private Point Scale(Point point)
        {
            var horizontal = italicSimulation ? OpenTypeItalicSimulation.GetOutlineX(point.X, point.Y, FractionScale) : point.X;
            var x = (float)(horizontal * FractionScale) * fixedScale;
            var y = (float)(-point.Y * FractionScale) * fixedScale;
            return new(x == 0 ? 0 : x, y == 0 ? 0 : y);
        }
    }
}

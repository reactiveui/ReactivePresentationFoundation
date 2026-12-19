// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Windows.Media.TextFormatting;
using RPF.Media;

namespace RPF.Presentation.Tests;

/// <summary>Checks the run properties that change the vertical placement, the drawing and the shaping of text.</summary>
public sealed partial class TextFormatterTests
{
    /// <summary>The em size of the aligned run of the vertical alignment tests.</summary>
    private const double AlignedEm = 20;

    /// <summary>The line height of the vertical alignment tests that request one.</summary>
    private const double AlignedLineHeight = 30;

    /// <summary>The ideal units of the font metrics of one em.</summary>
    private const int EmIdeal = 300;

    /// <summary>The distance the text effect moves the glyphs.</summary>
    private const double EffectShift = 7;

    /// <summary>The Arabic-Indic digit five.</summary>
    private const string ArabicFive = "\x0665";

    /// <summary>A Latin letter, a digit and a Latin letter.</summary>
    private const string LetterDigitLetter = "A5B";

    /// <summary>The culture whose native digits the substitution tests use.</summary>
    private const string SaudiArabic = "ar-SA";

    /// <summary>An Arabic letter, which gives digits after it the Arabic context.</summary>
    private const string ArabicLetter = "\x0628";

    /// <summary>The number that divides the superscript offset.</summary>
    private const int ThreeLetters = 3;

    /// <summary>Runs with the baseline alignments that move them are placed and counted in the line height the way the formatter places them.</summary>
    /// <param name="alignment">The alignment of the larger letter.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(BaselineAlignment.TextTop)]
    [Arguments(BaselineAlignment.TextBottom)]
    [Arguments(BaselineAlignment.Superscript)]
    [Arguments(BaselineAlignment.Subscript)]
    [Arguments(BaselineAlignment.Top)]
    [Arguments(BaselineAlignment.Bottom)]
    [Arguments(BaselineAlignment.Center)]
    public async Task AlignedRunsMoveAsTheFormatterMovesThem(BaselineAlignment alignment)
    {
        using var line = FormatAlignedLine(alignment);
        var (ascent, descent, move) = ExpectedAlignment(alignment, 0);
        var (larger, _, height) = IdealMetrics(AlignedEm);
        await Assert.That(line.TextBaseline).IsEqualTo(ascent / LineIdeal).Within(LineTolerance);
        await Assert.That(line.TextHeight).IsEqualTo((ascent + descent) / LineIdeal).Within(LineTolerance);
        await Assert.That(line.Height).IsEqualTo(line.TextHeight).Within(LineTolerance);
        await Assert.That(line.Baseline).IsEqualTo(line.TextBaseline).Within(LineTolerance);
        var run = line.GetTextBounds(1, 1)[0].TextRunBounds[0].Rectangle;
        await Assert.That(run.Top).IsEqualTo((ascent + move - larger) / LineIdeal).Within(LineTolerance);
        await Assert.That(run.Height).IsEqualTo(height / LineIdeal).Within(LineTolerance);
    }

    /// <summary>A requested line height fixes the height and baseline of the line while the text keeps the extent its runs need.</summary>
    /// <param name="alignment">The alignment of the larger letter.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(BaselineAlignment.Top)]
    [Arguments(BaselineAlignment.Bottom)]
    [Arguments(BaselineAlignment.Center)]
    [Arguments(BaselineAlignment.Superscript)]
    [Arguments(BaselineAlignment.Subscript)]
    public async Task AlignedRunsUseTheRequestedLineHeight(BaselineAlignment alignment)
    {
        using var line = FormatAlignedLine(alignment, AlignedLineHeight);
        var requested = (int)Math.Round(AlignedLineHeight * EmIdeal);
        var (ascent, descent, _) = ExpectedAlignment(alignment, requested);
        var (a1, _, h1) = IdealMetrics(LineEm);
        await Assert.That(line.Height).IsEqualTo(AlignedLineHeight).Within(LineTolerance);
        await Assert.That(line.Baseline).IsEqualTo((int)Math.Round((double)requested * a1 / h1) / LineIdeal).Within(LineTolerance);
        await Assert.That(line.TextBaseline).IsEqualTo(ascent / LineIdeal).Within(LineTolerance);
        await Assert.That(line.TextHeight).IsEqualTo((ascent + descent) / LineIdeal).Within(LineTolerance);
    }

    /// <summary>Text effects split the run at their boundaries and draw each part with the transform, clip and foreground of the effects that cover it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TextEffectsAreAppliedToTheRunsTheyCover()
    {
        var effects = new TextEffectCollection
        {
            new(null!, null!, new RectangleGeometry(new(0, 0, WideParagraph, WideParagraph)), 0, PairLength),
            new(new TranslateTransform(EffectShift, 0), Brushes.Red, null!, 1, 1),
        };
        var source = new ScriptSource().Add(Latin, new LineRun { Effects = effects }).End();
        using var line = FormatTextLine(source, 0, WideParagraph, new());
        List<(GlyphRunDrawing Drawing, double Offset, bool Clipped)> found = [];
        CollectOffsets(DrawLine(line), 0, false, found);
        await Assert.That(found.Count).IsEqualTo(PairLength);
        await Assert.That(found[0].Offset).IsEqualTo(0.0);
        await Assert.That(found[0].Clipped).IsTrue();
        await Assert.That(ReferenceEquals(found[0].Drawing.ForegroundBrush, Brushes.Black)).IsTrue();
        await Assert.That(found[1].Offset).IsEqualTo(EffectShift);
        await Assert.That(found[1].Clipped).IsTrue();
        await Assert.That(ReferenceEquals(found[1].Drawing.ForegroundBrush, Brushes.Red)).IsTrue();
        await Assert.That(new List<IndexedGlyphRun>(line.GetIndexedGlyphRuns()).Count).IsEqualTo(PairLength);
        await Assert.That(line.GetTextRunSpans()[0].Length).IsEqualTo(Latin.Length);
    }

    /// <summary>A run without text effects stays one glyph run.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RunsWithoutTextEffectsAreNotSplit()
    {
        var source = new ScriptSource().Add(Latin, new LineRun { Effects = new() }).End();
        using var line = FormatTextLine(source, 0, WideParagraph, new());
        await Assert.That(new List<IndexedGlyphRun>(line.GetIndexedGlyphRuns()).Count).IsEqualTo(1);
    }

    /// <summary>Number substitution maps the digits of a run before shaping: native national digits of the override culture replace European digits.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [NotInParallel]
    public async Task NumberSubstitutionMapsDigitsBeforeShaping()
    {
        var substitution = new NumberSubstitution(NumberCultureSource.Override, new CultureInfo(SaudiArabic), NumberSubstitutionMethod.NativeNational);
        var calls = ShapeWithProvider(new() { Substitution = substitution }, LetterDigitLetter);
        await Assert.That(calls.Count).IsEqualTo(1);
        await Assert.That(calls[0].Text).IsEqualTo($"A{ArabicFive}B");
        var plain = ShapeWithProvider(new(), LetterDigitLetter);
        await Assert.That(plain[0].Text).IsEqualTo(LetterDigitLetter);
        var european = ShapeWithProvider(new() { Substitution = new(NumberCultureSource.Override, new CultureInfo(SaudiArabic), NumberSubstitutionMethod.European) }, LetterDigitLetter);
        await Assert.That(european[0].Text).IsEqualTo(LetterDigitLetter);
    }

    /// <summary>Contextual number substitution maps only the digits that follow an Arabic letter.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [NotInParallel]
    public async Task ContextualNumberSubstitutionFollowsArabicLetters()
    {
        var substitution = new NumberSubstitution(NumberCultureSource.Override, new CultureInfo(SaudiArabic), NumberSubstitutionMethod.Context);
        var calls = ShapeWithProvider(new() { Substitution = substitution }, $"5 {ArabicLetter}5");
        var texts = calls.ConvertAll(static call => call.Text);
        await Assert.That(texts.Contains("5 ")).IsTrue();
        await Assert.That(texts.Contains(ArabicFive)).IsTrue();
        await Assert.That(texts.Contains("5")).IsFalse();
    }

    /// <summary>Typography properties reach the shaper as OpenType features, and the default typography passes none.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [NotInParallel]
    public async Task TypographyPropertiesAreCompiledToShapingFeatures()
    {
        var defaults = ShapeWithProvider(new() { Typography = new LineTypography() }, Latin);
        await Assert.That(defaults[0].Options.Features).IsNull();
        var plain = ShapeWithProvider(new(), Latin);
        await Assert.That(plain[0].Options.Features).IsNull();
        var typography = new LineTypography("DiscretionaryLigatures", "StylisticSet1") { CapitalsValue = FontCapitals.SmallCaps, AnnotationValue = PairLength };
        var custom = ShapeWithProvider(new() { Typography = typography }, Latin);
        await Assert.That(custom[0].Options.Features).IsEqualTo("calt,clig,dlig,kern,liga,ss01,nalt=2,smcp");
        await Assert.That(custom[0].Options.IsRightToLeft).IsFalse();
    }

    /// <summary>Shapes a text with a glyph provider that records what it is asked to shape.</summary>
    /// <param name="properties">The run properties.</param>
    /// <param name="text">The text.</param>
    /// <returns>The shaping requests.</returns>
    private static List<(string Text, TextShapingOptions Options)> ShapeWithProvider(LineRun properties, string text)
    {
        var previous = TextServices.Measurer;
        var provider = new RecordingProvider();
        TextServices.Measurer = provider;
        try
        {
            var source = new ScriptSource().Add(text, properties).End();
            using var line = FormatTextLine(source, 0, WideParagraph, new());
        }
        finally
        {
            TextServices.Measurer = previous;
        }

        return provider.Calls;
    }

    /// <summary>Collects the glyph run drawings of a drawing with the horizontal offset and clipping of the groups around them.</summary>
    /// <param name="drawing">The drawing.</param>
    /// <param name="offset">The offset of the enclosing groups.</param>
    /// <param name="clipped">Whether an enclosing group clips.</param>
    /// <param name="found">Receives the geometries in drawing order.</param>
    private static void CollectOffsets(Drawing drawing, double offset, bool clipped, List<(GlyphRunDrawing Drawing, double Offset, bool Clipped)> found)
    {
        if (drawing is GlyphRunDrawing { ForegroundBrush: not null } glyphs)
        {
            found.Add((glyphs, offset, clipped));
        }

        if (drawing is not DrawingGroup group)
        {
            return;
        }

        var shifted = offset + (group.Transform is TranslateTransform translation ? translation.X : 0);
        foreach (var child in group.Children)
        {
            CollectOffsets(child, shifted, clipped || group.ClipGeometry is not null, found);
        }
    }

    /// <summary>The ideal font metrics of the test font at an em size.</summary>
    /// <param name="em">The em size.</param>
    /// <returns>The ascent, the descent and the height in ideal units.</returns>
    private static (int Ascent, int Descent, int Height) IdealMetrics(double em)
    {
        var family = LineTypeface().FontFamily;
        var ascent = (int)Math.Round(family.Baseline * Math.Round(em * EmIdeal));
        var height = (int)Math.Round(family.LineSpacing * Math.Round(em * EmIdeal));
        return (ascent, height - ascent, height);
    }

    /// <summary>Formats a line of a baseline-aligned letter and a larger letter with another alignment.</summary>
    /// <param name="alignment">The alignment of the larger letter.</param>
    /// <param name="lineHeight">The requested line height, or zero.</param>
    /// <returns>The line.</returns>
    private static TextLine FormatAlignedLine(BaselineAlignment alignment, double lineHeight = 0)
    {
        var source = new ScriptSource().Add("A", new LineRun()).Add("B", new LineRun { Size = AlignedEm, Alignment = alignment }).End();
        return FormatTextLine(source, 0, WideParagraph, new LineParagraph { Height = lineHeight });
    }

    /// <summary>Computes the ascent and descent of the text of the aligned line and how far the larger letter moves down, as the formatter positions aligned runs.</summary>
    /// <param name="alignment">The alignment of the larger letter.</param>
    /// <param name="lineHeight">The requested line height in ideal units, or zero.</param>
    /// <returns>The ascent and descent of the text and the move of the larger letter, in ideal units.</returns>
    private static (int Ascent, int Descent, int Move) ExpectedAlignment(BaselineAlignment alignment, int lineHeight)
    {
        var (a1, d1, h1) = IdealMetrics(LineEm);
        var (a2, d2, h2) = IdealMetrics(AlignedEm);
        var baseline = lineHeight > 0 ? (int)Math.Round((double)lineHeight * a1 / h1) : 0;
        var top = lineHeight > 0 ? -baseline : -a1;
        var textBottom = alignment switch
        {
            BaselineAlignment.Top => Math.Max(d1, h2 + top),
            BaselineAlignment.TextTop => Math.Max(d1, h2 - a1),
            _ => d1,
        };
        var bottom = lineHeight > 0 ? lineHeight - baseline : textBottom;
        var move = alignment switch
        {
            BaselineAlignment.Top => top + a2,
            BaselineAlignment.Bottom => bottom - h2 + a2,
            BaselineAlignment.TextTop => -a1 + a2,
            BaselineAlignment.TextBottom => textBottom - h2 + a2,
            BaselineAlignment.Center => ((top + bottom) / PairLength) - (h2 / PairLength) + a2,
            BaselineAlignment.Superscript => top * PairLength / ThreeLetters,
            BaselineAlignment.Subscript => bottom / PairLength,
            _ => 0,
        };
        return (Math.Max(a1, a2 - move), Math.Max(d1, d2 + move), move);
    }

    /// <summary>A glyph provider that records the requests and leaves the shaping to the formatter.</summary>
    private sealed class RecordingProvider : ITextMeasurer, ITextGlyphProvider
    {
        /// <summary>Gets the recorded requests.</summary>
        public List<(string Text, TextShapingOptions Options)> Calls { get; } = [];

        /// <inheritdoc/>
        public Size Measure(string text, double fontSize) => new(text.Length * fontSize, fontSize);

        /// <inheritdoc/>
        public ShapedText? ShapeGlyphs(string text, double fontSize, Typeface? typeface, TextShapingOptions options)
        {
            Calls.Add((text, options));
            return null;
        }

        /// <inheritdoc/>
        public Geometry? BuildOutline(string text, double fontSize, Typeface? typeface, TextShapingOptions options) => null;
    }

    /// <summary>Typography properties of the tests: the named switches are on, and the four default features are on unless named with a minus sign.</summary>
    /// <param name="on">The names of the switches that are on.</param>
    private sealed class LineTypography(params string[] on) : TextRunTypographyProperties
    {
        /// <summary>Gets the capitals.</summary>
        public FontCapitals CapitalsValue { get; init; }

        /// <summary>Gets the annotation alternates.</summary>
        public int AnnotationValue { get; init; }

        /// <inheritdoc/>
        public override bool StandardLigatures => Array.IndexOf(on, "-StandardLigatures") < 0;

        /// <inheritdoc/>
        public override bool ContextualLigatures => Array.IndexOf(on, "-ContextualLigatures") < 0;

        /// <inheritdoc/>
        public override bool ContextualAlternates => Array.IndexOf(on, "-ContextualAlternates") < 0;

        /// <inheritdoc/>
        public override bool Kerning => Array.IndexOf(on, "-Kerning") < 0;

        /// <inheritdoc/>
        public override bool DiscretionaryLigatures => Array.IndexOf(on, nameof(DiscretionaryLigatures)) >= 0;

        /// <inheritdoc/>
        public override bool HistoricalLigatures => Array.IndexOf(on, nameof(HistoricalLigatures)) >= 0;

        /// <inheritdoc/>
        public override bool HistoricalForms => Array.IndexOf(on, nameof(HistoricalForms)) >= 0;

        /// <inheritdoc/>
        public override bool CapitalSpacing => Array.IndexOf(on, nameof(CapitalSpacing)) >= 0;

        /// <inheritdoc/>
        public override bool CaseSensitiveForms => Array.IndexOf(on, nameof(CaseSensitiveForms)) >= 0;

        /// <inheritdoc/>
        public override bool StylisticSet1 => Array.IndexOf(on, nameof(StylisticSet1)) >= 0;

        /// <inheritdoc/>
        public override bool StylisticSet2 => Array.IndexOf(on, nameof(StylisticSet2)) >= 0;

        /// <inheritdoc/>
        public override bool StylisticSet3 => Array.IndexOf(on, nameof(StylisticSet3)) >= 0;

        /// <inheritdoc/>
        public override bool StylisticSet4 => Array.IndexOf(on, nameof(StylisticSet4)) >= 0;

        /// <inheritdoc/>
        public override bool StylisticSet5 => Array.IndexOf(on, nameof(StylisticSet5)) >= 0;

        /// <inheritdoc/>
        public override bool StylisticSet6 => Array.IndexOf(on, nameof(StylisticSet6)) >= 0;

        /// <inheritdoc/>
        public override bool StylisticSet7 => Array.IndexOf(on, nameof(StylisticSet7)) >= 0;

        /// <inheritdoc/>
        public override bool StylisticSet8 => Array.IndexOf(on, nameof(StylisticSet8)) >= 0;

        /// <inheritdoc/>
        public override bool StylisticSet9 => Array.IndexOf(on, nameof(StylisticSet9)) >= 0;

        /// <inheritdoc/>
        public override bool StylisticSet10 => Array.IndexOf(on, nameof(StylisticSet10)) >= 0;

        /// <inheritdoc/>
        public override bool StylisticSet11 => Array.IndexOf(on, nameof(StylisticSet11)) >= 0;

        /// <inheritdoc/>
        public override bool StylisticSet12 => Array.IndexOf(on, nameof(StylisticSet12)) >= 0;

        /// <inheritdoc/>
        public override bool StylisticSet13 => Array.IndexOf(on, nameof(StylisticSet13)) >= 0;

        /// <inheritdoc/>
        public override bool StylisticSet14 => Array.IndexOf(on, nameof(StylisticSet14)) >= 0;

        /// <inheritdoc/>
        public override bool StylisticSet15 => Array.IndexOf(on, nameof(StylisticSet15)) >= 0;

        /// <inheritdoc/>
        public override bool StylisticSet16 => Array.IndexOf(on, nameof(StylisticSet16)) >= 0;

        /// <inheritdoc/>
        public override bool StylisticSet17 => Array.IndexOf(on, nameof(StylisticSet17)) >= 0;

        /// <inheritdoc/>
        public override bool StylisticSet18 => Array.IndexOf(on, nameof(StylisticSet18)) >= 0;

        /// <inheritdoc/>
        public override bool StylisticSet19 => Array.IndexOf(on, nameof(StylisticSet19)) >= 0;

        /// <inheritdoc/>
        public override bool StylisticSet20 => Array.IndexOf(on, nameof(StylisticSet20)) >= 0;

        /// <inheritdoc/>
        public override bool SlashedZero => Array.IndexOf(on, nameof(SlashedZero)) >= 0;

        /// <inheritdoc/>
        public override bool MathematicalGreek => Array.IndexOf(on, nameof(MathematicalGreek)) >= 0;

        /// <inheritdoc/>
        public override bool EastAsianExpertForms => Array.IndexOf(on, nameof(EastAsianExpertForms)) >= 0;

        /// <inheritdoc/>
        public override FontVariants Variants => default;

        /// <inheritdoc/>
        public override FontFraction Fraction => default;

        /// <inheritdoc/>
        public override FontNumeralStyle NumeralStyle => default;

        /// <inheritdoc/>
        public override FontNumeralAlignment NumeralAlignment => default;

        /// <inheritdoc/>
        public override FontEastAsianWidths EastAsianWidths => default;

        /// <inheritdoc/>
        public override FontEastAsianLanguage EastAsianLanguage => default;

        /// <inheritdoc/>
        public override FontCapitals Capitals => CapitalsValue;

        /// <inheritdoc/>
        public override int StandardSwashes => 0;

        /// <inheritdoc/>
        public override int ContextualSwashes => 0;

        /// <inheritdoc/>
        public override int StylisticAlternates => 0;

        /// <inheritdoc/>
        public override int AnnotationAlternates => AnnotationValue;
    }
}

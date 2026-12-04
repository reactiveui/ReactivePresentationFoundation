// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.IO;
using System.Windows.Markup;
using RPF.Text;

namespace RPF.Presentation.Tests;

/// <summary>Checks that text blocks and formatted text read the text options of their element: metrics mode, number substitution, language and hyphenation.</summary>
[NotInParallel]
public sealed class TextBlockTextOptionsTests
{
    /// <summary>The font size of the tests.</summary>
    private const double FontSize = 10;

    /// <summary>The width of a line of seven and a half characters of the fixed measurer.</summary>
    private const double SevenAndAHalf = 75;

    /// <summary>The tolerance of the measured sizes.</summary>
    private const double Tolerance = 1e-6;

    /// <summary>The text of the five characters the display tests measure.</summary>
    private const string FiveLetters = "ABCDE";

    /// <summary>The width of five characters whose advances were rounded to whole pixels: four pixels each.</summary>
    private const double DisplayWidthAtOnePixel = 20;

    /// <summary>The width of five characters whose advances were rounded to half pixels at a scale of two.</summary>
    private const double DisplayWidthAtTwoPixels = 22.5;

    /// <summary>The ideal width of five characters.</summary>
    private const double IdealWidth = 22;

    /// <summary>The height of a display line at one pixel per unit.</summary>
    private const double DisplayHeightAtOnePixel = 11;

    /// <summary>The height of an ideal line.</summary>
    private const double IdealHeight = 11.3;

    /// <summary>The number of digits.</summary>
    private const int Three = 3;

    /// <summary>The Arabic-Indic digits one, two and three.</summary>
    private const string ArabicDigits = "١٢٣";

    /// <summary>The Persian digits one, two and three.</summary>
    private const string PersianDigits = "۱۲۳";

    /// <summary>The Arabic language of Saudi Arabia.</summary>
    private const string ArabicLanguage = "ar-SA";

    /// <summary>The language of the hyphenation tests.</summary>
    private const string HyphenationLanguage = "en-AU";

    /// <summary>The word the hyphenation tests break.</summary>
    private const string Word = "hyphenation";

    /// <summary>The scale of the second display test.</summary>
    private const double DoubleScale = 2;

    /// <summary>The culture the hyphenation tests use.</summary>
    private static readonly CultureInfo HyphenationCulture = CultureInfo.GetCultureInfo(HyphenationLanguage);

    /// <summary>The previous text measurement service.</summary>
    private ITextMeasurer? _previousMeasurer;

    /// <summary>Gets the patterns of the example in the paper of Liang that describes the algorithm, for the word hyphenation.</summary>
    private static ReadOnlySpan<byte> LiangPatterns => "hy3ph he2n hena4 hen5at 1na n2at 1tio 2io o2n\n"u8;

    /// <summary>Installs a measurer with fractional advances.</summary>
    [Before(Test)]
    public void BeforeTest()
    {
        _previousMeasurer = TextServices.Measurer;
        TextServices.Measurer = new OptionsMeasurer();
    }

    /// <summary>Restores the previous text measurement service.</summary>
    [After(Test)]
    public void AfterTest() => TextServices.Measurer = _previousMeasurer;

    /// <summary>A text block measures with the fractional advances of the measurer unless it is in display mode.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task IdealModeKeepsTheFractionalMetrics()
    {
        var target = new TextBlock { Text = FiveLetters, FontSize = FontSize };
        target.Measure(new(double.PositiveInfinity, double.PositiveInfinity));
        await Assert.That(Math.Abs(target.DesiredSize.Width - IdealWidth)).IsLessThan(Tolerance);
        await Assert.That(Math.Abs(target.DesiredSize.Height - IdealHeight)).IsLessThan(Tolerance);
    }

    /// <summary>In display mode every advance is rounded to whole device pixels and the line height to whole pixels.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DisplayModeRoundsAdvancesAndLineHeightToWholePixels()
    {
        var target = new TextBlock { Text = FiveLetters, FontSize = FontSize };
        TextOptions.SetTextFormattingMode(target, TextFormattingMode.Display);
        target.Measure(new(double.PositiveInfinity, double.PositiveInfinity));
        await Assert.That(Math.Abs(target.DesiredSize.Width - DisplayWidthAtOnePixel)).IsLessThan(Tolerance);
        await Assert.That(Math.Abs(target.DesiredSize.Height - DisplayHeightAtOnePixel)).IsLessThan(Tolerance);
    }

    /// <summary>Display mode rounds at the device scale of the element.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DisplayModeUsesTheDeviceScaleOfTheElement()
    {
        var target = new TextBlock { Text = FiveLetters, FontSize = FontSize };
        TextOptions.SetTextFormattingMode(target, TextFormattingMode.Display);
        VisualTreeHelper.SetRootDpi(target, new(DoubleScale, DoubleScale));
        target.Measure(new(double.PositiveInfinity, double.PositiveInfinity));
        await Assert.That(Math.Abs(target.DesiredSize.Width - DisplayWidthAtTwoPixels)).IsLessThan(Tolerance);
    }

    /// <summary>The attached mode is inherited from a parent, as it is in WPF.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DisplayModeIsInheritedFromTheParent()
    {
        var target = new TextBlock { Text = FiveLetters, FontSize = FontSize };
        var parent = new StackPanel();
        _ = parent.Children.Add(target);
        TextOptions.SetTextFormattingMode(parent, TextFormattingMode.Display);
        parent.Measure(new(double.PositiveInfinity, double.PositiveInfinity));
        await Assert.That(Math.Abs(target.DesiredSize.Width - DisplayWidthAtOnePixel)).IsLessThan(Tolerance);
    }

    /// <summary>Formatted text takes the mode of its constructor.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FormattedTextMeasuresInDisplayMode()
    {
        var typeface = new Typeface("Arial");
        var ideal = new FormattedText(FiveLetters, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, typeface, FontSize, Brushes.Black, 1);
        var display = new FormattedText(
            FiveLetters,
            CultureInfo.InvariantCulture,
            FlowDirection.LeftToRight,
            typeface,
            FontSize,
            Brushes.Black,
            new NumberSubstitution(),
            TextFormattingMode.Display,
            1);
        await Assert.That(Math.Abs(ideal.Width - IdealWidth)).IsLessThan(Tolerance);
        await Assert.That(Math.Abs(display.Width - DisplayWidthAtOnePixel)).IsLessThan(Tolerance);
    }

    /// <summary>The traditional substitution of the Arabic language draws and measures Arabic-Indic digits.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TraditionalSubstitutionReplacesTheDigitsOfTheDrawnText()
    {
        var target = CreateNumberBlock(ArabicLanguage, NumberSubstitutionMethod.Traditional);
        target.Measure(new(double.PositiveInfinity, double.PositiveInfinity));
        target.Arrange(new(default, target.DesiredSize));
        await Assert.That(Drawn(target)).IsEqualTo(ArabicDigits);
        await Assert.That(Math.Abs(target.DesiredSize.Width - (Three * FontSize * OptionsMeasurer.WideDigitUnits * OptionsMeasurer.AdvanceRatio))).IsLessThan(Tolerance);
    }

    /// <summary>The digits stay European when nothing asks for a substitution.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DigitsStayEuropeanWithTheDefaultSubstitution()
    {
        var target = CreateNumberBlock("en-US", NumberSubstitutionMethod.AsCulture);
        target.Measure(new(double.PositiveInfinity, double.PositiveInfinity));
        target.Arrange(new(default, target.DesiredSize));
        await Assert.That(Drawn(target)).IsEqualTo("123");
    }

    /// <summary>A culture override and the method of a parent reach the text through the attached properties.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AttachedSubstitutionIsInheritedAndUsesTheOverrideCulture()
    {
        var target = new TextBlock { Text = "123", FontSize = FontSize };
        var parent = new StackPanel();
        _ = parent.Children.Add(target);
        NumberSubstitution.SetCultureSource(parent, NumberCultureSource.Override);
        NumberSubstitution.SetCultureOverride(parent, CultureInfo.GetCultureInfo("fa-IR"));
        NumberSubstitution.SetSubstitution(parent, NumberSubstitutionMethod.Traditional);
        parent.Measure(new(double.PositiveInfinity, double.PositiveInfinity));
        parent.Arrange(new(default, parent.DesiredSize));
        await Assert.That(Drawn(target)).IsEqualTo(PersianDigits);
    }

    /// <summary>Formatted text draws the digits of its number substitution.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FormattedTextDrawsTheSubstitutedDigits()
    {
        var substitution = new NumberSubstitution(NumberCultureSource.Override, CultureInfo.GetCultureInfo(ArabicLanguage), NumberSubstitutionMethod.Traditional);
        var text = new FormattedText("123", CultureInfo.InvariantCulture, FlowDirection.LeftToRight, new("Arial"), FontSize, Brushes.Black, substitution, 1);
        using var drawing = new DrawingRecorder();
        drawing.DrawText(text, default);
        var command = (FormattedTextDrawCommand)drawing.Commands[0];
        await Assert.That(command.DrawnText).IsEqualTo(ArabicDigits);
        await Assert.That(command.Text.Text).IsEqualTo("123");
    }

    /// <summary>The language of the text block reaches the shaping options and the culture of its runs.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LanguageReachesTheShapingOfTheRuns()
    {
        var target = new TextBlock { Text = "abc", FontSize = FontSize, Language = XmlLanguage.GetLanguage("ja-JP") };
        target.Measure(new(double.PositiveInfinity, double.PositiveInfinity));
        target.Arrange(new(default, target.DesiredSize));
        var command = Texts(target)[0];
        await Assert.That(command.Shaping.Language).IsEqualTo("ja-jp");
        await Assert.That(command.Text.Culture.Name).IsEqualTo("ja-JP");
    }

    /// <summary>The default language selects no language specific shaping.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DefaultLanguageLeavesTheShapingToTheBackend()
    {
        var target = new TextBlock { Text = "abc", FontSize = FontSize };
        target.Measure(new(double.PositiveInfinity, double.PositiveInfinity));
        target.Arrange(new(default, target.DesiredSize));
        await Assert.That(Texts(target)[0].Shaping.Language is null).IsTrue();
    }

    /// <summary>With hyphenation a word that does not fit breaks at a hyphenation opportunity and the line ends with a hyphen.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task HyphenationBreaksTheWordAndDrawsTheHyphen()
    {
        RegisterPatterns();
        try
        {
            var target = CreateWordBlock(hyphenate: true);
            var drawn = Texts(target);
            await Assert.That(drawn.Exists(static command => command.Text.Text == "-")).IsTrue();
            await Assert.That(drawn.Exists(static command => command.Text.Text == "hyphen")).IsTrue();
            await Assert.That(drawn.Exists(static command => command.Text.Text == "ation")).IsTrue();
        }
        finally
        {
            _ = HyphenationPatterns.Unregister(HyphenationCulture);
        }
    }

    /// <summary>Without the property the same word is broken at the width of the line and no hyphen is drawn.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task WordsAreNotHyphenatedUnlessEnabled()
    {
        RegisterPatterns();
        try
        {
            var target = CreateWordBlock(hyphenate: false);
            await Assert.That(Texts(target).Exists(static command => command.Text.Text == "-")).IsFalse();
        }
        finally
        {
            _ = HyphenationPatterns.Unregister(HyphenationCulture);
        }
    }

    /// <summary>On a right-to-left line the hyphen is placed at the visual end, which is the left edge; with positions measured from the leading edge it lies after the head of the word.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task HyphenOfARightToLeftLineIsPlacedAtTheLeftEdge()
    {
        RegisterPatterns();
        try
        {
            var target = CreateWordBlock(hyphenate: true);
            target.FlowDirection = FlowDirection.RightToLeft;
            target.Measure(new(SevenAndAHalf, double.PositiveInfinity));
            target.Arrange(new(default, target.DesiredSize));
            var drawn = Texts(target);
            var hyphen = drawn.Find(static command => command.Text.Text == "-");
            var head = drawn.Find(static command => command.Text.Text == "hyphen");
            await Assert.That(hyphen).IsNotNull();
            await Assert.That(head).IsNotNull();
            await Assert.That(hyphen!.Origin.X).IsGreaterThan(head!.Origin.X);
        }
        finally
        {
            _ = HyphenationPatterns.Unregister(HyphenationCulture);
        }
    }

    /// <summary>A line collapsed by trimming is not hyphenated, as in the reference line properties that carry no hyphenator.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TrimmedLastLineIsNotHyphenated()
    {
        RegisterPatterns();
        try
        {
            var target = CreateWordBlock(hyphenate: true);
            target.TextTrimming = TextTrimming.CharacterEllipsis;
            target.Measure(new(SevenAndAHalf, FontSize));
            target.Arrange(new(default, target.DesiredSize));
            await Assert.That(Texts(target).Exists(static command => command.Text.Text == "-")).IsFalse();
        }
        finally
        {
            _ = HyphenationPatterns.Unregister(HyphenationCulture);
        }
    }

    /// <summary>Registers the pattern file of the example for the language of the tests.</summary>
    private static void RegisterPatterns()
    {
        using var stream = new MemoryStream(LiangPatterns.ToArray());
        HyphenationPatterns.Register(HyphenationCulture, stream);
    }

    /// <summary>Creates a wrapping text block with one long word.</summary>
    /// <param name="hyphenate">Whether the block hyphenates.</param>
    /// <returns>The arranged block.</returns>
    private static TextBlock CreateWordBlock(bool hyphenate)
    {
        var target = new TextBlock
        {
            Text = Word,
            FontSize = FontSize,
            TextWrapping = TextWrapping.Wrap,
            IsHyphenationEnabled = hyphenate,
            Language = XmlLanguage.GetLanguage(HyphenationLanguage),
        };
        TextServices.Measurer = new FixedAdvanceTextMeasurer();
        target.Measure(new(SevenAndAHalf, double.PositiveInfinity));
        target.Arrange(new(default, target.DesiredSize));
        return target;
    }

    /// <summary>Creates a text block with the digits one, two and three.</summary>
    /// <param name="language">The language of the block.</param>
    /// <param name="method">The substitution method.</param>
    /// <returns>The block.</returns>
    private static TextBlock CreateNumberBlock(string language, NumberSubstitutionMethod method)
    {
        var target = new TextBlock { Text = "123", FontSize = FontSize, Language = XmlLanguage.GetLanguage(language) };
        NumberSubstitution.SetCultureSource(target, NumberCultureSource.Text);
        NumberSubstitution.SetSubstitution(target, method);
        return target;
    }

    /// <summary>Gets the characters the text block draws.</summary>
    /// <param name="target">The arranged text block.</param>
    /// <returns>The concatenated drawn text.</returns>
    private static string Drawn(TextBlock target)
    {
        var result = new System.Text.StringBuilder();
        foreach (var command in Texts(target))
        {
            _ = result.Append(command.DrawnText);
        }

        return result.ToString();
    }

    /// <summary>Records the text runs of a text block.</summary>
    /// <param name="target">The text block.</param>
    /// <returns>The text commands in drawing order.</returns>
    private static List<FormattedTextDrawCommand> Texts(TextBlock target)
    {
        using var drawing = new DrawingRecorder();
        target.RenderDrawing(drawing);
        List<FormattedTextDrawCommand> result = [];
        foreach (var command in drawing.Commands)
        {
            if (command is FormattedTextDrawCommand text)
            {
                result.Add(text);
            }
        }

        return result;
    }

    /// <summary>A measurer with fractional advances, in which the Arabic-Indic digits are twice as wide as the other characters.</summary>
    private sealed class OptionsMeasurer : IFormattedTextMeasurer, RPF.Media.ITextBaselineProvider
    {
        /// <summary>The advance of a character as a fraction of the font size.</summary>
        internal const double AdvanceRatio = 0.44;

        /// <summary>The width of an Arabic-Indic digit in characters.</summary>
        internal const int WideDigitUnits = 2;

        /// <summary>The height of a line as a fraction of the font size.</summary>
        private const double HeightRatio = 1.13;

        /// <summary>The baseline as a fraction of the font size.</summary>
        private const double BaselineRatio = 0.83;

        /// <summary>The first Arabic-Indic digit.</summary>
        private const char FirstArabicDigit = '٠';

        /// <summary>The last Arabic-Indic digit.</summary>
        private const char LastArabicDigit = '٩';

        /// <inheritdoc/>
        public Size Measure(string text, double fontSize)
        {
            var units = 0;
            foreach (var character in text)
            {
                units += character is >= FirstArabicDigit and <= LastArabicDigit ? WideDigitUnits : 1;
            }

            return new(units * fontSize * AdvanceRatio, fontSize * HeightRatio);
        }

        /// <inheritdoc/>
        public Size Measure(string text, double fontSize, Typeface typeface) => Measure(text, fontSize);

        /// <inheritdoc/>
        public double MeasureBaseline(string text, double fontSize, Typeface typeface) => fontSize * BaselineRatio;
    }
}

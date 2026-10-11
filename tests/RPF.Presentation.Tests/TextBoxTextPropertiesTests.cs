// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Windows.Documents;
using RPF.Media;

namespace RPF.Presentation.Tests;

/// <summary>Verifies that a text box measures, wraps, places the caret and draws with its typeface, typography, number substitution and language.</summary>
[NotInParallel]
public sealed class TextBoxTextPropertiesTests
{
    /// <summary>The tolerance of two computed widths.</summary>
    private const double Tolerance = 1e-9;

    /// <summary>The name of the narrow family of the test measurer.</summary>
    private const string MonoFamily = "Mono";

    /// <summary>A longer text of the fixtures.</summary>
    private const string Word = "abcdef";

    /// <summary>The first selected character of the selection fixture.</summary>
    private const int SelectionStart = 1;

    /// <summary>The number of selected characters of the selection fixture.</summary>
    private const int SelectionLength = 2;

    /// <summary>The offset at which the binding fixture types a space: after the text.</summary>
    private const int AppendPosition = 2;

    /// <summary>The short text of most fixtures.</summary>
    private const string Sample = "abc";

    /// <summary>The number of characters of the wrapping fixture.</summary>
    private const int WrapChars = 9;

    /// <summary>The font size of the fixtures.</summary>
    private const double FontSize = 10;

    /// <summary>The viewport of an arranged text box.</summary>
    private const double Viewport = 400;

    /// <summary>The extra advance of a bold character, in em.</summary>
    private const double BoldExtra = 0.5;

    /// <summary>The caret column the placement tests use.</summary>
    private const int Column = 3;

    /// <summary>The font size of the large fixtures.</summary>
    private const double LargeFontSize = 20;

    /// <summary>The share of the regular text width that the wrapping viewport has: room for regular text and not for bold text.</summary>
    private const double WrapRoom = 1.25;

    /// <summary>The number of lines two words of bold text need in a viewport that holds regular text.</summary>
    private const int BoldLineCount = 2;

    /// <summary>The previous text measurement service.</summary>
    private ITextMeasurer? _previousMeasurer;

    /// <summary>The measurer the test installed.</summary>
    private FontAwareMeasurer _measurer = new();

    /// <summary>Registers the font aware measurer.</summary>
    [Before(Test)]
    public void BeforeTest()
    {
        _previousMeasurer = TextServices.Measurer;
        _measurer = new();
        TextServices.Measurer = _measurer;
    }

    /// <summary>Restores the previous measurer.</summary>
    [After(Test)]
    public void AfterTest() => TextServices.Measurer = _previousMeasurer;

    /// <summary>The weight, style, family and stretch change the measured width of the text.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TypefaceChangesTheMeasuredWidth()
    {
        const string Text = Word;
        var regular = Measured(new() { Text = Text, FontSize = FontSize });
        var bold = Measured(new() { Text = Text, FontSize = FontSize, FontWeight = FontWeights.Bold });
        var mono = Measured(new() { Text = Text, FontSize = FontSize, FontFamily = new(MonoFamily) });
        await Assert.That(bold.DesiredSize.Width - regular.DesiredSize.Width).IsEqualTo(Text.Length * FontSize * BoldExtra).Within(Tolerance);
        await Assert.That(mono.DesiredSize.Width).IsLessThan(regular.DesiredSize.Width);
    }

    /// <summary>The measured width of a text box with a larger font equals that of a text block with the same font.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TextBoxAndTextBlockMeasureAlike()
    {
        var box = new TextBox { Text = Word, FontWeight = FontWeights.Bold, FontSize = LargeFontSize, Padding = default, BorderThickness = default };
        var block = new TextBlock { Text = Word, FontWeight = FontWeights.Bold, FontSize = LargeFontSize };
        _ = Measured(box);
        block.Measure(new(double.PositiveInfinity, double.PositiveInfinity));
        await Assert.That(ContentWidth(box)).IsEqualTo(block.DesiredSize.Width).Within(Tolerance);
    }

    /// <summary>Bold text wraps in a viewport that holds the same regular text on one line.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task WrappingUsesTheTypeface()
    {
        var regular = new TextBox { Text = "abcd efgh", TextWrapping = TextWrapping.Wrap, FontSize = FontSize };
        var bold = new TextBox { Text = "abcd efgh", TextWrapping = TextWrapping.Wrap, FontSize = FontSize, FontWeight = FontWeights.Bold };
        const double Width = WrapChars * FontSize * WrapRoom;
        foreach (var box in new[] { regular, bold })
        {
            box.Measure(new(Width, Viewport));
            box.Arrange(new(0, 0, Width, Viewport));
        }

        await Assert.That(regular.LineCount).IsEqualTo(1);
        await Assert.That(bold.LineCount).IsEqualTo(BoldLineCount);
    }

    /// <summary>The caret rectangle and the hit test use the advances of the typeface.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CaretAndHitTestingUseTheTypeface()
    {
        var box = Measured(new() { Text = Word, FontSize = FontSize, FontWeight = FontWeights.Bold });
        box.Arrange(new(0, 0, Viewport, Viewport));
        const double Advance = FontSize * (1 + BoldExtra);
        var origin = box.GetRectFromCharacterIndex(0).X;
        await Assert.That(box.GetRectFromCharacterIndex(Column).X - origin).IsEqualTo(Column * Advance).Within(Tolerance);
        var point = new Point(origin + (Column * Advance) + 1, 1);
        await Assert.That(box.GetCharacterIndexFromPoint(point, true)).IsEqualTo(Column);
        point = new(origin + (Column * Advance) - 1, 1);
        await Assert.That(box.GetCharacterIndexFromPoint(point, true)).IsEqualTo(Column - 1);
    }

    /// <summary>The drawn text carries the typeface, size, language and typography of the text box.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DrawnTextCarriesTheTextProperties()
    {
        var box = new TextBox
        {
            Text = Sample,
            FontFamily = new(MonoFamily),
            FontWeight = FontWeights.Bold,
            FontStyle = FontStyles.Italic,
            FontStretch = FontStretches.Condensed,
            FontSize = LargeFontSize,
            Language = System.Windows.Markup.XmlLanguage.GetLanguage("de-DE"),
        };
        Typography.SetNumeralAlignment(box, FontNumeralAlignment.Tabular);
        _ = Measured(box);
        box.Arrange(new(0, 0, Viewport, Viewport));
        var drawn = Drawn(box);
        await Assert.That(drawn.Count).IsEqualTo(1);
        var text = drawn[0].Text;
        await Assert.That(text.Typeface.FontFamily.Source).IsEqualTo(MonoFamily);
        await Assert.That(text.Typeface.Weight).IsEqualTo(FontWeights.Bold);
        await Assert.That(text.Typeface.Style).IsEqualTo(FontStyles.Italic);
        await Assert.That(text.Typeface.Stretch).IsEqualTo(FontStretches.Condensed);
        await Assert.That(text.FontSize).IsEqualTo(LargeFontSize);
        await Assert.That(text.Culture.Name).IsEqualTo("de-DE");
        await Assert.That(drawn[0].Shaping.Features).Contains("tnum");
        await Assert.That(_measurer.Features).Contains("tnum");
    }

    /// <summary>Selected text is drawn in the typeface of the text box.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SelectedTextIsDrawnInTheTypeface()
    {
        var box = new TextBox { Text = Word, FontWeight = FontWeights.Bold, SelectionTextBrush = Brushes.Red };
        _ = Measured(box);
        box.Arrange(new(0, 0, Viewport, Viewport));
        box.Select(SelectionStart, SelectionLength);
        _ = box.Focus();
        var drawn = Drawn(box);
        await Assert.That(drawn.Count).IsEqualTo(Column);
        foreach (var command in drawn)
        {
            await Assert.That(command.Text.Typeface.Weight).IsEqualTo(FontWeights.Bold);
        }
    }

    /// <summary>The text decorations are drawn as lines, and none are drawn without decorations.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TextDecorationsAreDrawn()
    {
        var box = new TextBox { Text = Sample };
        _ = Measured(box);
        box.Arrange(new(0, 0, Viewport, Viewport));
        var without = Lines(box);
        box.TextDecorations = TextDecorations.Underline;
        _ = Measured(box);
        box.Arrange(new(0, 0, Viewport, Viewport));
        var with = Lines(box);
        await Assert.That(without).IsEqualTo(0);
        await Assert.That(with).IsGreaterThan(0);
    }

    /// <summary>The number substitution and the language of the text box give the digits that are measured and drawn.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NumberSubstitutionAndLanguageChangeTheDigits()
    {
        var box = new TextBox { Text = "12", Language = System.Windows.Markup.XmlLanguage.GetLanguage("fa-IR") };
        NumberSubstitution.SetCultureSource(box, NumberCultureSource.Text);
        NumberSubstitution.SetSubstitution(box, NumberSubstitutionMethod.Traditional);
        _ = Measured(box);
        box.Arrange(new(0, 0, Viewport, Viewport));
        var drawn = Drawn(box);
        await Assert.That(drawn[0].Text.Text).IsEqualTo("۱۲");
        await Assert.That(box.Text).IsEqualTo("12");
        await Assert.That(_measurer.Texts).Contains("۱۲");
        NumberSubstitution.SetSubstitution(box, NumberSubstitutionMethod.European);
        await Assert.That(box.IsMeasureValid).IsFalse();
        box.Arrange(new(0, 0, Viewport, Viewport));
        await Assert.That(Drawn(box)[0].Text.Text).IsEqualTo("12");
    }

    /// <summary>A change of any text property invalidates the measure of the text box, as the metadata of WPF says.</summary>
    /// <param name="property">The name of the property that changes.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("FontFamily")]
    [Arguments("FontWeight")]
    [Arguments("FontStyle")]
    [Arguments("FontStretch")]
    [Arguments("FontSize")]
    [Arguments("Language")]
    [Arguments("Typography")]
    [Arguments("NumberSubstitution")]
    public async Task TextPropertyChangesInvalidateMeasure(string property)
    {
        var box = Measured(new() { Text = Sample });
        box.Arrange(new(0, 0, Viewport, Viewport));
        await Assert.That(box.IsMeasureValid).IsTrue();
        ChangeProperty(box, property);
        await Assert.That(box.IsMeasureValid).IsFalse();
    }

    /// <summary>With the default switch the display follows the text property when a binding round trip leaves the text unchanged.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [NotInParallel]
    public async Task DisplayFollowsTheTextPropertyByDefault()
    {
        await Assert.That(FrameworkCompatibilityPreferences.KeepTextBoxDisplaySynchronizedWithTextProperty).IsTrue();
        var (box, _) = BoundBox();
        box.CaretIndex = AppendPosition;
        box.SelectedText = " ";
        await Assert.That(box.Text).IsEqualTo("hi");
        await Assert.That(box.GetLineText(0)).IsEqualTo("hi");
    }

    /// <summary>Without the switch the display keeps the edited text, as WPF 4.0 does, while the text property keeps its earlier value.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [NotInParallel]
    public async Task DisplayKeepsTheEditWithoutTheSwitch()
    {
        // Reading the switch seals it, as in WPF, so clear the seal that earlier text box edits caused.
        var seal = typeof(FrameworkCompatibilityPreferences).GetField("_isSealed", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)!;
        var previous = FrameworkCompatibilityPreferences.KeepTextBoxDisplaySynchronizedWithTextProperty;
        seal.SetValue(null, false);
        FrameworkCompatibilityPreferences.KeepTextBoxDisplaySynchronizedWithTextProperty = false;
        try
        {
            var (box, source) = BoundBox();
            box.CaretIndex = AppendPosition;
            box.SelectedText = " ";
            await Assert.That(box.Text).IsEqualTo("hi");
            await Assert.That(source.Value).IsEqualTo("hi");
            await Assert.That(box.GetLineText(0)).IsEqualTo("hi ");
            box.Text = "other";
            await Assert.That(box.GetLineText(0)).IsEqualTo("other");
        }
        finally
        {
            seal.SetValue(null, false);
            FrameworkCompatibilityPreferences.KeepTextBoxDisplaySynchronizedWithTextProperty = previous;
        }
    }

    /// <summary>An edit reads the switch, which seals the compatibility switches as in WPF.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [NotInParallel]
    public async Task AnEditSealsTheSwitch()
    {
        var seal = typeof(FrameworkCompatibilityPreferences).GetField("_isSealed", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)!;
        seal.SetValue(null, false);
        var (box, _) = BoundBox();
        box.CaretIndex = AppendPosition;
        box.SelectedText = " ";
        InvalidOperationException? failure = null;
        try
        {
            FrameworkCompatibilityPreferences.KeepTextBoxDisplaySynchronizedWithTextProperty = true;
        }
        catch (InvalidOperationException exception)
        {
            failure = exception;
        }
        finally
        {
            seal.SetValue(null, false);
        }

        await Assert.That(failure).IsNotNull();
        await Assert.That(failure!.Message).Contains(nameof(FrameworkCompatibilityPreferences.KeepTextBoxDisplaySynchronizedWithTextProperty));
    }

    /// <summary>Changes one text property of a text box.</summary>
    /// <param name="box">The text box.</param>
    /// <param name="property">The name of the property.</param>
    private static void ChangeProperty(TextBox box, string property)
    {
        if (property == "FontFamily")
        {
            box.FontFamily = new(MonoFamily);
        }
        else if (property == "FontWeight")
        {
            box.FontWeight = FontWeights.Bold;
        }
        else if (property == "FontStyle")
        {
            box.FontStyle = FontStyles.Italic;
        }
        else if (property == "FontStretch")
        {
            box.FontStretch = FontStretches.Expanded;
        }
        else if (property == "FontSize")
        {
            box.FontSize = LargeFontSize;
        }
        else if (property == "Language")
        {
            box.Language = System.Windows.Markup.XmlLanguage.GetLanguage("ja-JP");
        }
        else if (property == "Typography")
        {
            Typography.SetNumeralAlignment(box, FontNumeralAlignment.Tabular);
        }
        else
        {
            NumberSubstitution.SetSubstitution(box, NumberSubstitutionMethod.Traditional);
        }
    }

    /// <summary>Creates a text box bound to a source that trims every value it receives.</summary>
    /// <returns>The text box and its source.</returns>
    private static (TextBox Box, TrimmingSource Source) BoundBox()
    {
        var source = new TrimmingSource { Value = "hi" };
        var box = new TextBox();
        _ = box.SetBinding(TextBox.TextProperty, new Binding(nameof(TrimmingSource.Value)) { Source = source, Mode = BindingMode.TwoWay, UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged });
        return (box, source);
    }

    /// <summary>Measures a text box with unlimited room.</summary>
    /// <param name="box">The text box.</param>
    /// <returns>The same text box.</returns>
    private static TextBox Measured(TextBox box)
    {
        box.Measure(new(double.PositiveInfinity, double.PositiveInfinity));
        return box;
    }

    /// <summary>Gets the width of the text, without the space the text box adds around it.</summary>
    /// <param name="box">The measured text box.</param>
    /// <returns>The width of the text.</returns>
    private static double ContentWidth(TextBox box) => box.DesiredSize.Width - box.Padding.Left - box.Padding.Right - box.BorderThickness.Left - box.BorderThickness.Right;

    /// <summary>Records the formatted text commands a text box draws.</summary>
    /// <param name="box">The text box.</param>
    /// <returns>The commands.</returns>
    private static List<FormattedTextDrawCommand> Drawn(TextBox box)
    {
        using var drawing = new DrawingRecorder();
        box.RenderDrawing(drawing);
        var result = new List<FormattedTextDrawCommand>();
        foreach (var command in drawing.Commands)
        {
            if (command is FormattedTextDrawCommand text)
            {
                result.Add(text);
            }
        }

        return result;
    }

    /// <summary>Counts the line commands a text box draws.</summary>
    /// <param name="box">The text box.</param>
    /// <returns>The number of geometry commands.</returns>
    private static int Lines(TextBox box)
    {
        using var drawing = new DrawingRecorder();
        box.RenderDrawing(drawing);
        var count = 0;
        foreach (var command in drawing.Commands)
        {
            if (command is GeometryDrawCommand)
            {
                count++;
            }
        }

        return count;
    }

    /// <summary>A source that stores the trimmed value it receives and announces the stored value.</summary>
    private sealed class TrimmingSource : INotifyPropertyChanged
    {
        /// <inheritdoc/>
        public event PropertyChangedEventHandler? PropertyChanged;

        /// <summary>Gets or sets the value, which is stored trimmed.</summary>
        public string Value
        {
            get;
            set
            {
                field = value.Trim();
                PropertyChanged?.Invoke(this, new(nameof(Value)));
            }
        }
            = string.Empty;
    }

    /// <summary>Measures text with advances that depend on the typeface, and records the shaping features.</summary>
    private sealed class FontAwareMeasurer : IFormattedTextMeasurer, ITextRunShaper, ITextBaselineProvider, ITextDecorationMetricsProvider
    {
        /// <summary>The share of an em that a monospaced face is narrower by.</summary>
        private const double MonoNarrowing = 0.25;

        /// <summary>The ratio of the baseline to the font size.</summary>
        private const double AscentRatio = 0.8;

        /// <summary>The ratio of decoration strokes to the font size.</summary>
        private const double StrokeRatio = 0.1;

        /// <summary>Gets the texts that were measured with a typeface.</summary>
        internal List<string> Texts { get; } = [];

        /// <summary>Gets the last features the shaper was asked for.</summary>
        internal string? Features { get; private set; }

        /// <inheritdoc/>
        public Size Measure(string text, double fontSize) => new(text.Length * fontSize, fontSize);

        /// <inheritdoc/>
        public Size Measure(string text, double fontSize, Typeface typeface)
        {
            Texts.Add(text);
            var advance = 1.0 + (typeface.Weight == FontWeights.Bold ? BoldExtra : 0) - (typeface.FontFamily.Source == MonoFamily ? MonoNarrowing : 0);
            return new(text.Length * fontSize * advance, fontSize);
        }

        /// <inheritdoc/>
        public Size Measure(string text, double fontSize, Typeface typeface, TextShapingOptions options)
        {
            Features = options.Features;
            return Measure(text, fontSize, typeface);
        }

        /// <inheritdoc/>
        public IReadOnlyList<TextCluster> Shape(string text, double fontSize, Typeface typeface, TextShapingOptions options)
        {
            Features = options.Features;
            var clusters = new List<TextCluster>();
            var x = 0.0;
            for (var index = 0; index < text.Length; index++)
            {
                var width = Measure(text[index].ToString(), fontSize, typeface).Width;
                clusters.Add(new(index, 1, x, width, false));
                x += width;
            }

            return clusters;
        }

        /// <inheritdoc/>
        public double MeasureBaseline(string text, double fontSize, Typeface typeface) => fontSize * AscentRatio;

        /// <inheritdoc/>
        public TextDecorationMetrics MeasureDecorationMetrics(double fontSize, Typeface typeface) =>
            new(fontSize * StrokeRatio, fontSize * StrokeRatio, -fontSize * StrokeRatio, fontSize * StrokeRatio);
    }
}

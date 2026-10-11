// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Checks effective inline formatting reaches measurement and retained drawing.</summary>
[NotInParallel]
public sealed partial class TextBlockInlineFormattingTests
{
    /// <summary>The default test font size.</summary>
    private const double SmallSize = 10;

    /// <summary>The larger inline font size.</summary>
    private const double LargeSize = 20;

    /// <summary>The unconstrained test viewport.</summary>
    private const double Extent = 1000;

    /// <summary>The size ratio used by the measuring backend for a larger run.</summary>
    private const double LargeSizeRatio = 2;

    /// <summary>The width ratio after applying the bold and italic test factors.</summary>
    private const double BoldItalicWidthRatio = 4;

    /// <summary>The previous process-wide text service.</summary>
    private ITextMeasurer? _previousMeasurer;

    /// <summary>Installs deterministic measurement with observable face differences.</summary>
    [Before(Test)]
    public void BeforeTest()
    {
        _previousMeasurer = TextServices.Measurer;
        TextServices.Measurer = new InlineMeasurer();
    }

    /// <summary>Restores the process-wide text service.</summary>
    [After(Test)]
    public void AfterTest() => TextServices.Measurer = _previousMeasurer;

    /// <summary>Preserves inherited span values and explicit run overrides in actual draw commands.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NestedInlineFormattingMeasuresAndDrawsEffectiveValues()
    {
        const int CommandCount = 3;
        const double ExpectedWidth = 80;
        var target = new TextBlock { FontSize = SmallSize, FontFamily = new("Root"), Foreground = Brushes.Blue };
        target.Inlines.Add(new Run("A"));
        var span = new Span { FontSize = LargeSize, FontWeight = FontWeights.Bold, Foreground = Brushes.Red };
        span.Inlines.Add(new Run("B") { FontStyle = FontStyles.Italic, FontStretch = FontStretches.Condensed, FontFamily = new(nameof(Inline)) });
        span.Inlines.Add(new Run("C"));
        target.Inlines.Add(span);
        Layout(target);
        var commands = Draw(target);
        await Assert.That(target.Text).IsEqualTo(string.Empty);
        await Assert.That(target.DesiredSize.Width).IsEqualTo(ExpectedWidth);
        await Assert.That(commands.Count).IsEqualTo(CommandCount);
        await Assert.That(commands[0].Text.Text).IsEqualTo("A");
        await Assert.That(commands[0].Text.FontSize).IsEqualTo(SmallSize);
        await Assert.That(commands[0].Text.Foreground).IsEqualTo(Brushes.Blue);
        await Assert.That(commands[0].Text.Typeface.FontFamily.Source).IsEqualTo("Root");
        await Assert.That(commands[1].Text.Text).IsEqualTo("B");
        await Assert.That(commands[1].Text.FontSize).IsEqualTo(LargeSize);
        await Assert.That(commands[1].Text.Foreground).IsEqualTo(Brushes.Red);
        await Assert.That(commands[1].Text.Typeface.Weight).IsEqualTo(FontWeights.Bold);
        await Assert.That(commands[1].Text.Typeface.Style).IsEqualTo(FontStyles.Italic);
        await Assert.That(commands[1].Text.Typeface.Stretch).IsEqualTo(FontStretches.Condensed);
        await Assert.That(commands[1].Text.Typeface.FontFamily.Source).IsEqualTo(nameof(Inline));
        await Assert.That(commands[2].Text.Text).IsEqualTo("C");
        await Assert.That(commands[2].Text.Typeface.Weight).IsEqualTo(FontWeights.Bold);
        await Assert.That(commands[2].Text.Typeface.Style).IsEqualTo(FontStyles.Normal);
        await Assert.That(commands[2].Text.Typeface.FontFamily.Source).IsEqualTo("Root");
        await Assert.That(commands[1].Origin.X).IsEqualTo(commands[0].Text.Width);
        await Assert.That(commands[2].Origin.X).IsEqualTo(commands[0].Text.Width + commands[1].Text.Width);
    }

    /// <summary>Remeasures inherited size and style changes and retains the newest brush.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FormattingChangesInvalidateMeasureAndReplaceRetainedAppearance()
    {
        var run = new Run("AB");
        var span = new Span(run) { FontSize = SmallSize };
        var target = new TextBlock(span);
        Layout(target);
        var initialWidth = target.DesiredSize.Width;
        span.FontSize = LargeSize;
        await Assert.That(target.IsMeasureValid).IsFalse();
        Layout(target);
        await Assert.That(target.DesiredSize.Width).IsEqualTo(initialWidth * LargeSizeRatio);
        run.FontWeight = FontWeights.Bold;
        await Assert.That(target.IsMeasureValid).IsFalse();
        Layout(target);
        await Assert.That(target.DesiredSize.Width).IsEqualTo(initialWidth * BoldItalicWidthRatio);
        span.Foreground = Brushes.Red;
        Layout(target);
        var commands = Draw(target);
        await Assert.That(commands[0].Text.Foreground).IsEqualTo(Brushes.Red);
        await Assert.That(commands[0].Text.FontSize).IsEqualTo(LargeSize);
        await Assert.That(commands[0].Text.Typeface.Weight).IsEqualTo(FontWeights.Bold);
    }

    /// <summary>Uses effective style setters and releases detached runs from layout invalidation.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task StyledRunUsesEffectivePropertiesAndDetachedChangesDoNotInvalidateHost()
    {
        var style = new Style(typeof(Run));
        style.Setters.Add(new Setter(TextElement.FontSizeProperty, LargeSize));
        style.Setters.Add(new Setter(TextElement.ForegroundProperty, Brushes.Red));
        var run = new Run("A") { Style = style };
        var target = new TextBlock(run) { FontSize = SmallSize };
        Layout(target);
        await Assert.That(target.DesiredSize.Width).IsEqualTo(LargeSize);
        await Assert.That(Draw(target)[0].Text.Foreground).IsEqualTo(Brushes.Red);
        _ = target.Inlines.Remove(run);
        Layout(target);
        run.FontSize = SmallSize;
        run.Text = "detached";
        await Assert.That(target.IsMeasureValid).IsTrue();
        await Assert.That(target.Text).IsEqualTo(string.Empty);
    }

    /// <summary>Measures and arranges a block using the same viewport.</summary>
    /// <param name="target">The text block.</param>
    /// <param name="width">The wrapping width.</param>
    private static void Layout(TextBlock target, double width = Extent)
    {
        target.Measure(new(width, Extent));
        target.Arrange(new(0, 0, width, Extent));
    }

    /// <summary>Reads formatted text from the production retained recording.</summary>
    /// <param name="target">The arranged block.</param>
    /// <returns>The text commands in drawing order.</returns>
    private static List<FormattedTextDrawCommand> Draw(TextBlock target)
    {
        using var drawing = new DrawingRecorder();
        target.RenderDrawing(drawing);
        var commands = new List<FormattedTextDrawCommand>();
        foreach (var command in drawing.Commands)
        {
            if (command is FormattedTextDrawCommand formattedText)
            {
                commands.Add(formattedText);
            }
        }

        return commands;
    }

    /// <summary>Measures complete Unicode text elements and distinct effective faces.</summary>
    private sealed class InlineMeasurer : IFormattedTextMeasurer, RPF.Media.ITextBaselineProvider
    {
        /// <inheritdoc/>
        public Size Measure(string text, double fontSize) => new(StringInfo.ParseCombiningCharacters(text).Length * fontSize, fontSize);

        /// <inheritdoc/>
        public Size Measure(string text, double fontSize, Typeface typeface)
        {
            const double BoldFactor = 2;
            const double ItalicFactor = 1.5;
            const double CondensedFactor = 0.5;
            var size = Measure(text, fontSize);
            var factor = typeface.Weight == FontWeights.Bold ? BoldFactor : 1;
            factor *= typeface.Style == FontStyles.Italic ? ItalicFactor : 1;
            factor *= typeface.Stretch == FontStretches.Condensed ? CondensedFactor : 1;
            return new(size.Width * factor, size.Height);
        }

        /// <inheritdoc/>
        public double MeasureBaseline(string text, double fontSize, Typeface typeface)
        {
            const double AscentRatio = 0.75;
            return fontSize * AscentRatio;
        }
    }
}

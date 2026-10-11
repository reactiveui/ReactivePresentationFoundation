// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Checks line advances independently from natural glyph and object geometry.</summary>
[NotInParallel]
public sealed partial class TextBlockLineHeightTests
{
    /// <summary>The deterministic em height and character advance.</summary>
    private const double FontSize = 12;

    /// <summary>The larger inline's em height.</summary>
    private const double LargeFontSize = 24;

    /// <summary>The backend's ascent relative to the em.</summary>
    private const double BaselineRatio = 0.75;

    /// <summary>The ordinary font ascent.</summary>
    private const double FontBaseline = FontSize * BaselineRatio;

    /// <summary>A block advance that deliberately overlaps natural glyph boxes.</summary>
    private const double SmallAdvance = 6;

    /// <summary>A block advance larger than either text size.</summary>
    private const double LargeAdvance = 30;

    /// <summary>The viewport extent.</summary>
    private const double Extent = 200;

    /// <summary>The two lines in the explicit-break fixture.</summary>
    private const int TwoLines = 2;

    /// <summary>The previous process-wide text measurement backend.</summary>
    private ITextMeasurer? _previousMeasurer;

    /// <summary>The current deterministic backend.</summary>
    private LineMeasurer _backend = new();

    /// <summary>Installs a backend with exact metrics and optional reentrant callbacks.</summary>
    [Before(Test)]
    public void BeforeTest()
    {
        _previousMeasurer = TextServices.Measurer;
        _backend = new();
        TextServices.Measurer = _backend;
    }

    /// <summary>Restores the original backend.</summary>
    [After(Test)]
    public void AfterTest() => TextServices.Measurer = _previousMeasurer;

    /// <summary>Uses the requested advance while preserving natural glyph origins and automatic baseline.</summary>
    /// <param name="strategy">The stack rule.</param>
    /// <param name="height">The requested height.</param>
    /// <param name="advance">The expected advance between the two lines.</param>
    /// <param name="explicitRun">Whether the text comes from an explicit inline.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(LineStackingStrategy.MaxHeight, double.NaN, FontSize, false)]
    [Arguments(LineStackingStrategy.BlockLineHeight, double.NaN, FontSize, false)]
    [Arguments(LineStackingStrategy.MaxHeight, SmallAdvance, FontSize, false)]
    [Arguments(LineStackingStrategy.BlockLineHeight, SmallAdvance, SmallAdvance, false)]
    [Arguments(LineStackingStrategy.MaxHeight, LargeAdvance, LargeAdvance, false)]
    [Arguments(LineStackingStrategy.BlockLineHeight, LargeAdvance, LargeAdvance, false)]
    [Arguments(LineStackingStrategy.MaxHeight, double.NaN, FontSize, true)]
    [Arguments(LineStackingStrategy.BlockLineHeight, double.NaN, FontSize, true)]
    [Arguments(LineStackingStrategy.MaxHeight, SmallAdvance, FontSize, true)]
    [Arguments(LineStackingStrategy.BlockLineHeight, SmallAdvance, SmallAdvance, true)]
    [Arguments(LineStackingStrategy.MaxHeight, LargeAdvance, LargeAdvance, true)]
    [Arguments(LineStackingStrategy.BlockLineHeight, LargeAdvance, LargeAdvance, true)]
    public async Task PlainAndExplicitTextUseLineAdvanceWithoutResizingGlyphs(LineStackingStrategy strategy, double height, double advance, bool explicitRun)
    {
        var target = explicitRun ? new TextBlock(new Run("A\nB")) : new TextBlock { Text = "A\nB" };
        target.FontSize = FontSize;
        target.LineHeight = height;
        target.LineStackingStrategy = strategy;
        Layout(target);
        var commands = Draw(target);

        await Assert.That(target.DesiredSize).IsEqualTo(new(FontSize, advance * TwoLines));
        await Assert.That(commands.Count).IsEqualTo(TwoLines);
        await Assert.That(commands[0].Origin).IsEqualTo(new(0, 0));
        await Assert.That(commands[1].Origin).IsEqualTo(new(0, advance));
        await Assert.That(commands[0].Text.Height).IsEqualTo(FontSize);
        await Assert.That(commands[1].Text.Baseline).IsEqualTo(FontBaseline);
        await Assert.That(target.BaselineOffset).IsEqualTo(advance + FontBaseline);
        await Assert.That(target.ShouldSerializeBaselineOffset()).IsFalse();
    }

    /// <summary>Uses the same advance for automatic wraps and for the trailing empty line.</summary>
    /// <param name="strategy">The stack rule.</param>
    /// <param name="height">The requested height.</param>
    /// <param name="advance">The expected line advance.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(LineStackingStrategy.MaxHeight, SmallAdvance, FontSize)]
    [Arguments(LineStackingStrategy.BlockLineHeight, SmallAdvance, SmallAdvance)]
    [Arguments(LineStackingStrategy.MaxHeight, LargeAdvance, LargeAdvance)]
    [Arguments(LineStackingStrategy.BlockLineHeight, LargeAdvance, LargeAdvance)]
    public async Task WrappingAndTrailingEmptyLineBothConsumeAnAdvance(LineStackingStrategy strategy, double height, double advance)
    {
        const int VisibleLines = 3;
        const int TotalLines = 4;
        var target = new TextBlock(new Run("ABC\n"))
        {
            FontSize = FontSize,
            TextWrapping = TextWrapping.Wrap,
            LineHeight = height,
            LineStackingStrategy = strategy,
        };
        Layout(target, FontSize);
        var commands = Draw(target);

        await Assert.That(commands.Count).IsEqualTo(VisibleLines);
        await Assert.That(target.DesiredSize).IsEqualTo(new(FontSize, advance * TotalLines));
        await Assert.That(target.BaselineOffset).IsEqualTo((advance * VisibleLines) + FontBaseline);
        for (var index = 0; index < commands.Count; index++)
        {
            await Assert.That(commands[index].Origin.Y).IsEqualTo(advance * index);
        }
    }

    /// <summary>Maintains every alignment's natural first-line geometry when line boxes overlap.</summary>
    /// <param name="alignment">The small run alignment.</param>
    /// <param name="anchorTop">The large baseline run's top.</param>
    /// <param name="smallTop">The aligned small run's top.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(BaselineAlignment.Baseline, 0.0, 9.0)]
    [Arguments(BaselineAlignment.Top, 0.0, 0.0)]
    [Arguments(BaselineAlignment.Bottom, 0.0, 12.0)]
    [Arguments(BaselineAlignment.Center, 0.0, 6.0)]
    [Arguments(BaselineAlignment.Subscript, 0.0, 12.0)]
    [Arguments(BaselineAlignment.Superscript, 3.0, 0.0)]
    [Arguments(BaselineAlignment.TextTop, 0.0, 0.0)]
    [Arguments(BaselineAlignment.TextBottom, 0.0, 12.0)]
    public async Task MixedFontsRetainNaturalAlignmentInsideSmallBlockAdvance(BaselineAlignment alignment, double anchorTop, double smallTop)
    {
        const int Fragments = 3;
        var target = new TextBlock(new Run("A") { FontSize = LargeFontSize })
        {
            FontSize = FontSize,
            LineHeight = SmallAdvance,
            LineStackingStrategy = LineStackingStrategy.BlockLineHeight,
        };
        target.Inlines.Add(new Run("B") { BaselineAlignment = alignment });
        target.Inlines.Add(new LineBreak());
        target.Inlines.Add(new Run("C"));
        Layout(target);
        var commands = Draw(target);

        await Assert.That(commands.Count).IsEqualTo(Fragments);
        await Assert.That(commands[0].Origin).IsEqualTo(new(0, anchorTop));
        await Assert.That(commands[1].Origin).IsEqualTo(new(LargeFontSize, smallTop));
        await Assert.That(commands[2].Origin).IsEqualTo(new(0, SmallAdvance));
        await Assert.That(commands[0].Text.Height).IsEqualTo(LargeFontSize);
        await Assert.That(target.DesiredSize).IsEqualTo(new(LargeFontSize + FontSize, SmallAdvance * TwoLines));
        await Assert.That(target.BaselineOffset).IsEqualTo(SmallAdvance + FontBaseline);
    }

    /// <summary>MaxHeight resolves each mixed-font line separately while a fixed block advance stays constant.</summary>
    /// <param name="strategy">The stack rule.</param>
    /// <param name="height">The requested height.</param>
    /// <param name="secondTop">The second line top.</param>
    /// <param name="totalHeight">The final desired height.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(LineStackingStrategy.MaxHeight, SmallAdvance, LargeFontSize, LargeFontSize + FontSize)]
    [Arguments(LineStackingStrategy.BlockLineHeight, SmallAdvance, SmallAdvance, SmallAdvance * TwoLines)]
    [Arguments(LineStackingStrategy.MaxHeight, double.NaN, LargeFontSize, LargeFontSize + FontSize)]
    [Arguments(LineStackingStrategy.BlockLineHeight, double.NaN, LargeFontSize, LargeFontSize + FontSize)]
    [Arguments(LineStackingStrategy.MaxHeight, LargeAdvance, LargeAdvance, LargeAdvance * TwoLines)]
    public async Task MixedLineHeightsStackPerLine(LineStackingStrategy strategy, double height, double secondTop, double totalHeight)
    {
        var target = new TextBlock(new Run("A") { FontSize = LargeFontSize })
        {
            FontSize = FontSize,
            LineHeight = height,
            LineStackingStrategy = strategy,
        };
        target.Inlines.Add(new LineBreak());
        target.Inlines.Add(new Run("B"));
        Layout(target);

        await Assert.That(target.DesiredSize.Height).IsEqualTo(totalHeight);
        await Assert.That(Draw(target)[1].Origin.Y).IsEqualTo(secondTop);
        await Assert.That(target.BaselineOffset).IsEqualTo(secondTop + FontBaseline);
    }

    /// <summary>Embedded objects retain their measured size and natural baseline while successive lines overlap.</summary>
    /// <param name="alignment">The object's alignment.</param>
    /// <param name="textTop">The first text fragment's top.</param>
    /// <param name="childTop">The visual island's top.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(BaselineAlignment.Baseline, 0.0, 3.0)]
    [Arguments(BaselineAlignment.Top, 0.0, 0.0)]
    [Arguments(BaselineAlignment.Bottom, 12.0, 0.0)]
    [Arguments(BaselineAlignment.Center, 6.0, 0.0)]
    [Arguments(BaselineAlignment.Subscript, 0.0, 4.5)]
    [Arguments(BaselineAlignment.Superscript, 3.0, 0.0)]
    [Arguments(BaselineAlignment.TextTop, 0.0, 0.0)]
    [Arguments(BaselineAlignment.TextBottom, 12.0, 0.0)]
    public async Task InlineUiKeepsNaturalGeometryWithOverlappingLines(BaselineAlignment alignment, double textTop, double childTop)
    {
        const double ChildWidth = 18;
        const double ChildHeight = 24;
        const double ChildBaseline = 6;
        var child = new Border { Width = ChildWidth, Height = ChildHeight };
        TextBlock.SetBaselineOffset(child, ChildBaseline);
        var target = new TextBlock(new Run("A"))
        {
            FontSize = FontSize,
            LineHeight = SmallAdvance,
            LineStackingStrategy = LineStackingStrategy.BlockLineHeight,
        };
        target.Inlines.Add(new InlineUIContainer(child) { BaselineAlignment = alignment });
        target.Inlines.Add(new LineBreak());
        target.Inlines.Add(new Run("B"));
        Layout(target);
        var commands = Draw(target);
        var island = (ContainerVisual)VisualTreeHelper.GetParent(child)!;

        await Assert.That(child.RenderSize).IsEqualTo(new(ChildWidth, ChildHeight));
        await Assert.That(child.IsArrangeValid).IsTrue();
        await Assert.That(island.Offset).IsEqualTo(new(FontSize, childTop));
        await Assert.That(commands[0].Origin.Y).IsEqualTo(textTop);
        await Assert.That(commands[1].Origin.Y).IsEqualTo(SmallAdvance);
        await Assert.That(target.DesiredSize.Height).IsEqualTo(SmallAdvance * TwoLines);
        await Assert.That(target.BaselineOffset).IsEqualTo(SmallAdvance + FontBaseline);
    }

    /// <summary>Measures and arranges without constraining natural inline ink.</summary>
    /// <param name="target">The block.</param>
    /// <param name="width">The available wrapping width.</param>
    private static void Layout(TextBlock target, double width = Extent)
    {
        target.Measure(new(width, Extent));
        target.Arrange(new(0, 0, width, target.DesiredSize.Height));
    }

    /// <summary>Records actual retained glyph fragments.</summary>
    /// <param name="target">The arranged block.</param>
    /// <returns>The glyph commands.</returns>
    private static List<FormattedTextDrawCommand> Draw(TextBlock target)
    {
        using var drawing = new DrawingRecorder();
        target.RenderDrawing(drawing);
        List<FormattedTextDrawCommand> commands = [];
        foreach (var command in drawing.Commands)
        {
            if (command is FormattedTextDrawCommand text)
            {
                commands.Add(text);
            }
        }

        return commands;
    }

    /// <summary>Supplies exact natural heights, widths and ascents with one optional callback.</summary>
    private sealed class LineMeasurer : IFormattedTextMeasurer, RPF.Media.ITextBaselineProvider
    {
        /// <summary>Gets or sets a callback consumed on the next actual text measurement.</summary>
        internal Action? Callback { get; set; }

        /// <inheritdoc/>
        public Size Measure(string text, double fontSize)
        {
            var callback = Callback;
            Callback = null;
            callback?.Invoke();
            return new(text.Length * fontSize, fontSize);
        }

        /// <inheritdoc/>
        public Size Measure(string text, double fontSize, Typeface typeface) => Measure(text, fontSize);

        /// <inheritdoc/>
        public double MeasureBaseline(string text, double fontSize, Typeface typeface) => fontSize * BaselineRatio;
    }
}

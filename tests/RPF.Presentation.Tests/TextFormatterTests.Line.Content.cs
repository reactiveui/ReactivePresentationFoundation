// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media.TextFormatting;

namespace RPF.Presentation.Tests;

/// <summary>Checks the runs a line can hold besides plain characters.</summary>
public sealed partial class TextFormatterTests
{
    /// <summary>The fraction of the following text that sits before a center tab stop.</summary>
    private const double CenterFraction = 0.5;

    /// <summary>The em size modifiers set.</summary>
    private const double ModifiedEm = 20;

    /// <summary>The number of positions a hidden run takes.</summary>
    private const int HiddenLength = 3;

    /// <summary>The number of runs of the hidden-run test: two characters, hidden text, a character and the paragraph end.</summary>
    private const int HiddenRunCount = 4;

    /// <summary>The number of runs of the run span test.</summary>
    private const int SpanRunCount = 3;

    /// <summary>Hidden runs take source positions and no width.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task HiddenRunsTakePositionsAndNoWidth()
    {
        var hidden = new TextHidden(HiddenLength);
        var source = new ScriptSource().Add("AB", new LineRun()).Add(hidden).Add("C", new LineRun()).End();
        using var line = FormatTextLine(source, 0, WideParagraph, new());
        await Assert.That(line.Length).IsEqualTo(Abc.Length + HiddenLength + EndLength);
        await Assert.That(line.Width).IsEqualTo(LineAdvance(Abc)).Within(LineTolerance);
        var spans = line.GetTextRunSpans();
        await Assert.That(spans.Count).IsEqualTo(HiddenRunCount);
        await Assert.That(spans[1].Length).IsEqualTo(HiddenLength);
        await Assert.That(spans[1].Value).IsSameReferenceAs(hidden);
    }

    /// <summary>A modifier changes the properties of the runs until its segment ends.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ModifiersChangeRunPropertiesUntilTheSegmentEnds()
    {
        var source = new ScriptSource().Add(new ScaleModifier(ModifiedEm)).Add("A", new LineRun()).Add(new TextEndOfSegment(1)).Add("B", new LineRun()).End();
        using var line = FormatTextLine(source, 0, WideParagraph, new());
        await Assert.That(line.Width).IsEqualTo(LineAdvance("A", ModifiedEm) + LineAdvance("B")).Within(LineTolerance);
        await Assert.That(line.GetTextLineBreak()).IsNull();
    }

    /// <summary>A line that ends inside a modifier scope returns a break that restores the scope on the next line.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LineBreakCarriesTheOpenModifierScope()
    {
        const double Narrow = 50;
        var source = new ScriptSource().Add(new ScaleModifier(ModifiedEm)).Add("AAA BBB", new LineRun()).Add(new TextEndOfSegment(1)).End();
        var paragraph = new LineParagraph();
        using var first = FormatTextLine(source, 0, Narrow, paragraph);
        using var carried = first.GetTextLineBreak();
        await Assert.That(carried).IsNotNull();
        await Assert.That(first.Width).IsEqualTo(LineAdvance("AAA", ModifiedEm)).Within(LineTolerance);
        using var second = FormatTextLine(source, first.Length, Narrow, paragraph, carried);
        await Assert.That(second.Width).IsEqualTo(LineAdvance("BBB", ModifiedEm)).Within(LineTolerance);
        await Assert.That(second.GetTextLineBreak()).IsNull();
        using var cloned = carried!.Clone();
        using var third = FormatTextLine(source, first.Length, Narrow, paragraph, cloned);
        await Assert.That(third.Width).IsEqualTo(second.Width);
    }

    /// <summary>An embedded object takes its formatted width and raises the line when it is taller than the text.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EmbeddedObjectsAddWidthAndHeight()
    {
        const double Width = 12;
        const double Height = 40;
        const double Baseline = 30;
        var box = new BoxObject(Width, Height, Baseline);
        var source = new ScriptSource().Add("A", new LineRun()).Add(box).Add("B", new LineRun()).End();
        var paragraph = new LineParagraph();
        using var line = FormatTextLine(source, 0, WideParagraph, paragraph);
        var family = paragraph.Run.Typeface.FontFamily;
        await Assert.That(line.Width).IsEqualTo(LineAdvance("A") + Width + LineAdvance("B")).Within(LineTolerance);
        await Assert.That(line.Baseline).IsEqualTo(Baseline).Within(LineTolerance);
        var descent = Math.Max(Height - Baseline, LineMetric(family.LineSpacing) - LineMetric(family.Baseline));
        await Assert.That(line.Height).IsEqualTo(Baseline + descent).Within(LineTolerance);
        await Assert.That(box.FormatCalls).IsEqualTo(1);
    }

    /// <summary>An embedded object that does not fit moves to the next line.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EmbeddedObjectsWrap()
    {
        const double Width = 30;
        const double Narrow = 35;
        var source = new ScriptSource().Add("A", new LineRun()).Add(new BoxObject(Width, Width, Width)).Add("B", new LineRun()).End();
        using var line = FormatTextLine(source, 0, Narrow, new());
        await Assert.That(line.Length).IsEqualTo(1);
    }

    /// <summary>The default tab advances to the next multiple of the increment.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DefaultTabsAdvanceToTheNextIncrement()
    {
        const double Increment = 20;
        var source = new ScriptSource().Add("A\tB", new LineRun()).End();
        using var line = FormatTextLine(source, 0, WideParagraph, new() { Tab = Increment });
        await Assert.That(line.Width).IsEqualTo(Increment + LineAdvance("B")).Within(LineTolerance);
    }

    /// <summary>Left, right and center tab stops align the text that follows them.</summary>
    /// <param name="alignment">The tab alignment.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(TextTabAlignment.Left)]
    [Arguments(TextTabAlignment.Right)]
    [Arguments(TextTabAlignment.Center)]
    public async Task TabStopsAlignFollowingText(TextTabAlignment alignment)
    {
        const double Location = 36;
        var stops = new List<TextTabProperties> { new(alignment, Location, 0, 0) };
        var source = new ScriptSource().Add("A\tBB", new LineRun()).End();
        using var line = FormatTextLine(source, 0, WideParagraph, new() { Stops = stops });
        var follow = LineAdvance("BB");
        var wanted = alignment switch
        {
            TextTabAlignment.Left => Location + follow,
            TextTabAlignment.Right => Location,
            _ => Location + (follow * CenterFraction),
        };
        await Assert.That(line.Width).IsEqualTo(wanted).Within(1.0 / LineIdeal);
    }

    /// <summary>Runs of different properties are reported as separate spans with the lengths they cover.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RunSpansFollowTheSourceRuns()
    {
        var source = new ScriptSource().Add("AB", new LineRun()).Add("CD", new LineRun { Size = ModifiedEm }).End();
        using var line = FormatTextLine(source, 0, WideParagraph, new());
        var spans = line.GetTextRunSpans();
        await Assert.That(spans.Count).IsEqualTo(SpanRunCount);
        await Assert.That(spans[0].Length).IsEqualTo("AB".Length);
        await Assert.That(spans[1].Length).IsEqualTo("CD".Length);
        await Assert.That(spans[^1].Value).IsTypeOf<TextEndOfParagraph>();
    }

    /// <summary>Text markers are not formatted and keep throwing.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MarkersAreNotFormatted()
    {
        var source = new ScriptSource().Add("A", new LineRun()).End();
        var paragraph = new ParagraphProperties { Marker = new MarkerProperties() };
        using var formatter = TextFormatter.Create();
        await Assert.That(() => formatter.FormatLine(source, 0, WideParagraph, paragraph, null)).Throws<NotSupportedException>();
    }

    /// <summary>A modifier that scales the font size.</summary>
    /// <param name="size">The em size.</param>
    private sealed class ScaleModifier(double size) : TextModifier
    {
        /// <inheritdoc/>
        public override int Length => 1;

        /// <inheritdoc/>
        public override TextRunProperties Properties => null!;

        /// <inheritdoc/>
        public override bool HasDirectionalEmbedding => false;

        /// <inheritdoc/>
        public override FlowDirection FlowDirection => FlowDirection.LeftToRight;

        /// <inheritdoc/>
        public override TextRunProperties ModifyProperties(TextRunProperties properties) => new LineRun { Size = size };
    }

    /// <summary>An embedded object of fixed size.</summary>
    /// <param name="width">The width.</param>
    /// <param name="height">The height.</param>
    /// <param name="baseline">The baseline.</param>
    private sealed class BoxObject(double width, double height, double baseline) : TextEmbeddedObject
    {
        /// <summary>Gets the number of times the object was formatted.</summary>
        public int FormatCalls { get; private set; }

        /// <summary>Gets the number of times the object was drawn.</summary>
        public int DrawCalls { get; private set; }

        /// <inheritdoc/>
        public override CharacterBufferReference CharacterBufferReference => default;

        /// <inheritdoc/>
        public override int Length => 1;

        /// <inheritdoc/>
        public override TextRunProperties Properties { get; } = new LineRun();

        /// <inheritdoc/>
        public override LineBreakCondition BreakBefore => LineBreakCondition.BreakDesired;

        /// <inheritdoc/>
        public override LineBreakCondition BreakAfter => LineBreakCondition.BreakDesired;

        /// <inheritdoc/>
        public override bool HasFixedSize => true;

        /// <inheritdoc/>
        public override TextEmbeddedObjectMetrics Format(double remainingParagraphWidth)
        {
            FormatCalls++;
            return new(width, height, baseline);
        }

        /// <inheritdoc/>
        public override Rect ComputeBoundingBox(bool rightToLeft, bool sideways) => new(0, 0, width, height);

        /// <inheritdoc/>
        public override void Draw(DrawingContext drawingContext, Point origin, bool rightToLeft, bool sideways)
        {
            DrawCalls++;
            drawingContext.DrawRectangle(Brushes.Red, null, new(origin, new Size(width, height)));
        }
    }
}

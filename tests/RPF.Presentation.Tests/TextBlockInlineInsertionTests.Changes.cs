// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Checks live pointers and complete document change publication around inserted inlines.</summary>
public sealed partial class TextBlockInlineInsertionTests
{
    /// <summary>Trailing pointers and selections continue to identify the original characters after a split.</summary>
    /// <param name="inlineType">The inline constructor to use.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(typeof(Span))]
    [Arguments(typeof(Run))]
    [Arguments(typeof(LineBreak))]
    public async Task InsertionRetainsTrailingSelectionAndPointerOffsets(Type inlineType)
    {
        const int AddedRunTags = 2;
        const int AddedSpanAndChildTags = 4;
        const int AddedLineBreakTags = 2;
        var source = new Run(SourceText);
        var paragraph = new Paragraph(source);
        var document = new FlowDocument(paragraph);
        var split = source.ContentStart.GetPositionAtOffset(PrefixText.Length)!;
        var backward = split.GetPositionAtOffset(0, LogicalDirection.Backward)!;
        var forward = split.GetPositionAtOffset(0, LogicalDirection.Forward)!;
        var trailing = source.ContentStart.GetPositionAtOffset("abc".Length)!;
        var selection = new TextSelection(trailing, source.ContentEnd);
        var beforeOffset = document.ContentStart.GetOffsetToPosition(trailing);
        var inserted = CreateInserted(inlineType, new Run(InsertedText), split);
        var insertedSymbols = inserted switch
        {
            LineBreak => AddedLineBreakTags,
            Span => InsertedText.Length + AddedSpanAndChildTags,
            _ => InsertedText.Length + AddedRunTags,
        };
        await Assert.That(trailing.GetTextInRun(LogicalDirection.Forward)).IsEqualTo("d");
        await Assert.That(backward.GetTextInRun(LogicalDirection.Backward)).IsEqualTo(PrefixText);
        await Assert.That(forward.GetTextInRun(LogicalDirection.Forward)).IsEqualTo(SuffixText);
        await Assert.That(backward.CompareTo(inserted.ElementStart)).IsLessThan(0);
        await Assert.That(forward.CompareTo(inserted.ElementEnd)).IsGreaterThan(0);
        await Assert.That(selection.Text).IsEqualTo("d");
        await Assert.That(selection.Start.CompareTo(trailing)).IsEqualTo(0);
        await Assert.That(selection.Start.GetOffsetToPosition(selection.End)).IsEqualTo("d".Length);
        await Assert.That(document.ContentStart.GetOffsetToPosition(trailing)).IsEqualTo(beforeOffset + AddedRunTags + insertedSymbols);
        await Assert.That(new TextRange(inserted.ElementEnd, trailing).Text).IsEqualTo("c");
        await Assert.That(trailing.Parent).IsSameReferenceAs(paragraph.Inlines[^1]);
        await Assert.That(trailing.IsInSameDocument(document.ContentStart)).IsTrue();
    }

    /// <summary>Observers see one aggregated operation after the inserted text or child has been initialized.</summary>
    /// <param name="inlineType">The inline constructor to use.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(typeof(Span))]
    [Arguments(typeof(Bold))]
    [Arguments(typeof(Italic))]
    [Arguments(typeof(Underline))]
    [Arguments(typeof(Run))]
    [Arguments(typeof(LineBreak))]
    public async Task DocumentObserverSeesInitializedInsertionAsOneChange(Type inlineType)
    {
        var source = new Run(SourceText);
        var paragraph = new Paragraph(source);
        var document = new FlowDocument(paragraph);
        var child = new Run(InsertedText);
        var texts = new List<string>();
        var counts = new List<int>();
        var initialized = new List<bool>();
        document.Changed += (_, _) =>
        {
            texts.Add(ReadText(document));
            counts.Add(paragraph.Inlines.Count);
            var inserted = paragraph.Inlines[1];
            initialized.Add(inserted switch
            {
                Span span => span.Inlines.Count == 1 && ReferenceEquals(span.Inlines[0], child) && ReferenceEquals(child.Parent, span) && HasClassFormatting(span),
                Run run => run.Text == InsertedText,
                LineBreak => true,
                _ => false,
            });
        };

        _ = CreateInserted(inlineType, child, source.ContentStart.GetPositionAtOffset(PrefixText.Length)!);
        const int FinalInlineCount = 3;
        await Assert.That(texts.Count).IsEqualTo(1);
        await Assert.That(texts[0]).IsEqualTo(inlineType == typeof(LineBreak) ? LineBreakDocumentText : InsertedDocumentText);
        await Assert.That(counts[0]).IsEqualTo(FinalInlineCount);
        await Assert.That(initialized[0]).IsTrue();
    }

    /// <summary>Null text and children can be inserted as empty elements without changing visible content.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task NullContentCanBeInsertedIntoExistingDocument()
    {
        const int FinalInlineCount = 3;
        var source = new Run(PrefixText);
        var paragraph = new Paragraph(source);
        var document = new FlowDocument(paragraph);
        var span = new Span((Inline)null!, source.ElementStart);
        var run = new Run(null, source.ElementEnd);
        await Assert.That(span.Parent).IsSameReferenceAs(paragraph);
        await Assert.That(span.Inlines.Count).IsEqualTo(0);
        await Assert.That(run.Parent).IsSameReferenceAs(paragraph);
        await Assert.That(run.Text).IsEqualTo(string.Empty);
        await Assert.That(paragraph.Inlines.Count).IsEqualTo(FinalInlineCount);
        await Assert.That(ReadText(document)).IsEqualTo(PrefixText);
    }

    /// <summary>Checks that a formatted span has its class-specific formatting before change publication.</summary>
    /// <param name="span">The newly inserted span.</param>
    /// <returns>Whether the class formatting is initialized.</returns>
    private static bool HasClassFormatting(Span span) => span switch
    {
        Bold => span.FontWeight == FontWeights.Bold,
        Italic => span.FontStyle == FontStyles.Italic,
        Underline => span.TextDecorations is { Count: 1 } decorations && decorations[0].Location == TextDecorationLocation.Underline,
        _ => true,
    };
}

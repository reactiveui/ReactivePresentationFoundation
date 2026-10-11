// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Checks WPF insertion constructors through public document content and ownership.</summary>
[NotInParallel]
public sealed partial class TextBlockInlineInsertionTests
{
    /// <summary>The original text split by insertion.</summary>
    private const string SourceText = "abcd";

    /// <summary>The original text preceding insertion.</summary>
    private const string PrefixText = "ab";

    /// <summary>The original text following insertion.</summary>
    private const string SuffixText = "cd";

    /// <summary>The document text after inserting a text-bearing inline.</summary>
    private const string InsertedDocumentText = "abXYcd";

    /// <summary>The document text after inserting a line break.</summary>
    private const string LineBreakDocumentText = "ab\r\ncd";

    /// <summary>The text initialized by insertion constructors.</summary>
    private const string InsertedText = "XY";

    /// <summary>Null insertion positions leave initialized span owners detached.</summary>
    /// <param name="ownerType">The exact span subtype.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(typeof(Span))]
    [Arguments(typeof(Bold))]
    [Arguments(typeof(Italic))]
    [Arguments(typeof(Underline))]
    public async Task NullPositionRetainsChildAndSpanFormatting(Type ownerType)
    {
        var child = new Run(InsertedText);
        var owner = (Span)CreateInserted(ownerType, child, null);
        await Assert.That(owner.GetType()).IsEqualTo(ownerType);
        await Assert.That(owner.Parent).IsNull();
        await Assert.That(owner.Inlines.Count).IsEqualTo(1);
        await Assert.That(owner.Inlines[0]).IsSameReferenceAs(child);
        await Assert.That(child.Parent).IsSameReferenceAs(owner);
        await Assert.That(child.Text).IsEqualTo(InsertedText);
        await Assert.That(owner.FontWeight).IsEqualTo(ownerType == typeof(Bold) ? FontWeights.Bold : FontWeights.Normal);
        await Assert.That(owner.FontStyle).IsEqualTo(ownerType == typeof(Italic) ? FontStyles.Italic : FontStyles.Normal);
        await Assert.That(owner.TextDecorations).IsNotNull();
        await Assert.That(owner.TextDecorations!.Count).IsEqualTo(ownerType == typeof(Underline) ? 1 : 0);
        if (ownerType != typeof(Underline))
        {
            return;
        }

        await Assert.That(owner.TextDecorations[0].Location).IsEqualTo(TextDecorationLocation.Underline);
    }

    /// <summary>Null children create empty detached spans without optional constructor arguments.</summary>
    /// <param name="ownerType">The exact span subtype.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(typeof(Span))]
    [Arguments(typeof(Bold))]
    [Arguments(typeof(Italic))]
    [Arguments(typeof(Underline))]
    public async Task NullPositionAndChildCreateEmptySpan(Type ownerType)
    {
        var owner = (Span)CreateInserted(ownerType, null, null);
        await Assert.That(owner.Parent).IsNull();
        await Assert.That(owner.Inlines.Count).IsEqualTo(0);
    }

    /// <summary>Run and LineBreak accept null positions, and null Run text becomes empty.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task NullLeafArgumentsCreateDetachedEmptyContent()
    {
        var run = new Run(null, null);
        var text = new Run(InsertedText, null);
        var lineBreak = new LineBreak(null);
        await Assert.That(run.Text).IsEqualTo(string.Empty);
        await Assert.That(run.Parent).IsNull();
        await Assert.That(text.Text).IsEqualTo(InsertedText);
        await Assert.That(text.Parent).IsNull();
        await Assert.That(lineBreak.Parent).IsNull();
    }

    /// <summary>Every constructor inserts a new inline between split text while preserving local formatting.</summary>
    /// <param name="inlineType">The inserted inline type.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(typeof(Span))]
    [Arguments(typeof(Bold))]
    [Arguments(typeof(Italic))]
    [Arguments(typeof(Underline))]
    [Arguments(typeof(Run))]
    [Arguments(typeof(LineBreak))]
    public async Task MiddleInsertionPreservesTextOwnershipAndSplitFormatting(Type inlineType)
    {
        const double FontSize = 23;
        const int SplitInlineCount = 3;
        var source = new Run(SourceText) { FontSize = FontSize, FontWeight = FontWeights.Bold, Foreground = Brushes.Red };
        var paragraph = new Paragraph(source);
        var document = new FlowDocument(paragraph);
        var child = new Run(InsertedText);
        var inserted = CreateInserted(inlineType, child, source.ContentStart.GetPositionAtOffset(PrefixText.Length)!);
        await Assert.That(paragraph.Inlines.Count).IsEqualTo(SplitInlineCount);
        await Assert.That(paragraph.Inlines[0]).IsSameReferenceAs(source);
        await Assert.That(paragraph.Inlines[1]).IsSameReferenceAs(inserted);
        await Assert.That(inserted.Parent).IsSameReferenceAs(paragraph);
        await Assert.That(source.Text).IsEqualTo(PrefixText);
        var trailing = (Run)paragraph.Inlines[^1];
        await Assert.That(trailing.Text).IsEqualTo(SuffixText);
        await Assert.That(trailing.FontSize).IsEqualTo(FontSize);
        await Assert.That(trailing.FontWeight).IsEqualTo(FontWeights.Bold);
        await Assert.That(((SolidColorBrush)trailing.Foreground!).Color).IsEqualTo(Colors.Red);
        await Assert.That(source.FontSize).IsEqualTo(FontSize);
        await Assert.That(source.Foreground).IsSameReferenceAs(Brushes.Red);
        await Assert.That(ReadText(document)).IsEqualTo(inlineType == typeof(LineBreak) ? LineBreakDocumentText : InsertedDocumentText);
        if (inserted is not Span span)
        {
            return;
        }

        await Assert.That(span.Inlines[0]).IsSameReferenceAs(child);
        await Assert.That(child.Parent).IsSameReferenceAs(span);
    }

    /// <summary>Insertion at either text boundary preserves the original run as an ordered sibling.</summary>
    /// <param name="atEnd">Whether to insert at the final text boundary.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task RunBoundaryInsertionPreservesOriginalRun(bool atEnd)
    {
        const int FinalCount = 2;
        var source = new Run(PrefixText) { FontStyle = FontStyles.Italic };
        var paragraph = new Paragraph(source);
        var document = new FlowDocument(paragraph);
        var inserted = new Run(InsertedText, atEnd ? source.ContentEnd : source.ContentStart);
        await Assert.That(paragraph.Inlines.Count).IsEqualTo(FinalCount);
        await Assert.That(paragraph.Inlines[atEnd ? 0 : 1]).IsSameReferenceAs(source);
        await Assert.That(paragraph.Inlines[atEnd ? 1 : 0]).IsSameReferenceAs(inserted);
        await Assert.That(source.Text).IsEqualTo(PrefixText);
        await Assert.That(source.FontStyle).IsEqualTo(FontStyles.Italic);
        await Assert.That(ReadText(document)).IsEqualTo(atEnd ? "abXY" : "XYab");
    }

    /// <summary>Constructs only the supported insertion overloads.</summary>
    /// <param name="inlineType">The exact inline type.</param>
    /// <param name="child">The nullable child for span constructors.</param>
    /// <param name="position">The nullable document insertion position.</param>
    /// <returns>The initialized inline.</returns>
    private static Inline CreateInserted(Type inlineType, Inline? child, TextPointer? position) => inlineType switch
    {
        var type when type == typeof(Span) => new Span(child, position),
        var type when type == typeof(Bold) => new Bold(child, position),
        var type when type == typeof(Italic) => new Italic(child, position),
        var type when type == typeof(Underline) => new Underline(child, position),
        var type when type == typeof(Run) => new Run(InsertedText, position),
        var type when type == typeof(LineBreak) => new LineBreak(position),
        _ => throw new ArgumentOutOfRangeException(nameof(inlineType)),
    };

    /// <summary>Reads the test paragraph's text using its public content boundaries.</summary>
    /// <param name="document">The document to read.</param>
    /// <returns>The plain text.</returns>
    private static string ReadText(FlowDocument document)
    {
        var paragraph = (Paragraph)document.Blocks[0];
        return new TextRange(paragraph.ContentStart, paragraph.ContentEnd).Text;
    }
}

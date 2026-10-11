// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Verifies symbol-position edits retain formatting and ownership.</summary>
public sealed class TextPointerEditingTests
{
    /// <summary>Verifies signed deletion clamps at its containing run.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task DeleteTextClampsWithoutCrossingRunBoundaries()
    {
        const int halfRunLength = 2;
        const int runCount = 2;
        var first = new Run("abcd");
        var second = new Run("tail");
        var paragraph = new Paragraph(first);
        paragraph.Inlines.Add(second);
        _ = new FlowDocument(paragraph);
        var middle = first.ContentStart.GetPositionAtOffset(halfRunLength)!;
        var backward = middle.DeleteTextInRun(int.MinValue);
        var forward = first.ContentStart.DeleteTextInRun(int.MaxValue);
        await Assert.That(backward).IsEqualTo(-halfRunLength);
        await Assert.That(forward).IsEqualTo(halfRunLength);
        await Assert.That(first.Text).IsEqualTo(string.Empty);
        await Assert.That(second.Text).IsEqualTo("tail");
        await Assert.That(paragraph.Inlines.Count).IsEqualTo(runCount);
    }

    /// <summary>Verifies element boundaries cannot delete a neighboring run's text.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task DeleteAtElementBoundaryDoesNotEnterRun()
    {
        var run = new Run("abc");
        var document = new FlowDocument(new Paragraph(run));
        var deleted = run.ElementStart.DeleteTextInRun(int.MaxValue);
        await Assert.That(deleted).IsEqualTo(0);
        await Assert.That(run.Text).IsEqualTo("abc");
        await Assert.That(document.Blocks.Count).IsEqualTo(1);
    }

    /// <summary>Verifies insertion changes only the targeted run.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task TextInsertionRetainsNestedOwnersAndFormatting()
    {
        const double fontSize = 19;
        var run = new Run("ab") { FontSize = fontSize };
        var bold = new Bold(run);
        var paragraph = new Paragraph(bold);
        var section = new Section(paragraph);
        _ = new FlowDocument(section);
        run.ContentStart.GetPositionAtOffset(1)!.InsertTextInRun("XY");
        await Assert.That(run.Text).IsEqualTo("aXYb");
        await Assert.That(run.Parent).IsSameReferenceAs(bold);
        await Assert.That(bold.Parent).IsSameReferenceAs(paragraph);
        await Assert.That(paragraph.Parent).IsSameReferenceAs(section);
        await Assert.That(run.FontSize).IsEqualTo(fontSize);
    }

    /// <summary>Verifies a line break splits only its run inside nested spans.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task LineBreakSplitsRunInsideExistingSpan()
    {
        const double fontSize = 21;
        const int splitOffset = 2;
        const int trailingRunIndex = 2;
        const int inlineCount = 3;
        var run = new Run("abcd") { FontSize = fontSize };
        var italic = new Italic(run);
        var bold = new Bold(italic);
        var paragraph = new Paragraph(bold);
        _ = new FlowDocument(paragraph);
        var after = run.ContentStart.GetPositionAtOffset(splitOffset)!.InsertLineBreak();
        var lineBreak = (LineBreak)italic.Inlines[1];
        var trailing = (Run)italic.Inlines[trailingRunIndex];
        await Assert.That(italic.Inlines.Count).IsEqualTo(inlineCount);
        await Assert.That(run.Text).IsEqualTo("ab");
        await Assert.That(trailing.Text).IsEqualTo("cd");
        await Assert.That(trailing.FontSize).IsEqualTo(fontSize);
        await Assert.That(trailing.Parent).IsSameReferenceAs(italic);
        await Assert.That(bold.Inlines[0]).IsSameReferenceAs(italic);
        await Assert.That(after.CompareTo(lineBreak.ElementEnd)).IsEqualTo(0);
    }

    /// <summary>Verifies paragraph splitting retains inline hierarchy and block ownership.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task ParagraphBreakSplitsNestedFormattingInSameSection()
    {
        const double fontSize = 17;
        const int splitOffset = 2;
        var run = new Run("abcd") { FontSize = fontSize };
        var italic = new Italic(run);
        var bold = new Bold(italic);
        var tail = new Run("tail");
        var paragraph = new Paragraph(bold) { TextAlignment = TextAlignment.Right };
        paragraph.Inlines.Add(tail);
        var section = new Section(paragraph);
        var document = new FlowDocument(section);
        var result = run.ContentStart.GetPositionAtOffset(splitOffset)!.InsertParagraphBreak();
        var second = (Paragraph)section.Blocks[1];
        var secondBold = (Bold)second.Inlines[0];
        var secondItalic = (Italic)secondBold.Inlines[0];
        var secondRun = (Run)secondItalic.Inlines[0];
        await Assert.That(document.Blocks[0]).IsSameReferenceAs(section);
        await Assert.That(section.Blocks[0]).IsSameReferenceAs(paragraph);
        await Assert.That(run.Text).IsEqualTo("ab");
        await Assert.That(secondRun.Text).IsEqualTo("cd");
        await Assert.That(secondRun.FontSize).IsEqualTo(fontSize);
        await Assert.That(second.TextAlignment).IsEqualTo(TextAlignment.Right);
        await Assert.That(tail.Parent).IsSameReferenceAs(second);
        await Assert.That(second.Inlines[1]).IsSameReferenceAs(tail);
        await Assert.That(result.Paragraph).IsSameReferenceAs(second);
        await Assert.That(result.IsAtInsertionPosition).IsTrue();
    }

    /// <summary>Verifies hyperlink paragraph splitting fails before mutating content.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task HyperlinkCannotBeSplitAcrossParagraphs()
    {
        const int splitOffset = 2;
        var run = new Run("link");
        var link = new Hyperlink(new Bold(run));
        var paragraph = new Paragraph(link);
        var document = new FlowDocument(paragraph);
        var position = run.ContentStart.GetPositionAtOffset(splitOffset)!;
        await Assert.That(() => position.InsertParagraphBreak()).Throws<InvalidOperationException>();
        await Assert.That(run.Text).IsEqualTo("link");
        await Assert.That(document.Blocks.Count).IsEqualTo(1);
        await Assert.That(paragraph.Inlines[0]).IsSameReferenceAs(link);
    }

    /// <summary>Verifies text insertion supplies the missing legal paragraph and run.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task EmptyDocumentInsertionCreatesLegalStructure()
    {
        FlowDocument document = new();
        document.ContentStart.InsertTextInRun("text");
        var paragraph = (Paragraph)document.Blocks[0];
        var run = (Run)paragraph.Inlines[0];
        await Assert.That(run.Text).IsEqualTo("text");
        await Assert.That(paragraph.Parent).IsSameReferenceAs(document);
        await Assert.That(run.Parent).IsSameReferenceAs(paragraph);
    }

    /// <summary>Verifies text inserted at an inline edge stays outside the existing run.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task TextInsertionAtElementStartRetainsNeighborIdentity()
    {
        var existing = new Run("existing");
        var paragraph = new Paragraph(existing);
        _ = new FlowDocument(paragraph);
        existing.ElementStart.InsertTextInRun("prefix");
        await Assert.That(((Run)paragraph.Inlines[0]).Text).IsEqualTo("prefix");
        await Assert.That(paragraph.Inlines[1]).IsSameReferenceAs(existing);
        await Assert.That(existing.Text).IsEqualTo("existing");
    }

    /// <summary>Verifies null text is rejected without creating content.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task NullTextGuardPrecedesStructuralChanges()
    {
        FlowDocument document = new();
        await Assert.That(() => document.ContentStart.InsertTextInRun(null!)).Throws<ArgumentNullException>();
        await Assert.That(document.Blocks.Count).IsEqualTo(0);
    }

    /// <summary>Verifies an element-interior position normalizes to a legal inline boundary.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task LineBreakInteriorInsertionCreatesSiblingContent()
    {
        LineBreak existing = new();
        var paragraph = new Paragraph(existing);
        _ = new FlowDocument(paragraph);
        existing.ContentStart.InsertTextInRun("text");
        await Assert.That(((Run)paragraph.Inlines[0]).Text).IsEqualTo("text");
        await Assert.That(paragraph.Inlines[1]).IsSameReferenceAs(existing);
    }
}

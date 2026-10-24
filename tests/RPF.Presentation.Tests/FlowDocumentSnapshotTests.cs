// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Verifies retained document text stays current across edits and reactive publication.</summary>
public sealed class FlowDocumentSnapshotTests
{
    /// <summary>The initial run text.</summary>
    private const string OriginalText = "original";

    /// <summary>The replacement run text.</summary>
    private const string ReplacementText = "replacement";

    /// <summary>An unread deferred Run publishes the true typed prior value after a pointer edit.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UnreadRunPointerInsertionPublishesActualTypedPreviousValue()
    {
        const string original = "abc";
        const string inserted = "X";
        var run = new Run(original);
        var document = new FlowDocument(new Paragraph(run));
        var changes = new List<ReactivePropertyChange<object?>>();
        using var observation = run.ObserveChanges(Run.TextProperty).Subscribe(new Observer<ReactivePropertyChange<object?>>(changes.Add));
        run.ContentEnd.InsertTextInRun(inserted);
        await Assert.That(changes.Count).IsEqualTo(1);
        await Assert.That(changes[0].OldValue).IsEqualTo(original);
        await Assert.That(changes[0].NewValue).IsEqualTo(original + inserted);
        await Assert.That(Read(document)).IsEqualTo($"{original}{inserted}\r\n");
    }

    /// <summary>Typed pointer edits retain either the real cached value or the unread aggregate of an interrupted split.</summary>
    /// <param name="cached">Whether the effective aggregate was cached before child editing.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task RetainedSplitPointerInsertionPreservesActualTypedPreviousValue(bool cached)
    {
        const string original = "abcd";
        const double paragraphFont = 40;
        const int selectionEnd = 3;
        var run = new TextBlockFontEarlyFailureEditTests.FontRun { Text = original };
        var document = new FlowDocument(new Paragraph(run) { FontSize = paragraphFont });
        if (cached)
        {
            _ = run.Text;
        }

        TextBlockFontEarlyFailureEditTests.FontRun? child = null;
        TextBlockFontEarlyFailureEditTests.FontRun.Record.Value = (owner, args) =>
        {
            if (ReferenceEquals(owner, run) || args.Property != TextElement.FontSizeProperty)
            {
                return;
            }

            child = owner;
            throw new InvalidOperationException("initial font");
        };
        try
        {
            await Assert.That(() => new Bold(run.ContentStart.GetPositionAtOffset(1)!, run.ContentStart.GetPositionAtOffset(selectionEnd)!))
                .Throws<InvalidOperationException>();
        }
        finally
        {
            TextBlockFontEarlyFailureEditTests.FontRun.Record.Value = null;
        }

        ArgumentNullException.ThrowIfNull(child);
        var childChanges = new List<ReactivePropertyChange<object?>>();
        using var childObservation = child.ObserveChanges(Run.TextProperty).Subscribe(new Observer<ReactivePropertyChange<object?>>(childChanges.Add));
        child.ContentStart.InsertTextInRun("!");
        var changes = new List<ReactivePropertyChange<object?>>();
        using var observation = run.ObserveChanges(Run.TextProperty).Subscribe(new Observer<ReactivePropertyChange<object?>>(changes.Add));
        run.ContentStart.InsertTextInRun("?");
        await Assert.That(childChanges.Count).IsEqualTo(1);
        await Assert.That(childChanges[0].OldValue).IsEqualTo(string.Empty);
        await Assert.That(childChanges[0].NewValue).IsEqualTo("!bcd");
        await Assert.That(changes.Count).IsEqualTo(1);
        await Assert.That(changes[0].OldValue).IsEqualTo(cached ? original : "a!bcd");
        await Assert.That(changes[0].NewValue).IsEqualTo("?a!bcd");
        await Assert.That(Read(document)).IsEqualTo("?a!bcd\r\n");
    }

    /// <summary>Unchanged full-range reads reuse the document's text storage.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FullRangeReadsReuseSnapshotUntilContentChanges()
    {
        var run = new Run(OriginalText);
        var document = new FlowDocument(new Paragraph(run));
        var first = Read(document);
        var repeated = Read(document);
        run.Text = ReplacementText;
        var replaced = Read(document);
        var repeatedReplacement = Read(document);
        await Assert.That(first).IsEqualTo($"{OriginalText}\r\n");
        await Assert.That(ReferenceEquals(first, repeated)).IsTrue();
        await Assert.That(replaced).IsEqualTo($"{ReplacementText}\r\n");
        await Assert.That(ReferenceEquals(first, replaced)).IsFalse();
        await Assert.That(ReferenceEquals(replaced, repeatedReplacement)).IsTrue();
    }

    /// <summary>Every supported run assignment publishes current document text.</summary>
    /// <param name="assignment">The dependency property assignment path.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("Text")]
    [Arguments("SetValue")]
    [Arguments("SetCurrentValue")]
    [Arguments("ClearValue")]
    public async Task RunObserversReadCommittedDocumentText(string assignment)
    {
        var run = new Run(OriginalText);
        var document = new FlowDocument(new Paragraph(run));
        var warmed = Read(document);
        string? observed = null;
        using var observation = run.ObserveChanges(Run.TextProperty).Subscribe(new Observer<ReactivePropertyChange<object?>>(_ => observed = Read(document)));
        if (assignment == "Text")
        {
            run.Text = ReplacementText;
        }
        else if (assignment == "SetValue")
        {
            run.SetValue(Run.TextProperty, ReplacementText);
        }
        else if (assignment == "SetCurrentValue")
        {
            run.SetCurrentValue(Run.TextProperty, ReplacementText);
        }
        else
        {
            run.ClearValue(Run.TextProperty);
        }

        var expected = assignment == "ClearValue" ? "\r\n" : $"{ReplacementText}\r\n";
        await Assert.That(warmed).IsEqualTo($"{OriginalText}\r\n");
        await Assert.That(observed).IsEqualTo(expected);
        await Assert.That(Read(document)).IsEqualTo(expected);
    }

    /// <summary>Nested mutations are visible before a formatting batch publishes its revision.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BatchedFormattingObserverReadsNestedTextMutation()
    {
        var run = new Run(OriginalText);
        var document = new FlowDocument(new Paragraph(run));
        var warmed = Read(document);
        var revision = document.Revision;
        long observedRevision = -1;
        string? before = null;
        string? after = null;
        using var observation = run.ObserveChanges(TextElement.FontWeightProperty).Subscribe(new Observer<ReactivePropertyChange<object?>>(_ =>
        {
            before = Read(document);
            run.Text = "nested";
            after = Read(document);
            observedRevision = document.Revision;
        }));
        new TextRange(document.ContentStart, run.ContentEnd).ApplyPropertyValue(TextElement.FontWeightProperty, FontWeights.Bold);
        await Assert.That(warmed).IsEqualTo($"{OriginalText}\r\n");
        await Assert.That(before).IsEqualTo($"{OriginalText}\r\n");
        await Assert.That(after).IsEqualTo("nested\r\n");
        await Assert.That(observedRevision).IsEqualTo(revision);
        await Assert.That(document.Revision).IsEqualTo(revision + 1);
        await Assert.That(Read(document)).IsEqualTo("nested\r\n");
    }

    /// <summary>A throwing observer cannot leave text storage at the previous committed value.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ThrowingObserverLeavesCommittedTextReadable()
    {
        var run = new Run(OriginalText);
        var document = new FlowDocument(new Paragraph(run));
        var warmed = Read(document);
        using var observation = run.ObserveChanges(Run.TextProperty).Subscribe(new Observer<ReactivePropertyChange<object?>>(static _ => throw new InvalidOperationException("observer")));
        await Assert.That(() => run.Text = "committed").Throws<InvalidOperationException>();
        var committed = Read(document);
        await Assert.That(warmed).IsEqualTo($"{OriginalText}\r\n");
        await Assert.That(committed).IsEqualTo("committed\r\n");
        await Assert.That(ReferenceEquals(committed, Read(document))).IsTrue();
    }

    /// <summary>A run moved during publication invalidates both documents independently.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ObserverMovesRunBetweenDocumentsWithoutRetainingEitherSnapshot()
    {
        var run = new Run(OriginalText);
        var sourceParagraph = new Paragraph(run);
        var targetParagraph = new Paragraph(new Run("target"));
        var source = new FlowDocument(sourceParagraph);
        var target = new FlowDocument(targetParagraph);
        var sourceBefore = Read(source);
        var targetBefore = Read(target);
        using var observation = run.ObserveChanges(Run.TextProperty).Subscribe(new Observer<ReactivePropertyChange<object?>>(change =>
        {
            _ = change;
            _ = sourceParagraph.Inlines.Remove(run);
            targetParagraph.Inlines.Add(run);
        }));
        run.Text = "moved";
        var sourceAfter = Read(source);
        var targetAfter = Read(target);
        await Assert.That(sourceBefore).IsEqualTo($"{OriginalText}\r\n");
        await Assert.That(targetBefore).IsEqualTo("target\r\n");
        await Assert.That(sourceAfter).IsEqualTo("\r\n");
        await Assert.That(targetAfter).IsEqualTo("targetmoved\r\n");
        await Assert.That(ReferenceEquals(sourceAfter, Read(source))).IsTrue();
        await Assert.That(ReferenceEquals(targetAfter, Read(target))).IsTrue();
    }

    /// <summary>Nested inline and block collection changes refresh text and end offsets.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NestedCollectionsRefreshDocumentTextAndEndPointers()
    {
        var span = new Span(new Run("one"));
        var paragraph = new Paragraph(span);
        var section = new Section(paragraph);
        var document = new FlowDocument(section);
        var original = Read(document);
        span.Inlines[0] = new Run("two");
        var replacedInline = Read(document);
        span.Inlines.Clear();
        var clearedInline = Read(document);
        section.Blocks[0] = new Paragraph(new Run("three"));
        var replacedBlock = Read(document);
        section.Blocks.RemoveAt(0);
        var removedBlock = Read(document);
        document.Blocks.Add(new Paragraph(new Run("four")));
        var addedBlock = Read(document);
        document.Blocks.Clear();
        var clearedBlocks = Read(document);
        await Assert.That(original).IsEqualTo("one\r\n");
        await Assert.That(replacedInline).IsEqualTo("two\r\n");
        await Assert.That(clearedInline).IsEqualTo("\r\n");
        await Assert.That(replacedBlock).IsEqualTo("three\r\n");
        await Assert.That(removedBlock).IsEqualTo(string.Empty);
        await Assert.That(addedBlock).IsEqualTo("four\r\n");
        await Assert.That(clearedBlocks).IsEqualTo(string.Empty);
        await Assert.That(document.ContentStart.GetOffsetToPosition(document.ContentEnd)).IsEqualTo(0);
    }

    /// <summary>Reads the entire document through its public text range.</summary>
    /// <param name="document">The document to read.</param>
    /// <returns>The full document text.</returns>
    private static string Read(FlowDocument document) => new TextRange(document.ContentStart, document.ContentEnd).Text;
}

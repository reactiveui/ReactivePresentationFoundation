// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls;
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Verifies structural symbols and public pointer navigation.</summary>
public sealed class TextPointerSymbolTests
{
    /// <summary>Verifies empty documents contribute no root tags.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task EmptyDocumentHasNoSymbols()
    {
        FlowDocument document = new();
        await Assert.That(document.ContentStart.GetOffsetToPosition(document.ContentEnd)).IsEqualTo(0);
        await Assert.That(document.ContentStart.GetPointerContext(LogicalDirection.Forward)).IsEqualTo(TextPointerContext.None);
        await Assert.That(document.ContentEnd.GetNextContextPosition(LogicalDirection.Backward)).IsNull();
        await Assert.That(document.ContentStart.GetPositionAtOffset(int.MaxValue)).IsNull();
        await Assert.That(document.ContentEnd.GetPositionAtOffset(int.MinValue)).IsNull();
        await Assert.That(ReferenceEquals(ContentPosition.Missing, ContentPosition.Missing)).IsTrue();
        await Assert.That(typeof(TextPointer).BaseType).IsEqualTo(typeof(ContentPosition));
    }

    /// <summary>Verifies each element contributes two tags and UTF-16 text contributes individual symbols.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task TagsAndEmbeddedObjectsContributeSymbols()
    {
        const int expectedSymbols = 14;
        const int elementTagCount = 2;
        const int embeddedElementSymbolCount = 3;
        Run run = new("a😀");
        Span empty = new();
        LineBreak lineBreak = new();
        Border child = new();
        InlineUIContainer container = new(child);
        Paragraph paragraph = new(run);
        paragraph.Inlines.Add(empty);
        paragraph.Inlines.Add(lineBreak);
        paragraph.Inlines.Add(container);
        FlowDocument document = new(paragraph);
        await Assert.That(document.ContentStart.GetOffsetToPosition(document.ContentEnd)).IsEqualTo(expectedSymbols);
        await Assert.That(empty.ElementStart.GetOffsetToPosition(empty.ElementEnd)).IsEqualTo(elementTagCount);
        await Assert.That(lineBreak.ElementStart.GetOffsetToPosition(lineBreak.ElementEnd)).IsEqualTo(elementTagCount);
        await Assert.That(lineBreak.ContentStart.GetTextInRun(LogicalDirection.Forward)).IsEqualTo(string.Empty);
        await Assert.That(container.ElementStart.GetOffsetToPosition(container.ElementEnd)).IsEqualTo(embeddedElementSymbolCount);
        await Assert.That(container.ContentStart.GetPointerContext(LogicalDirection.Forward)).IsEqualTo(TextPointerContext.EmbeddedElement);
        await Assert.That(container.ContentStart.GetAdjacentElement(LogicalDirection.Forward)).IsEqualTo(child);
        await Assert.That(run.ContentStart.Parent).IsEqualTo(run);
        await Assert.That(run.ContentStart.Paragraph).IsEqualTo(paragraph);
    }

    /// <summary>Keeps the container and child distinct across a rebuilt symbol snapshot.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReplacingAnEmbeddedChildKeepsTheContainerAtTheBoundary()
    {
        var child = new Border();
        var container = new InlineUIContainer(child);
        _ = new FlowDocument(new Paragraph(container));
        var start = container.ContentStart;
        var before = start.GetAdjacentElement(LogicalDirection.Forward);
        var replacement = new Border();
        container.Child = replacement;

        await Assert.That(before).IsSameReferenceAs(child);
        await Assert.That(start.Parent).IsSameReferenceAs(container);
        await Assert.That(start.GetAdjacentElement(LogicalDirection.Forward)).IsSameReferenceAs(replacement);
        await Assert.That(container.ContentEnd.GetAdjacentElement(LogicalDirection.Backward)).IsSameReferenceAs(replacement);
    }

    /// <summary>Verifies boundary gravity and context traversal through an entire text run.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task ContextTraversalPreservesGravityAndSkipsRunText()
    {
        Run run = new("abc");
        FlowDocument document = new(new Paragraph(run));
        var start = run.ContentStart.GetPositionAtOffset(0, LogicalDirection.Backward)!;
        var end = start.GetNextContextPosition(LogicalDirection.Forward)!;
        await Assert.That(document.ContentStart.LogicalDirection).IsEqualTo(LogicalDirection.Backward);
        await Assert.That(document.ContentEnd.LogicalDirection).IsEqualTo(LogicalDirection.Forward);
        await Assert.That(run.ContentStart.LogicalDirection).IsEqualTo(LogicalDirection.Backward);
        await Assert.That(run.ContentEnd.LogicalDirection).IsEqualTo(LogicalDirection.Forward);
        await Assert.That(run.ElementStart.LogicalDirection).IsEqualTo(LogicalDirection.Forward);
        await Assert.That(run.ElementEnd.LogicalDirection).IsEqualTo(LogicalDirection.Backward);
        await Assert.That(start.GetPointerContext(LogicalDirection.Forward)).IsEqualTo(TextPointerContext.Text);
        await Assert.That(start.GetOffsetToPosition(end)).IsEqualTo("abc".Length);
        await Assert.That(end.CompareTo(run.ContentEnd)).IsEqualTo(0);
        await Assert.That(end.LogicalDirection).IsEqualTo(LogicalDirection.Backward);
        await Assert.That(end.GetNextContextPosition(LogicalDirection.Backward)!.CompareTo(start)).IsEqualTo(0);
        await Assert.That(end.GetTextInRun(LogicalDirection.Backward)).IsEqualTo("abc");
    }
}

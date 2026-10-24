// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Checks WPF hyperlink nesting validation and its observable failure order.</summary>
public sealed partial class TextBlockHyperlinkInsertionTests
{
    /// <summary>The append mutation name.</summary>
    private const string AddOperation = nameof(InlineCollection.Add);

    /// <summary>The indexed insertion mutation name.</summary>
    private const string InsertOperation = nameof(InlineCollection.Insert);

    /// <summary>The indexed replacement mutation name.</summary>
    private const string ReplaceOperation = "Replace";

    /// <summary>Invalid insertion inside an existing hyperlink fails before splitting its text.</summary>
    /// <param name="nestedSpan">Whether the text belongs to a span within the existing hyperlink.</param>
    /// <param name="atMiddle">Whether to use the middle of a run instead of the content boundary.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(false, true)]
    [Arguments(true, false)]
    [Arguments(true, true)]
    public async Task InvalidPositionLeavesExistingGraphAndPointersUntouched(bool nestedSpan, bool atMiddle)
    {
        var source = new Run(SourceText) { FontWeight = FontWeights.Bold };
        var span = nestedSpan ? new Span(source) : null;
        var existing = new Hyperlink(span ?? (Inline)source);
        var paragraph = new Paragraph(existing);
        var document = new FlowDocument(paragraph);
        var position = atMiddle ? source.ContentStart.GetPositionAtOffset(PrefixText.Length)! : existing.ContentStart;
        var trailing = source.ContentEnd.GetPositionAtOffset(-SelectedText.Length)!;
        var oldOffset = document.ContentStart.GetOffsetToPosition(trailing);
        var child = new Run(InsertedText);
        var changes = 0;
        document.Changed += (_, _) => changes++;
        await Assert.That(() => new Hyperlink(child, position)).Throws<InvalidOperationException>();
        await Assert.That(changes).IsEqualTo(0);
        await Assert.That(paragraph.Inlines.Count).IsEqualTo(1);
        await Assert.That(paragraph.Inlines[0]).IsSameReferenceAs(existing);
        await Assert.That(existing.Inlines.Count).IsEqualTo(1);
        await Assert.That(existing.Inlines[0]).IsSameReferenceAs(nestedSpan ? span : (Inline)source);
        await Assert.That(source.Parent).IsSameReferenceAs(nestedSpan ? span : (DependencyObject)existing);
        await Assert.That(source.Text).IsEqualTo(SourceText);
        await Assert.That(source.FontWeight).IsEqualTo(FontWeights.Bold);
        await Assert.That(child.Parent).IsNull();
        await Assert.That(trailing.Parent).IsSameReferenceAs(source);
        await Assert.That(document.ContentStart.GetOffsetToPosition(trailing)).IsEqualTo(oldOffset);
        await Assert.That(trailing.GetTextInRun(LogicalDirection.Forward)).IsEqualTo(SelectedText);
        await Assert.That(ReadText(paragraph)).IsEqualTo(SourceText);
    }

    /// <summary>Constructor child validation occurs after a legal wrapper insertion.</summary>
    /// <param name="subtree">Whether the invalid child contains the inner hyperlink through a span.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task InvalidChildCanLeaveAttachedEmptyWrapper(bool subtree)
    {
        const int FinalCount = 3;
        var source = new Run(SourceText);
        var paragraph = new Paragraph(source);
        _ = new FlowDocument(paragraph);
        var inner = new Hyperlink(new Run(InsertedText));
        Inline child = subtree ? new Span(inner) : inner;
        await Assert.That(() => new Hyperlink(child, source.ContentStart.GetPositionAtOffset(PrefixText.Length)!))
            .Throws<InvalidOperationException>();
        await Assert.That(paragraph.Inlines.Count).IsEqualTo(FinalCount);
        await Assert.That(paragraph.Inlines[1]).IsTypeOf<Hyperlink>();
        var wrapper = (Hyperlink)paragraph.Inlines[1];
        await Assert.That(wrapper.Parent).IsSameReferenceAs(paragraph);
        await Assert.That(wrapper.Inlines.Count).IsEqualTo(0);
        await Assert.That(source.Text).IsEqualTo(PrefixText);
        await Assert.That(((Run)paragraph.Inlines[^1]).Text).IsEqualTo(SuffixText);
        await Assert.That(child.Parent).IsNull();
        await Assert.That(inner.Parent).IsSameReferenceAs(subtree ? child : null);
        await Assert.That(ReadText(paragraph)).IsEqualTo(SourceText);
    }

    /// <summary>Detached constructors also reject hyperlink descendants without stealing their children.</summary>
    /// <param name="subtree">Whether the child contains the inner hyperlink through a span.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task DetachedConstructorRejectsNestedHyperlink(bool subtree)
    {
        var inner = new Hyperlink(new Run(InsertedText));
        Inline child = subtree ? new Span(inner) : inner;
        await Assert.That(() => new Hyperlink(child)).Throws<InvalidOperationException>();
        await Assert.That(child.Parent).IsNull();
        await Assert.That(inner.Parent).IsSameReferenceAs(subtree ? child : null);
        await Assert.That(inner.Inlines.Count).IsEqualTo(1);
    }

    /// <summary>Collection append, insert and replacement reject illegal descendants before mutation.</summary>
    /// <param name="operation">The public collection operation.</param>
    /// <param name="nestedOwner">Whether the target collection is below an ordinary span.</param>
    /// <param name="subtree">Whether the candidate contains the hyperlink through a span.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(AddOperation, false, false)]
    [Arguments(AddOperation, false, true)]
    [Arguments(AddOperation, true, false)]
    [Arguments(AddOperation, true, true)]
    [Arguments(InsertOperation, false, false)]
    [Arguments(InsertOperation, false, true)]
    [Arguments(InsertOperation, true, false)]
    [Arguments(InsertOperation, true, true)]
    [Arguments(ReplaceOperation, false, false)]
    [Arguments(ReplaceOperation, false, true)]
    [Arguments(ReplaceOperation, true, false)]
    [Arguments(ReplaceOperation, true, true)]
    public async Task CollectionRejectsHyperlinkSubtreeWithoutChangingContent(string operation, bool nestedOwner, bool subtree)
    {
        var original = new Run(SourceText);
        var span = nestedOwner ? new Span(original) : null;
        var outer = new Hyperlink(span ?? (Inline)original);
        var collection = span?.Inlines ?? outer.Inlines;
        var inner = new Hyperlink(new Run(InsertedText));
        Inline candidate = subtree ? new Span(inner) : inner;
        await Assert.That(() => MutateCollection(collection, candidate, operation)).Throws<InvalidOperationException>();
        await Assert.That(collection.Count).IsEqualTo(1);
        await Assert.That(collection[0]).IsSameReferenceAs(original);
        await Assert.That(candidate.Parent).IsNull();
        await Assert.That(inner.Parent).IsSameReferenceAs(subtree ? candidate : null);
        await Assert.That(original.Text).IsEqualTo(SourceText);
    }

    /// <summary>Sibling hyperlinks remain valid inside a regular span.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task OrdinarySpanAcceptsSiblingHyperlinksAndValidLinkContent()
    {
        const int FinalCount = 2;
        var first = new Hyperlink(new Bold(new Run(PrefixText)));
        var container = new Span(first);
        var paragraph = new Paragraph(container);
        _ = new FlowDocument(paragraph);
        var second = new Hyperlink(new Span(new Run(SuffixText)), first.ElementEnd);
        await Assert.That(container.Inlines.Count).IsEqualTo(FinalCount);
        await Assert.That(container.Inlines[0]).IsSameReferenceAs(first);
        await Assert.That(container.Inlines[1]).IsSameReferenceAs(second);
        await Assert.That(second.Parent).IsSameReferenceAs(container);
        await Assert.That(second.Inlines[0]).IsTypeOf<Span>();
        await Assert.That(ReadText(paragraph)).IsEqualTo(SourceText);
    }

    /// <summary>Applies a single public mutation to the target collection.</summary>
    /// <param name="collection">The target collection.</param>
    /// <param name="child">The invalid candidate subtree.</param>
    /// <param name="operation">The mutation name.</param>
    private static void MutateCollection(InlineCollection collection, Inline child, string operation)
    {
        if (operation == AddOperation)
        {
            collection.Add(child);
            return;
        }

        if (operation == InsertOperation)
        {
            collection.Insert(0, child);
            return;
        }

        if (operation == ReplaceOperation)
        {
            collection[0] = child;
            return;
        }

        throw new ArgumentOutOfRangeException(nameof(operation));
    }
}

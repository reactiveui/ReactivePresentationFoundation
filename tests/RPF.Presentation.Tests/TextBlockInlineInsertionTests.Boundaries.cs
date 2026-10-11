// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Checks symbol boundaries that share a plain text offset but have different owners.</summary>
public sealed partial class TextBlockInlineInsertionTests
{
    /// <summary>Insertion into an empty Run replaces its implicit formatting container.</summary>
    /// <param name="direction">The pointer gravity.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(LogicalDirection.Backward)]
    [Arguments(LogicalDirection.Forward)]
    public async Task EmptyRunInsertionReplacesImplicitRun(LogicalDirection direction)
    {
        var empty = new Run();
        var paragraph = new Paragraph(empty);
        var document = new FlowDocument(paragraph);
        var inserted = new Run(InsertedText, empty.ContentStart.GetPositionAtOffset(0, direction)!);
        await Assert.That(paragraph.Inlines.Count).IsEqualTo(1);
        await Assert.That(paragraph.Inlines[0]).IsSameReferenceAs(inserted);
        await Assert.That(inserted.Parent).IsSameReferenceAs(paragraph);
        await Assert.That(empty.Parent).IsNull();
        await Assert.That(ReadText(document)).IsEqualTo(InsertedText);
    }

    /// <summary>Span content boundaries insert children while element boundaries insert siblings.</summary>
    /// <param name="edge">The public span boundary.</param>
    /// <param name="direction">The pointer's gravity, which must not change its symbol location.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(nameof(Span.ContentStart), LogicalDirection.Backward)]
    [Arguments(nameof(Span.ContentStart), LogicalDirection.Forward)]
    [Arguments(nameof(Span.ContentEnd), LogicalDirection.Backward)]
    [Arguments(nameof(Span.ContentEnd), LogicalDirection.Forward)]
    [Arguments(nameof(Span.ElementStart), LogicalDirection.Backward)]
    [Arguments(nameof(Span.ElementStart), LogicalDirection.Forward)]
    [Arguments(nameof(Span.ElementEnd), LogicalDirection.Backward)]
    [Arguments(nameof(Span.ElementEnd), LogicalDirection.Forward)]
    public async Task SpanEdgesRetainSymbolDistinctInsertionOwners(string edge, LogicalDirection direction)
    {
        const int FinalCount = 2;
        var child = new Run(PrefixText);
        var span = new Span(child);
        var paragraph = new Paragraph(span);
        var document = new FlowDocument(paragraph);
        var position = SpanEdge(span, edge).GetPositionAtOffset(0, direction)!;
        var inserted = new Run(InsertedText, position);
        var inside = edge is nameof(Span.ContentStart) or nameof(Span.ContentEnd);
        var atStart = edge is nameof(Span.ContentStart) or nameof(Span.ElementStart);
        var collection = inside ? span.Inlines : paragraph.Inlines;
        await Assert.That(inserted.Parent).IsSameReferenceAs(inside ? span : (DependencyObject)paragraph);
        await Assert.That(collection.Count).IsEqualTo(FinalCount);
        await Assert.That(collection[atStart ? 0 : 1]).IsSameReferenceAs(inserted);
        await Assert.That(collection[atStart ? 1 : 0]).IsSameReferenceAs(inside ? child : (Inline)span);
        await Assert.That(ReadText(document)).IsEqualTo(atStart ? "XYab" : "abXY");
    }

    /// <summary>Empty spans retain their element tags when their content gap receives a child.</summary>
    /// <param name="atEnd">Whether to use the empty span's content end.</param>
    /// <param name="direction">The insertion pointer gravity.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(false, LogicalDirection.Backward)]
    [Arguments(false, LogicalDirection.Forward)]
    [Arguments(true, LogicalDirection.Backward)]
    [Arguments(true, LogicalDirection.Forward)]
    public async Task EmptySpanContentInsertionRetainsAdjacentEmptySibling(bool atEnd, LogicalDirection direction)
    {
        const int SpanCount = 2;
        var target = new Span();
        var adjacent = new Span();
        var paragraph = new Paragraph(target);
        paragraph.Inlines.Add(adjacent);
        var document = new FlowDocument(paragraph);
        var position = (atEnd ? target.ContentEnd : target.ContentStart).GetPositionAtOffset(0, direction)!;
        var inserted = new Run(InsertedText, position);
        await Assert.That(inserted.Parent).IsSameReferenceAs(target);
        await Assert.That(target.Inlines.Count).IsEqualTo(1);
        await Assert.That(target.Inlines[0]).IsSameReferenceAs(inserted);
        await Assert.That(adjacent.Inlines.Count).IsEqualTo(0);
        await Assert.That(paragraph.Inlines.Count).IsEqualTo(SpanCount);
        await Assert.That(paragraph.Inlines[1]).IsSameReferenceAs(adjacent);
        await Assert.That(ReadText(document)).IsEqualTo(InsertedText);
    }

    /// <summary>The shared gap between adjacent span elements remains a paragraph insertion point.</summary>
    /// <param name="direction">The insertion pointer gravity.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(LogicalDirection.Backward)]
    [Arguments(LogicalDirection.Forward)]
    public async Task AdjacentSpanGapInsertsSiblingWithEitherGravity(LogicalDirection direction)
    {
        const int FinalCount = 3;
        var first = new Span(new Run("a"));
        var second = new Span(new Run("b"));
        var paragraph = new Paragraph(first);
        paragraph.Inlines.Add(second);
        var document = new FlowDocument(paragraph);
        await Assert.That(first.ElementEnd.CompareTo(second.ElementStart)).IsEqualTo(0);
        var inserted = new LineBreak(first.ElementEnd.GetPositionAtOffset(0, direction)!);
        await Assert.That(paragraph.Inlines.Count).IsEqualTo(FinalCount);
        await Assert.That(paragraph.Inlines[1]).IsSameReferenceAs(inserted);
        await Assert.That(inserted.Parent).IsSameReferenceAs(paragraph);
        await Assert.That(first.Inlines.Count).IsEqualTo(1);
        await Assert.That(second.Inlines.Count).IsEqualTo(1);
        await Assert.That(ReadText(document)).IsEqualTo("a\r\nb");
    }

    /// <summary>The existing visual insertion constructor also honors an empty span's content boundary.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task InlineUiConstructorUsesSymbolOwnerForEmptySpan()
    {
        var span = new Span();
        var paragraph = new Paragraph(new Run("a"));
        paragraph.Inlines.Add(span);
        paragraph.Inlines.Add(new Run("b"));
        var document = new FlowDocument(paragraph);
        var child = new Border();
        var inserted = new InlineUIContainer(child, span.ContentStart);
        await Assert.That(inserted.Parent).IsSameReferenceAs(span);
        await Assert.That(span.Inlines[0]).IsSameReferenceAs(inserted);
        await Assert.That(inserted.Child).IsSameReferenceAs(child);
        await Assert.That(child.Parent).IsSameReferenceAs(inserted);
        await Assert.That(inserted.ContentStart.GetAdjacentElement(LogicalDirection.Forward)).IsSameReferenceAs(child);
        await Assert.That(inserted.ElementStart.IsInSameDocument(document.ContentStart)).IsTrue();
        await Assert.That(new TextRange(document.ContentStart, inserted.ElementStart).Text).IsEqualTo("a");
        await Assert.That(new TextRange(inserted.ElementEnd, paragraph.ContentEnd).Text).IsEqualTo("b");
    }

    /// <summary>Retrieves a named public boundary without converting to a text offset.</summary>
    /// <param name="span">The containing span.</param>
    /// <param name="edge">The boundary property name.</param>
    /// <returns>The exact symbol boundary.</returns>
    private static TextPointer SpanEdge(Span span, string edge) => edge switch
    {
        nameof(Span.ContentStart) => span.ContentStart,
        nameof(Span.ContentEnd) => span.ContentEnd,
        nameof(Span.ElementStart) => span.ElementStart,
        nameof(Span.ElementEnd) => span.ElementEnd,
        _ => throw new ArgumentOutOfRangeException(nameof(edge)),
    };
}

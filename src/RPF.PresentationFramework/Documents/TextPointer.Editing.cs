// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls;

namespace System.Windows.Documents;

/// <summary>Provides edits at symbol positions while retaining the flow tree.</summary>
public partial class TextPointer
{
    /// <summary>Deletes adjacent text within the containing run.</summary>
    /// <param name="count">The signed number of UTF-16 characters to delete.</param>
    /// <returns>The signed number of characters actually deleted.</returns>
    public int DeleteTextInRun(int count)
    {
        Container.VerifyAccess();
        if (Parent is not Run run || count == 0)
        {
            return 0;
        }

        var offset = Math.Clamp(SymbolOffset - run.ContentStart.SymbolOffset, 0, run.PhysicalText.Length);
        var deleted = count > 0 ? Math.Min(count, run.PhysicalText.Length - offset) : Math.Max(count, -offset);
        if (deleted != 0)
        {
            run.ReplaceTextRange(deleted > 0 ? offset : offset + deleted, Math.Abs(deleted), string.Empty);
        }

        return deleted;
    }

    /// <summary>Inserts text, creating a legal text scope when needed.</summary>
    /// <param name="textData">The text to insert.</param>
    public void InsertTextInRun(string textData)
    {
        ArgumentNullException.ThrowIfNull(textData);
        Container.VerifyAccess();
        if (Container.Document is null && Container.GetSnapshot().GetParent(0) is TextBlock host)
        {
            InsertTextInBlock(host, textData);
            return;
        }

        if (Container.Document is null && Parent is Run detachedRun)
        {
            var detachedOffset = Math.Clamp(SymbolOffset - detachedRun.ContentStart.SymbolOffset, 0, detachedRun.PhysicalText.Length);
            detachedRun.ReplaceTextRange(detachedOffset, 0, textData);
            return;
        }

        Document.BeginChange();
        try
        {
            if (Parent is Run run)
            {
                var offset = Math.Clamp(SymbolOffset - run.ContentStart.SymbolOffset, 0, run.PhysicalText.Length);
                run.ReplaceTextRange(offset, 0, textData);
                return;
            }

            var boundary = GetEditingBoundary();
            boundary.Inlines.Insert(boundary.Index, new Run(textData));
        }
        finally
        {
            Document.EndChange();
        }
    }

    /// <summary>Splits the containing run and inserts a line break.</summary>
    /// <returns>The symbol position immediately after the inserted line break.</returns>
    public TextPointer InsertLineBreak()
    {
        if (Container.TextBlock is { } host)
        {
            Container.VerifyAccess();
            return InsertLineBreakInBlock(host);
        }

        Document.VerifyAccess();
        Document.BeginChange();
        try
        {
            var boundary = GetEditingBoundary();
            LineBreak lineBreak = new();
            boundary.Inlines.Insert(boundary.Index, lineBreak);
            return CreateSymbol(Document, lineBreak.ElementEnd.SymbolOffset);
        }
        finally
        {
            Document.EndChange();
        }
    }

    /// <summary>Splits inline ancestors and the containing paragraph.</summary>
    /// <returns>An insertion position at the beginning of the second paragraph.</returns>
    public TextPointer InsertParagraphBreak()
    {
        if (Container.TextBlock is { } host)
        {
            throw new InvalidOperationException($"Cannot insert elements of type 'Paragraph' into this '{host.GetType()}'.");
        }

        Document.VerifyAccess();
        VerifySplittableAncestors();
        Runtime.ExceptionServices.ExceptionDispatchInfo? failure = null;
        Document.BeginChange();
        try
        {
            if (Paragraph is null)
            {
                var created = CreateEditingParagraph();
                return created.ContentStart.GetInsertionPosition(LogicalDirection.Forward);
            }

            var boundary = GetEditingBoundary();
            while (boundary.Owner is Span span)
            {
                boundary = SplitEditingSpan(span, boundary.Index);
            }

            var paragraph = (Paragraph)boundary.Owner;
            var second = SplitEditingParagraph(paragraph, boundary.Index);
            return second.ContentStart.GetInsertionPosition(LogicalDirection.Forward);
        }
        catch (Exception exception)
        {
            failure = Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
            throw;
        }
        finally
        {
            try
            {
                Document.EndChange();
            }
            catch (Exception) when (failure is not null)
            {
                failure.Throw();
            }
        }
    }

    /// <summary>Divides a formatting span while moving its existing trailing children.</summary>
    /// <param name="span">The span to split.</param>
    /// <param name="index">The first trailing child.</param>
    /// <returns>The boundary in the parent collection.</returns>
    private static EditingBoundary SplitEditingSpan(Span span, int index)
    {
        var owner = span.Parent as TextElement ?? throw new InvalidOperationException("The span has no owner.");
        var collection = GetEditingInlines(owner);
        var second = (Span)Activator.CreateInstance(span.GetType())!;
        span.CopyLocalEditingValuesTo(second);
        var splitIndex = collection.InsertSplitSpan(span, second, index);
        return new(owner, collection, splitIndex);
    }

    /// <summary>Divides a paragraph within its existing block owner.</summary>
    /// <param name="paragraph">The paragraph to split.</param>
    /// <param name="index">The first trailing inline.</param>
    /// <returns>The second paragraph.</returns>
    private static Paragraph SplitEditingParagraph(Paragraph paragraph, int index)
    {
        var blocks = paragraph.Parent switch
        {
            FlowDocument document => document.Blocks,
            Section section => section.Blocks,
            _ => throw new InvalidOperationException("The paragraph has no block owner."),
        };
        Paragraph second = new();
        paragraph.CopyLocalEditingValuesTo(second);

        blocks.InsertSplitShell(blocks.IndexOf(paragraph) + 1, second, paragraph.Inlines, index, second.Inlines);
        return second;
    }

    /// <summary>Gets the inline children of a supported owner.</summary>
    /// <param name="owner">The inline owner.</param>
    /// <returns>The owner's collection.</returns>
    private static InlineCollection GetEditingInlines(TextElement owner) => owner switch
    {
        Paragraph paragraph => paragraph.Inlines,
        Span span => span.Inlines,
        _ => throw new InvalidOperationException("The element cannot contain inline content."),
    };

    /// <summary>Resolves a run-edge edit without replacing the original run.</summary>
    /// <param name="run">The original run.</param>
    /// <param name="owner">The containing inline owner.</param>
    /// <param name="collection">The containing inline collection.</param>
    /// <param name="index">The original run's index.</param>
    /// <param name="offset">The selected text boundary.</param>
    /// <param name="keepEmptyFormatting">Whether to create an empty sibling.</param>
    /// <returns>The resolved boundary, or null for an interior split.</returns>
    private static EditingBoundary? TrySplitEditingRunEdge(Run run, TextElement owner, InlineCollection collection, int index, int offset, bool keepEmptyFormatting)
    {
        if (keepEmptyFormatting && run.EditingSplitChild is not null)
        {
            // A reentrant split must transfer the pending physical child, even
            // when its boundary coincides with the current prefix edge.
            return null;
        }

        if (!keepEmptyFormatting && run.PhysicalText.Length == 0)
        {
            collection.RemoveAt(index);
            return new(owner, collection, index);
        }

        if (offset != 0 && offset != run.PhysicalText.Length)
        {
            return null;
        }

        return keepEmptyFormatting
            ? SplitEditingRunEdge(run, owner, collection, index, offset)
            : new(owner, collection, offset == 0 ? index : index + 1);
    }

    /// <summary>Creates an empty copied sibling at a run edge without replacing the original run.</summary>
    /// <param name="run">The original run.</param>
    /// <param name="owner">The containing inline owner.</param>
    /// <param name="collection">The containing inline collection.</param>
    /// <param name="index">The original run's index.</param>
    /// <param name="offset">The selected text boundary.</param>
    /// <returns>The boundary between the original and empty copy.</returns>
    private static EditingBoundary SplitEditingRunEdge(Run run, TextElement owner, InlineCollection collection, int index, int offset)
    {
        var trailing = offset != 0 || run.PhysicalText.Length == 0;
        var empty = (Run)Activator.CreateInstance(run.GetType())!;
        run.CopyLocalEditingValuesTo(empty);
        empty.InsertEmptyEditingSibling(collection, index + (trailing ? 1 : 0));
        var emptyIndex = collection.IndexOf(empty);
        if (emptyIndex < 0 || collection.IndexOf(run) < 0 || !ReferenceEquals(empty.Parent, owner) || !ReferenceEquals(run.Parent, owner))
        {
            throw new ArgumentException("The insertion position is not in the original inline scope.");
        }

        return new(owner, collection, emptyIndex + (trailing ? 0 : 1));
    }

    /// <summary>Rejects ancestors whose identity cannot be divided.</summary>
    private void VerifySplittableAncestors()
    {
        for (var ancestor = Parent as TextElement; ancestor is not null; ancestor = ancestor.Parent as TextElement)
        {
            if (ancestor is Hyperlink)
            {
                throw new InvalidOperationException("A paragraph break cannot split a Hyperlink.");
            }
        }
    }

    /// <summary>Finds or creates an inline scope and divides a containing run.</summary>
    /// <param name="keepEmptyFormatting">Whether run splitting retains empty formatting halves.</param>
    /// <returns>The insertion collection and index.</returns>
    private EditingBoundary GetOrdinaryEditingBoundary(bool keepEmptyFormatting)
    {
        var owner = GetEditingOwner();
        if (owner is Run run)
        {
            return SplitEditingRun(run, keepEmptyFormatting);
        }

        if (owner is Inline inline && owner is not Span)
        {
            var parent = inline.Parent as TextElement ?? throw new InvalidOperationException("The inline has no owner.");
            var inlines = GetEditingInlines(parent);
            var index = inlines.IndexOf(inline);
            return new(parent, inlines, SymbolOffset <= inline.ContentStart.SymbolOffset ? index : index + 1);
        }

        if (owner is not Documents.Paragraph && owner is not Span)
        {
            owner = CreateEditingParagraph();
        }

        var collection = GetEditingInlines(owner);
        return new(owner, collection, FindEditingIndex(collection));
    }

    /// <summary>Resolves a nested pending shell's opening boundary to the original formatting scope.</summary>
    /// <returns>The actual scope to divide at this position.</returns>
    private TextElement GetEditingOwner()
    {
        var owner = Parent as TextElement ?? Document;
        return owner is Run { Parent: Run original } child && SymbolOffset == child.ContentStart.SymbolOffset
            ? original
            : owner;
    }

    /// <summary>Divides a run into independently owned, identically formatted halves.</summary>
    /// <param name="run">The run to divide.</param>
    /// <param name="keepEmptyFormatting">Whether to retain empty formatting halves.</param>
    /// <returns>The boundary between the halves.</returns>
    private EditingBoundary SplitEditingRun(Run run, bool keepEmptyFormatting)
    {
        var owner = run.Parent as TextElement ?? throw new InvalidOperationException("The run has no owner.");
        var collection = GetEditingInlines(owner);
        var index = collection.IndexOf(run);
        var offset = Math.Clamp(SymbolOffset - run.ContentStart.SymbolOffset, 0, run.PhysicalText.Length);
        if (TrySplitEditingRunEdge(run, owner, collection, index, offset, keepEmptyFormatting) is { } edge)
        {
            return edge;
        }

        index++;
        var after = (Run)Activator.CreateInstance(run.GetType())!;
        run.CopyLocalEditingValuesTo(after);
        var document = run.RootDocument ?? throw new InvalidOperationException("The run has no document.");
        document.PrepareRunSplit(run, after, offset);
        document.BeginMutation();
        try
        {
            run.BeginEditingSplit(after, offset);
            after.InitializeEditingText();
            index = collection.IndexOf(run) + 1;
            collection.InsertSplitRun(index, after, run);
        }
        finally
        {
            document.EndMutation();
        }

        return new(owner, collection, index);
    }

    /// <summary>Creates a paragraph at a block boundary.</summary>
    /// <returns>The newly attached paragraph.</returns>
    private Paragraph CreateEditingParagraph()
    {
        var owner = Parent as TextElement ?? Document;
        var blocks = owner switch
        {
            FlowDocument document => document.Blocks,
            Section section => section.Blocks,
            _ => throw new InvalidOperationException("This position cannot contain paragraph content."),
        };
        var index = 0;
        while (index < blocks.Count && blocks[index].ElementEnd.SymbolOffset <= SymbolOffset)
        {
            index++;
        }

        Paragraph paragraph = new();
        blocks.Insert(index, paragraph);
        return paragraph;
    }

    /// <summary>Finds a child boundary without using flattened text offsets.</summary>
    /// <param name="inlines">The containing collection.</param>
    /// <returns>The index of the next child.</returns>
    private int FindEditingIndex(InlineCollection inlines)
    {
        var index = 0;
        while (index < inlines.Count && inlines[index].ElementEnd.SymbolOffset <= SymbolOffset)
        {
            index++;
        }

        return index;
    }

    /// <summary>Describes an insertion boundary within an inline owner.</summary>
    /// <param name="Owner">The owner of the collection.</param>
    /// <param name="Inlines">The inline collection.</param>
    /// <param name="Index">The insertion index.</param>
    private sealed record EditingBoundary(TextElement Owner, InlineCollection Inlines, int Index);
}

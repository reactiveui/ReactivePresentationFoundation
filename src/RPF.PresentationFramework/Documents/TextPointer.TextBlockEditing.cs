// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls;

namespace System.Windows.Documents;

/// <summary>Edits text in an inline host without creating a document.</summary>
public partial class TextPointer
{
    /// <summary>Gets the original collection containing a hosted run.</summary>
    /// <param name="owner">The run's logical owner.</param>
    /// <returns>The owner's inline collection.</returns>
    private static InlineCollection GetBlockEditingInlines(DependencyObject? owner) => owner switch
    {
        TextBlock block => block.Inlines,
        Span span => span.Inlines,
        _ => throw new InvalidOperationException("The run has no inline owner."),
    };

    /// <summary>Creates a run in the nearest hosted inline scope.</summary>
    /// <param name="host">The owning text block.</param>
    /// <param name="position">The normalized insertion position.</param>
    /// <param name="text">The inserted text.</param>
    private static void InsertNewBlockRun(TextBlock host, TextPointer position, string text)
    {
        var inlines = position.Parent is Span span ? span.Inlines : host.Inlines;
        var index = 0;
        while (index < inlines.Count && inlines[index].ElementEnd.SymbolOffset <= position.SymbolOffset)
        {
            index++;
        }

        if (ReferenceEquals(position.Parent, host) && inlines.Count == 1 && inlines[0] is LineBreak)
        {
            index = 0;
        }

        Run created = new();
        inlines.Insert(index, created);
        created.ReplaceTextRange(0, 0, text);
    }

    /// <summary>Normalizes the returned caret across consecutive copied formatting shells.</summary>
    /// <param name="position">The position following the inserted break.</param>
    /// <returns>The stable forward insertion position with backward gravity.</returns>
    private static TextPointer NormalizeBlockEditingResult(TextPointer position)
    {
        while (true)
        {
            var next = position.GetInsertionPosition(LogicalDirection.Forward);
            if (next.SymbolOffset == position.SymbolOffset)
            {
                return next;
            }

            position = next;
        }
    }

    /// <summary>Rejects a hosted edge split disconnected by initialization callbacks.</summary>
    /// <param name="collection">The original containing collection.</param>
    /// <param name="run">The original run.</param>
    /// <param name="after">The copied sibling.</param>
    /// <param name="owner">The original owner.</param>
    private void VerifyBlockSplitOwner(InlineCollection collection, Run run, Run after, DependencyObject? owner)
    {
        if (collection.Contains(after) && collection.Contains(run) && ReferenceEquals(run.Parent, owner) &&
            ReferenceEquals(after.Parent, owner) && ReferenceEquals(run.GetTextContainer(), Container))
        {
            return;
        }

        throw new ArgumentException("TextPointer is not in the TextTree associated with this object.");
    }

    /// <summary>Inserts a physical break into the selected hosted formatting scope.</summary>
    /// <param name="host">The owning text block.</param>
    /// <returns>The normalized position following the insertion.</returns>
    private TextPointer InsertLineBreakInBlock(TextBlock host)
    {
        var position = this;
        if (position.Parent is LineBreak or InlineUIContainer)
        {
            position = GetInsertionPosition(LogicalDirection);
            if (position.Parent is not Run)
            {
                var inlines = position.Parent is Span span ? span.Inlines : host.Inlines;
                var index = position.FindEditingIndex(inlines);
                Run created = new();
                inlines.Insert(index, created);
                position = created.ContentStart;
            }
        }

        var owner = position.Parent is Run ? position.GetEditingOwner() : position.Parent;
        var collection = owner switch
        {
            Run run => GetBlockEditingInlines(run.Parent),
            Span span => span.Inlines,
            _ => host.Inlines,
        };
        var insertionIndex = owner is Run containingRun
            ? position.SplitBlockEditingRun(containingRun, collection)
            : position.FindEditingIndex(collection);
        LineBreak lineBreak = new();
        collection.Insert(insertionIndex, lineBreak);
        var result = CreateSymbol(Container, lineBreak.ElementEnd.SymbolOffset, LogicalDirection.Backward);
        return NormalizeBlockEditingResult(result);
    }

    /// <summary>Divides a hosted run while retaining its physical text and live anchors.</summary>
    /// <param name="run">The original run.</param>
    /// <param name="collection">Its owning collection.</param>
    /// <returns>The insertion index between both fragments.</returns>
    private int SplitBlockEditingRun(Run run, InlineCollection collection)
    {
        var owner = run.Parent;
        var index = collection.IndexOf(run);
        var offset = Math.Clamp(SymbolOffset - run.ContentStart.SymbolOffset, 0, run.PhysicalText.Length);
        var after = (Run)RPF.TextElementSplitTypeRegistry.Create(run.GetType())!;
        run.CopyLocalEditingValuesTo(after);
        if (run.EditingSplitChild is null && (offset == 0 || offset == run.PhysicalText.Length))
        {
            var trailing = offset != 0 || run.PhysicalText.Length == 0;
            after.InsertEmptyEditingSibling(collection, index + (trailing ? 1 : 0));
            index = collection.IndexOf(after);
            VerifyBlockSplitOwner(collection, run, after, owner);

            return GetBlockSplitInsertionIndex(collection, index, trailing);
        }

        var previous = run.CaptureDeferredCurrentValue(Run.TextProperty);
        var observerPrevious = run.CapturePhysicalObserverPrevious(Run.TextProperty, previous, run.GetPhysicalTextContent);
        Container.PrepareRunSplit(run, after, offset);
        run.BeginEditingSplit(after, offset);
        after.InitializeEditingText();
        index = collection.IndexOf(run) + 1;
        collection.InsertSplitRun(index, after, run, observerPrevious, true);
        VerifyBlockSplitOwner(collection, run, after, owner);
        return collection.IndexOf(run) + 1;
    }

    /// <summary>Places a break on the selected side of a copied empty shell between adjoining runs.</summary>
    /// <param name="collection">The split run's collection.</param>
    /// <param name="index">The copied empty shell's index.</param>
    /// <param name="trailing">Whether the original run precedes the empty shell.</param>
    /// <returns>The physical line-break insertion index.</returns>
    private int GetBlockSplitInsertionIndex(InlineCollection collection, int index, bool trailing)
    {
        if (trailing && LogicalDirection == LogicalDirection.Forward && index + 1 < collection.Count && collection[index + 1] is Run)
        {
            return index + 1;
        }

        return !trailing && LogicalDirection == LogicalDirection.Backward && index > 0 && collection[index - 1] is Run
            ? index
            : index + (trailing ? 0 : 1);
    }

    /// <summary>Inserts text in an existing hosted run or creates an inline text scope.</summary>
    /// <param name="host">The text block that owns this position.</param>
    /// <param name="text">The inserted text.</param>
    private void InsertTextInBlock(TextBlock host, string text)
    {
        var original = SymbolOffset;
        var position = Parent is Run ? this : GetInsertionPosition(LogicalDirection);
        if (position.Parent is Run run)
        {
            var offset = Math.Clamp(position.SymbolOffset - run.ContentStart.SymbolOffset, 0, run.PhysicalText.Length);
            if (!ReferenceEquals(position, this) && LogicalDirection == LogicalDirection.Forward && position.SymbolOffset < original)
            {
                offset = 0;
            }

            run.ReplaceTextRange(offset, 0, text);
            return;
        }

        InsertNewBlockRun(host, position, text);
    }
}

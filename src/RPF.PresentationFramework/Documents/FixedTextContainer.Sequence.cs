// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Documents;

/// <content>
/// The text of a document sequence. The container of a sequence has no flow order of its own: the text of a page is read by the container of the document that
/// holds it, and the positions that selection, ranges and find hold are <see cref="DocumentSequenceTextPointer"/> positions of the text container of the sequence,
/// which wrap a position of the container of one document. The pages are numbered across the documents, as the page views of a viewer are.
/// </content>
internal sealed partial class FixedTextContainer
{
    /// <summary>Checks that a position belongs to this container: a position of the container of the sequence for a sequence, else a position of the document.</summary>
    /// <param name="position">The position.</param>
    internal void VerifyOwned(ITextPointer position)
    {
        if (source is FixedDocumentSequence sequence)
        {
            _ = sequence.TextContainer.VerifyPosition(position);
        }
        else
        {
            _ = VerifyPosition(position);
        }
    }

    /// <summary>Gets the index across the documents of the first page of the document of a block.</summary>
    /// <param name="sequence">The sequence.</param>
    /// <param name="block">The block of the document.</param>
    /// <returns>The number of pages of the documents before it.</returns>
    private static int GetPageBase(FixedDocumentSequence sequence, ChildDocumentBlock block)
    {
        var references = sequence.References;
        var count = 0;
        for (var index = 0; index < references.Count; index++)
        {
            if (ReferenceEquals(references[index], block.DocRef))
            {
                return count;
            }

            count += references[index].GetDocument(false)?.Pages.Count ?? 0;
        }

        return count;
    }

    /// <summary>Gets the index of the page that holds a position of a sequence.</summary>
    /// <param name="sequence">The sequence.</param>
    /// <param name="textPointer">The position.</param>
    /// <returns>The page index across the documents; <see cref="int.MaxValue"/> for a position that is not in the text of a document.</returns>
    private static int GetSequencePageNumber(FixedDocumentSequence sequence, ITextPointer textPointer)
    {
        if (textPointer is not DocumentSequenceTextPointer pointer || pointer.ChildBlock.ChildContainer is not FixedTextContainer child)
        {
            return int.MaxValue;
        }

        var local = child.GetPageNumber(pointer.ChildPointer);
        return local == int.MaxValue ? local : local + GetPageBase(sequence, pointer.ChildBlock);
    }

    /// <summary>Finds the place of a position of a sequence: the one of the container of its document, and when that document has no text, the nearest text of another document.</summary>
    /// <param name="sequence">The sequence.</param>
    /// <param name="pointer">The position.</param>
    /// <param name="preferred">The direction of the character that is looked at first.</param>
    /// <returns>The place with the page index across the documents; the first place when no document has text.</returns>
    private static FixedTextPosition ResolveSequencePlace(FixedDocumentSequence sequence, DocumentSequenceTextPointer pointer, LogicalDirection preferred)
    {
        if (pointer.ChildBlock.ChildContainer is FixedTextContainer && pointer.ChildPointer is FixedTextPointer child
            && TryResolvePlace(child, preferred) is { } place)
        {
            return place with { Page = place.Page + GetPageBase(sequence, pointer.ChildBlock) };
        }

        var other = preferred == LogicalDirection.Forward ? LogicalDirection.Backward : LogicalDirection.Forward;
        return FindNearbyPlace(sequence, pointer.ChildBlock, preferred) ?? FindNearbyPlace(sequence, pointer.ChildBlock, other) ?? default;
    }

    /// <summary>Finds the text that is nearest to a document in a direction: the first character of the next document that has text, or the last one of the previous.</summary>
    /// <param name="sequence">The sequence.</param>
    /// <param name="block">The block of the document to start from, which is left out.</param>
    /// <param name="direction">The direction.</param>
    /// <returns>The place with the page index across the documents; null when no document in that direction has text.</returns>
    private static FixedTextPosition? FindNearbyPlace(FixedDocumentSequence sequence, ChildDocumentBlock block, LogicalDirection direction)
    {
        var forward = direction == LogicalDirection.Forward;
        for (var current = forward ? block.NextBlock : block.PreviousBlock; current is not null; current = forward ? current.NextBlock : current.PreviousBlock)
        {
            if (current.ChildContainer is FixedTextContainer child && child.GetAllSpan() is { } span)
            {
                var place = forward ? span.Start : span.End;
                return place with { Page = place.Page + GetPageBase(sequence, current) };
            }
        }

        return null;
    }

    /// <summary>Makes the position of a sequence for a place.</summary>
    /// <param name="sequence">The sequence.</param>
    /// <param name="place">The place, with the page index across the documents.</param>
    /// <param name="gravity">The direction in which the new position clings.</param>
    /// <returns>The position, which wraps a position of the container of the document that holds the page; null when the page or the run does not exist.</returns>
    private static DocumentSequenceTextPointer? CreateSequencePointer(FixedDocumentSequence sequence, FixedTextPosition place, LogicalDirection gravity)
    {
        var remaining = place.Page;
        var references = sequence.References;
        for (var index = 0; remaining >= 0 && index < references.Count; index++)
        {
            if (references[index].GetDocument(false) is not { } document)
            {
                continue;
            }

            var count = document.Pages.Count;
            if (remaining >= count)
            {
                remaining -= count;
                continue;
            }

            return sequence.TextContainer.FindChildBlock(references[index]) is { } block && document.FixedContainer.CreatePointer(place with { Page = remaining }, gravity) is { } child
                ? new(block, child)
                : null;
        }

        return null;
    }

    /// <summary>Reads the text of a page of a sequence from the container of the document that holds the page.</summary>
    /// <param name="page">The page index across the documents.</param>
    /// <returns>The text of the page, or null when the page cannot be read.</returns>
    private PageText? GetSequencePageText(int page) =>
        Locate(page) is { } located ? located.Document.FixedContainer.GetPageText(located.Local) : null;
}

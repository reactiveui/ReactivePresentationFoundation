// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/DocumentSequenceTextContainer.cs.
using System.Collections.Specialized;

namespace System.Windows.Documents;

/// <summary>
/// The text container of a document sequence: the text containers of its documents in a list of blocks, with positions that walk across the documents.
/// The list is made when the container is first used, and the document of a block is loaded when its container is first asked for.
/// </summary>
internal sealed class DocumentSequenceTextContainer : ITextContainer
{
    /// <summary>The sequence that the container is of.</summary>
    private readonly FixedDocumentSequence _parent;

    /// <summary>The view of the container.</summary>
    private ITextView? _textView;

    /// <summary>Initializes a new instance of the <see cref="DocumentSequenceTextContainer"/> class.</summary>
    /// <param name="parent">The sequence.</param>
    internal DocumentSequenceTextContainer(FixedDocumentSequence parent) => _parent = parent;

    /// <inheritdoc/>
    bool ITextContainer.IsReadOnly => true;

    /// <inheritdoc/>
    ITextPointer ITextContainer.Start => Blocks.Start;

    /// <inheritdoc/>
    ITextPointer ITextContainer.End => Blocks.End;

    /// <inheritdoc/>
    DependencyObject? ITextContainer.Parent => _parent;

    /// <inheritdoc/>
    uint ITextContainer.Generation => 0;

    /// <inheritdoc/>
    int ITextContainer.SymbolCount => ((ITextPointer)Blocks.Start).GetOffsetToPosition(Blocks.End);

    /// <summary>Gets or sets the view of the container; the container makes a view that asks the views of the containers of its documents when none was set.</summary>
    ITextView? ITextContainer.TextView
    {
        get => _textView ??= new DocumentSequenceContainerView(this);
        set => _textView = value;
    }

    /// <summary>Gets the view of the container.</summary>
    internal ITextView? TextView => ((ITextContainer)this).TextView;

    /// <summary>Gets the sequence that the container is of.</summary>
    internal FixedDocumentSequence Sequence => _parent;

    /// <summary>Gets the list of the blocks of the documents.</summary>
    private BlockList Blocks => field ??= CreateBlocks();

    /// <summary>Gets the distance between two blocks in the list.</summary>
    /// <param name="block1">The first block.</param>
    /// <param name="block2">The second block.</param>
    /// <returns>Zero for the same block; the number of steps from the first to the second block, which is negative when the second block is before the first.</returns>
    internal static int GetChildBlockDistance(ChildDocumentBlock block1, ChildDocumentBlock block2)
    {
        if (ReferenceEquals(block1, block2))
        {
            return 0;
        }

        var count = 0;
        var block = block1;
        while (block is not null)
        {
            if (ReferenceEquals(block, block2))
            {
                return count;
            }

            count++;
            block = block.NextBlock;
        }

        count = 0;
        block = block1;
        while (block is not null)
        {
            if (ReferenceEquals(block, block2))
            {
                return count;
            }

            count--;
            block = block.PreviousBlock;
        }

        return 0;
    }

    /// <summary>
    /// Gets the position one caret unit from a position. The view of the document answers while it can move; at the first or last position of a document the
    /// position moves to the next insertion position, which crosses into the neighbouring document, as the default of <c>FixedTextView</c> moves a position.
    /// </summary>
    /// <param name="position">The position of the sequence.</param>
    /// <param name="childView">The view of the document that holds the position; null when the document has no view.</param>
    /// <param name="direction">The direction to move in.</param>
    /// <param name="backspace">Whether to give the position that a backspace leads to instead of the next caret unit.</param>
    /// <returns>The new position; a copy of the position at the first or last position of the sequence.</returns>
    internal static DocumentSequenceTextPointer GetCaretUnitPosition(DocumentSequenceTextPointer position, ITextView? childView, LogicalDirection direction, bool backspace)
    {
        var child = position.ChildPointer;
        if (childView is not null)
        {
            child = backspace ? childView.GetBackspaceCaretUnitPosition(child) : childView.GetNextCaretUnitPosition(child, direction);
            if (child.CompareTo(position.ChildPointer) != 0)
            {
                return DocumentSequenceTextPointer.FromChild(position.ChildBlock, child);
            }
        }

        var moved = ((ITextPointer)position).CreatePointer();
        return moved.MoveToNextInsertionPosition(direction) && moved is DocumentSequenceTextPointer crossed ? crossed : DocumentSequenceTextPointer.FromChild(position.ChildBlock, child);
    }

    /// <inheritdoc/>
    void ITextContainer.BeginChange()
    {
    }

    /// <inheritdoc/>
    void ITextContainer.EndChange()
    {
    }

    /// <inheritdoc/>
    ITextPointer ITextContainer.CreatePointerAtOffset(int offset, LogicalDirection direction) => ((ITextPointer)Blocks.Start).CreatePointer(offset, direction);

    /// <summary>Checks that a position belongs to this container.</summary>
    /// <param name="position">The position.</param>
    /// <returns>The position as a document sequence text pointer.</returns>
    internal DocumentSequenceTextPointer VerifyPosition(ITextPointer position)
    {
        ArgumentNullException.ThrowIfNull(position);
        if (!ReferenceEquals(position.TextContainer, this))
        {
            throw new ArgumentException("'position' is not in the TextContainer associated with this object.", nameof(position));
        }

        return position as DocumentSequenceTextPointer ?? throw new ArgumentException("'position' is not a TextPosition supplied by this TextContainer.", nameof(position));
    }

    /// <summary>Makes a position of this container for a position in the container of one of its documents.</summary>
    /// <param name="position">The position in the container of a document.</param>
    /// <returns>The position; null when the container is not the container of a document of the sequence.</returns>
    internal DocumentSequenceTextPointer? MapChildPositionToParent(ITextPointer position)
    {
        var block = Blocks.Head;
        while (block is not null)
        {
            if (ReferenceEquals(block.ChildContainer, position.TextContainer))
            {
                return new(block, position);
            }

            block = block.NextBlock;
        }

        return null;
    }

    /// <summary>Finds the block of a document reference.</summary>
    /// <param name="docRef">The reference.</param>
    /// <returns>The block; null when the sequence has no such reference.</returns>
    internal ChildDocumentBlock? FindChildBlock(DocumentReference docRef)
    {
        var block = Blocks.Head.NextBlock;
        while (block is not null)
        {
            if (ReferenceEquals(block.DocRef, docRef))
            {
                return block;
            }

            block = block.NextBlock;
        }

        return null;
    }

    /// <summary>Finds the block of the text container of a document.</summary>
    /// <param name="childContainer">The text container of the document.</param>
    /// <returns>The block; null when the sequence has no document with this container.</returns>
    internal ChildDocumentBlock? FindChildBlock(ITextContainer childContainer)
    {
        var block = Blocks.Head.NextBlock;
        while (block is { IsTail: false })
        {
            if (ReferenceEquals(block.ChildContainer, childContainer))
            {
                return block;
            }

            block = block.NextBlock;
        }

        return null;
    }

    /// <summary>Freezes a position.</summary>
    /// <param name="pointer">The position.</param>
    /// <returns>The same position, which does not move any more.</returns>
    private static DocumentSequenceTextPointer Freeze(DocumentSequenceTextPointer pointer)
    {
        ((ITextPointer)pointer).Freeze();
        return pointer;
    }

    /// <summary>Makes the list of the blocks and follows the references of the sequence from then on.</summary>
    /// <returns>The list.</returns>
    private BlockList CreateBlocks()
    {
        var blocks = new BlockList(this, _parent.References);
        _parent.References.CollectionChanged += OnContentChanged;
        return blocks;
    }

    /// <summary>Adds the block of a document that was added to the sequence; documents are only added at the end.</summary>
    /// <param name="sender">The collection of references.</param>
    /// <param name="args">The change.</param>
    private void OnContentChanged(object? sender, NotifyCollectionChangedEventArgs args)
    {
        if (args.Action != NotifyCollectionChangedAction.Add)
        {
            throw new NotSupportedException($"Unexpected collection change action '{args.Action}'.");
        }

        if (args.NewItems is not { Count: 1 } items)
        {
            throw new NotSupportedException("Range actions are not supported.");
        }

        if (args.NewStartingIndex != _parent.References.Count - 1)
        {
            throw new NotSupportedException($"Unexpected collection change action '{args.Action}'.");
        }

        var blocks = Blocks;
        var block = new ChildDocumentBlock(this, (DocumentReference)items[0]!);
        _ = blocks.Tail.PreviousBlock!.InsertNextBlock(block);
        blocks.End = Freeze(new(block, block.ChildContainer.End));
        if (ReferenceEquals(block.NextBlock, blocks.Tail) && ReferenceEquals(block.PreviousBlock, blocks.Head))
        {
            blocks.Start = Freeze(new(block, block.ChildContainer.Start));
        }
    }

    /// <summary>The blocks of the documents between a head and a tail that hold no document, and the positions at the ends of the content.</summary>
    private sealed class BlockList
    {
        /// <summary>Initializes a new instance of the <see cref="BlockList"/> class.</summary>
        /// <param name="owner">The container that the blocks belong to.</param>
        /// <param name="references">The references to the documents of the sequence.</param>
        internal BlockList(DocumentSequenceTextContainer owner, DocumentReferenceCollection references)
        {
            Head = new(owner, new NullTextContainer());
            Tail = new(owner, new NullTextContainer());
            _ = Head.InsertNextBlock(Tail);
            var current = Head;
            for (var index = 0; index < references.Count; index++)
            {
                current = current.InsertNextBlock(new(owner, references[index]));
            }

            if (references.Count == 0)
            {
                Start = Freeze(new(Head, Head.ChildContainer.Start));
                End = Freeze(new(Tail, Tail.ChildContainer.End));
            }
            else
            {
                var first = Head.NextBlock!;
                var last = Tail.PreviousBlock!;
                Start = Freeze(new(first, first.ChildContainer.Start));
                End = Freeze(new(last, last.ChildContainer.End));
            }
        }

        /// <summary>Gets the head of the list.</summary>
        internal ChildDocumentBlock Head { get; }

        /// <summary>Gets the tail of the list.</summary>
        internal ChildDocumentBlock Tail { get; }

        /// <summary>Gets or sets the position at the start of the content.</summary>
        internal DocumentSequenceTextPointer Start { get; set; }

        /// <summary>Gets or sets the position at the end of the content.</summary>
        internal DocumentSequenceTextPointer End { get; set; }
    }
}

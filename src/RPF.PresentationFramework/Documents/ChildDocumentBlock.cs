// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/ChildDocumentBlock.cs.
namespace System.Windows.Documents;

/// <summary>An entry of the list of the documents of a sequence: the text container of one document, which is loaded when it is first asked for.</summary>
internal sealed class ChildDocumentBlock
{
    /// <summary>The reference to the document; null for the head and the tail of the list.</summary>
    private readonly DocumentReference? _docRef;

    /// <summary>The text container of the document; null until the document is loaded.</summary>
    private ITextContainer? _container;

    /// <summary>Initializes a new instance of the <see cref="ChildDocumentBlock"/> class for a container that is already known.</summary>
    /// <param name="aggregatedContainer">The container of the sequence.</param>
    /// <param name="childContainer">The container of the block.</param>
    internal ChildDocumentBlock(DocumentSequenceTextContainer aggregatedContainer, ITextContainer childContainer)
    {
        AggregatedContainer = aggregatedContainer;
        _container = childContainer;
    }

    /// <summary>Initializes a new instance of the <see cref="ChildDocumentBlock"/> class for a document that is loaded when it is first asked for.</summary>
    /// <param name="aggregatedContainer">The container of the sequence.</param>
    /// <param name="docRef">The reference to the document.</param>
    internal ChildDocumentBlock(DocumentSequenceTextContainer aggregatedContainer, DocumentReference docRef)
    {
        AggregatedContainer = aggregatedContainer;
        _docRef = docRef;
    }

    /// <summary>Gets the container of the sequence that the block belongs to.</summary>
    internal DocumentSequenceTextContainer AggregatedContainer { get; }

    /// <summary>Gets the text container of the document; the document is loaded first when it was not, and a document without a text container has a null container.</summary>
    internal ITextContainer ChildContainer => _container ??= LoadContainer();

    /// <summary>Gets the reference to the document; null for the head and the tail of the list.</summary>
    internal DocumentReference? DocRef => _docRef;

    /// <summary>Gets the position at the end of the container of the document.</summary>
    internal ITextPointer End => ChildContainer.End;

    /// <summary>Gets a value indicating whether the block is the head of the list.</summary>
    internal bool IsHead => PreviousBlock is null;

    /// <summary>Gets a value indicating whether the block is the tail of the list.</summary>
    internal bool IsTail => NextBlock is null;

    /// <summary>Gets the block before this one.</summary>
    internal ChildDocumentBlock? PreviousBlock { get; private set; }

    /// <summary>Gets the block after this one.</summary>
    internal ChildDocumentBlock? NextBlock { get; private set; }

    /// <summary>Links a block after this one.</summary>
    /// <param name="newBlock">The new block.</param>
    /// <returns>The block that was linked.</returns>
    internal ChildDocumentBlock InsertNextBlock(ChildDocumentBlock newBlock)
    {
        newBlock.NextBlock = NextBlock;
        newBlock.PreviousBlock = this;
        NextBlock?.PreviousBlock = newBlock;
        NextBlock = newBlock;
        return newBlock;
    }

    /// <summary>Loads the document and asks it for its text container.</summary>
    /// <returns>The container; an empty container when the document has none.</returns>
    private ITextContainer LoadContainer()
    {
        var document = _docRef?.GetDocument(false);
        return (document as IServiceProvider)?.GetService(typeof(ITextContainer)) as ITextContainer ?? new NullTextContainer();
    }
}

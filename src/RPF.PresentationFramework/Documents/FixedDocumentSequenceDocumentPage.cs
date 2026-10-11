// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/DocumentSequence.cs.
namespace System.Windows.Documents;

/// <summary>Snapshots child page geometry without transferring ownership of the child page, and answers the text view of the page.</summary>
/// <param name="sequence">The sequence that created the page.</param>
/// <param name="paginator">The paginator that created the child page.</param>
/// <param name="page">The child page.</param>
internal sealed class FixedDocumentSequenceDocumentPage(FixedDocumentSequence sequence, DynamicDocumentPaginator paginator, DocumentPage page)
    : DocumentPage(FixedDocumentPaginator.GetRawVisual(page), page.Size, page.BleedBox, page.ContentBox), IServiceProvider
{
    /// <summary>The text view of the page, created when it is first asked for.</summary>
    private DocumentSequenceTextView? _textView;

    /// <inheritdoc/>
    public override Visual Visual
    {
        get
        {
            if (!IsLaidOut)
            {
                IsLaidOut = true;
                if (base.Visual is UIElement element)
                {
                    element.Measure(Size);
                    element.Arrange(new(Size));
                }
            }

            return base.Visual;
        }
    }

    /// <summary>Gets the sequence that created the page.</summary>
    internal FixedDocumentSequence FixedDocumentSequence => sequence;

    /// <summary>Gets the child page.</summary>
    internal DocumentPage ChildDocumentPage => page;

    /// <summary>Gets the reference of the document that holds the child page.</summary>
    internal DocumentReference? ChildDocumentReference => FindReference();

    /// <summary>Gets a new sequence position for the child page's text position.</summary>
    internal ContentPosition? ContentPosition => paginator.GetPagePosition(page) is FixedDocumentPaginationPosition position
        ? new FixedDocumentSequencePaginationPosition(FindReference(), position)
        : null;

    /// <summary>Gets or sets whether the wrapper's first visual-access layout has occurred.</summary>
    private bool IsLaidOut { get; set; }

    /// <inheritdoc/>
    object? IServiceProvider.GetService(Type serviceType)
    {
        ArgumentNullException.ThrowIfNull(serviceType);
        return serviceType == typeof(ITextView) ? _textView ??= new DocumentSequenceTextView(this) : null;
    }

    /// <summary>Finds the currently loaded reference for the child paginator's document.</summary>
    /// <returns>The reference, or null if the document is no longer source-loaded.</returns>
    private DocumentReference? FindReference()
    {
        var references = sequence.References;
        for (var index = 0; index < references.Count; index++)
        {
            if (ReferenceEquals(references[index].CurrentlyLoadedDoc, paginator.Source))
            {
                return references[index];
            }
        }

        return null;
    }
}

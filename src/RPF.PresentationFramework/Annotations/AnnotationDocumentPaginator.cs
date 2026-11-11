// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Windows.Annotations.Storage;
using System.Windows.Documents;

namespace System.Windows.Annotations;

/// <summary>Paginates a document together with the annotations of an annotation store.</summary>
/// <remarks>The annotations are not rendered on the pages yet, so the pages are those of the original paginator.</remarks>
public sealed class AnnotationDocumentPaginator : DocumentPaginator
{
    /// <summary>The paginator of the document without annotations.</summary>
    private readonly DocumentPaginator _originalPaginator;

    /// <summary>Initializes a new instance of the <see cref="AnnotationDocumentPaginator"/> class that reads annotations from a stream.</summary>
    /// <param name="originalPaginator">The paginator of the document.</param>
    /// <param name="annotationStore">The stream that holds the annotations as XML.</param>
    public AnnotationDocumentPaginator(DocumentPaginator originalPaginator, Stream annotationStore)
        : this(originalPaginator, new XmlStreamStore(annotationStore), FlowDirection.LeftToRight)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="AnnotationDocumentPaginator"/> class that reads annotations from a stream.</summary>
    /// <param name="originalPaginator">The paginator of the document.</param>
    /// <param name="annotationStore">The stream that holds the annotations as XML.</param>
    /// <param name="flowDirection">The flow direction of the document.</param>
    public AnnotationDocumentPaginator(DocumentPaginator originalPaginator, Stream annotationStore, FlowDirection flowDirection)
        : this(originalPaginator, new XmlStreamStore(annotationStore), flowDirection)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="AnnotationDocumentPaginator"/> class that reads annotations from a store.</summary>
    /// <param name="originalPaginator">The paginator of the document.</param>
    /// <param name="annotationStore">The store that holds the annotations.</param>
    public AnnotationDocumentPaginator(DocumentPaginator originalPaginator, AnnotationStore annotationStore)
        : this(originalPaginator, annotationStore, FlowDirection.LeftToRight)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="AnnotationDocumentPaginator"/> class that reads annotations from a store.</summary>
    /// <param name="originalPaginator">The paginator of the document.</param>
    /// <param name="annotationStore">The store that holds the annotations.</param>
    /// <param name="flowDirection">The flow direction of the document.</param>
    public AnnotationDocumentPaginator(DocumentPaginator originalPaginator, AnnotationStore annotationStore, FlowDirection flowDirection)
    {
        ArgumentNullException.ThrowIfNull(originalPaginator);
        ArgumentNullException.ThrowIfNull(annotationStore);
        if (originalPaginator.Source is not (FlowDocument or FixedDocument or FixedDocumentSequence))
        {
            throw new ArgumentException("Only flow and fixed documents are supported.", nameof(originalPaginator));
        }

        _originalPaginator = originalPaginator;
        _ = flowDirection;
        _originalPaginator.GetPageCompleted += OnOriginalGetPageCompleted;
        _originalPaginator.ComputePageCountCompleted += OnOriginalComputePageCountCompleted;
        _originalPaginator.PagesChanged += OnOriginalPagesChanged;
    }

    /// <summary>Gets a value indicating whether the page count is final.</summary>
    public override bool IsPageCountValid => _originalPaginator.IsPageCountValid;

    /// <summary>Gets the number of pages.</summary>
    public override int PageCount => _originalPaginator.PageCount;

    /// <summary>Gets or sets the suggested size of a page.</summary>
    public override Size PageSize
    {
        get => _originalPaginator.PageSize;
        set => _originalPaginator.PageSize = value;
    }

    /// <summary>Gets the document that is paginated.</summary>
    public override IDocumentPaginatorSource Source => _originalPaginator.Source;

    /// <summary>Cancels an asynchronous operation of the original paginator.</summary>
    /// <param name="userState">The state that identifies the operation.</param>
    public override void CancelAsync(object userState) => _originalPaginator.CancelAsync(userState);

    /// <summary>Computes the page count.</summary>
    public override void ComputePageCount() => _originalPaginator.ComputePageCount();

    /// <summary>Computes the page count in the background.</summary>
    /// <param name="userState">The state that identifies the operation.</param>
    public override void ComputePageCountAsync(object userState) => _originalPaginator.ComputePageCountAsync(userState);

    /// <summary>Gets a page.</summary>
    /// <param name="pageNumber">The zero-based page number.</param>
    /// <returns>The page.</returns>
    public override DocumentPage GetPage(int pageNumber)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(pageNumber);
        return _originalPaginator.GetPage(pageNumber);
    }

    /// <summary>Gets a page in the background.</summary>
    /// <param name="pageNumber">The zero-based page number.</param>
    /// <param name="userState">The state that identifies the operation.</param>
    public override void GetPageAsync(int pageNumber, object userState)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(pageNumber);
        _originalPaginator.GetPageAsync(pageNumber, userState);
    }

    /// <summary>Forwards the completion of a page request.</summary>
    /// <param name="sender">The original paginator.</param>
    /// <param name="e">The event data.</param>
    private void OnOriginalGetPageCompleted(object sender, GetPageCompletedEventArgs e) => OnGetPageCompleted(e);

    /// <summary>Forwards the completion of a page count computation.</summary>
    /// <param name="sender">The original paginator.</param>
    /// <param name="e">The event data.</param>
    private void OnOriginalComputePageCountCompleted(object? sender, AsyncCompletedEventArgs e) => OnComputePageCountCompleted(e);

    /// <summary>Forwards a change of the pages.</summary>
    /// <param name="sender">The original paginator.</param>
    /// <param name="e">The event data.</param>
    private void OnOriginalPagesChanged(object sender, PagesChangedEventArgs e) => OnPagesChanged(e);
}

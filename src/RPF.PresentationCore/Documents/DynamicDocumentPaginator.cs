// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Documents;

#nullable disable annotations

/// <summary>Provides a paginator that maps content positions to pages as the content changes.</summary>
public abstract class DynamicDocumentPaginator : DocumentPaginator
{
    /// <summary>Stores the handlers for the page-number completion event.</summary>
    private GetPageNumberCompletedEventHandler _getPageNumberCompleted;

    /// <summary>Stores the handlers for the pagination-completed event.</summary>
    private EventHandler _paginationCompleted;

    /// <summary>Stores the handlers for the pagination-progress event.</summary>
    private PaginationProgressEventHandler _paginationProgress;

    /// <summary>Initializes a new instance of the <see cref="DynamicDocumentPaginator"/> class.</summary>
    protected DynamicDocumentPaginator()
    {
    }

    /// <summary>Occurs when an asynchronous page-number lookup completes.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Roslynator", "RCS1159", Justification = "Preserves the WPF page-number event delegate contract.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2304", Justification = "Preserves the WPF page-number event delegate contract.")]
    public event GetPageNumberCompletedEventHandler GetPageNumberCompleted
    {
        add => _getPageNumberCompleted += value;
        remove => _getPageNumberCompleted -= value;
    }

    /// <summary>Occurs when pagination completes.</summary>
    public event EventHandler PaginationCompleted
    {
        add => _paginationCompleted += value;
        remove => _paginationCompleted -= value;
    }

    /// <summary>Occurs as pagination makes progress.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Roslynator", "RCS1159", Justification = "Preserves the WPF pagination progress event delegate contract.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2304", Justification = "Preserves the WPF pagination progress event delegate contract.")]
    public event PaginationProgressEventHandler PaginationProgress
    {
        add => _paginationProgress += value;
        remove => _paginationProgress -= value;
    }

    /// <summary>Gets or sets whether pagination may run in the background. The base class stores the flag for derived paginators to honour.</summary>
    public bool IsBackgroundPaginationEnabled { get; set; }

    /// <summary>Gets the content position of an object.</summary>
    /// <param name="value">The object to locate.</param>
    /// <returns>The content position of the object.</returns>
    public abstract ContentPosition GetObjectPosition(object value);

    /// <summary>Gets the zero-based page number that contains a content position.</summary>
    /// <param name="contentPosition">The content position to locate.</param>
    /// <returns>The zero-based page number.</returns>
    public abstract int GetPageNumber(ContentPosition contentPosition);

    /// <summary>Gets the page number of a content position and raises <see cref="GetPageNumberCompleted"/>.</summary>
    /// <param name="contentPosition">The content position to locate.</param>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "RCS1047", Justification = "Preserves the WPF asynchronous method name.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "SST1321", Justification = "Preserves the WPF asynchronous method name.")]
    public virtual void GetPageNumberAsync(ContentPosition contentPosition) => GetPageNumberAsync(contentPosition, null);

    /// <summary>Gets the page number of a content position and raises <see cref="GetPageNumberCompleted"/> with an operation identifier.</summary>
    /// <param name="contentPosition">The content position to locate.</param>
    /// <param name="userState">The operation identifier.</param>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "RCS1047", Justification = "Preserves the WPF asynchronous method name.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "SST1321", Justification = "Preserves the WPF asynchronous method name.")]
    public virtual void GetPageNumberAsync(ContentPosition contentPosition, object userState) =>
        OnGetPageNumberCompleted(new(contentPosition, GetPageNumber(contentPosition), null, false, userState));

    /// <summary>Gets the content position at the start of a page.</summary>
    /// <param name="page">The page to locate.</param>
    /// <returns>The content position at the start of the page.</returns>
    public abstract ContentPosition GetPagePosition(DocumentPage page);

    /// <summary>Raises the <see cref="GetPageNumberCompleted"/> event.</summary>
    /// <param name="e">The completion data.</param>
    protected virtual void OnGetPageNumberCompleted(GetPageNumberCompletedEventArgs e) => _getPageNumberCompleted?.Invoke(this, e);

    /// <summary>Raises the <see cref="PaginationCompleted"/> event.</summary>
    /// <param name="e">The event data.</param>
    protected virtual void OnPaginationCompleted(EventArgs e) => _paginationCompleted?.Invoke(this, e);

    /// <summary>Raises the <see cref="PaginationProgress"/> event.</summary>
    /// <param name="e">The progress data.</param>
    protected virtual void OnPaginationProgress(PaginationProgressEventArgs e) => _paginationProgress?.Invoke(this, e);
}

#nullable restore annotations

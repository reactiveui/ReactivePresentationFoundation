// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;

namespace System.Windows.Documents;

#nullable disable annotations

/// <summary>Provides the pages of a document for layout and printing.</summary>
public abstract class DocumentPaginator
{
    /// <summary>Stores the handlers for the pages-changed event.</summary>
    private PagesChangedEventHandler _pagesChanged;

    /// <summary>Stores the handlers for the page-count completion event.</summary>
    private AsyncCompletedEventHandler _computePageCountCompleted;

    /// <summary>Stores the handlers for the page-request completion event.</summary>
    private GetPageCompletedEventHandler _getPageCompleted;

    /// <summary>Initializes a new instance of the <see cref="DocumentPaginator"/> class.</summary>
    protected DocumentPaginator()
    {
    }

    /// <summary>Occurs when the pages of the document change.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Roslynator", "RCS1159", Justification = "Preserves the WPF pages-changed event delegate contract.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2304", Justification = "Preserves the WPF pages-changed event delegate contract.")]
    public event PagesChangedEventHandler PagesChanged
    {
        add => _pagesChanged += value;
        remove => _pagesChanged -= value;
    }

    /// <summary>Occurs when an asynchronous page-count computation completes.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Roslynator", "RCS1159", Justification = "Preserves the WPF asynchronous completion delegate contract.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2304", Justification = "Preserves the WPF asynchronous completion delegate contract.")]
    public event AsyncCompletedEventHandler ComputePageCountCompleted
    {
        add => _computePageCountCompleted += value;
        remove => _computePageCountCompleted -= value;
    }

    /// <summary>Occurs when an asynchronous page request completes.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Roslynator", "RCS1159", Justification = "Preserves the WPF page-request event delegate contract.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2304", Justification = "Preserves the WPF page-request event delegate contract.")]
    public event GetPageCompletedEventHandler GetPageCompleted
    {
        add => _getPageCompleted += value;
        remove => _getPageCompleted -= value;
    }

    /// <summary>Gets a value indicating whether the page count is known.</summary>
    public abstract bool IsPageCountValid { get; }

    /// <summary>Gets the number of pages in the document.</summary>
    public abstract int PageCount { get; }

    /// <summary>Gets or sets the size of each page.</summary>
    public abstract Size PageSize { get; set; }

    /// <summary>Gets the source that produced this paginator.</summary>
    public abstract IDocumentPaginatorSource Source { get; }

    /// <summary>Gets a value indicating whether a handler is subscribed to <see cref="PagesChanged"/>, which lets a paginator skip the work that only the event needs.</summary>
    internal bool HasPagesChangedHandlers => _pagesChanged is not null;

    /// <summary>Cancels a pending asynchronous operation. The base paginator runs its operations synchronously, so there is nothing to cancel.</summary>
    /// <param name="userState">The operation identifier to cancel.</param>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "RCS1047", Justification = "Preserves the WPF asynchronous method name.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "SST1321", Justification = "Preserves the WPF asynchronous method name.")]
    public virtual void CancelAsync(object userState)
    {
        _ = userState;
    }

    /// <summary>Computes the page count. The base paginator has no pages to count until a derived paginator overrides this.</summary>
    public virtual void ComputePageCount()
    {
    }

    /// <summary>Computes the page count and raises <see cref="ComputePageCountCompleted"/>.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "RCS1047", Justification = "Preserves the WPF asynchronous method name.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "SST1321", Justification = "Preserves the WPF asynchronous method name.")]
    public virtual void ComputePageCountAsync() => ComputePageCountAsync(null);

    /// <summary>Computes the page count and raises <see cref="ComputePageCountCompleted"/> with an operation identifier.</summary>
    /// <param name="userState">The operation identifier.</param>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "RCS1047", Justification = "Preserves the WPF asynchronous method name.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "SST1321", Justification = "Preserves the WPF asynchronous method name.")]
    public virtual void ComputePageCountAsync(object userState)
    {
        ComputePageCount();
        OnComputePageCountCompleted(new(null, false, userState));
    }

    /// <summary>Gets the page at a zero-based page number.</summary>
    /// <param name="pageNumber">The zero-based page number.</param>
    /// <returns>The requested page.</returns>
    public abstract DocumentPage GetPage(int pageNumber);

    /// <summary>Gets a page and raises <see cref="GetPageCompleted"/>.</summary>
    /// <param name="pageNumber">The zero-based page number.</param>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "RCS1047", Justification = "Preserves the WPF asynchronous method name.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "SST1321", Justification = "Preserves the WPF asynchronous method name.")]
    public virtual void GetPageAsync(int pageNumber) => GetPageAsync(pageNumber, null);

    /// <summary>Gets a page and raises <see cref="GetPageCompleted"/> with an operation identifier.</summary>
    /// <param name="pageNumber">The zero-based page number.</param>
    /// <param name="userState">The operation identifier.</param>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "RCS1047", Justification = "Preserves the WPF asynchronous method name.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "SST1321", Justification = "Preserves the WPF asynchronous method name.")]
    public virtual void GetPageAsync(int pageNumber, object userState)
    {
        var page = GetPage(pageNumber);
        OnGetPageCompleted(new(page, pageNumber, null, false, userState));
    }

    /// <summary>Raises the <see cref="ComputePageCountCompleted"/> event.</summary>
    /// <param name="e">The completion data.</param>
    protected virtual void OnComputePageCountCompleted(AsyncCompletedEventArgs e) => _computePageCountCompleted?.Invoke(this, e);

    /// <summary>Raises the <see cref="GetPageCompleted"/> event.</summary>
    /// <param name="e">The completion data.</param>
    protected virtual void OnGetPageCompleted(GetPageCompletedEventArgs e) => _getPageCompleted?.Invoke(this, e);

    /// <summary>Raises the <see cref="PagesChanged"/> event.</summary>
    /// <param name="e">The changed page range.</param>
    protected virtual void OnPagesChanged(PagesChangedEventArgs e) => _pagesChanged?.Invoke(this, e);
}

#nullable restore annotations

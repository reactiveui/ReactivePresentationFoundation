// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf commit 4726a1a94599e1c2aa090f5326e2ca930f016c7d, PageContentAsyncResult.cs and PageContent.cs.
// Licensed to the .NET Foundation under one or more agreements under the MIT license.
using System.IO;
using System.Windows.Threading;

namespace System.Windows.Documents;

/// <summary>Preserves WPF's dispatcher request snapshots, selective errors, and cancellation state.</summary>
public sealed partial class PageContent
{
    /// <summary>The dispatcher request's canonical mutable loading state.</summary>
    private enum PageRequestStatus
    {
        /// <summary>The request can load its captured child or source.</summary>
        Loading,

        /// <summary>The request was cancelled before successful loading finished.</summary>
        Cancelled,

        /// <summary>The request successfully finished loading.</summary>
        Finished,
    }

    /// <summary>Runs a captured page request without broadening WPF's completion-error catch list.</summary>
    /// <param name="request">The queued request.</param>
    private void DispatchRequest(PageRequest request)
    {
        if (request.Status == PageRequestStatus.Loading)
        {
            try
            {
                request.Result = request.Child ?? LoadExternalPage(request.BaseUri, request.Source!);
                request.Status = PageRequestStatus.Finished;
            }
            catch (ApplicationException exception)
            {
                request.Error = exception;
            }
            catch (FileFormatException exception)
            {
                request.Error = exception;
            }
        }

        CompleteRequest(request);
    }

    /// <summary>Attaches only a current successful result, then releases pending state before notifying.</summary>
    /// <param name="request">The completed or cancelled queued request.</param>
    private void CompleteRequest(PageRequest request)
    {
        if (ReferenceEquals(_request, request) && request.Result is { } page)
        {
            AddLogicalChild(page);
            _pageReference = new(page);
        }

        // WPF releases the pending field even for a stale callback after cancellation and reentry.
        _request = null;
        GetPageRootCompleted?.Invoke(this, new(request.Result, request.Error, request.Status == PageRequestStatus.Cancelled, null));
    }

    /// <summary>Captures immutable input identity while retaining mutable result and cancellation state.</summary>
    /// <param name="child">The inline child captured when enqueued.</param>
    /// <param name="baseUri">The captured referring base URI.</param>
    /// <param name="source">The resolved source URI captured when enqueued.</param>
    private sealed class PageRequest(FixedPage? child, Uri? baseUri, Uri? source)
    {
        /// <summary>Gets the inline child captured at enqueue time.</summary>
        internal FixedPage? Child { get; } = child;

        /// <summary>Gets the referring base URI captured at enqueue time.</summary>
        internal Uri? BaseUri { get; } = baseUri;

        /// <summary>Gets the resolved source URI captured at enqueue time.</summary>
        internal Uri? Source { get; } = source;

        /// <summary>Gets or sets the mutable loading state.</summary>
        internal PageRequestStatus Status { get; set; }

        /// <summary>Gets or sets the page produced by dispatch.</summary>
        internal FixedPage? Result { get; set; }

        /// <summary>Gets or sets the selectively caught completion error.</summary>
        internal Exception? Error { get; set; }

        /// <summary>Gets or sets the queued dispatcher operation.</summary>
        internal DispatcherOperation Operation { get; set; } = null!;
    }
}

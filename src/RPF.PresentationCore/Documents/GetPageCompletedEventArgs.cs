// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// Adapted from dotnet/wpf v10.0.13, commit 4726a1a94599e1c2aa090f5326e2ca930f016c7d.
namespace System.Windows.Documents;

#nullable disable annotations

/// <summary>Provides the result of an asynchronous document-page request.</summary>
public class GetPageCompletedEventArgs : System.ComponentModel.AsyncCompletedEventArgs
{
    /// <summary>The requested page.</summary>
    private readonly DocumentPage _page;

    /// <summary>The zero-based page number.</summary>
    private readonly int _pageNumber;

    /// <summary>Initializes a new instance of the <see cref="GetPageCompletedEventArgs"/> class.</summary>
    /// <param name="page">The requested page.</param>
    /// <param name="pageNumber">The zero-based page number.</param>
    /// <param name="error">The asynchronous operation error.</param>
    /// <param name="cancelled">Whether the operation was cancelled.</param>
    /// <param name="userState">The asynchronous operation identifier.</param>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST2241", Justification = "Explicit constructor preserves canonical public metadata without synthesized member attributes.")]
    public GetPageCompletedEventArgs(DocumentPage page, int pageNumber, Exception error, bool cancelled, object userState)
        : base(error, cancelled, userState)
    {
        _page = page;
        _pageNumber = pageNumber;
    }

    /// <summary>Gets the requested page after checking operation completion.</summary>
    public DocumentPage DocumentPage
    {
        get
        {
            RaiseExceptionIfNecessary();
            return _page;
        }
    }

    /// <summary>Gets the requested page number after checking operation completion.</summary>
    public int PageNumber
    {
        get
        {
            RaiseExceptionIfNecessary();
            return _pageNumber;
        }
    }
}

/// <summary>Handles completion of an asynchronous document-page request.</summary>
/// <param name="sender">The event sender.</param>
/// <param name="e">The operation result.</param>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "CA1711", Justification = "The delegate name preserves the canonical WPF public contract.")]
public delegate void GetPageCompletedEventHandler(object sender, GetPageCompletedEventArgs e);

#nullable restore annotations

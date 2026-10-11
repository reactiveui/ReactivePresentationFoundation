// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// Adapted from dotnet/wpf v10.0.0; retained source and license:
// validation/COHORTS.md (cohort GetPageNumberCompletedEventArgsParityV1434); license: third-party/dotnet-wpf/LICENSE.TXT.
namespace System.Windows.Documents;

#nullable disable annotations

/// <summary>Provides the result of an asynchronous page number request.</summary>
public class GetPageNumberCompletedEventArgs : System.ComponentModel.AsyncCompletedEventArgs
{
    /// <summary>The requested content position.</summary>
    private readonly ContentPosition _contentPosition;

    /// <summary>The resulting page number.</summary>
    private readonly int _pageNumber;

    /// <summary>Initializes a new instance of the <see cref="GetPageNumberCompletedEventArgs"/> class.</summary>
    /// <param name="contentPosition">The requested content position.</param>
    /// <param name="pageNumber">The resulting page number.</param>
    /// <param name="error">The asynchronous operation error.</param>
    /// <param name="cancelled">Whether the operation was cancelled.</param>
    /// <param name="userState">The asynchronous operation identifier.</param>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST2241", Justification = "Explicit constructor preserves canonical public metadata without synthesized member attributes.")]
    public GetPageNumberCompletedEventArgs(ContentPosition contentPosition, int pageNumber, Exception error, bool cancelled, object userState)
        : base(error, cancelled, userState)
    {
        _contentPosition = contentPosition;
        _pageNumber = pageNumber;
    }

    /// <summary>Gets the requested content position after checking operation completion.</summary>
    public ContentPosition ContentPosition
    {
        get
        {
            RaiseExceptionIfNecessary();
            return _contentPosition;
        }
    }

    /// <summary>Gets the resulting page number after checking operation completion.</summary>
    public int PageNumber
    {
        get
        {
            RaiseExceptionIfNecessary();
            return _pageNumber;
        }
    }
}

/// <summary>Handles completion of an asynchronous page number request.</summary>
/// <param name="sender">The event sender.</param>
/// <param name="e">The operation result.</param>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "CA1711", Justification = "The delegate name preserves the canonical WPF public contract.")]
public delegate void GetPageNumberCompletedEventHandler(object sender, GetPageNumberCompletedEventArgs e);

#nullable restore annotations

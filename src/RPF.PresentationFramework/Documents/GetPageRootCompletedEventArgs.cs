// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// Adapted from dotnet/wpf v10.0.13, PageContent.cs.
namespace System.Windows.Documents;

#nullable disable annotations

/// <summary>Provides the result of an asynchronous page-root request.</summary>
public sealed class GetPageRootCompletedEventArgs : AsyncCompletedEventArgs
{
    /// <summary>The page returned by the operation.</summary>
    private readonly FixedPage _page;

    /// <summary>Initializes a new instance of the <see cref="GetPageRootCompletedEventArgs"/> class.</summary>
    /// <param name="page">The resulting page.</param>
    /// <param name="error">The operation error.</param>
    /// <param name="cancelled">Whether the operation was cancelled.</param>
    /// <param name="userToken">The caller's operation token.</param>
    internal GetPageRootCompletedEventArgs(FixedPage page, Exception error, bool cancelled, object userToken)
        : base(error, cancelled, userToken) => _page = page;

    /// <summary>Gets the requested page after checking the operation's completion status.</summary>
    public FixedPage Result
    {
        get
        {
            RaiseExceptionIfNecessary();
            return _page;
        }
    }
}

/// <summary>Handles completion of an asynchronous page-root request.</summary>
/// <param name="sender">The event sender.</param>
/// <param name="e">The operation result.</param>
[SuppressMessage("Naming", "CA1711:Identifiers should not have incorrect suffix", Justification = "WPF defines this public delegate name.")]
public delegate void GetPageRootCompletedEventHandler(object sender, GetPageRootCompletedEventArgs e);

#nullable restore annotations

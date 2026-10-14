// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation;

/// <summary>Allows cancellation before an engine accepts a navigation.</summary>
/// <param name="uri">The proposed document URI.</param>
/// <param name="navigationMode">The history operation.</param>
public sealed class BrowserNavigatingEventArgs(Uri? uri, NavigationMode navigationMode) : CancelEventArgs
{
    /// <summary>Gets the proposed document URI.</summary>
    public Uri? Uri { get; } = uri;

    /// <summary>Gets the history operation.</summary>
    public NavigationMode NavigationMode { get; } = navigationMode;
}

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation;

/// <summary>Reports an engine navigation.</summary>
/// <param name="uri">The committed document URI.</param>
public sealed class BrowserNavigationEventArgs(Uri? uri) : EventArgs
{
    /// <summary>Gets the committed document URI.</summary>
    public Uri? Uri { get; } = uri;
}

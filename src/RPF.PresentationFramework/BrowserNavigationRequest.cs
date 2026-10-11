// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation;

/// <summary>Stores a navigation request and its independently owned POST payload.</summary>
public sealed class BrowserNavigationRequest
{
    /// <summary>Initializes a new instance of the <see cref="BrowserNavigationRequest"/> class.</summary>
    /// <param name="uri">The destination.</param>
    /// <param name="targetFrameName">The optional target frame.</param>
    /// <param name="postData">The optional POST bytes.</param>
    /// <param name="additionalHeaders">The optional request headers.</param>
    public BrowserNavigationRequest(Uri uri, string? targetFrameName, byte[]? postData, string? additionalHeaders)
    {
        ArgumentNullException.ThrowIfNull(uri);
        Uri = uri;
        TargetFrameName = targetFrameName;
        PostData = postData is null ? (ReadOnlyMemory<byte>?)null : new ReadOnlyMemory<byte>((byte[])postData.Clone());
        AdditionalHeaders = additionalHeaders;
    }

    /// <summary>Gets the destination.</summary>
    public Uri Uri { get; }

    /// <summary>Gets the optional target frame.</summary>
    public string? TargetFrameName { get; }

    /// <summary>Gets the independently owned POST bytes.</summary>
    public ReadOnlyMemory<byte>? PostData { get; }

    /// <summary>Gets the additional headers.</summary>
    public string? AdditionalHeaders { get; }
}

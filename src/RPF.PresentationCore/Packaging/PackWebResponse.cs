// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Net;

namespace System.IO.Packaging;

/// <summary>Holds the stream of a package part that a pack web request read.</summary>
public sealed class PackWebResponse : WebResponse
{
    /// <summary>The stream of the part.</summary>
    private readonly Stream _stream;

    /// <summary>The content type of the part.</summary>
    private readonly string? _contentType;

    /// <summary>The URI of the response.</summary>
    private readonly Uri _responseUri;

    /// <summary>Initializes a new instance of the <see cref="PackWebResponse"/> class for a part stream.</summary>
    /// <param name="responseUri">The pack URI of the part.</param>
    /// <param name="contentType">The content type of the part.</param>
    /// <param name="stream">The stream of the part.</param>
    internal PackWebResponse(Uri responseUri, string? contentType, Stream stream)
    {
        _responseUri = responseUri;
        _contentType = contentType;
        _stream = stream;
    }

    /// <summary>Gets the length of the part, or -1 when the stream cannot report its length.</summary>
    public override long ContentLength => _stream.CanSeek ? _stream.Length : -1;

    /// <summary>Gets the content type of the part, or an empty string when the part has none.</summary>
    public override string ContentType => _contentType ?? string.Empty;

    /// <summary>Gets the response headers, which pack responses leave empty.</summary>
    public override WebHeaderCollection Headers { get; } = new();

    /// <summary>Gets the response that this one wraps, which pack responses do not have.</summary>
    public WebResponse? InnerResponse => null;

    /// <summary>Gets whether the response came from a cache, which pack responses never do.</summary>
    public override bool IsFromCache => false;

    /// <summary>Gets the pack URI of the response.</summary>
    public override Uri ResponseUri => _responseUri;

    /// <summary>Closes the response and the part stream.</summary>
    public override void Close() => _stream.Dispose();

    /// <summary>Gets the stream of the part.</summary>
    /// <returns>The part stream.</returns>
    public override Stream GetResponseStream() => _stream;

    /// <summary>Releases the part stream.</summary>
    /// <param name="disposing">True when called from <see cref="IDisposable.Dispose"/>.</param>
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _stream.Dispose();
        }

        base.Dispose(disposing);
    }
}

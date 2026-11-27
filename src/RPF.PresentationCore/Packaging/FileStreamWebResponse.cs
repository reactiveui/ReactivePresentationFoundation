// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Net;

namespace System.IO.Packaging;

/// <summary>Holds the stream of a file that a <see cref="FileStreamWebRequest"/> opened.</summary>
internal sealed class FileStreamWebResponse : WebResponse
{
    /// <summary>The URI of the file.</summary>
    private readonly Uri _responseUri;

    /// <summary>The stream of the file.</summary>
    private readonly FileStream _stream;

    /// <summary>The content type that the extension of the file gives.</summary>
    private readonly string _contentType;

    /// <summary>Initializes a new instance of the <see cref="FileStreamWebResponse"/> class.</summary>
    /// <param name="responseUri">The URI of the file.</param>
    /// <param name="stream">The opened file.</param>
    internal FileStreamWebResponse(Uri responseUri, FileStream stream)
    {
        _responseUri = responseUri;
        _stream = stream;
        _contentType = PackApplicationParts.ContentTypeOf(stream.Name);
    }

    /// <summary>Gets the length of the file.</summary>
    public override long ContentLength => _stream.Length;

    /// <summary>Gets the content type that the extension of the file gives.</summary>
    public override string ContentType => _contentType;

    /// <summary>Gets the headers, which hold the length and the content type.</summary>
    public override WebHeaderCollection Headers => field ??= new()
    {
        { HttpResponseHeader.ContentLength, ContentLength.ToString(Globalization.CultureInfo.InvariantCulture) },
        { HttpResponseHeader.ContentType, ContentType },
    };

    /// <summary>Gets the URI of the file.</summary>
    public override Uri ResponseUri => _responseUri;

    /// <summary>Gets the stream of the file.</summary>
    /// <returns>The file stream.</returns>
    public override Stream GetResponseStream() => _stream;

    /// <summary>Closes the file stream.</summary>
    public override void Close() => _stream.Dispose();
}

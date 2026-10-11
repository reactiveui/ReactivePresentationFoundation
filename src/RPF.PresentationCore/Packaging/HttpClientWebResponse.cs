// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Net;

namespace System.IO.Packaging;

/// <summary>Holds the response of an <see cref="HttpClientWebRequest"/>.</summary>
internal sealed class HttpClientWebResponse : WebResponse
{
    /// <summary>The length that a response reports when the server did not send it.</summary>
    private const long UnknownLength = -1;

    /// <summary>The response of the client.</summary>
    private readonly HttpResponseMessage _message;

    /// <summary>The URI of the request, which names the response when the client reports none.</summary>
    private readonly Uri _requestUri;

    /// <summary>The body stream, opened on first use.</summary>
    private Stream? _stream;

    /// <summary>Initializes a new instance of the <see cref="HttpClientWebResponse"/> class.</summary>
    /// <param name="message">The response of the client.</param>
    /// <param name="requestUri">The URI of the request.</param>
    internal HttpClientWebResponse(HttpResponseMessage message, Uri requestUri)
    {
        _message = message;
        _requestUri = requestUri;
    }

    /// <summary>Gets the status of the response.</summary>
    public HttpStatusCode StatusCode => _message.StatusCode;

    /// <summary>Gets the length of the body, or -1 when the server did not send it.</summary>
    public override long ContentLength => _message.Content.Headers.ContentLength ?? UnknownLength;

    /// <summary>Gets the content type, or an empty string when the server did not send it.</summary>
    public override string ContentType => _message.Content.Headers.ContentType?.ToString() ?? string.Empty;

    /// <summary>Gets the headers of the response and of its content.</summary>
    public override WebHeaderCollection Headers
    {
        get
        {
            if (field is not null)
            {
                return field;
            }

            field = [];
            Append(field, _message.Headers);
            Append(field, _message.Content.Headers);
            return field;
        }
    }

    /// <summary>Gets the URI that answered the request.</summary>
    public override Uri ResponseUri => _message.RequestMessage?.RequestUri ?? _requestUri;

    /// <summary>Gets the stream of the body.</summary>
    /// <returns>The body stream.</returns>
    public override Stream GetResponseStream() => _stream ??= _message.Content.ReadAsStream();

    /// <summary>Closes the body stream and the response of the client.</summary>
    public override void Close()
    {
        _stream?.Dispose();
        _message.Dispose();
    }

    /// <summary>Copies headers into a collection.</summary>
    /// <param name="target">The collection.</param>
    /// <param name="source">The headers to copy.</param>
    private static void Append(WebHeaderCollection target, IEnumerable<KeyValuePair<string, IEnumerable<string>>> source)
    {
        foreach (var header in source)
        {
            target.Add(header.Key, string.Join(",", header.Value));
        }
    }
}

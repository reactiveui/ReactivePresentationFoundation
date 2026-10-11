// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Net;
using System.Net.Http;

namespace System.Printing.Spooling.Ipp;

/// <summary>The body of an HTTP request that carries an IPP request and the document data that follows it.</summary>
internal sealed class IppContent : HttpContent
{
    /// <summary>The encoded IPP request.</summary>
    private readonly byte[] _message;

    /// <summary>Copies the document data to the request; null for a request without a document. The caller keeps the document stream.</summary>
    private readonly Func<Stream, CancellationToken, Task>? _copyDocument;

    /// <summary>Copies the document data to the request without waiting asynchronously; null for a request without a document.</summary>
    private readonly Action<Stream>? _copyDocumentNow;

    /// <summary>The number of bytes of the document data; null when the stream cannot tell.</summary>
    private readonly long? _documentLength;

    /// <summary>Initializes a new instance of the <see cref="IppContent"/> class.</summary>
    /// <param name="request">The IPP request.</param>
    /// <param name="document">The document data, read from its current position; null for none. The caller keeps the stream.</param>
    internal IppContent(IppMessage request, Stream? document)
    {
        using var buffer = new MemoryStream();
        IppCodec.Write(buffer, request);
        _message = buffer.ToArray();
        Headers.ContentType = new("application/ipp");
        if (document is null)
        {
            _documentLength = 0;
            return;
        }

        _copyDocument = document.CopyToAsync;
        _copyDocumentNow = document.CopyTo;
        _documentLength = document.CanSeek ? document.Length - document.Position : null;
    }

    /// <inheritdoc/>
    protected override void SerializeToStream(Stream stream, TransportContext? context, CancellationToken cancellationToken)
    {
        stream.Write(_message);
        _copyDocumentNow?.Invoke(stream);
    }

    /// <inheritdoc/>
    protected override Task SerializeToStreamAsync(Stream stream, TransportContext? context) => SerializeToStreamAsync(stream, context, CancellationToken.None);

    /// <inheritdoc/>
    protected override async Task SerializeToStreamAsync(Stream stream, TransportContext? context, CancellationToken cancellationToken)
    {
        await stream.WriteAsync(_message, cancellationToken).ConfigureAwait(false);
        if (_copyDocument is null)
        {
            return;
        }

        await _copyDocument(stream, cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc/>
    protected override bool TryComputeLength(out long length)
    {
        length = _message.Length + _documentLength.GetValueOrDefault();
        return _documentLength is not null;
    }
}

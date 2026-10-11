// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/System/IO/Packaging/PackWebResponse.cs.
using System.Net;

namespace System.IO.Packaging;

/// <summary>Holds the stream of a package part that a pack web request read.</summary>
public sealed class PackWebResponse : WebResponse
{
    /// <summary>The length that a response reports when its stream cannot tell it.</summary>
    private const long UnknownLength = -1;

    /// <summary>The URI of the request.</summary>
    private readonly Uri _uri;

    /// <summary>The name of the part, or null for the whole package.</summary>
    private readonly Uri? _partName;

    /// <summary>The response of the inner request, or null when no inner request was made.</summary>
    private readonly WebResponse? _innerResponse;

    /// <summary>The package that was opened from the inner response, or null.</summary>
    private readonly Package? _openedPackage;

    /// <summary>The content type of the part.</summary>
    private readonly string _contentType;

    /// <summary>Whether the part came from a package that is stored by the application.</summary>
    private readonly bool _fromCache;

    /// <summary>The stream of the part.</summary>
    private Stream? _stream;

    /// <summary>Whether the response was closed.</summary>
    private bool _disposed;

    /// <summary>Initializes a new instance of the <see cref="PackWebResponse"/> class.</summary>
    /// <param name="uri">The pack URI of the request.</param>
    /// <param name="partName">The name of the part, or null for the whole package.</param>
    /// <param name="contentType">The content type of the part.</param>
    /// <param name="stream">The stream of the part.</param>
    /// <param name="innerResponse">The response of the inner request, or null.</param>
    /// <param name="openedPackage">The package that was opened from the inner response, or null.</param>
    private PackWebResponse(Uri uri, Uri? partName, string contentType, Stream stream, WebResponse? innerResponse, Package? openedPackage)
    {
        _uri = uri;
        _partName = partName;
        _contentType = contentType;
        _stream = stream;
        _innerResponse = innerResponse;
        _openedPackage = openedPackage;
        _fromCache = innerResponse is null;
    }

    /// <summary>Gets the length of the part, or -1 when the stream cannot report its length.</summary>
    public override long ContentLength
    {
        get
        {
            ThrowIfDisposed();
            return _stream!.CanSeek ? _stream.Length : UnknownLength;
        }
    }

    /// <summary>Gets the content type of the part.</summary>
    public override string ContentType
    {
        get
        {
            ThrowIfDisposed();
            return _contentType;
        }
    }

    /// <summary>Gets the response headers, which are those of the inner response, or empty for a stored package.</summary>
    public override WebHeaderCollection Headers
    {
        get
        {
            ThrowIfDisposed();
            return _innerResponse?.Headers ?? [];
        }
    }

    /// <summary>Gets the response of the inner request, which a stored package or the application does not have.</summary>
    public WebResponse? InnerResponse
    {
        get
        {
            ThrowIfDisposed();
            return _innerResponse;
        }
    }

    /// <summary>Gets a value indicating whether the response came from a cache.</summary>
    public override bool IsFromCache
    {
        get
        {
            ThrowIfDisposed();
            return _fromCache || _innerResponse!.IsFromCache;
        }
    }

    /// <summary>Gets the pack URI of the response.</summary>
    public override Uri ResponseUri
    {
        get
        {
            ThrowIfDisposed();
            if (_innerResponse is null)
            {
                return _uri;
            }

            return _partName is null ? PackUriHelper.Create(_innerResponse.ResponseUri) : PackUriHelper.Create(_innerResponse.ResponseUri, _partName);
        }
    }

    /// <summary>Gets the stream of the part.</summary>
    /// <returns>The part stream.</returns>
    public override Stream GetResponseStream()
    {
        ThrowIfDisposed();
        return _stream!;
    }

    /// <summary>Closes the response, the part stream, the opened package and the inner response.</summary>
    public override void Close()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _stream?.Dispose();
        _stream = null;
        _openedPackage?.Close();
        _innerResponse?.Dispose();
    }

    /// <summary>Creates a response for a stream of the application.</summary>
    /// <param name="uri">The pack URI of the request.</param>
    /// <param name="contentType">The content type of the part.</param>
    /// <param name="stream">The stream of the part.</param>
    /// <returns>The response.</returns>
    internal static PackWebResponse FromStream(Uri uri, string contentType, Stream stream) => new(uri, null, contentType, stream, null, null);

    /// <summary>Creates a response for a part of a package that the application stores.</summary>
    /// <param name="uri">The pack URI of the request.</param>
    /// <param name="partName">The name of the part.</param>
    /// <param name="package">The package.</param>
    /// <returns>The response.</returns>
    /// <exception cref="WebException">The package has no such part.</exception>
    internal static PackWebResponse FromPackage(Uri uri, Uri partName, Package package)
    {
        lock (package)
        {
            if (!package.PartExists(partName))
            {
                throw new WebException("The package has no part at the pack URI.", WebExceptionStatus.ProtocolError);
            }

            var part = package.GetPart(partName);
            return new(uri, null, part.ContentType, Seekable(part.GetStream(FileMode.Open, FileAccess.Read)), null, null);
        }
    }

    /// <summary>Creates a response from the package that the inner request returns.</summary>
    /// <param name="uri">The pack URI of the request.</param>
    /// <param name="partName">The name of the part, or null for the whole package.</param>
    /// <param name="request">The inner request.</param>
    /// <returns>The response.</returns>
    /// <exception cref="WebException">The package has no such part.</exception>
    internal static PackWebResponse FromInnerRequest(Uri uri, Uri? partName, WebRequest request)
    {
        var response = request.GetResponse();
        try
        {
            var container = Seekable(response.GetResponseStream());
            if (partName is null)
            {
                return new(uri, null, response.ContentType, container, response, null);
            }

            var package = Package.Open(container, FileMode.Open, FileAccess.Read);
            if (!package.PartExists(partName))
            {
                package.Close();
                throw new WebException("The package has no part at the pack URI.", WebExceptionStatus.ProtocolError);
            }

            var part = package.GetPart(partName);
            return new(uri, partName, part.ContentType, Seekable(part.GetStream(FileMode.Open, FileAccess.Read)), response, package);
        }
        catch
        {
            response.Dispose();
            throw;
        }
    }

    /// <summary>Returns a seekable stream with the content of a stream.</summary>
    /// <param name="stream">The stream.</param>
    /// <returns>The stream itself when it can seek; otherwise a memory copy.</returns>
    private static Stream Seekable(Stream stream)
    {
        if (stream.CanSeek)
        {
            return stream;
        }

        var copy = new MemoryStream();
        using (stream)
        {
            stream.CopyTo(copy);
        }

        copy.Position = 0;
        return copy;
    }

    /// <summary>Refuses access after the response was closed.</summary>
    private void ThrowIfDisposed() => ObjectDisposedException.ThrowIf(_disposed, this);
}

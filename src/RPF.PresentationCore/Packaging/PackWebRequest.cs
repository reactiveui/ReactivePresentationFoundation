// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Net;
using System.Net.Cache;

namespace System.IO.Packaging;

/// <summary>Reads a part of a package that is stored in <see cref="PackageStore"/> through a pack URI.</summary>
public sealed class PackWebRequest : WebRequest
{
    /// <summary>The timeout that a new request starts with, in milliseconds.</summary>
    private const int DefaultTimeoutMilliseconds = 100_000;

    /// <summary>Initializes a new instance of the <see cref="PackWebRequest"/> class for a pack URI.</summary>
    /// <param name="requestUri">The pack URI.</param>
    internal PackWebRequest(Uri requestUri)
    {
        if (!string.Equals(requestUri.Scheme, PackUriHelper.UriSchemePack, StringComparison.OrdinalIgnoreCase))
        {
            throw new ArgumentException("The URI must use the pack scheme.", nameof(requestUri));
        }

        RequestUri = requestUri;
    }

    /// <summary>Gets or sets the cache policy, which packages do not use.</summary>
    public override RequestCachePolicy? CachePolicy { get; set; }

    /// <summary>Gets or sets the name of the connection group, which packages do not use.</summary>
    public override string? ConnectionGroupName { get; set; }

    /// <summary>Gets or sets the length of the request body, which packages do not use.</summary>
    public override long ContentLength { get; set; }

    /// <summary>Gets or sets the content type of the request body, which packages do not use.</summary>
    public override string? ContentType { get; set; }

    /// <summary>Gets or sets the credentials, which packages do not use.</summary>
    public override ICredentials? Credentials { get; set; }

    /// <summary>Gets or sets the request headers.</summary>
    public override WebHeaderCollection Headers { get; set; } = new();

    /// <summary>Gets or sets the request method, which is GET for reading a part.</summary>
    public override string Method { get; set; } = "GET";

    /// <summary>Gets or sets whether the request authenticates before it is challenged, which packages do not use.</summary>
    public override bool PreAuthenticate { get; set; }

    /// <summary>Gets or sets the proxy, which packages do not use.</summary>
    public override IWebProxy? Proxy { get; set; }

    /// <summary>Gets the pack URI of the request.</summary>
    public override Uri RequestUri { get; }

    /// <summary>Gets or sets the time to wait for the request, in milliseconds.</summary>
    public override int Timeout { get; set; } = DefaultTimeoutMilliseconds;

    /// <summary>Gets or sets whether the default credentials are used, which packages do not use.</summary>
    public override bool UseDefaultCredentials { get; set; }

    /// <summary>Gets the request that is wrapped by this one, which packages do not have.</summary>
    /// <returns>Never returns; packages do not wrap another request.</returns>
    /// <exception cref="NotSupportedException">Always thrown, because a package part has no inner request.</exception>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "CA1024", Justification = "WPF 10.0.13 declares GetInnerRequest as a method, so the public surface keeps it.")]
    public WebRequest GetInnerRequest() =>
        throw new NotSupportedException("A pack request has no inner request.");

    /// <summary>Gets a stream to write the request body to, which packages do not accept.</summary>
    /// <returns>Never returns; packages are read-only through pack URIs.</returns>
    /// <exception cref="NotSupportedException">Always thrown, because pack URIs are read-only.</exception>
    public override Stream GetRequestStream() =>
        throw new NotSupportedException("Pack URIs are read-only.");

    /// <summary>Gets the response that holds the stream of the part that the pack URI names.</summary>
    /// <returns>The response for the part.</returns>
    /// <exception cref="NotSupportedException">The method is not GET.</exception>
    /// <exception cref="WebException">The package or the part is not stored.</exception>
    public override WebResponse GetResponse()
    {
        if (!string.Equals(Method, "GET", StringComparison.OrdinalIgnoreCase))
        {
            throw new NotSupportedException("Pack URIs can only be read with GET.");
        }

        var package = PackageStore.GetPackage(PackUriHelper.GetPackageUri(RequestUri))
            ?? throw new WebException("No package is stored under the pack URI.", WebExceptionStatus.ConnectFailure);
        var partUri = PackUriHelper.GetPartUri(RequestUri)
            ?? throw new WebException("The pack URI names no part.", WebExceptionStatus.ProtocolError);
        if (!package.PartExists(partUri))
        {
            throw new WebException("The package has no part at the pack URI.", WebExceptionStatus.ProtocolError);
        }

        var part = package.GetPart(partUri);
        return new PackWebResponse(RequestUri, part.ContentType, part.GetStream(FileMode.Open, FileAccess.Read));
    }
}

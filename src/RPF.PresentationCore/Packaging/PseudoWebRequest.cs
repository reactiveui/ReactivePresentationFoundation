// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/MS/Internal/IO/Packaging/PseudoWebRequest.cs.
using System.Net;
using System.Net.Cache;

namespace System.IO.Packaging;

/// <summary>Holds the request settings of a package location that no request type serves.</summary>
internal sealed class PseudoWebRequest : WebRequest
{
    /// <summary>The timeout of the HTTP request type, in milliseconds.</summary>
    private const int HttpTimeoutMilliseconds = 100_000;

    /// <summary>The length that a request without a body reports.</summary>
    private const long NoContentLength = -1;

    /// <summary>The URI of the package location.</summary>
    private readonly Uri _innerUri;

    /// <summary>The request method.</summary>
    private string? _method;

    /// <summary>The time to wait, in milliseconds.</summary>
    private int _timeout;

    /// <summary>Initializes a new instance of the <see cref="PseudoWebRequest"/> class.</summary>
    /// <param name="packageUri">The URI of the package location.</param>
    internal PseudoWebRequest(Uri packageUri)
    {
        _innerUri = packageUri;
        var isHttp = IsScheme(Uri.UriSchemeHttp);
        _timeout = isHttp ? HttpTimeoutMilliseconds : System.Threading.Timeout.Infinite;
        _method = isHttp ? WebRequestMethods.Http.Get : FtpMethod();
    }

    /// <summary>Gets or sets the cache policy, which the pack request handles itself.</summary>
    public override RequestCachePolicy? CachePolicy { get; set; }

    /// <summary>Gets or sets the name of the connection group.</summary>
    public override string? ConnectionGroupName { get; set; } = string.Empty;

    /// <summary>Gets or sets the length of the request body, which is never sent.</summary>
    /// <exception cref="NotSupportedException">The value is set.</exception>
    public override long ContentLength
    {
        get => NoContentLength;
        set => throw new NotSupportedException();
    }

    /// <summary>Gets or sets the content type of the request.</summary>
    public override string? ContentType { get; set; }

    /// <summary>Gets or sets the credentials.</summary>
    public override ICredentials? Credentials { get; set; }

    /// <summary>Gets or sets the request headers.</summary>
    public override WebHeaderCollection Headers
    {
        get => field ??= [];
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            field = value;
        }
    }

    /// <summary>Gets or sets the request method.</summary>
    public override string Method
    {
        get => _method!;
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            _method = value;
        }
    }

    /// <summary>Gets or sets whether the request authenticates before it is challenged.</summary>
    public override bool PreAuthenticate { get; set; }

    /// <summary>Gets or sets the proxy.</summary>
    public override IWebProxy? Proxy
    {
        get => field ??= DefaultWebProxy;
        set => field = value;
    }

    /// <summary>Gets or sets the time to wait, in milliseconds.</summary>
    public override int Timeout
    {
        get => _timeout;
        set
        {
            if (value != System.Threading.Timeout.Infinite)
            {
                ArgumentOutOfRangeException.ThrowIfNegative(value);
            }

            _timeout = value;
        }
    }

    /// <summary>Gets or sets whether the default credentials are used.</summary>
    /// <exception cref="NotSupportedException">The package location is an FTP location.</exception>
    public override bool UseDefaultCredentials
    {
        get
        {
            ThrowIfFtp();
            return field;
        }

        set
        {
            ThrowIfFtp();
            field = value;
        }
    }

    /// <summary>Gets a stream to write the request body to, which packages do not accept.</summary>
    /// <returns>Never returns.</returns>
    public override Stream GetRequestStream() => throw new NotSupportedException();

    /// <summary>Gets a response, which the pack request creates itself.</summary>
    /// <returns>Never returns.</returns>
    public override WebResponse GetResponse() => throw new NotSupportedException();

    /// <summary>Gets the default method of an FTP location.</summary>
    /// <returns>The download method for an FTP location; otherwise null.</returns>
    private string? FtpMethod() => IsScheme(Uri.UriSchemeFtp) ? WebRequestMethods.Ftp.DownloadFile : null;

    /// <summary>Determines whether the package location has a scheme.</summary>
    /// <param name="scheme">The scheme.</param>
    /// <returns>Whether the package location uses the scheme.</returns>
    private bool IsScheme(string scheme) => string.Equals(_innerUri.Scheme, scheme, StringComparison.Ordinal);

    /// <summary>Refuses the default credentials for an FTP location.</summary>
    private void ThrowIfFtp()
    {
        if (!IsScheme(Uri.UriSchemeFtp))
        {
            return;
        }

        throw new NotSupportedException();
    }
}

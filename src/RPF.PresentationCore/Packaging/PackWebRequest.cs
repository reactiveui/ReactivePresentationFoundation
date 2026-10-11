// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/System/IO/Packaging/PackWebRequest.cs.
using System.Net;
using System.Net.Cache;

namespace System.IO.Packaging;

/// <summary>Reads a part of a package through a pack URI, from a registered package, from the application, or from the inner request.</summary>
public sealed class PackWebRequest : WebRequest
{
    /// <summary>The message of the error for a cache-only request whose package is not stored.</summary>
    private const string NotInCacheMessage = "Current CachePolicy is CacheOnly but the requested resource does not exist in the cache.";

    /// <summary>The message of the error for a cache policy that packages do not support.</summary>
    private const string IllegalCachePolicyMessage = "Cache policy is not valid.";

    /// <summary>The message of the error for a bypassed cache and an inner request that cannot be created.</summary>
    private const string SchemaInvalidMessage =
        "Cannot resolve current inner request URI schema. Bypass cache only for resolvable schema types such as http, ftp, or file.";

    /// <summary>The cache policy that a new request starts with.</summary>
    private static readonly RequestCachePolicy DefaultPolicy = new(RequestCacheLevel.CacheIfAvailable);

    /// <summary>The pack URI of the request.</summary>
    private readonly Uri _uri;

    /// <summary>The URI of the package.</summary>
    private readonly Uri _innerUri;

    /// <summary>The name of the part, or null for the whole package.</summary>
    private readonly Uri? _partName;

    /// <summary>The package that serves the request, or null when none was found.</summary>
    private readonly Package? _cacheEntry;

    /// <summary>The application location that serves the request, or null when none applies.</summary>
    private readonly PackApplicationParts.Location? _location;

    /// <summary>The request of the package location, or a stand-in when that location has no request type.</summary>
    private WebRequest? _webRequest;

    /// <summary>The cache policy of this request.</summary>
    private RequestCachePolicy _cachePolicy = DefaultPolicy;

    /// <summary>Initializes a new instance of the <see cref="PackWebRequest"/> class.</summary>
    /// <param name="uri">The pack URI.</param>
    /// <param name="packageUri">The URI of the package.</param>
    /// <param name="partName">The name of the part, or null for the whole package.</param>
    /// <param name="cacheEntry">The package that serves the request, or null.</param>
    /// <param name="location">The application location that serves the request, or null.</param>
    internal PackWebRequest(Uri uri, Uri packageUri, Uri? partName, Package? cacheEntry, PackApplicationParts.Location? location)
    {
        _uri = uri;
        _innerUri = packageUri;
        _partName = partName;
        _cacheEntry = cacheEntry;
        _location = location;
    }

    /// <summary>Gets or sets the cache policy of this request, which differs from the policy of the inner request.</summary>
    /// <exception cref="WebException">The cache level is not one that packages support.</exception>
    public override RequestCachePolicy? CachePolicy
    {
        get => _cachePolicy;
        set
        {
            if (value is null)
            {
                _cachePolicy = DefaultPolicy;
                return;
            }

            if (value.Level is not (RequestCacheLevel.BypassCache or RequestCacheLevel.CacheOnly or RequestCacheLevel.CacheIfAvailable))
            {
                throw new WebException(IllegalCachePolicyMessage);
            }

            _cachePolicy = value;
        }
    }

    /// <summary>Gets or sets the name of the connection group of the inner request.</summary>
    public override string? ConnectionGroupName
    {
        get => GetRequest().ConnectionGroupName;
        set => GetRequest().ConnectionGroupName = value;
    }

    /// <summary>Gets or sets the length of the request body, which packages do not accept.</summary>
    /// <exception cref="NotSupportedException">The value is set.</exception>
    public override long ContentLength
    {
        get => GetRequest().ContentLength;
        set => throw new NotSupportedException();
    }

    /// <summary>Gets or sets the content type of the inner request.</summary>
    public override string? ContentType
    {
        get => GetRequest().ContentType;
        set => GetRequest().ContentType = value;
    }

    /// <summary>Gets or sets the credentials of the inner request.</summary>
    public override ICredentials? Credentials
    {
        get => GetRequest().Credentials;
        set => GetRequest().Credentials = value!;
    }

    /// <summary>Gets or sets the headers of the inner request.</summary>
    public override WebHeaderCollection Headers
    {
        get => GetRequest().Headers;
        set => GetRequest().Headers = value;
    }

    /// <summary>Gets or sets the method of the inner request.</summary>
    public override string Method
    {
        get => GetRequest().Method;
        set => GetRequest().Method = value;
    }

    /// <summary>Gets or sets whether the inner request authenticates before it is challenged.</summary>
    public override bool PreAuthenticate
    {
        get => GetRequest().PreAuthenticate;
        set => GetRequest().PreAuthenticate = value;
    }

    /// <summary>Gets or sets the proxy of the inner request.</summary>
    public override IWebProxy? Proxy
    {
        get => GetRequest().Proxy;
        set => GetRequest().Proxy = value;
    }

    /// <summary>Gets the pack URI of the request.</summary>
    public override Uri RequestUri => _uri;

    /// <summary>Gets or sets the time to wait for the inner request, in milliseconds.</summary>
    public override int Timeout
    {
        get => GetRequest().Timeout;
        set
        {
            if (value != System.Threading.Timeout.Infinite)
            {
                ArgumentOutOfRangeException.ThrowIfNegative(value);
            }

            GetRequest().Timeout = value;
        }
    }

    /// <summary>Gets or sets whether the inner request uses the default credentials.</summary>
    public override bool UseDefaultCredentials
    {
        get => GetRequest().UseDefaultCredentials;
        set => GetRequest().UseDefaultCredentials = value;
    }

    /// <summary>Gets a value indicating whether a registered package or the application serves the request.</summary>
    private bool IsCachedPackage => _cacheEntry is not null || _location is not null;

    /// <summary>Gets a value indicating whether the application serves the request.</summary>
    private bool IsPreloadedPackage => _location is not null;

    /// <summary>Gets the request for the package location, when that location has a request type.</summary>
    /// <returns>The inner request, or null when the package comes from a registered package or the application.</returns>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "CA1024", Justification = "WPF declares GetInnerRequest as a method, so the public surface keeps it.")]
    public WebRequest? GetInnerRequest()
    {
        var request = GetRequest(false);
        return (request is null or PseudoWebRequest) ? null : request;
    }

    /// <summary>Gets a stream to write the request body to, which packages do not accept.</summary>
    /// <returns>Never returns.</returns>
    /// <exception cref="NotSupportedException">Always thrown, because pack URIs are read-only.</exception>
    public override Stream GetRequestStream() => throw new NotSupportedException();

    /// <summary>Gets the response that holds the stream of the part that the pack URI names.</summary>
    /// <returns>The response for the part.</returns>
    /// <exception cref="WebException">The cache policy forbids the request, or the package or the part cannot be read.</exception>
    /// <exception cref="InvalidOperationException">The cache is bypassed and the package location has no request type.</exception>
    public override WebResponse GetResponse()
    {
        var cacheAvailable = IsCachedPackage;
        if (!cacheAvailable || _cacheEntry is not null)
        {
            cacheAvailable = ApplyCachePolicy(cacheAvailable);
        }

        if (cacheAvailable)
        {
            return CreateCachedResponse();
        }

        var request = GetRequest(false);
        if (request is null or PseudoWebRequest)
        {
            throw new InvalidOperationException(SchemaInvalidMessage);
        }

        return PackWebResponse.FromInnerRequest(_uri, _partName, request);
    }

    /// <summary>Applies the cache policy to the availability of the cached package.</summary>
    /// <param name="cacheAvailable">Whether a cached package exists.</param>
    /// <returns>Whether the cached package is used.</returns>
    private bool ApplyCachePolicy(bool cacheAvailable) => (_cachePolicy.Level == RequestCacheLevel.Default ? DefaultPolicy.Level : _cachePolicy.Level) switch
    {
        RequestCacheLevel.BypassCache => false,
        RequestCacheLevel.CacheOnly when !cacheAvailable => throw new WebException(NotInCacheMessage),
        RequestCacheLevel.CacheOnly or RequestCacheLevel.CacheIfAvailable => cacheAvailable,
        _ => throw new WebException(IllegalCachePolicyMessage),
    };

    /// <summary>Creates the response from the cached package or from the application.</summary>
    /// <returns>The response.</returns>
    private PackWebResponse CreateCachedResponse()
    {
        if (_partName is null)
        {
            throw new WebException("The pack URI names no part.", WebExceptionStatus.ProtocolError);
        }

        if (_location is { } location)
        {
            return PackApplicationParts.TryOpen(location, _partName, out var stream, out var contentType)
                ? PackWebResponse.FromStream(_uri, contentType, stream)
                : throw new WebException("The application has no resource or content file at the pack URI.", WebExceptionStatus.ProtocolError);
        }

        return PackWebResponse.FromPackage(_uri, _partName, _cacheEntry!);
    }

    /// <summary>Gets the request of the package location, creating a stand-in when that location has no request type.</summary>
    /// <returns>The request.</returns>
    private WebRequest GetRequest() => GetRequest(true)!;

    /// <summary>Gets the request of the package location.</summary>
    /// <param name="allowPseudoRequest">Whether a stand-in is created when the location has no request type.</param>
    /// <returns>The request, or null when none exists and no stand-in is allowed.</returns>
    private WebRequest? GetRequest(bool allowPseudoRequest)
    {
        if (_webRequest is null)
        {
            if (!IsPreloadedPackage)
            {
                try
                {
                    _webRequest = WpfWebRequestHelper.CreateRequest(_innerUri);
                }
                catch (NotSupportedException) when (IsCachedPackage)
                {
                    // A registered package may have a location that no request type serves.
                }
            }

            if (_webRequest is null && allowPseudoRequest)
            {
                _webRequest = new PseudoWebRequest(_innerUri);
            }
        }

        return _webRequest;
    }
}

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Net;
using System.Net.Cache;
using System.Net.Http;
using System.Net.Http.Headers;

namespace System.Windows.Media.Imaging;

/// <summary>Turns the cache policy of a bitmap download into the cache directives of its HTTP request.</summary>
internal static class BitmapRequestPolicy
{
    /// <summary>The message of the failure of a policy that allows only cached data.</summary>
    private const string CacheOnlyMessage = "The cache policy allows only cached data and there is none.";

    /// <summary>The value of the no-cache pragma.</summary>
    private const string NoCache = "no-cache";

    /// <summary>Creates the request of a download.</summary>
    /// <param name="uri">The requested image.</param>
    /// <param name="policy">The cache policy, or null.</param>
    /// <returns>The request.</returns>
    /// <exception cref="WebException">The policy allows only cached data, which this process does not keep for downloads.</exception>
    internal static HttpRequestMessage CreateRequest(Uri uri, RequestCachePolicy? policy)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, uri);
        if (policy is null)
        {
            return request;
        }

        try
        {
            Apply(request.Headers, policy);
            return request;
        }
        catch (WebException)
        {
            request.Dispose();
            throw;
        }
    }

    /// <summary>Writes the cache directives of a policy.</summary>
    /// <param name="headers">The request headers.</param>
    /// <param name="policy">The policy.</param>
    private static void Apply(HttpRequestHeaders headers, RequestCachePolicy policy)
    {
        var control = new CacheControlHeaderValue();
        var level = GetLevel(policy);
        if (level == RequestCacheLevel.CacheOnly)
        {
            throw new WebException(CacheOnlyMessage, WebExceptionStatus.CacheEntryNotFound);
        }

        ApplyLevel(headers, control, level);
        if (policy is HttpRequestCachePolicy http)
        {
            ApplyFreshness(control, http);
        }

        headers.CacheControl = control.NoCache || control.NoStore || control.MaxAge is not null || control.MinFresh is not null || control.MaxStale
            ? control
            : null;
    }

    /// <summary>Writes the directives of a cache level.</summary>
    /// <param name="headers">The request headers.</param>
    /// <param name="control">The directives.</param>
    /// <param name="level">The level.</param>
    private static void ApplyLevel(HttpRequestHeaders headers, CacheControlHeaderValue control, RequestCacheLevel level)
    {
        control.NoCache = level is RequestCacheLevel.BypassCache or RequestCacheLevel.Reload or RequestCacheLevel.NoCacheNoStore;
        control.NoStore = level == RequestCacheLevel.NoCacheNoStore;
        control.MaxAge = level == RequestCacheLevel.Revalidate ? TimeSpan.Zero : null;
        if (!control.NoCache)
        {
            return;
        }

        headers.Pragma.Add(new(NoCache));
    }

    /// <summary>Writes the freshness limits of an HTTP policy.</summary>
    /// <param name="control">The directives.</param>
    /// <param name="policy">The policy.</param>
    private static void ApplyFreshness(CacheControlHeaderValue control, HttpRequestCachePolicy policy)
    {
        if (policy.Level == HttpRequestCacheLevel.CacheOrNextCacheOnly)
        {
            throw new WebException(CacheOnlyMessage, WebExceptionStatus.CacheEntryNotFound);
        }

        if (policy.Level == HttpRequestCacheLevel.Refresh)
        {
            control.MaxAge = TimeSpan.Zero;
        }

        if (policy.Level == HttpRequestCacheLevel.Default && policy.MaxAge != TimeSpan.MaxValue)
        {
            control.MaxAge = policy.MaxAge;
        }

        if (policy.MinFresh > TimeSpan.Zero)
        {
            control.MinFresh = policy.MinFresh;
        }

        control.MaxStale = policy.MaxStale > TimeSpan.Zero;
        control.MaxStaleLimit = control.MaxStale ? policy.MaxStale : null;
    }

    /// <summary>Gets the level of a policy as the level of the general cache policy.</summary>
    /// <param name="policy">The policy.</param>
    /// <returns>The level; levels that only an HTTP policy has are the default level.</returns>
    private static RequestCacheLevel GetLevel(RequestCachePolicy policy) => policy is HttpRequestCachePolicy http
        ? http.Level switch
        {
            HttpRequestCacheLevel.BypassCache => RequestCacheLevel.BypassCache,
            HttpRequestCacheLevel.CacheOnly => RequestCacheLevel.CacheOnly,
            HttpRequestCacheLevel.Revalidate => RequestCacheLevel.Revalidate,
            HttpRequestCacheLevel.Reload => RequestCacheLevel.Reload,
            HttpRequestCacheLevel.NoCacheNoStore => RequestCacheLevel.NoCacheNoStore,
            _ => RequestCacheLevel.Default,
        }
        : policy.Level;
}

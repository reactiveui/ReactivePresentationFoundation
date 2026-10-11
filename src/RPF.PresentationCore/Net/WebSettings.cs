// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/MS/internal/WpfWebRequestHelper.cs and MS/internal/AppModel/CookieHandler.cs.
using System.Net;
using System.Net.Http;
using RPF.Presentation;

namespace MS.Internal;

/// <summary>Applies the user agent and the cookies of the Internet settings to outgoing requests and stores the cookies that responses set.</summary>
/// <remarks>
/// With a registered <see cref="IInternetSettingsProvider"/> (Windows: WinInet and urlmon) the settings come from the operating system, as in WPF.
/// Without one the framework uses its own default user agent and an in-process cookie store that <c>Application.GetCookie</c> and <c>Application.SetCookie</c> share.
/// </remarks>
internal static class WebSettings
{
    /// <summary>The user agent of requests when neither the host nor the operating system supplies one.</summary>
    internal const string FallbackUserAgent = "Mozilla/4.0 (compatible; MSIE 8.0; RPF)";

    /// <summary>The name of the request header that carries the user agent.</summary>
    private const string UserAgentHeader = "User-Agent";

    /// <summary>The name of the request header that carries cookies.</summary>
    private const string CookieHeader = "Cookie";

    /// <summary>The name of the response header that sets cookies.</summary>
    private const string SetCookieHeader = "Set-Cookie";

    /// <summary>The name of the response header that carries the privacy policy.</summary>
    private const string P3pHeader = "P3P";

    /// <summary>The user agent the host chose, or null for the default.</summary>
    private static string? _userAgent;

    /// <summary>Gets the in-process cookie store that is used when no provider is registered.</summary>
    internal static CookieContainer ManagedCookies { get; } = new();

    /// <summary>Gets or sets the user agent that requests carry when they have none.</summary>
    internal static string DefaultUserAgent
    {
        get => Volatile.Read(ref _userAgent) ?? InternetSettings.Provider?.UserAgent ?? FallbackUserAgent;
        set => Volatile.Write(ref _userAgent, value);
    }

    /// <summary>Reads the cookies that apply to an address.</summary>
    /// <param name="uri">The absolute address.</param>
    /// <returns>The cookie string, or null when none applies.</returns>
    internal static string? GetCookie(Uri uri)
    {
        var provider = InternetSettings.Provider;
        var cookies = provider is null ? ManagedCookies.GetCookieHeader(uri) : provider.GetCookie(uri);
        return string.IsNullOrEmpty(cookies) ? null : cookies;
    }

    /// <summary>Stores a cookie for an address.</summary>
    /// <param name="uri">The absolute address.</param>
    /// <param name="cookieData">The cookie in the form of a Set-Cookie header value.</param>
    /// <param name="p3pHeader">The P3P header of the response, or null.</param>
    /// <returns>Whether the cookie was accepted.</returns>
    internal static bool SetCookie(Uri uri, string cookieData, string? p3pHeader)
    {
        var provider = InternetSettings.Provider;
        if (provider is not null)
        {
            return provider.SetCookie(uri, cookieData, p3pHeader);
        }

        ManagedCookies.SetCookies(uri, cookieData);
        return true;
    }

    /// <summary>Adds the default user agent and the stored cookies to a request that has none of its own.</summary>
    /// <param name="message">The request.</param>
    internal static void Prepare(HttpRequestMessage message)
    {
        var uri = message.RequestUri;
        if (uri is null)
        {
            return;
        }

        if (!message.Headers.Contains(UserAgentHeader))
        {
            _ = message.Headers.TryAddWithoutValidation(UserAgentHeader, DefaultUserAgent);
        }

        if (message.Headers.Contains(CookieHeader))
        {
            return;
        }

        if (GetCookie(uri) is { } cookies)
        {
            _ = message.Headers.TryAddWithoutValidation(CookieHeader, cookies);
        }
    }

    /// <summary>Stores the cookies that a response sets; a malformed cookie does not fail the request.</summary>
    /// <param name="uri">The address of the response.</param>
    /// <param name="response">The response.</param>
    internal static void StoreCookies(Uri uri, HttpResponseMessage response)
    {
        if (!response.Headers.TryGetValues(SetCookieHeader, out var cookies))
        {
            return;
        }

        string? p3p = null;
        if (response.Headers.TryGetValues(P3pHeader, out var policy))
        {
            using var enumerator = policy.GetEnumerator();
            p3p = enumerator.MoveNext() ? enumerator.Current : null;
        }

        foreach (var cookie in cookies)
        {
            try
            {
                _ = SetCookie(uri, cookie, p3p);
            }
            catch (CookieException)
            {
                // A malformed cookie must not fail the whole request.
            }
        }
    }
}

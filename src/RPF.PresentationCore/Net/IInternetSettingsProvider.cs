// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation;

/// <summary>Supplies the Internet settings of the operating system to the web requests of the framework: the user agent, the cookie store and the security zones.</summary>
/// <remarks>
/// The Windows platform registers a provider over WinInet and urlmon, which is where WPF reads them. Where no provider is registered the framework uses
/// its own user agent, an in-process cookie store and no zone mapping.
/// </remarks>
public interface IInternetSettingsProvider
{
    /// <summary>Gets the default user agent string of the operating system, or null when it has none.</summary>
    string? UserAgent { get; }

    /// <summary>Reads the cookies that apply to an address.</summary>
    /// <param name="uri">The absolute address.</param>
    /// <returns>The cookie header value, or null when no cookie applies.</returns>
    string? GetCookie(Uri uri);

    /// <summary>Stores a cookie for an address.</summary>
    /// <param name="uri">The absolute address.</param>
    /// <param name="cookieData">The cookie in the form of a Set-Cookie header value.</param>
    /// <param name="p3pHeader">The P3P header of the response that set the cookie, or null.</param>
    /// <returns>Whether the store accepted the cookie.</returns>
    bool SetCookie(Uri uri, string cookieData, string? p3pHeader);

    /// <summary>Maps an address to its security zone.</summary>
    /// <param name="uri">The absolute address.</param>
    /// <returns>The URLZONE value, or -1 when the zone cannot be determined.</returns>
    int MapUrlToZone(Uri uri);
}

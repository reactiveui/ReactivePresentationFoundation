// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/MS/internal/WpfWebRequestHelper.cs, AppModel/CookieHandler.cs and AppModel/DefaultCredentialsZonePolicy.cs.
using System.Net;

namespace System.Windows.Documents;

/// <summary>Creates the HTTP requests of document sources as WPF does: with a default user agent, the cookies of the application and the response cookies stored back.</summary>
/// <remarks>
/// The user agent, the cookies and the zone mapping come from <see cref="MS.Internal.WebSettings"/> and <see cref="MS.Internal.DefaultCredentialsZonePolicy"/>: on Windows the
/// registered Internet settings provider reads and writes the cookies of WinInet, takes the default user agent from urlmon and maps hosts to zones with
/// IInternetSecurityManager; elsewhere the in-process cookie store of <see cref="Application.GetCookie"/> and <see cref="Application.SetCookie"/> and a fixed user agent
/// are used and the default credentials go only to literal local and private addresses on Windows.
/// </remarks>
internal static class XpsWebRequestHelper
{
    /// <summary>The compatibility switch that sends the default credentials to every host.</summary>
    internal const string DoNotApplyZoneCheckSwitch = MS.Internal.DefaultCredentialsZonePolicy.DoNotApplyZoneCheckSwitch;

    /// <summary>The cookie header name that carries stored response cookies.</summary>
    private const string SetCookieHeader = "Set-Cookie";

    /// <summary>Gets or sets the user agent that requests carry when they have none.</summary>
    internal static string DefaultUserAgent
    {
        get => MS.Internal.WebSettings.DefaultUserAgent;
        set => MS.Internal.WebSettings.DefaultUserAgent = value;
    }

    /// <summary>Creates a web request for an HTTP or HTTPS source and prepares it as WPF does.</summary>
    /// <param name="uri">The absolute source URI.</param>
    /// <returns>The request.</returns>
    [SuppressMessage("Style", "SST1426", Justification = "SYSLIB0014 is a compiler diagnostic that SuppressMessage cannot silence; WPF requires the concrete HttpWebRequest.")]
    internal static WebRequest CreateRequest(Uri uri)
    {
#pragma warning disable SYSLIB0014 // WPF requires WebRequest's concrete HttpWebRequest and HttpWebResponse.
        WebRequest request = WebRequest.Create(uri);
#pragma warning restore SYSLIB0014
        if (request is not HttpWebRequest httpRequest)
        {
            return request;
        }

        if (string.IsNullOrEmpty(httpRequest.UserAgent))
        {
            httpRequest.UserAgent = DefaultUserAgent;
        }

        AttachCookies(httpRequest);
        if (AppContext.TryGetSwitch(DoNotApplyZoneCheckSwitch, out bool noZoneCheck) && noZoneCheck)
        {
            httpRequest.UseDefaultCredentials = true;
        }
        else if (ShouldSendDefaultCredentials(uri, OperatingSystem.IsWindows()))
        {
            httpRequest.UseDefaultCredentials = true;
        }

        return request;
    }

    /// <summary>Gets the response of a request and stores the cookies that it sets.</summary>
    /// <param name="request">The request.</param>
    /// <returns>The response.</returns>
    internal static WebResponse GetResponse(WebRequest request)
    {
        WebResponse response = request.GetResponse();
        StoreCookies(response);
        return response;
    }

    /// <summary>Decides whether the default network credentials may go to a host.</summary>
    /// <param name="uri">The request URI.</param>
    /// <param name="isWindows">Whether the platform maps hosts to security zones; only then are credentials sent.</param>
    /// <returns>Whether the request may use the default credentials.</returns>
    internal static bool ShouldSendDefaultCredentials(Uri uri, bool isWindows) => MS.Internal.DefaultCredentialsZonePolicy.ShouldSend(uri, isWindows);

    /// <summary>Adds the stored cookies of the application to a request; a failure to read them does not fail the request.</summary>
    /// <param name="request">The request.</param>
    private static void AttachCookies(HttpWebRequest request)
    {
        string? cookies = MS.Internal.WebSettings.GetCookie(request.RequestUri);
        if (string.IsNullOrEmpty(cookies))
        {
            return;
        }

        request.CookieContainer ??= new();
        try
        {
            request.CookieContainer.SetCookies(request.RequestUri, cookies.Replace(';', ','));
        }
        catch (CookieException)
        {
            // A cookie that the container rejects must not fail the request.
        }
    }

    /// <summary>Stores the cookies that an HTTP response sets; a malformed cookie does not fail the request.</summary>
    /// <param name="response">The response.</param>
    private static void StoreCookies(WebResponse response)
    {
        if (response is not HttpWebResponse httpResponse)
        {
            return;
        }

        string[]? cookies = httpResponse.Headers.GetValues(SetCookieHeader);
        if (cookies is null)
        {
            return;
        }

        foreach (string cookie in cookies)
        {
            try
            {
                _ = MS.Internal.WebSettings.SetCookie(httpResponse.ResponseUri, cookie, httpResponse.Headers["P3P"]);
            }
            catch (CookieException)
            {
                // A malformed cookie must not fail the whole request.
            }
        }
    }
}

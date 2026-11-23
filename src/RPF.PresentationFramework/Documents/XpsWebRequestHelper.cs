// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/MS/internal/WpfWebRequestHelper.cs, AppModel/CookieHandler.cs and AppModel/DefaultCredentialsZonePolicy.cs.
using System.Net;
using System.Net.Sockets;

namespace System.Windows.Documents;

/// <summary>Creates the HTTP requests of document sources as WPF does: with a default user agent, the cookies of the application and the response cookies stored back.</summary>
/// <remarks>
/// WPF reads and writes the cookies of the Windows internet settings (WinInet) and takes its default user agent from urlmon;
/// RPF uses the in-process cookie store of <see cref="Application.GetCookie"/> and <see cref="Application.SetCookie"/> and its own default user agent.
/// WPF sends the default network credentials only to hosts of the local machine, intranet and trusted zones, which Windows maps with
/// IInternetSecurityManager. RPF sends them only on Windows, and only to the literal addresses of the local machine and of private networks;
/// no other host is mapped to a zone, so no other host receives them unless the compatibility switch below is set.
/// </remarks>
internal static class XpsWebRequestHelper
{
    /// <summary>The compatibility switch that sends the default credentials to every host.</summary>
    internal const string DoNotApplyZoneCheckSwitch = "Switch.System.Windows.Net.DoNotApplyZoneCheckForDefaultCredentials";

    /// <summary>The user agent of requests when the host has not set one.</summary>
    private const string FallbackUserAgent = "Mozilla/4.0 (compatible; MSIE 8.0; RPF)";

    /// <summary>The cookie header name that carries stored response cookies.</summary>
    private const string SetCookieHeader = "Set-Cookie";

    /// <summary>The first octet of the 10.0.0.0/8 private range.</summary>
    private const byte PrivateTenFirstOctet = 10;

    /// <summary>The first octet of the 172.16.0.0/12 private range.</summary>
    private const byte PrivateOneSevenTwoFirstOctet = 172;

    /// <summary>The first octet of the 192.168.0.0/16 private range.</summary>
    private const byte PrivateOneNineTwoFirstOctet = 192;

    /// <summary>The second octet of the 192.168.0.0/16 private range.</summary>
    private const byte PrivateOneNineTwoSecondOctet = 168;

    /// <summary>The lowest second octet of the 172.16.0.0/12 private range.</summary>
    private const byte PrivateOneSevenTwoLowSecondOctet = 16;

    /// <summary>The highest second octet of the 172.16.0.0/12 private range.</summary>
    private const byte PrivateOneSevenTwoHighSecondOctet = 31;

    /// <summary>The first octet of the 169.254.0.0/16 link-local range.</summary>
    private const byte LinkLocalFirstOctet = 169;

    /// <summary>The second octet of the 169.254.0.0/16 link-local range.</summary>
    private const byte LinkLocalSecondOctet = 254;

    /// <summary>The user agent the host chose, or null for the default.</summary>
    private static string? _defaultUserAgent;

    /// <summary>Gets or sets the user agent that requests carry when they have none.</summary>
    internal static string DefaultUserAgent
    {
        get => _defaultUserAgent ?? FallbackUserAgent;
        set => _defaultUserAgent = value;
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
    internal static bool ShouldSendDefaultCredentials(Uri uri, bool isWindows) =>
        isWindows && IPAddress.TryParse(uri.IdnHost, out IPAddress? address) && IsNonRoutable(address);

    /// <summary>Checks for the addresses that never leave the local machine or the private network.</summary>
    /// <param name="address">The literal address of the host.</param>
    /// <returns>Whether the address is loopback, private or link-local.</returns>
    private static bool IsNonRoutable(IPAddress address)
    {
        if (IPAddress.IsLoopback(address))
        {
            return true;
        }

        return address.AddressFamily == AddressFamily.InterNetworkV6
            ? address.IsIPv6LinkLocal || address.IsIPv6SiteLocal || address.IsIPv6UniqueLocal
            : IsPrivateIPv4(address.GetAddressBytes());
    }

    /// <summary>Checks the private and link-local IPv4 ranges.</summary>
    /// <param name="octets">The four octets of the address.</param>
    /// <returns>Whether the address is in 10.0.0.0/8, 172.16.0.0/12, 192.168.0.0/16 or 169.254.0.0/16.</returns>
    private static bool IsPrivateIPv4(byte[] octets) => octets[0] switch
    {
        PrivateTenFirstOctet => true,
        PrivateOneSevenTwoFirstOctet => octets[1] is >= PrivateOneSevenTwoLowSecondOctet and <= PrivateOneSevenTwoHighSecondOctet,
        PrivateOneNineTwoFirstOctet => octets[1] == PrivateOneNineTwoSecondOctet,
        LinkLocalFirstOctet => octets[1] == LinkLocalSecondOctet,
        _ => false,
    };

    /// <summary>Adds the stored cookies of the application to a request; a failure to read them does not fail the request.</summary>
    /// <param name="request">The request.</param>
    private static void AttachCookies(HttpWebRequest request)
    {
        string? cookies = Application.GetCookie(request.RequestUri);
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
                Application.SetCookie(httpResponse.ResponseUri, cookie);
            }
            catch (CookieException)
            {
                // A malformed cookie must not fail the whole request.
            }
        }
    }
}

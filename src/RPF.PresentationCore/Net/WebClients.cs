// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Net;
using System.Net.Http;

namespace MS.Internal;

/// <summary>Holds the HTTP clients that the image, color profile and web request code share, and picks the one whose credentials the zone policy allows for an address.</summary>
internal static class WebClients
{
    /// <summary>The client that sends no credentials of its own and keeps no cookies; cookies come from <see cref="WebSettings"/>.</summary>
    private static readonly HttpClient Plain = new(new SocketsHttpHandler { UseCookies = false });

    /// <summary>The client that answers authentication challenges with the default network credentials; created on first use.</summary>
    private static readonly Lazy<HttpClient> WithDefaultCredentials = new(
        static () => new(new SocketsHttpHandler { UseCookies = false, Credentials = CredentialCache.DefaultCredentials }),
        LazyThreadSafetyMode.ExecutionAndPublication);

    /// <summary>Gets the client without credentials, for addresses that need no zone decision.</summary>
    internal static HttpClient PlainClient => Plain;

    /// <summary>Gets the client for a request address.</summary>
    /// <param name="uri">The request address.</param>
    /// <returns>The client that uses the default credentials when the zone policy allows them for the address, otherwise the plain client.</returns>
    internal static HttpClient For(Uri uri) => DefaultCredentialsZonePolicy.ShouldSend(uri) ? WithDefaultCredentials.Value : Plain;

    /// <summary>Prepares a request with the user agent and cookies and sends it for its headers.</summary>
    /// <param name="message">The request.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The response; its cookies have been stored.</returns>
    internal static HttpResponseMessage Send(HttpRequestMessage message, CancellationToken cancellationToken = default)
    {
        WebSettings.Prepare(message);
        var response = For(message.RequestUri!).Send(message, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
        WebSettings.StoreCookies(message.RequestUri!, response);
        return response;
    }

    /// <summary>Prepares a request with the user agent and cookies and sends it for its headers.</summary>
    /// <param name="message">The request.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The task of the response; its cookies have been stored.</returns>
    internal static async Task<HttpResponseMessage> SendAsync(HttpRequestMessage message, CancellationToken cancellationToken = default)
    {
        WebSettings.Prepare(message);
        var response = await For(message.RequestUri!).SendAsync(message, HttpCompletionOption.ResponseHeadersRead, cancellationToken).ConfigureAwait(false);
        WebSettings.StoreCookies(message.RequestUri!, response);
        return response;
    }
}

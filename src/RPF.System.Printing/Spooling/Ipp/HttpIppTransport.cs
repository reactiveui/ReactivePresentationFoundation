// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Sockets;

namespace System.Printing.Spooling.Ipp;

/// <summary>Carries IPP requests to a print server over HTTP, through TCP or through the Unix domain socket of a CUPS server.</summary>
internal sealed class HttpIppTransport : IIppTransport, IDisposable
{
    /// <summary>The authentication scheme by which CUPS trusts the user at the other end of its Unix domain socket.</summary>
    private const string PeerCredentials = "PeerCred";

    /// <summary>How long a request may take.</summary>
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(30);

    /// <summary>The HTTP client.</summary>
    private readonly HttpClient _client;

    /// <summary>Whether the server is reached through a Unix domain socket.</summary>
    private readonly bool _isLocalSocket;

    /// <summary>Initializes a new instance of the <see cref="HttpIppTransport"/> class.</summary>
    /// <param name="endpoint">Where the server listens.</param>
    internal HttpIppTransport(IppEndpoint endpoint)
    {
        var handler = new SocketsHttpHandler { UseProxy = false, AllowAutoRedirect = false };
        if (endpoint.SocketPath is { } socketPath)
        {
            _isLocalSocket = true;
            handler.ConnectCallback = (_, _) => ValueTask.FromResult<Stream>(ConnectSocket(socketPath));
        }

        _client = new(handler, true) { BaseAddress = endpoint.Address, Timeout = Timeout };
    }

    /// <inheritdoc/>
    public IppMessage Send(string path, IppMessage request, Stream? document)
    {
        var canRewind = document?.CanSeek == true;
        var start = canRewind ? document!.Position : 0;
        try
        {
            using var response = Post(path, request, document, null);
            if (!_isLocalSocket || !OffersPeerCredentials(response))
            {
                return Read(response);
            }

            // CUPS asks who is calling; over its own socket it accepts the name of the user it can see at the other end.
            if (canRewind)
            {
                document!.Position = start;
            }

            using var retried = Post(path, request, document, new(PeerCredentials, Environment.UserName));
            return Read(retried);
        }
        catch (Exception failure) when (failure is HttpRequestException or TaskCanceledException or SocketException or IOException)
        {
            throw new Win32Exception(PrintSpoolerError.ServerUnavailable);
        }
    }

    /// <inheritdoc/>
    public void Dispose() => _client.Dispose();

    /// <summary>Connects to a Unix domain socket.</summary>
    /// <param name="socketPath">The path of the socket.</param>
    /// <returns>The connection.</returns>
    private static NetworkStream ConnectSocket(string socketPath)
    {
        var socket = new Socket(AddressFamily.Unix, SocketType.Stream, ProtocolType.Unspecified);
        try
        {
            socket.Connect(new UnixDomainSocketEndPoint(socketPath));
            return new(socket, true);
        }
        catch
        {
            socket.Dispose();
            throw;
        }
    }

    /// <summary>Tells whether a response asks for authentication and offers the peer credentials scheme.</summary>
    /// <param name="response">The response.</param>
    /// <returns>True when the scheme is offered.</returns>
    private static bool OffersPeerCredentials(HttpResponseMessage response)
    {
        if (response.StatusCode != HttpStatusCode.Unauthorized)
        {
            return false;
        }

        foreach (var challenge in response.Headers.WwwAuthenticate)
        {
            if (string.Equals(challenge.Scheme, PeerCredentials, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Reads the IPP response of an HTTP response.</summary>
    /// <param name="response">The HTTP response.</param>
    /// <returns>The IPP response.</returns>
    /// <exception cref="Win32Exception">The server refused the caller or does not know the resource.</exception>
    private static IppMessage Read(HttpResponseMessage response)
    {
        if (response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden)
        {
            throw new Win32Exception(PrintSpoolerError.AccessDenied);
        }

        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            throw new Win32Exception(PrintSpoolerError.InvalidPrinterName);
        }

        if (!response.IsSuccessStatusCode)
        {
            throw new Win32Exception(PrintSpoolerError.ServerUnavailable);
        }

        using var body = response.Content.ReadAsStream();
        return IppCodec.Read(body);
    }

    /// <summary>Posts an IPP request.</summary>
    /// <param name="path">The path of the resource on the server.</param>
    /// <param name="request">The request.</param>
    /// <param name="document">The document data; null for none.</param>
    /// <param name="authorization">The authorization to send; null for none.</param>
    /// <returns>The HTTP response.</returns>
    private HttpResponseMessage Post(string path, IppMessage request, Stream? document, AuthenticationHeaderValue? authorization)
    {
        using var message = new HttpRequestMessage(HttpMethod.Post, path) { Content = new IppContent(request, document) };
        message.Headers.Authorization = authorization;
        return _client.Send(message, HttpCompletionOption.ResponseHeadersRead);
    }
}

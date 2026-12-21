// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Net;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Text;

namespace RPF.Printing.Tests;

/// <summary>A minimal HTTP server for tests: it answers each POST request on a TCP port or a Unix domain socket with what a handler returns.</summary>
internal sealed class TinyHttpServer : IDisposable
{
    /// <summary>The socket the server listens on.</summary>
    private readonly Socket _listener;

    /// <summary>The handler of the requests.</summary>
    private readonly Func<Request, Response> _handler;

    /// <summary>Interrupts a pending accept or a client that has only sent part of a request.</summary>
    private readonly CancellationTokenSource _shutdown = new();

    /// <summary>The loop that accepts connections.</summary>
    private readonly Task _acceptLoop;

    /// <summary>Initializes a new instance of the <see cref="TinyHttpServer"/> class.</summary>
    /// <param name="endPoint">The address to listen on: a loopback TCP address with port zero, or the path of a Unix domain socket.</param>
    /// <param name="handler">The handler of the requests.</param>
    internal TinyHttpServer(EndPoint endPoint, Func<Request, Response> handler)
    {
        _handler = handler;
        _listener = new(endPoint.AddressFamily, SocketType.Stream, endPoint is IPEndPoint ? ProtocolType.Tcp : ProtocolType.Unspecified);
        _listener.Bind(endPoint);
        _listener.Listen();
        _acceptLoop = AcceptAsync(_shutdown.Token);
    }

    /// <summary>Gets the TCP port the server listens on; zero for a Unix domain socket.</summary>
    internal int Port => (_listener.LocalEndPoint as IPEndPoint)?.Port ?? 0;

    /// <summary>Gets the marker between the headers and the body of a message.</summary>
    private static ReadOnlySpan<byte> HeaderEnd => "\r\n\r\n"u8;

    /// <inheritdoc/>
    public void Dispose()
    {
        _shutdown.Cancel();
        _listener.Dispose();
        _acceptLoop.GetAwaiter().GetResult();
        _shutdown.Dispose();
    }

    /// <summary>Reads from a connection until a marker has arrived.</summary>
    /// <param name="stream">The connection.</param>
    /// <param name="received">The bytes received so far.</param>
    /// <returns>The index after the marker; minus one when the connection closed first.</returns>
    private static int ReadHeaders(NetworkStream stream, List<byte> received)
    {
        var buffer = new byte[1];
        while (stream.Read(buffer, 0, 1) == 1)
        {
            received.Add(buffer[0]);
            if (CollectionsMarshal.AsSpan(received).EndsWith(HeaderEnd))
            {
                return received.Count;
            }
        }

        return -1;
    }

    /// <summary>Accepts connections until the listener is closed, and answers one request on each.</summary>
    /// <param name="cancellationToken">Cancelled when the server shuts down.</param>
    /// <returns>The lifetime of the server.</returns>
    private async Task AcceptAsync(CancellationToken cancellationToken)
    {
        while (true)
        {
            Socket connection;
            try
            {
                connection = await _listener.AcceptAsync(cancellationToken).ConfigureAwait(false);
            }
            catch (Exception failure) when (cancellationToken.IsCancellationRequested && failure is SocketException or ObjectDisposedException or OperationCanceledException)
            {
                return;
            }

            await using var stream = new NetworkStream(connection, true);
            await using var registration = cancellationToken.Register(static socket => ((Socket)socket!).Dispose(), connection);
            try
            {
                Serve(stream);
            }
            catch (IOException)
            {
                // A client that got its answer may close the connection before the rest is written.
            }
            catch (ObjectDisposedException) when (cancellationToken.IsCancellationRequested)
            {
                return;
            }
        }
    }

    /// <summary>Answers one request.</summary>
    /// <param name="stream">The connection.</param>
    private void Serve(NetworkStream stream)
    {
        List<byte> received = [];
        if (ReadHeaders(stream, received) < 0)
        {
            return;
        }

        var lines = Encoding.ASCII.GetString([.. received]).Split("\r\n", StringSplitOptions.RemoveEmptyEntries);
        Dictionary<string, string> headers = [with(StringComparer.OrdinalIgnoreCase)];
        for (var index = 1; index < lines.Length; index++)
        {
            var separator = lines[index].IndexOf(':', StringComparison.Ordinal);
            headers[lines[index][..separator]] = lines[index][(separator + 1)..].Trim();
        }

        var body = new byte[headers.TryGetValue("Content-Length", out var length) ? int.Parse(length, CultureInfo.InvariantCulture) : 0];
        stream.ReadExactly(body);
        var response = _handler(new(lines[0].Split(' ')[1], headers, body));
        StringBuilder head = new();
        _ = head.Append(CultureInfo.InvariantCulture, $"HTTP/1.1 {response.Status} Status\r\nContent-Length: {response.Body.Length}\r\nConnection: close\r\n");
        foreach (var (name, value) in response.Headers)
        {
            _ = head.Append(CultureInfo.InvariantCulture, $"{name}: {value}\r\n");
        }

        stream.Write(Encoding.ASCII.GetBytes(head.Append("\r\n").ToString()));
        stream.Write(response.Body);
    }

    /// <summary>A request the server received.</summary>
    /// <param name="Path">The path of the request.</param>
    /// <param name="Headers">The headers of the request.</param>
    /// <param name="Body">The body of the request.</param>
    internal sealed record Request(string Path, Dictionary<string, string> Headers, byte[] Body);

    /// <summary>A response the server sends.</summary>
    /// <param name="Status">The HTTP status code.</param>
    /// <param name="Body">The body of the response.</param>
    /// <param name="Headers">The headers of the response beyond the length.</param>
    internal sealed record Response(int Status, byte[] Body, Dictionary<string, string> Headers);
}

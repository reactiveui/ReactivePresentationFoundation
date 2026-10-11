// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Net;
using System.Net.Sockets;
using System.Text;

namespace RPF.Browser.Servo.Engine.Tests;

/// <summary>Provides byte-preserving loopback HTTP fixtures.</summary>
public sealed partial class ServoNavigationPayloadEngineTests
{
    /// <summary>The number of bytes in the HTTP header terminator.</summary>
    private const int HeaderTerminatorLength = 4;

    /// <summary>The offset of the first line feed in the header terminator.</summary>
    private const int FirstLineFeedOffset = 3;

    /// <summary>The offset of the second carriage return in the header terminator.</summary>
    private const int SecondCarriageReturnOffset = 2;

    /// <summary>The HTTP carriage return byte.</summary>
    private const byte CarriageReturn = 13;

    /// <summary>The HTTP line feed byte.</summary>
    private const byte LineFeed = 10;

    /// <summary>Builds the URI from the listener's ephemeral port.</summary>
    /// <param name="listener">The running loopback listener.</param>
    /// <returns>The fixture destination.</returns>
    private static Uri Destination(TcpListener listener) => new($"http://127.0.0.1:{((IPEndPoint)listener.LocalEndpoint).Port}/start");

    /// <summary>Serves actual engine requests with bounded asynchronous ownership.</summary>
    /// <param name="listener">The owned listener.</param>
    /// <param name="redirect">A preserving redirect status, or zero for cache responses.</param>
    /// <param name="cancellationToken">The test cancellation token.</param>
    /// <param name="requestCount">The number of actual requests to serve.</param>
    /// <param name="noStore">Whether each response disables caching.</param>
    /// <param name="redirectTarget">An optional absolute redirect destination.</param>
    /// <returns>The exact received headers and payloads.</returns>
    private static async Task<List<CapturedRequest>> ServeRequests(
        TcpListener listener,
        int redirect,
        CancellationToken cancellationToken,
        int requestCount = 2,
        bool noStore = false,
        Uri? redirectTarget = null)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(TimeoutSeconds));
        var requests = new List<CapturedRequest>();
        while (requests.Count < requestCount)
        {
            using var client = await listener.AcceptTcpClientAsync(timeout.Token);
            await using var stream = client.GetStream();
            var received = await ReadRequest(stream, timeout.Token);
            if (received.Headers.Contains("/favicon.ico ", StringComparison.Ordinal))
            {
                // The engine requests an icon after each document; it is not part of the navigation under test.
                await stream.WriteAsync("HTTP/1.1 404 Not Found\r\nContent-Length: 0\r\nConnection: close\r\n\r\n"u8.ToArray(), timeout.Token);
                continue;
            }

            var index = requests.Count + 1;
            requests.Add(received);
            var body = $"<!doctype html><script>function identify(){{return 'response-{index}'}}</script>";
            var cachePolicy = noStore ? "no-store" : "max-age=3600";
            var location = redirectTarget?.AbsoluteUri ?? "/final";
            var headers = redirect != 0 && index == 1
                ? $"HTTP/1.1 {redirect} Redirect\r\nLocation: {location}\r\nContent-Length: 0\r\nConnection: close\r\n\r\n"
                : $"HTTP/1.1 200 OK\r\nCache-Control: {cachePolicy}\r\nContent-Type: text/html\r\nContent-Length: {body.Length}\r\nConnection: close\r\n\r\n{body}";
            await stream.WriteAsync(Encoding.ASCII.GetBytes(headers), timeout.Token);
        }

        return requests;
    }

    /// <summary>Reads the ASCII header boundary without consuming or decoding payload bytes.</summary>
    /// <param name="stream">The client stream.</param>
    /// <param name="cancellationToken">The bounded cancellation token.</param>
    /// <returns>The exact request payload.</returns>
    private static async Task<CapturedRequest> ReadRequest(NetworkStream stream, CancellationToken cancellationToken)
    {
        var bytes = new List<byte>();
        var single = new byte[1];
        const int MaximumHeaderBytes = 65_536;
        while (true)
        {
            await stream.ReadExactlyAsync(single, cancellationToken);
            bytes.Add(single[0]);
            var count = bytes.Count;
            if (count >= HeaderTerminatorLength &&
                bytes[count - HeaderTerminatorLength] == CarriageReturn &&
                bytes[count - FirstLineFeedOffset] == LineFeed &&
                bytes[count - SecondCarriageReturnOffset] == CarriageReturn && bytes[count - 1] == LineFeed)
            {
                break;
            }

            if (count >= MaximumHeaderBytes)
            {
                throw new InvalidDataException("HTTP request header exceeded fixture limit.");
            }
        }

        var headers = Encoding.ASCII.GetString(bytes.ToArray());
        var length = ContentLength(headers);
        var body = new byte[length];
        await stream.ReadExactlyAsync(body, cancellationToken);
        return new(headers, body);
    }

    /// <summary>Reads the declared request payload byte count.</summary>
    /// <param name="headers">The ASCII request header block.</param>
    /// <returns>The declared body length or zero.</returns>
    private static int ContentLength(string headers)
    {
        foreach (var line in headers.Split("\r\n", StringSplitOptions.RemoveEmptyEntries))
        {
            if (line.StartsWith("Content-Length:", StringComparison.OrdinalIgnoreCase))
            {
                var length = int.Parse(line.AsSpan("Content-Length:".Length), System.Globalization.CultureInfo.InvariantCulture);
                const int MaximumBodyBytes = 65_536;
                ArgumentOutOfRangeException.ThrowIfNegative(length);
                ArgumentOutOfRangeException.ThrowIfGreaterThan(length, MaximumBodyBytes);
                return length;
            }
        }

        return 0;
    }

    /// <summary>The actual request bytes captured at the HTTP boundary.</summary>
    /// <param name="Headers">The ASCII request headers.</param>
    /// <param name="Body">The unmodified binary payload.</param>
    private sealed record CapturedRequest(string Headers, byte[] Body);
}

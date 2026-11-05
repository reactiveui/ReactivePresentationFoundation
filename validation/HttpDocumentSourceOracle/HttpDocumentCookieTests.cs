// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.Concurrent;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Windows.Documents;

namespace HttpDocumentSourceOracle;

/// <summary>Checks cookies across distinct HTTP document source loads.</summary>
public sealed class HttpDocumentCookieTests
{
    /// <summary>Checks whether a session cookie set by the first load reaches the second load.</summary>
    /// <param name="firstPage">Whether the first load uses PageContent.</param>
    /// <param name="secondPage">Whether the second load uses PageContent.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(false, true)]
    [Arguments(true, false)]
    [Arguments(true, true)]
    public async Task SessionCookieAcrossSources(bool firstPage, bool secondPage)
    {
        await using var server = new CookieServer { FirstPage = firstPage, SecondPage = secondPage };
        var first = Load(firstPage, new(server.BaseUri, "first.xaml"));
        var second = Load(secondPage, new(server.BaseUri, "second.xaml"));
        await Assert.That(first).IsNotNull();
        await Assert.That(second).IsNotNull();
        var requests = server.Requests.ToArray();
        await Assert.That(requests.Length).IsEqualTo(1 + 1);
        await Assert.That(requests[0]).IsEqualTo(string.Empty);
        await Assert.That(requests[1]).IsEqualTo("rpf_cookie=observed");
    }

    /// <summary>Loads the chosen document type.</summary>
    /// <param name="page">Whether to load a page.</param>
    /// <param name="uri">The source URI.</param>
    /// <returns>The loaded root.</returns>
    private static object? Load(bool page, Uri uri) => page
        ? new PageContent { Source = uri }.GetPageRoot(false)
        : new DocumentReference { Source = uri }.GetDocument(false);

    /// <summary>Loopback-only cookie test server.</summary>
    private sealed class CookieServer : IAsyncDisposable
    {
        /// <summary>Maximum buffered request header length.</summary>
        private const int ReaderBufferSize = 1024;

        /// <summary>The listener.</summary>
        private readonly TcpListener _listener = new(IPAddress.Loopback, 0);

        /// <summary>Stops the server.</summary>
        private readonly CancellationTokenSource _cancellation = new();

        /// <summary>The server task.</summary>
        private readonly Task _worker;

        /// <summary>Unique cookie scope.</summary>
        private readonly string _path = $"/{Guid.NewGuid():N}/";

        /// <summary>Initializes a new instance of the <see cref="CookieServer"/> class.</summary>
        public CookieServer()
        {
            _listener.Start();
            BaseUri = new($"http://127.0.0.1:{((IPEndPoint)_listener.LocalEndpoint).Port}{_path}");
            _worker = Task.Run(ServeAsync);
        }

        /// <summary>Gets the base URI.</summary>
        public Uri BaseUri { get; }

        /// <summary>Gets captured request cookie headers.</summary>
        public ConcurrentQueue<string> Requests { get; } = new();

        /// <summary>Gets a value indicating whether the first response is a page.</summary>
        public bool FirstPage { get; init; }

        /// <summary>Gets a value indicating whether the second response is a page.</summary>
        public bool SecondPage { get; init; }

        /// <summary>Stops the server.</summary>
        /// <returns>The disposal task.</returns>
        public async ValueTask DisposeAsync()
        {
            await _cancellation.CancelAsync();
            _listener.Dispose();
            try
            {
                await _worker;
            }
            catch (OperationCanceledException)
            {
            }

            _cancellation.Dispose();
        }

        /// <summary>Serves requests.</summary>
        /// <returns>The server task.</returns>
        private async Task ServeAsync()
        {
            while (!_cancellation.IsCancellationRequested)
            {
                using var client = await _listener.AcceptTcpClientAsync(_cancellation.Token);
                await using var stream = client.GetStream();
                using var reader = new StreamReader(stream, Encoding.ASCII, false, ReaderBufferSize, true);
                _ = await reader.ReadLineAsync(_cancellation.Token);
                var cookie = string.Empty;
                string? line;
                while (!string.IsNullOrEmpty(line = await reader.ReadLineAsync(_cancellation.Token)))
                {
                    if (line.StartsWith("Cookie:", StringComparison.OrdinalIgnoreCase))
                    {
                        cookie = line["Cookie:".Length..].Trim();
                    }
                }

                Requests.Enqueue(cookie);
                var isPage = Requests.Count == 1 ? FirstPage : SecondPage;
                var root = isPage ? "FixedPage" : "FixedDocument";
                var body = Encoding.UTF8.GetBytes($"<{root} xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' />");
                var headers = Encoding.ASCII.GetBytes($"HTTP/1.1 200 OK\r\nContent-Type: application/xaml+xml\r\nContent-Length: {body.Length}\r\n" +
                    $"Set-Cookie: rpf_cookie=observed; Path={_path}\r\nConnection: close\r\n\r\n");
                await stream.WriteAsync(headers, _cancellation.Token);
                await stream.WriteAsync(body, _cancellation.Token);
            }
        }
    }
}

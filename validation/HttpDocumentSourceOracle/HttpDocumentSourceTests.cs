// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.Concurrent;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Windows.Documents;
using System.Windows.Markup;
using RPF.Presentation.Tests;
using TUnit.Core.Executors;

[assembly: TestExecutor<DispatcherTestExecutor>]

namespace HttpDocumentSourceOracle;

/// <summary>Checks genuine WPF HTTP source behavior against a loopback HTTP server.</summary>
public sealed class HttpDocumentSourceTests
{
    /// <summary>Checks status and MIME dispatch independently of source extensions.</summary>
    /// <param name="page">Whether to load a page.</param>
    /// <param name="path">The request path.</param>
    /// <param name="expected">The expected exception type or success marker.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false, "/ok.bin", "success")]
    [Arguments(true, "/ok.bin", "success")]
    [Arguments(false, "/plain.xaml", "success")]
    [Arguments(true, "/plain.xaml", "success")]
    [Arguments(false, "/plain.txt", "System.ApplicationException")]
    [Arguments(true, "/plain.txt", "System.ApplicationException")]
    [Arguments(false, "/json.xaml", "System.ApplicationException")]
    [Arguments(true, "/json.xaml", "System.ApplicationException")]
    [Arguments(false, "/missing.xaml", "System.Net.WebException")]
    [Arguments(true, "/missing.xaml", "System.Net.WebException")]
    [Arguments(false, "/failure.xaml", "System.Net.WebException")]
    [Arguments(true, "/failure.xaml", "System.Net.WebException")]
    [Arguments(false, "/created.bin", "success")]
    [Arguments(true, "/created.bin", "success")]
    [Arguments(false, "/plain.fdoc", "System.ApplicationException")]
    [Arguments(true, "/plain.fpage", "System.ApplicationException")]
    [Arguments(false, "/ok.txt", "success")]
    [Arguments(true, "/ok.txt", "success")]
    [Arguments(false, "/octet.xaml", "success")]
    [Arguments(true, "/octet.xaml", "success")]
    [Arguments(false, "/empty.xaml", "System.Windows.Markup.XamlParseException")]
    [Arguments(true, "/empty.xaml", "System.Windows.Markup.XamlParseException")]
    [Arguments(false, "/redirect.xaml", "success")]
    [Arguments(true, "/redirect.xaml", "success")]
    [Arguments(false, "/redirect-to-xaml.bin", "success")]
    [Arguments(true, "/redirect-to-xaml.bin", "success")]
    [Arguments(false, "/redirect-to-bin.xaml", "System.ApplicationException")]
    [Arguments(true, "/redirect-to-bin.xaml", "System.ApplicationException")]
    public Task LoadStatusAndContentType(bool page, string path, string expected) => AssertLoad(page, path, expected);

    /// <summary>Checks MIME parameters, casing and XPS media type dispatch.</summary>
    /// <param name="page">Whether to load a page.</param>
    /// <param name="path">The request path.</param>
    /// <param name="expected">The expected exception type or success marker.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false, "/xaml-charset.bin", "System.ApplicationException")]
    [Arguments(true, "/xaml-charset.bin", "System.ApplicationException")]
    [Arguments(false, "/xaml-charset.xaml", "System.ApplicationException")]
    [Arguments(true, "/xaml-charset.xaml", "System.ApplicationException")]
    [Arguments(false, "/xaml-upper.bin", "success")]
    [Arguments(true, "/xaml-upper.bin", "success")]
    [Arguments(false, "/xaml-mixed.bin", "System.ApplicationException")]
    [Arguments(true, "/xaml-mixed.bin", "System.ApplicationException")]
    [Arguments(false, "/xaml-mixed.xaml", "System.ApplicationException")]
    [Arguments(true, "/xaml-mixed.xaml", "System.ApplicationException")]
    [Arguments(false, "/xps-page.bin", "success")]
    [Arguments(true, "/xps-page.bin", "success")]
    [Arguments(false, "/xps-document.bin", "success")]
    [Arguments(true, "/xps-document.bin", "success")]
    [Arguments(false, "/xps-sequence.bin", "success")]
    [Arguments(true, "/xps-sequence.bin", "success")]
    [Arguments(false, "/xps-page-charset.bin", "System.ApplicationException")]
    [Arguments(true, "/xps-page-charset.bin", "System.ApplicationException")]
    [Arguments(false, "/xps-document-charset.bin", "System.ApplicationException")]
    [Arguments(true, "/xps-document-charset.bin", "System.ApplicationException")]
    [Arguments(false, "/xps-sequence-charset.bin", "System.ApplicationException")]
    [Arguments(true, "/xps-sequence-charset.bin", "System.ApplicationException")]
    [Arguments(false, "/plain-charset.xaml", "success")]
    [Arguments(true, "/plain-charset.xaml", "success")]
    [Arguments(false, "/plain-charset.bin", "System.ApplicationException")]
    [Arguments(true, "/plain-charset.bin", "System.ApplicationException")]
    public Task LoadMimeVariants(bool page, string path, string expected) => LoadStatusAndContentType(page, path, expected);

    /// <summary>Resolves a relative source against the explicitly supplied base URI.</summary>
    /// <param name="page">Whether to load a page.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task RelativeSourceUsesBaseUri(bool page)
    {
        await using var server = new LoopbackServer(page);
        var relative = new Uri("nested/ok.bin", UriKind.Relative);
        object? root;
        if (page)
        {
            var reference = new PageContent { Source = relative };
            ((IUriContext)reference).BaseUri = server.BaseUri;
            root = reference.GetPageRoot(false);
        }
        else
        {
            var reference = new DocumentReference { Source = relative };
            ((IUriContext)reference).BaseUri = server.BaseUri;
            root = reference.GetDocument(false);
        }

        await Assert.That(root).IsNotNull();
        await Assert.That(((IUriContext)root!).BaseUri).IsEqualTo(new(server.BaseUri, relative));
        await Assert.That(server.Requests.TryPeek(out var path) && path == "/nested/ok.bin").IsTrue();
    }

    /// <summary>Checks the result and source of a loopback request.</summary>
    /// <param name="page">Whether to load a page.</param>
    /// <param name="path">The request path.</param>
    /// <param name="expected">The expected exception type or success marker.</param>
    /// <returns>The assertion task.</returns>
    private static async Task AssertLoad(bool page, string path, string expected)
    {
        await using var server = new LoopbackServer(page);
        object? result = null;
        Exception? error = null;
        try
        {
            result = Load(page, new(server.BaseUri, path));
        }
        catch (Exception exception)
        {
            error = exception;
        }

        await Assert.That(error?.GetType().FullName ?? "success").IsEqualTo(expected);
        if (error is null)
        {
            await Assert.That(result).IsNotNull();
            Uri source = new(server.BaseUri, path);
            await Assert.That(((IUriContext)result!).BaseUri).IsEqualTo(source);
        }

        if (error is WebException webException)
        {
            await Assert.That(webException.Status).IsEqualTo(WebExceptionStatus.ProtocolError);
            await Assert.That(((HttpWebResponse)webException.Response!).StatusCode).IsEqualTo(
                path == "/missing.xaml" ? HttpStatusCode.NotFound : HttpStatusCode.InternalServerError);
        }

        await Assert.That(server.Requests.TryPeek(out var firstPath) && firstPath == path).IsTrue();
    }

    /// <summary>Loads the requested WPF root.</summary>
    /// <param name="page">Whether to load a page.</param>
    /// <param name="uri">The source URI.</param>
    /// <returns>The loaded root.</returns>
    private static object? Load(bool page, Uri uri) => page
        ? new PageContent { Source = uri }.GetPageRoot(false)
        : new DocumentReference { Source = uri }.GetDocument(false);

    /// <summary>Serves deterministic loopback responses without HTTP URL reservations.</summary>
    private sealed class LoopbackServer : IAsyncDisposable
    {
        /// <summary>Server lifetime state.</summary>
        private const int ReaderBufferSize = 1024;

        /// <summary>The socket listener.</summary>
        private readonly TcpListener _listener = new(IPAddress.Loopback, 0);

        /// <summary>Server lifetime state.</summary>
        private readonly CancellationTokenSource _cancellation = new();

        /// <summary>Server lifetime state.</summary>
        private readonly Task _worker;

        /// <summary>Server lifetime state.</summary>
        private readonly bool _page;

        /// <summary>Initializes a new instance of the <see cref="LoopbackServer"/> class.</summary>
        /// <param name="page">Whether to serve a page.</param>
        public LoopbackServer(bool page)
        {
            _page = page;
            _listener.Start();
            BaseUri = new($"http://127.0.0.1:{((IPEndPoint)_listener.LocalEndpoint).Port}/");
            _worker = Task.Run(ServeAsync);
        }

        /// <summary>Gets the loopback origin.</summary>
        public Uri BaseUri { get; }

        /// <summary>Gets received request paths.</summary>
        public ConcurrentQueue<string> Requests { get; } = new();

        /// <summary>Stops the accept loop.</summary>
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

        /// <summary>Maps routes to MIME types.</summary>
        /// <param name="path">The route.</param>
        /// <returns>The MIME type.</returns>
        private static string GetMime(string path)
        {
            var variant = GetVariantMime(path);
            if (variant is not null)
            {
                return variant;
            }

            if (path.StartsWith("/json", StringComparison.Ordinal))
            {
                return "application/json";
            }

            if (path.StartsWith("/plain", StringComparison.Ordinal))
            {
                return "text/plain";
            }

            return path.StartsWith("/octet", StringComparison.Ordinal) ? "application/octet-stream" : "application/xaml+xml";
        }

        /// <summary>Maps MIME variant routes to their media types.</summary>
        /// <param name="path">The route.</param>
        /// <returns>The MIME type or null when the route is not a variant.</returns>
        private static string? GetVariantMime(string path)
        {
            if (path.StartsWith("/xaml-charset", StringComparison.Ordinal))
            {
                return "application/xaml+xml; charset=utf-8";
            }

            if (path.StartsWith("/xaml-upper", StringComparison.Ordinal))
            {
                return "APPLICATION/XAML+XML";
            }

            if (path.StartsWith("/xaml-mixed", StringComparison.Ordinal))
            {
                return "Application/Xaml+Xml; Charset=UTF-8";
            }

            if (path.StartsWith("/xps-", StringComparison.Ordinal))
            {
                return GetXpsMime(path);
            }

            return path.StartsWith("/plain-charset", StringComparison.Ordinal) ? "text/plain; charset=utf-8" : null;
        }

        /// <summary>Maps XPS routes to the corresponding package part MIME type.</summary>
        /// <param name="path">The route.</param>
        /// <returns>The MIME type.</returns>
        private static string GetXpsMime(string path)
        {
            var part = "fixeddocumentsequence";
            if (path.StartsWith("/xps-page", StringComparison.Ordinal))
            {
                part = "fixedpage";
            }
            else if (path.StartsWith("/xps-document", StringComparison.Ordinal))
            {
                part = "fixeddocument";
            }

            var parameter = path.Contains("-charset", StringComparison.Ordinal) ? "; charset=utf-8" : string.Empty;
            return $"application/vnd.ms-package.xps-{part}+xml{parameter}";
        }

        /// <summary>Maps routes to deterministic response codes.</summary>
        /// <param name="path">The route.</param>
        /// <returns>The HTTP status.</returns>
        private static string GetStatus(string path)
        {
            if (path.StartsWith("/missing", StringComparison.Ordinal))
            {
                return "404 Not Found";
            }

            if (path.StartsWith("/failure", StringComparison.Ordinal))
            {
                return "500 Internal Server Error";
            }

            if (path.StartsWith("/created", StringComparison.Ordinal))
            {
                return "201 Created";
            }

            if (path.StartsWith("/empty", StringComparison.Ordinal))
            {
                return "204 No Content";
            }

            return path.StartsWith("/redirect", StringComparison.Ordinal) ? "302 Found" : "200 OK";
        }

        /// <summary>Gets the redirect target for the requested route.</summary>
        /// <param name="path">The request route.</param>
        /// <param name="status">The response status.</param>
        /// <returns>The location header, if any.</returns>
        private static string GetLocation(string path, string status)
        {
            if (path.StartsWith("/redirect-to-xaml", StringComparison.Ordinal))
            {
                return "Location: /plain-target.xaml\r\n";
            }

            if (path.StartsWith("/redirect-to-bin", StringComparison.Ordinal))
            {
                return "Location: /plain-target.bin\r\n";
            }

            return status.StartsWith("302", StringComparison.Ordinal) ? "Location: /target/final.bin\r\n" : string.Empty;
        }

        /// <summary>Accepts and responds to one connection at a time.</summary>
        /// <returns>The server lifetime task.</returns>
        private async Task ServeAsync()
        {
            while (!_cancellation.IsCancellationRequested)
            {
                using var client = await _listener.AcceptTcpClientAsync(_cancellation.Token);
                await using var stream = client.GetStream();
                using var reader = new StreamReader(stream, Encoding.ASCII, false, ReaderBufferSize, true);
                var request = await reader.ReadLineAsync(_cancellation.Token);
                var path = request!.Split(' ')[1];
                Requests.Enqueue(path);
                while (!string.IsNullOrEmpty(await reader.ReadLineAsync(_cancellation.Token)))
                {
                    // Consume request headers before replying.
                }

                var status = GetStatus(path);
                var mime = GetMime(path);
                var root = _page ? "FixedPage" : "FixedDocument";
                var body = Encoding.UTF8.GetBytes($"<{root} xmlns=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation\" />");
                if (status.StartsWith("204", StringComparison.Ordinal))
                {
                    body = [];
                }

                var location = GetLocation(path, status);
                var headers = Encoding.ASCII.GetBytes($"HTTP/1.1 {status}\r\nContent-Type: {mime}\r\nContent-Length: {body.Length}\r\n{location}Connection: close\r\n\r\n");
                await stream.WriteAsync(headers, _cancellation.Token);
                await stream.WriteAsync(body, _cancellation.Token);
            }
        }
    }
}

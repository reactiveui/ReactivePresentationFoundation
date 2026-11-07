// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Windows.Documents;
using System.Windows.Markup;

namespace RPF.Presentation.Tests;

/// <summary>Checks direct HTTP fixed-document loading against WPF 10.0.13.</summary>
[NotInParallel]
public sealed class HttpFixedSourceTests
{
    /// <summary>The MIME type for loose XAML.</summary>
    private const string XamlContentType = "application/xaml+xml";

    /// <summary>The MIME type for plain text.</summary>
    private const string PlainTextContentType = "text/plain";

    /// <summary>One document and one page request.</summary>
    private const int SourceRequestCount = 2;

    /// <summary>The width of the page served by the fixture.</summary>
    private const double PageWidth = 123D;

    /// <summary>The height of the page served by the fixture.</summary>
    private const double PageHeight = 222D;

    /// <summary>The maximum wait for shutdown test synchronization.</summary>
    private static readonly TimeSpan ShutdownTimeout = TimeSpan.FromSeconds(10);

    /// <summary>HTTP MIME types select XAML, with an extension fallback for ordinary streams.</summary>
    /// <param name="extension">The requested extension.</param>
    /// <param name="contentType">The response MIME type.</param>
    /// <param name="status">The successful HTTP status.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(".bin", XamlContentType, 200)]
    [Arguments(".txt", XamlContentType, 200)]
    [Arguments(".xaml", PlainTextContentType, 200)]
    [Arguments(".xaml", "text/plain; charset=utf-8", 200)]
    [Arguments(".xaml", "application/octet-stream", 200)]
    [Arguments(".bin", "APPLICATION/XAML+XML", 200)]
    [Arguments(".bin", "application/vnd.ms-package.xps-fixedpage+xml", 200)]
    [Arguments(".bin", "application/vnd.ms-package.xps-fixeddocument+xml", 200)]
    [Arguments(".bin", "application/vnd.ms-package.xps-fixeddocumentsequence+xml", 200)]
    [Arguments(".bin", XamlContentType, 201)]
    public async Task SuccessfulResponseLoadsDocumentAndPage(string extension, string contentType, int status)
    {
        await using var server = new Server(contentType, status);
        var documentSource = server.Source($"document{extension}");
        var pageSource = server.Source($"page{extension}");
        var document = new DocumentReference { Source = documentSource }.GetDocument(false);
        var page = new PageContent { Source = pageSource }.GetPageRoot(false);

        await Assert.That(document).IsNotNull();
        await Assert.That(((IUriContext)document!).BaseUri).IsEqualTo(documentSource);
        await Assert.That(((IUriContext)page).BaseUri).IsEqualTo(pageSource);
        await Assert.That(page.Width).IsEqualTo(PageWidth);
        await Assert.That(page.Height).IsEqualTo(PageHeight);
        await Assert.That(server.RequestCount).IsEqualTo(SourceRequestCount);
    }

    /// <summary>Unsupported HTTP streams preserve each caller's WPF diagnostic.</summary>
    /// <param name="documentExtension">The document suffix.</param>
    /// <param name="pageExtension">The page suffix.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(".txt", ".txt")]
    [Arguments(".fdoc", ".fpage")]
    public async Task UnsupportedResponsePreservesCallerDiagnostic(string documentExtension, string pageExtension)
    {
        await using var server = new Server(PlainTextContentType, (int)HttpStatusCode.OK);
        var document = new DocumentReference { Source = server.Source($"document{documentExtension}") };
        var page = new PageContent { Source = server.Source($"page{pageExtension}") };

        var documentError = await Assert.That(() => document.GetDocument(false)).Throws<ApplicationException>();
        var pageError = await Assert.That(() => page.GetPageRoot(false)).Throws<ApplicationException>();

        await Assert.That(documentError!.Message).IsEqualTo("DocumentReference.Source references an unrecognized type of document stream.");
        await Assert.That(pageError!.Message).IsEqualTo("PageContent.Source references an unrecognized type of page stream.");
        await Assert.That(server.RequestCount).IsEqualTo(SourceRequestCount);
    }

    /// <summary>An explicit unrelated MIME type is not overridden by a XAML extension.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ExplicitOtherMimeDoesNotUseExtensionFallback()
    {
        await using var server = new Server("application/json", (int)HttpStatusCode.OK);
        var document = new DocumentReference { Source = server.Source("document.xaml") };
        var page = new PageContent { Source = server.Source("page.xaml") };
        await Assert.That(() => document.GetDocument(false)).Throws<ApplicationException>();
        await Assert.That(() => page.GetPageRoot(false)).Throws<ApplicationException>();
    }

    /// <summary>XAML and fixed-payload MIME parameters prevent converter selection in WPF.</summary>
    /// <param name="contentType">The parameterized response MIME type.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments("application/xaml+xml; charset=utf-8")]
    [Arguments("application/vnd.ms-package.xps-fixedpage+xml; charset=utf-8")]
    [Arguments("application/vnd.ms-package.xps-fixeddocument+xml; charset=utf-8")]
    [Arguments("application/vnd.ms-package.xps-fixeddocumentsequence+xml; charset=utf-8")]
    public async Task ParameterizedXamlMimeIsRejected(string contentType)
    {
        await using var server = new Server(contentType, (int)HttpStatusCode.OK);
        var document = new DocumentReference { Source = server.Source("document.xaml") };
        var page = new PageContent { Source = server.Source("page.xaml") };
        await Assert.That(() => document.GetDocument(false)).Throws<ApplicationException>();
        await Assert.That(() => page.GetPageRoot(false)).Throws<ApplicationException>();
    }

    /// <summary>HTTP failures precede MIME validation for both fixed-source callers.</summary>
    /// <param name="status">The failure status.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(404)]
    [Arguments(500)]
    public async Task HttpErrorThrowsWebException(int status)
    {
        await using var server = new Server(PlainTextContentType, status);
        var document = new DocumentReference { Source = server.Source("document.txt") };
        var page = new PageContent { Source = server.Source("page.txt") };

        var documentError = await Assert.That(() => document.GetDocument(false)).Throws<WebException>();
        var pageError = await Assert.That(() => page.GetPageRoot(false)).Throws<WebException>();

        await Assert.That(documentError!.Status).IsEqualTo(WebExceptionStatus.ProtocolError);
        await Assert.That(pageError!.Status).IsEqualTo(WebExceptionStatus.ProtocolError);
        using var documentResponse = await Assert.That(documentError.Response).IsTypeOf<HttpWebResponse>();
        using var pageResponse = await Assert.That(pageError.Response).IsTypeOf<HttpWebResponse>();
        await Assert.That(documentResponse!.StatusCode).IsEqualTo((HttpStatusCode)status);
        await Assert.That(pageResponse!.StatusCode).IsEqualTo((HttpStatusCode)status);
        await Assert.That(server.RequestCount).IsEqualTo(SourceRequestCount);
    }

    /// <summary>A successful empty response reaches the XAML parser.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NoContentThrowsXamlParseException()
    {
        await using var server = new Server(XamlContentType, (int)HttpStatusCode.NoContent);
        var document = new DocumentReference { Source = server.Source("document.bin") };
        var page = new PageContent { Source = server.Source("page.bin") };

        await Assert.That(() => document.GetDocument(false)).Throws<XamlParseException>();
        await Assert.That(() => page.GetPageRoot(false)).Throws<XamlParseException>();
        await Assert.That(server.RequestCount).IsEqualTo(SourceRequestCount);
    }

    /// <summary>Redirects load their response while keeping the requested root identity.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RedirectKeepsOriginalBaseUri()
    {
        await using var server = new Server(XamlContentType, (int)HttpStatusCode.OK);
        var documentSource = server.Source("redirect/document.bin");
        var pageSource = server.Source("redirect/page.bin");
        var document = new DocumentReference { Source = documentSource }.GetDocument(false);
        var page = new PageContent { Source = pageSource }.GetPageRoot(false);

        await Assert.That(document).IsNotNull();
        await Assert.That(((IUriContext)document!).BaseUri).IsEqualTo(documentSource);
        await Assert.That(((IUriContext)page).BaseUri).IsEqualTo(pageSource);
        await Assert.That(server.RequestCount).IsEqualTo(SourceRequestCount + SourceRequestCount);
    }

    /// <summary>Extension fallback uses the final response URI while retaining the original base URI.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RedirectMimeFallbackUsesFinalExtension()
    {
        await using var server = new Server(PlainTextContentType, (int)HttpStatusCode.OK);
        var documentSource = server.Source("redirect-xaml/document.bin");
        var pageSource = server.Source("redirect-xaml/page.bin");
        var document = new DocumentReference { Source = documentSource }.GetDocument(false);
        var page = new PageContent { Source = pageSource }.GetPageRoot(false);
        await Assert.That(((IUriContext)document!).BaseUri).IsEqualTo(documentSource);
        await Assert.That(((IUriContext)page).BaseUri).IsEqualTo(pageSource);
        await Assert.That(() => new DocumentReference { Source = server.Source("redirect-bin/document.xaml") }.GetDocument(false)).Throws<ApplicationException>();
        await Assert.That(() => new PageContent { Source = server.Source("redirect-bin/page.xaml") }.GetPageRoot(false)).Throws<ApplicationException>();
    }

    /// <summary>Package-bound sources reject HTTP escapes before contacting the endpoint.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task PackageContainmentPreventsNetworkRequests()
    {
        const string fixedNamespace = "http://schemas.microsoft.com/xps/2005/06";
        using var package = new XpsFixedPageMaterializerTests.Fixture($"<FixedPage xmlns='{fixedNamespace}' Width='100' Height='200' xml:lang='en-US'/>");
        await using var server = new Server(XamlContentType, (int)HttpStatusCode.OK);
        var document = new DocumentReference { Source = server.Source("document.bin") };
        var page = new PageContent { Source = server.Source("page.bin") };
        ((IUriContext)document).BaseUri = package.PartPackUri;
        ((IUriContext)page).BaseUri = package.PartPackUri;

        await Assert.That(() => document.GetDocument(false)).Throws<FileFormatException>();
        await Assert.That(() => page.GetPageRoot(false)).Throws<FileFormatException>();
        await Assert.That(server.RequestCount).IsEqualTo(0);
    }

    /// <summary>Disposal waits for a response worker before closing its listener.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DisposalAfterResponseAllowsWorkerToObserveCancellation()
    {
        var pause = new ResponsePause();
        var server = new Server(XamlContentType, (int)HttpStatusCode.OK, pause);
        Task? disposal = null;
        try
        {
            using var client = new TcpClient();
            await client.ConnectAsync(IPAddress.Loopback, server.Source("shutdown").Port);
            await using var stream = client.GetStream();
            await stream.WriteAsync("GET /page.xaml HTTP/1.1\r\nHost: localhost\r\nConnection: close\r\n\r\n"u8.ToArray());
            await pause.ResponseWritten.Task.WaitAsync(ShutdownTimeout);

            disposal = server.DisposeAsync().AsTask();
            await pause.CancellationCompleted.Task.WaitAsync(ShutdownTimeout);
            await Assert.That(server.RequestCount).IsEqualTo(1);
        }
        finally
        {
            _ = pause.Continue.TrySetResult();
            await (disposal ?? server.DisposeAsync().AsTask());
        }
    }

    /// <summary>Coordinates disposal with a worker that has finished writing a response.</summary>
    private sealed class ResponsePause
    {
        /// <summary>Gets the signal that the response has been written.</summary>
        public TaskCompletionSource ResponseWritten { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        /// <summary>Gets the signal that server cancellation has completed.</summary>
        public TaskCompletionSource CancellationCompleted { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        /// <summary>Gets the signal allowing the worker to continue.</summary>
        public TaskCompletionSource Continue { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
    }

    /// <summary>Serves complete deterministic responses on an operating-system-assigned loopback port.</summary>
    private sealed class Server : IAsyncDisposable
    {
        /// <summary>The ordinary presentation namespace used by loose XAML.</summary>
        private const string Presentation = "http://schemas.microsoft.com/winfx/2006/xaml/presentation";

        /// <summary>The route segment identifying a fixed document.</summary>
        private const string DocumentName = "document";

        /// <summary>The private listener.</summary>
        private readonly TcpListener _listener = new(IPAddress.Loopback, 0);

        /// <summary>The cancellation lifetime for socket operations.</summary>
        private readonly CancellationTokenSource _stop = new(TimeSpan.FromSeconds(30));

        /// <summary>The response loop.</summary>
        private readonly Task _worker;

        /// <summary>The response content type.</summary>
        private readonly string _contentType;

        /// <summary>The response status.</summary>
        private readonly int _status;

        /// <summary>An optional pause after writing a response.</summary>
        private readonly ResponsePause? _responsePause;

        /// <summary>The number of accepted requests.</summary>
        private int _requestCount;

        /// <summary>Initializes a new instance of the <see cref="Server"/> class and starts its listener.</summary>
        /// <param name="contentType">The response MIME type.</param>
        /// <param name="status">The response status.</param>
        /// <param name="responsePause">Optional synchronization for shutdown testing.</param>
        public Server(string contentType, int status, ResponsePause? responsePause = null)
        {
            _contentType = contentType;
            _status = status;
            _responsePause = responsePause;
            _listener.Start();
            _worker = Task.Run(Serve);
        }

        /// <summary>Gets the number of fully read requests.</summary>
        public int RequestCount => Volatile.Read(ref _requestCount);

        /// <summary>Builds a source on this server.</summary>
        /// <param name="path">The source path.</param>
        /// <returns>The absolute loopback URI.</returns>
        public Uri Source(string path) => new($"http://127.0.0.1:{((IPEndPoint)_listener.LocalEndpoint).Port}/{path}");

        /// <inheritdoc/>
        public async ValueTask DisposeAsync()
        {
            await _stop.CancelAsync();
            _ = _responsePause?.CancellationCompleted.TrySetResult();
            try
            {
                await _worker;
            }
            catch (OperationCanceledException) when (_stop.IsCancellationRequested)
            {
            }
            finally
            {
                _listener.Dispose();
                _stop.Dispose();
            }
        }

        /// <summary>Gets a final route whose extension can differ from the requested route.</summary>
        /// <param name="path">The initial route.</param>
        /// <returns>The redirect target.</returns>
        private static string GetRedirectTarget(string path)
        {
            var name = path.Contains(DocumentName, StringComparison.Ordinal) ? DocumentName : "page";
            if (path.StartsWith("/redirect-xaml/", StringComparison.Ordinal))
            {
                return $"/final/{name}.xaml";
            }

            return path.StartsWith("/redirect-bin/", StringComparison.Ordinal) ? $"/final/{name}.bin" : $"/final{path}";
        }

        /// <summary>Reads each request and writes its complete response before accepting another.</summary>
        /// <returns>The server lifetime task.</returns>
        private async Task Serve()
        {
            while (true)
            {
                using var client = await _listener.AcceptTcpClientAsync(_stop.Token);
                await using var stream = client.GetStream();
                using var reader = new StreamReader(stream, Encoding.ASCII, leaveOpen: true);
                var request = await reader.ReadLineAsync(_stop.Token) ?? throw new InvalidDataException("Missing HTTP request line.");
                var header = await reader.ReadLineAsync(_stop.Token);
                while (!string.IsNullOrEmpty(header))
                {
                    header = await reader.ReadLineAsync(_stop.Token);
                }

                _ = Interlocked.Increment(ref _requestCount);
                var path = request.Split(' ')[1];
                var redirect = path.StartsWith("/redirect", StringComparison.Ordinal);
                var status = redirect ? (int)HttpStatusCode.Redirect : _status;
                var body = path.Contains(DocumentName, StringComparison.Ordinal)
                    ? $"<FixedDocument xmlns='{Presentation}'/>"
                    : $"<FixedPage xmlns='{Presentation}' Width='123' Height='222'/>";
                if (redirect || status == (int)HttpStatusCode.NoContent)
                {
                    body = string.Empty;
                }

                var payload = Encoding.UTF8.GetBytes(body);
                var location = redirect ? $"Location: {GetRedirectTarget(path)}\r\n" : string.Empty;
                var headers = Encoding.ASCII.GetBytes($"HTTP/1.1 {status} Test\r\n{location}Content-Type: {_contentType}\r\nContent-Length: {payload.Length}\r\nConnection: close\r\n\r\n");
                await stream.WriteAsync(headers, _stop.Token);
                await stream.WriteAsync(payload, _stop.Token);
                if (_responsePause is not null)
                {
                    _ = _responsePause.ResponseWritten.TrySetResult();
                    await _responsePause.Continue.Task;
                }
            }
        }
    }
}

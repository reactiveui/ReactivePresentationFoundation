// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Reflection;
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

    /// <summary>The route of a document with the XAML extension.</summary>
    private const string DocumentXamlName = "document.xaml";

    /// <summary>The route of a page with the XAML extension.</summary>
    private const string PageXamlName = "page.xaml";

    /// <summary>The route of a page with an unknown extension.</summary>
    private const string PageBinName = "page.bin";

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
    /// <param name="contentType">The response media type.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(".txt", ".txt", PlainTextContentType)]
    [Arguments(".fdoc", ".fpage", PlainTextContentType)]
    [Arguments(".html", ".html", "text/html")]
    [Arguments(".xbap", ".xbap", "application/x-ms-xbap")]
    public async Task UnsupportedResponsePreservesCallerDiagnostic(string documentExtension, string pageExtension, string contentType)
    {
        await using var server = new Server(contentType, (int)HttpStatusCode.OK);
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
        var document = new DocumentReference { Source = server.Source(DocumentXamlName) };
        var page = new PageContent { Source = server.Source(PageXamlName) };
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
        var document = new DocumentReference { Source = server.Source(DocumentXamlName) };
        var page = new PageContent { Source = server.Source(PageXamlName) };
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
        var page = new PageContent { Source = server.Source(PageBinName) };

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

    /// <summary>Requests carry the default user agent that WPF gives requests that have none.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RequestsCarryTheDefaultUserAgent()
    {
        await using var server = new Server(XamlContentType, (int)HttpStatusCode.OK);

        _ = new PageContent { Source = server.Source(PageXamlName) }.GetPageRoot(false);

        await Assert.That(server.LastRequestHeaders).Contains("User-Agent: Mozilla/4.0 (compatible; MSIE 8.0; RPF)");
    }

    /// <summary>The cookies that the application stored for the address are sent with the request, among any others stored for the host.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task StoredCookiesAreSent()
    {
        await using var server = new Server(XamlContentType, (int)HttpStatusCode.OK);
        Application.SetCookie(server.Source(PageXamlName), "rpfsent=one; path=/");

        _ = new PageContent { Source = server.Source(PageXamlName) }.GetPageRoot(false);

        var cookies = string.Empty;
        foreach (var line in server.LastRequestHeaders.Split('\n'))
        {
            if (line.StartsWith("Cookie:", StringComparison.Ordinal))
            {
                cookies = line;
                break;
            }
        }

        await Assert.That(cookies).Contains("rpfsent=one");
    }

    /// <summary>The cookies that a response sets are stored for the address.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ResponseCookiesAreStored()
    {
        await using var server = new Server(XamlContentType, (int)HttpStatusCode.OK) { SetCookie = "rpfstored=two; path=/" };

        _ = new DocumentReference { Source = server.Source(DocumentXamlName) }.GetDocument(false);

        await Assert.That(Application.GetCookie(server.Source("anything.xaml"))).Contains("rpfstored=two");
    }

    /// <summary>HTTP responses cannot select the compiled root loader by MIME type or final extension.</summary>
    /// <param name="contentType">The response content type, or an empty value when it is omitted.</param>
    /// <param name="documentName">The document response path.</param>
    /// <param name="pageName">The page response path.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments("application/baml+xml", "document.bin", "page.bin")]
    [Arguments("APPLICATION/BAML+XML", "document.bin", "page.bin")]
    [Arguments("", "document.baml", "page.BAML")]
    public async Task CompiledResponsesAreRejectedBeforeRootActivation(string contentType, string documentName, string pageName)
    {
        await using var server = new Server(contentType, (int)HttpStatusCode.OK);
        var previous = PresentationRuntime.ComponentLoader;
        var loader = new RootLoaderStub();
        PresentationRuntime.ComponentLoader = loader;
        try
        {
            var document = new DocumentReference { Source = server.Source(documentName) };
            var page = new PageContent { Source = server.Source(pageName) };

            var documentError = await Assert.That(() => document.GetDocument(false)).Throws<ApplicationException>();
            var pageError = await Assert.That(() => page.GetPageRoot(false)).Throws<ApplicationException>();

            await Assert.That(documentError!.Message).IsEqualTo("DocumentReference.Source references an unrecognized type of document stream.");
            await Assert.That(pageError!.Message).IsEqualTo("PageContent.Source references an unrecognized type of page stream.");
            await Assert.That(loader.CallCount).IsEqualTo(0);
            await Assert.That(server.RequestCount).IsEqualTo(SourceRequestCount);
        }
        finally
        {
            PresentationRuntime.ComponentLoader = previous;
        }
    }

    /// <summary>Default credentials go only to local and private literal addresses, and only where zones exist.</summary>
    /// <param name="address">The request address.</param>
    /// <param name="isWindows">Whether the platform maps zones.</param>
    /// <param name="expected">Whether credentials are sent.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments("http://127.0.0.1/page.xaml", true, true)]
    [Arguments("http://10.1.2.3/page.xaml", true, true)]
    [Arguments("http://172.16.0.1/page.xaml", true, true)]
    [Arguments("http://172.32.0.1/page.xaml", true, false)]
    [Arguments("http://192.168.1.1/page.xaml", true, true)]
    [Arguments("http://169.254.1.1/page.xaml", true, true)]
    [Arguments("http://[::1]/page.xaml", true, true)]
    [Arguments("http://[fe80::1]/page.xaml", true, true)]
    [Arguments("http://8.8.8.8/page.xaml", true, false)]
    [Arguments("http://intranet/page.xaml", true, false)]
    [Arguments("http://127.0.0.1/page.xaml", false, false)]
    public async Task DefaultCredentialsFollowTheZonePolicy(string address, bool isWindows, bool expected)
    {
        var helper = typeof(XamlReader).Assembly.GetType("System.Windows.Documents.XpsWebRequestHelper", true)!;
        var method = helper.GetMethod("ShouldSendDefaultCredentials", BindingFlags.Static | BindingFlags.NonPublic)!;

        var result = (bool)method.Invoke(null, [new Uri(address), isWindows])!;

        await Assert.That(result).IsEqualTo(expected);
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
        var page = new PageContent { Source = server.Source(PageBinName) };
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

    /// <summary>A root loader that records whether untrusted compiled markup reached it.</summary>
    private sealed class RootLoaderStub : ICompiledComponentLoader, ICompiledRootLoader
    {
        /// <summary>Gets the number of root activations.</summary>
        public int CallCount { get; private set; }

        /// <inheritdoc/>
        public void LoadComponent(object component, Uri resourceLocator) => throw new NotSupportedException();

        /// <inheritdoc/>
        public object LoadRoot(Stream stream, Uri baseUri, Assembly? resourceAssembly)
        {
            CallCount++;
            return new FixedPage();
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

        /// <summary>The header lines of the most recent request.</summary>
        private string _lastRequestHeaders = string.Empty;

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

        /// <summary>Gets the cookie that every response sets, or null for none.</summary>
        public string? SetCookie { get; init; }

        /// <summary>Gets the header lines of the most recent request.</summary>
        public string LastRequestHeaders => Volatile.Read(ref _lastRequestHeaders);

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

        /// <summary>Reads the header lines of a request up to the empty line.</summary>
        /// <param name="reader">The request reader, positioned after the request line.</param>
        /// <returns>The header lines.</returns>
        private async Task<string> ReadHeaders(StreamReader reader)
        {
            var captured = new StringBuilder();
            var header = await reader.ReadLineAsync(_stop.Token);
            while (!string.IsNullOrEmpty(header))
            {
                _ = captured.AppendLine(header);
                header = await reader.ReadLineAsync(_stop.Token);
            }

            return captured.ToString();
        }

        /// <summary>Builds the response headers and body for a request path.</summary>
        /// <param name="path">The request path.</param>
        /// <returns>The encoded headers and the body bytes.</returns>
        private (byte[] Headers, byte[] Payload) BuildResponse(string path)
        {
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
            var cookieHeader = SetCookie is null ? string.Empty : $"Set-Cookie: {SetCookie}\r\n";
            var contentTypeHeader = _contentType.Length == 0 ? string.Empty : $"Content-Type: {_contentType}\r\n";
            var headers = Encoding.ASCII.GetBytes($"HTTP/1.1 {status} Test\r\n{location}{cookieHeader}{contentTypeHeader}" +
                $"Content-Length: {payload.Length}\r\nConnection: close\r\n\r\n");
            return (headers, payload);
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
                Volatile.Write(ref _lastRequestHeaders, await ReadHeaders(reader));

                _ = Interlocked.Increment(ref _requestCount);
                var path = request.Split(' ')[1];
                var (headers, payload) = BuildResponse(path);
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

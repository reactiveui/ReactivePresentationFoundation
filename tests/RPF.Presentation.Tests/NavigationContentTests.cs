// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics;
using System.IO.Packaging;
using System.Net;
using System.Net.Sockets;
using System.Windows.Threading;

namespace RPF.Presentation.Tests;

/// <summary>Verifies navigation to loose XAML, site of origin files, web documents and HTML content, and the sandbox flag.</summary>
[NotInParallel]
public sealed class NavigationContentTests
{
    /// <summary>The extension of XAML files.</summary>
    private const string XamlExtension = ".xaml";

    /// <summary>The name of the XAML document of the test server.</summary>
    private const string PageXaml = "page.xaml";

    /// <summary>The name of the HTML document of the test server.</summary>
    private const string PageHtml = "page.html";

    /// <summary>The name of the XAML document that the test server delays.</summary>
    private const string SlowXaml = "slow.xaml";

    /// <summary>The name of the Navigating event.</summary>
    private const string NavigatingName = "Navigating";

    /// <summary>The XAML document that every test server and file serves.</summary>
    private const string BorderXaml = "<Border xmlns=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation\" Width=\"40\" />";

    /// <summary>The HTML document that every test server and file serves.</summary>
    private const string Html = "<html><body>hello</body></html>";

    /// <summary>The seconds to wait for an asynchronous navigation.</summary>
    private const int TimeoutSeconds = 20;

    /// <summary>The milliseconds between two dispatcher pumps.</summary>
    private const int PumpIntervalMilliseconds = 5;

    /// <summary>The milliseconds a late response is given to arrive.</summary>
    private const int SettleMilliseconds = 500;

    /// <summary>The expected width of the loaded border.</summary>
    private const double BorderWidth = 40;

    /// <summary>Registers the pack URI scheme before a test creates a pack URI.</summary>
    static NavigationContentTests() => _ = PackUriHelper.UriSchemePack;

    /// <summary>A site of origin XAML file is loaded, reports progress and hands out its response.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SiteOfOriginXamlFileIsLoaded()
    {
        var name = $"nav-site-{Guid.NewGuid():N}{XamlExtension}";
        var path = Path.Combine(AppContext.BaseDirectory, name);
        await File.WriteAllTextAsync(path, BorderXaml);
        try
        {
            var frame = new Frame();
            var raised = new List<string>();
            string? responseType = null;
            long progress = -1;
            frame.Navigating += (_, e) => raised.Add(NavigatingName);
            frame.NavigationProgress += (_, e) =>
            {
                raised.Add("Progress");
                progress = e.BytesRead;
            };
            frame.Navigated += (_, e) =>
            {
                raised.Add("Navigated");
                responseType = e.WebResponse?.ContentType;
            };
            frame.LoadCompleted += (_, _) => raised.Add("LoadCompleted");

            _ = frame.Navigate(Abs($"pack://siteoforigin:,,,/{name}"));

            await Assert.That(frame.Content).IsTypeOf<Border>();
            await Assert.That(((Border)frame.Content!).Width).IsEqualTo(BorderWidth);
            await Assert.That(string.Join(",", raised)).IsEqualTo("Navigating,Progress,Navigated,LoadCompleted");
            await Assert.That(progress).IsEqualTo(new FileInfo(path).Length);
            await Assert.That(responseType).IsEqualTo("application/xaml+xml");
        }
        finally
        {
            File.Delete(path);
        }
    }

    /// <summary>A relative URI that names a content file beside the application is loaded.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RelativeContentFileIsLoaded()
    {
        var name = $"nav-content-{Guid.NewGuid():N}{XamlExtension}";
        var path = Path.Combine(AppContext.BaseDirectory, name);
        await File.WriteAllTextAsync(path, BorderXaml);
        try
        {
            var frame = new Frame();

            _ = frame.Navigate(Rel(name));

            await Assert.That(frame.Content).IsTypeOf<Border>();
            await Assert.That(frame.Source!.OriginalString).IsEqualTo(name);
        }
        finally
        {
            File.Delete(path);
        }
    }

    /// <summary>A file URI to XAML is loaded and the sandbox flag shows it in a web browser instead.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SandboxShowsExternalXamlInBrowser()
    {
        var path = Path.Combine(Path.GetTempPath(), $"nav-file-{Guid.NewGuid():N}{XamlExtension}");
        await File.WriteAllTextAsync(path, BorderXaml);
        using var scope = new BrowserScope();
        try
        {
            var plain = new Frame();
            _ = plain.Navigate(FileUri(path));
            var sandboxed = new Frame { SandboxExternalContent = true };
            _ = sandboxed.Navigate(FileUri(path));

            await Assert.That(plain.Content).IsTypeOf<Border>();
            await Assert.That(sandboxed.Content).IsTypeOf<WebBrowser>();
            await Assert.That(scope.Requests.Count).IsEqualTo(1);
            await Assert.That(scope.Requests[0].Uri).IsEqualTo(FileUri(path));
        }
        finally
        {
            File.Delete(path);
        }
    }

    /// <summary>An HTML file is handed to the web browser.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task HtmlFileIsHostedInWebBrowser()
    {
        var name = $"nav-html-{Guid.NewGuid():N}.html";
        var path = Path.Combine(AppContext.BaseDirectory, name);
        await File.WriteAllTextAsync(path, Html);
        using var scope = new BrowserScope();
        try
        {
            var frame = new Frame();

            _ = frame.Navigate(Abs($"pack://siteoforigin:,,,/{name}"));

            await Assert.That(frame.Content).IsTypeOf<WebBrowser>();
            await Assert.That(scope.Requests.Count).IsEqualTo(1);
            await Assert.That(scope.Requests[0].Uri.LocalPath).IsEqualTo(Path.GetFullPath(path));
        }
        finally
        {
            File.Delete(path);
        }
    }

    /// <summary>A web XAML document is fetched asynchronously, with the request and response in the event arguments.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task WebXamlIsLoadedAsynchronously()
    {
        using var server = new TestServer();
        var frame = new Frame();
        var raised = new List<string>();
        WebRequest? request = null;
        WebResponse? response = null;
        frame.Navigating += (_, e) =>
        {
            raised.Add(NavigatingName);
            request = e.WebRequest;
        };
        frame.Navigated += (_, e) =>
        {
            raised.Add("Navigated");
            response = e.WebResponse;
        };
        frame.LoadCompleted += (_, _) => raised.Add("LoadCompleted");

        var result = frame.Navigate(server.Address(PageXaml));

        await Assert.That(result).IsTrue();
        await Assert.That(frame.Content).IsNull();
        await Assert.That(string.Join(",", raised)).IsEqualTo(NavigatingName);
        await Assert.That(request).IsNotNull();
        await Assert.That(PumpUntil(() => frame.Content is not null)).IsTrue();
        await Assert.That(frame.Content).IsTypeOf<Border>();
        await Assert.That(string.Join(",", raised)).IsEqualTo("Navigating,Navigated,LoadCompleted");
        await Assert.That(response).IsNotNull();
        await Assert.That(frame.CurrentSource).IsEqualTo(server.Address(PageXaml));
    }

    /// <summary>A web HTML document is handed to the web browser.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task WebHtmlIsHostedInWebBrowser()
    {
        using var server = new TestServer();
        using var scope = new BrowserScope();
        var frame = new Frame();

        _ = frame.Navigate(server.Address(PageHtml));

        await Assert.That(PumpUntil(() => frame.Content is not null)).IsTrue();
        await Assert.That(frame.Content).IsTypeOf<WebBrowser>();
        await Assert.That(scope.Requests.Count).IsEqualTo(1);
        await Assert.That(scope.Requests[0].Uri).IsEqualTo(server.Address(PageHtml));
    }

    /// <summary>StopLoading aborts a pending web request and raises NavigationStopped; the late response is dropped.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task StopLoadingAbortsPendingWebNavigation()
    {
        using var server = new TestServer();
        var frame = new Frame();
        var stopped = 0;
        var navigated = 0;
        frame.NavigationStopped += (_, _) => stopped++;
        frame.Navigated += (_, _) => navigated++;
        _ = frame.Navigate(server.Address(SlowXaml));
        await Assert.That(server.WaitForRequest()).IsTrue();

        frame.StopLoading();
        server.ReleaseSlow();
        Pump(TimeSpan.FromMilliseconds(SettleMilliseconds));

        await Assert.That(stopped).IsEqualTo(1);
        await Assert.That(navigated).IsEqualTo(0);
        await Assert.That(frame.Content).IsNull();
    }

    /// <summary>A second navigation supersedes a pending web navigation, which raises NavigationStopped.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NewNavigationSupersedesPendingWebNavigation()
    {
        using var server = new TestServer();
        var frame = new Frame();
        var stopped = 0;
        frame.NavigationStopped += (_, _) => stopped++;
        _ = frame.Navigate(server.Address(SlowXaml));
        await Assert.That(server.WaitForRequest()).IsTrue();

        _ = frame.Navigate(new Page());
        server.ReleaseSlow();

        await Assert.That(stopped).IsEqualTo(1);
        await Assert.That(frame.Content).IsTypeOf<Page>();
    }

    /// <summary>A missing web document raises NavigationFailed with the request and the web exception.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task MissingWebDocumentRaisesNavigationFailed()
    {
        using var server = new TestServer();
        var frame = new Frame();
        Exception? failure = null;
        WebRequest? request = null;
        frame.NavigationFailed += (_, e) =>
        {
            failure = e.Exception;
            request = e.WebRequest;
            e.Handled = true;
        };

        _ = frame.Navigate(server.Address("missing.xaml"));

        await Assert.That(PumpUntil(() => failure is not null)).IsTrue();
        await Assert.That(failure).IsTypeOf<WebException>();
        await Assert.That(request).IsNotNull();
        await Assert.That(frame.Content).IsNull();
    }

    /// <summary>Creates a relative URI.</summary>
    /// <param name="path">The path.</param>
    /// <returns>The URI.</returns>
    private static Uri Rel(string path) => new(path, UriKind.Relative);

    /// <summary>Creates an absolute URI.</summary>
    /// <param name="address">The address.</param>
    /// <returns>The URI.</returns>
    private static Uri Abs(string address) => new(address, UriKind.Absolute);

    /// <summary>Creates the URI of a file.</summary>
    /// <param name="path">The file path.</param>
    /// <returns>The URI.</returns>
    private static Uri FileUri(string path) => new(path);

    /// <summary>Pumps the dispatcher of the test thread until a condition holds.</summary>
    /// <param name="condition">The condition.</param>
    /// <returns>Whether the condition held before the timeout.</returns>
    private static bool PumpUntil(Func<bool> condition)
    {
        var start = Stopwatch.GetTimestamp();
        while (Stopwatch.GetElapsedTime(start) < TimeSpan.FromSeconds(TimeoutSeconds))
        {
            Dispatcher.CurrentDispatcher.Pump();
            if (condition())
            {
                return true;
            }

            Thread.Sleep(PumpIntervalMilliseconds);
        }

        return false;
    }

    /// <summary>Pumps the dispatcher of the test thread for a while.</summary>
    /// <param name="duration">How long to pump.</param>
    private static void Pump(TimeSpan duration)
    {
        var start = Stopwatch.GetTimestamp();
        while (Stopwatch.GetElapsedTime(start) < duration)
        {
            Dispatcher.CurrentDispatcher.Pump();
            Thread.Sleep(PumpIntervalMilliseconds);
        }
    }

    /// <summary>Installs a browser backend that records navigation requests, and restores the previous factory.</summary>
    private sealed class BrowserScope : IDisposable
    {
        /// <summary>Stores the factory that was installed before the scope.</summary>
        private readonly IBrowserBackendFactory? _previous = PresentationRuntime.BrowserBackendFactory;

        /// <summary>Initializes a new instance of the <see cref="BrowserScope"/> class.</summary>
        public BrowserScope() => PresentationRuntime.BrowserBackendFactory = new RecordingFactory(Requests);

        /// <summary>Gets the navigation requests that reached a backend.</summary>
        internal List<BrowserNavigationRequest> Requests { get; } = [];

        /// <inheritdoc/>
        public void Dispose() => PresentationRuntime.BrowserBackendFactory = _previous;
    }

    /// <summary>Creates backends that record navigation requests.</summary>
    /// <param name="requests">The list that receives the requests.</param>
    private sealed class RecordingFactory(List<BrowserNavigationRequest> requests) : IBrowserBackendFactory
    {
        /// <inheritdoc/>
        public IBrowserBackend CreateBackend() => new RecordingBackend(requests);
    }

    /// <summary>A backend that records navigation requests.</summary>
    /// <param name="requests">The list that receives the requests.</param>
    private sealed class RecordingBackend(List<BrowserNavigationRequest> requests) : IBrowserBackend
    {
        /// <inheritdoc/>
        public event EventHandler<BrowserNavigatingEventArgs>? Navigating
        {
            add { }
            remove { }
        }

        /// <inheritdoc/>
        public event EventHandler<BrowserNavigationEventArgs>? Navigated
        {
            add { }
            remove { }
        }

        /// <inheritdoc/>
        public event EventHandler<BrowserNavigationEventArgs>? LoadCompleted
        {
            add { }
            remove { }
        }

        /// <inheritdoc/>
        public event EventHandler? FrameChanged
        {
            add { }
            remove { }
        }

        /// <inheritdoc/>
        public Uri? Source { get; private set; }

        /// <inheritdoc/>
        public bool CanGoBack => false;

        /// <inheritdoc/>
        public bool CanGoForward => false;

        /// <inheritdoc/>
        public object? Document => null;

        /// <inheritdoc/>
        public object? ObjectForScripting { get; set; }

        /// <inheritdoc/>
        public ImageSource? Frame => null;

        /// <inheritdoc/>
        public void Pump()
        {
        }

        /// <inheritdoc/>
        public void Navigate(BrowserNavigationRequest request)
        {
            Source = request.Uri;
            requests.Add(request);
        }

        /// <inheritdoc/>
        public void NavigateToStream(Stream stream)
        {
        }

        /// <inheritdoc/>
        public void NavigateToString(string text)
        {
        }

        /// <inheritdoc/>
        public void GoBack()
        {
        }

        /// <inheritdoc/>
        public void GoForward()
        {
        }

        /// <inheritdoc/>
        public void Refresh(bool noCache)
        {
        }

        /// <inheritdoc/>
        public object? InvokeScript(string scriptName, object[] arguments) => null;

        /// <inheritdoc/>
        public void Resize(Size size, double scale)
        {
        }

        /// <inheritdoc/>
        public void SetFocus(bool focused)
        {
        }

        /// <inheritdoc/>
        public void SendPointer(BrowserPointerEvent input)
        {
        }

        /// <inheritdoc/>
        public bool SendKey(BrowserKeyEvent input) => false;

        /// <inheritdoc/>
        public bool SendText(string text) => false;

        /// <inheritdoc/>
        public bool SendWheel(BrowserWheelEvent input) => false;

        /// <inheritdoc/>
        public void Dispose()
        {
        }
    }

    /// <summary>A local HTTP server that serves XAML, HTML and a response that waits until it is released.</summary>
    private sealed class TestServer : IDisposable
    {
        /// <summary>The listener.</summary>
        private readonly HttpListener _listener = new();

        /// <summary>The port the listener uses.</summary>
        private readonly int _port;

        /// <summary>Releases the slow response.</summary>
        private readonly ManualResetEventSlim _slow = new(false);

        /// <summary>Signals that a slow request arrived.</summary>
        private readonly ManualResetEventSlim _arrived = new(false);

        /// <summary>Initializes a new instance of the <see cref="TestServer"/> class and starts listening.</summary>
        public TestServer()
        {
            using var probe = new TcpListener(IPAddress.Loopback, 0);
            probe.Start();
            _port = ((IPEndPoint)probe.LocalEndpoint).Port;
            probe.Stop();
            _listener.Prefixes.Add($"http://127.0.0.1:{_port}/");
            _listener.Start();
            _ = Task.Run(Serve);
        }

        /// <summary>Gets the address of a document.</summary>
        /// <param name="name">The document name.</param>
        /// <returns>The absolute address.</returns>
        public Uri Address(string name) => new($"http://127.0.0.1:{_port}/{name}");

        /// <summary>Waits until the slow document was requested.</summary>
        /// <returns>Whether the request arrived.</returns>
        public bool WaitForRequest() => _arrived.Wait(TimeSpan.FromSeconds(TimeoutSeconds));

        /// <summary>Lets the slow response complete.</summary>
        public void ReleaseSlow() => _slow.Set();

        /// <inheritdoc/>
        public void Dispose()
        {
            _slow.Set();
            _listener.Close();
            _slow.Dispose();
            _arrived.Dispose();
        }

        /// <summary>Writes a document by name.</summary>
        /// <param name="context">The request context.</param>
        /// <param name="path">The document name.</param>
        private static void Write(HttpListenerContext context, string path)
        {
            var isHtml = path == PageHtml;
            if (!isHtml && path is not (PageXaml or SlowXaml))
            {
                context.Response.StatusCode = (int)HttpStatusCode.NotFound;
                context.Response.Close();
                return;
            }

            var body = System.Text.Encoding.UTF8.GetBytes(isHtml ? Html : BorderXaml);
            context.Response.ContentType = isHtml ? "text/html" : "application/xaml+xml";
            context.Response.ContentLength64 = body.Length;
            context.Response.OutputStream.Write(body);
            context.Response.Close();
        }

        /// <summary>Answers requests until the listener closes.</summary>
        /// <returns>The task of the accept loop.</returns>
        private async Task Serve()
        {
            while (_listener.IsListening)
            {
                HttpListenerContext context;
                try
                {
                    context = await _listener.GetContextAsync();
                }
                catch (Exception exception) when (exception is HttpListenerException or ObjectDisposedException)
                {
                    return;
                }

                _ = Task.Run(() => Respond(context));
            }
        }

        /// <summary>Writes the response of one request.</summary>
        /// <param name="context">The request context.</param>
        private void Respond(HttpListenerContext context)
        {
            var path = context.Request.Url!.AbsolutePath.TrimStart('/');
            try
            {
                if (path == SlowXaml)
                {
                    _arrived.Set();
                    _ = _slow.Wait(TimeSpan.FromSeconds(TimeoutSeconds));
                }

                Write(context, path);
            }
            catch (Exception exception) when (exception is HttpListenerException or IOException or ObjectDisposedException)
            {
                // The client aborted the request.
            }
        }
    }
}

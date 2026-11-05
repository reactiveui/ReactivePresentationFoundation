// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Windows.Documents;

namespace HttpDocumentSourceOracle;

/// <summary>Checks asynchronous PageContent HTTP behavior in WPF.</summary>
public sealed class PageContentHttpAsyncTests
{
    /// <summary>Successful status.</summary>
    private const string Ok = "200 OK";

    /// <summary>XAML MIME type.</summary>
    private const string XamlMime = "application/xaml+xml";

    /// <summary>The operation timeout.</summary>
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

    /// <summary>Checks completion timing and cache behavior for successful requests.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SuccessfulRequestCachesAndForceReloads()
    {
        await using var server = new PageServer(Ok, XamlMime);
        var content = new PageContent { Source = server.Uri };
        var first = new TaskCompletionSource<GetPageRootCompletedEventArgs>(TaskCreationOptions.RunContinuationsAsynchronously);
        content.GetPageRootCompleted += (_, args) => first.TrySetResult(args);
        content.GetPageRootAsync(false);
        await Assert.That(first.Task.IsCompleted).IsFalse();
        var result = await first.Task.WaitAsync(Timeout);
        await Assert.That(result.Error).IsNull();
        await Assert.That(result.Cancelled).IsFalse();
        var page = result.Result;
        await Assert.That(page).IsNotNull();
        await Assert.That(server.RequestCount).IsEqualTo(1);

        GetPageRootCompletedEventArgs? cached = null;
        content.GetPageRootCompleted += (_, args) => cached = args;
        content.GetPageRootAsync(false);
        await Assert.That(cached).IsNotNull();
        await Assert.That(ReferenceEquals(page, cached!.Result)).IsTrue();
        await Assert.That(server.RequestCount).IsEqualTo(1);

        var reloaded = new TaskCompletionSource<GetPageRootCompletedEventArgs>(TaskCreationOptions.RunContinuationsAsynchronously);
        content.GetPageRootCompleted += (_, args) => reloaded.TrySetResult(args);
        content.GetPageRootAsync(true);
        await Assert.That(reloaded.Task.IsCompleted).IsFalse();
        var second = await reloaded.Task.WaitAsync(Timeout);
        await Assert.That(second.Error).IsNull();
        await Assert.That(ReferenceEquals(page, second.Result)).IsFalse();
        await Assert.That(server.RequestCount).IsEqualTo(1 + 1);
    }

    /// <summary>Checks an unsupported HTTP MIME response is reported through completion.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task UnsupportedMimeReportsCompletionError()
    {
        await using var server = new PageServer(Ok, "application/json");
        var content = new PageContent { Source = server.Uri };
        var completion = new TaskCompletionSource<GetPageRootCompletedEventArgs>(TaskCreationOptions.RunContinuationsAsynchronously);
        content.GetPageRootCompleted += (_, args) => completion.TrySetResult(args);
        content.GetPageRootAsync(false);
        var result = await completion.Task.WaitAsync(Timeout);
        await Assert.That(result.Error).IsTypeOf<ApplicationException>();
        await Assert.That(result.Cancelled).IsFalse();
        await Assert.That(server.RequestCount).IsEqualTo(1);
    }

    /// <summary>Checks an HTTP protocol failure escapes through the dispatcher.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task MissingPageThrowsOnDispatcherWithoutCompletion()
    {
        await using var server = new PageServer("404 Not Found", XamlMime);
        var content = new PageContent { Source = server.Uri };
        var exception = new TaskCompletionSource<Exception>(TaskCreationOptions.RunContinuationsAsynchronously);
        var completed = false;
        content.GetPageRootCompleted += (_, _) => completed = true;
        DispatcherUnhandledExceptionEventHandler handler = (_, args) =>
        {
            args.Handled = true;
            _ = exception.TrySetResult(args.Exception);
        };
        Dispatcher.CurrentDispatcher.UnhandledException += handler;
        try
        {
            content.GetPageRootAsync(false);
            var error = await exception.Task.WaitAsync(Timeout);
            var webError = await Assert.That(error).IsTypeOf<WebException>();
            await Assert.That(webError!.Status).IsEqualTo(WebExceptionStatus.ProtocolError);
            using var response = (HttpWebResponse)webError.Response!;
            await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.NotFound);
            await Assert.That(completed).IsFalse();
            await Assert.That(server.RequestCount).IsEqualTo(1);
        }
        finally
        {
            Dispatcher.CurrentDispatcher.UnhandledException -= handler;
        }
    }

    /// <summary>Checks cancellation before dispatch completes without making an HTTP request.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CancelBeforeDispatchCompletesAsCancelled()
    {
        await using var server = new PageServer(Ok, XamlMime);
        var content = new PageContent { Source = server.Uri };
        var completion = new TaskCompletionSource<GetPageRootCompletedEventArgs>(TaskCreationOptions.RunContinuationsAsynchronously);
        content.GetPageRootCompleted += (_, args) => completion.TrySetResult(args);
        content.GetPageRootAsync(false);
        content.GetPageRootAsyncCancel();
        var result = await completion.Task.WaitAsync(Timeout);
        await Assert.That(result.Cancelled).IsTrue();
        await Assert.That(result.Error).IsNull();
        await Assert.That(server.RequestCount).IsEqualTo(0);
    }

    /// <summary>Serves a simple response from an ephemeral loopback port.</summary>
    private sealed class PageServer : IAsyncDisposable
    {
        /// <summary>The reader buffer size.</summary>
        private const int ReaderBufferSize = 1024;

        /// <summary>The listener.</summary>
        private readonly TcpListener _listener = new(IPAddress.Loopback, 0);

        /// <summary>The cancellation source.</summary>
        private readonly CancellationTokenSource _cancellation = new();

        /// <summary>The server worker.</summary>
        private readonly Task _worker;

        /// <summary>The status line.</summary>
        private readonly string _status;

        /// <summary>The response MIME type.</summary>
        private readonly string _mime;

        /// <summary>The request count.</summary>
        private int _requestCount;

        /// <summary>Initializes a new instance of the <see cref="PageServer"/> class.</summary>
        /// <param name="status">The status.</param>
        /// <param name="mime">The MIME type.</param>
        public PageServer(string status, string mime)
        {
            _status = status;
            _mime = mime;
            _listener.Start();
            Uri = new($"http://127.0.0.1:{((IPEndPoint)_listener.LocalEndpoint).Port}/page.xaml");
            _worker = Task.Run(ServeAsync);
        }

        /// <summary>Gets the URI.</summary>
        public Uri Uri { get; }

        /// <summary>Gets the request count.</summary>
        public int RequestCount => Volatile.Read(ref _requestCount);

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

        /// <summary>Handles requests.</summary>
        /// <returns>The server task.</returns>
        private async Task ServeAsync()
        {
            while (!_cancellation.IsCancellationRequested)
            {
                using var client = await _listener.AcceptTcpClientAsync(_cancellation.Token);
                await using var stream = client.GetStream();
                using var reader = new StreamReader(stream, Encoding.ASCII, false, ReaderBufferSize, true);
                while (!string.IsNullOrEmpty(await reader.ReadLineAsync(_cancellation.Token)))
                {
                    // Consume headers.
                }

                _ = Interlocked.Increment(ref _requestCount);
                var body = "<FixedPage xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' />"u8.ToArray();
                var headers = Encoding.ASCII.GetBytes($"HTTP/1.1 {_status}\r\nContent-Type: {_mime}\r\nContent-Length: {body.Length}\r\nConnection: close\r\n\r\n");
                await stream.WriteAsync(headers, _cancellation.Token);
                await stream.WriteAsync(body, _cancellation.Token);
            }
        }
    }
}

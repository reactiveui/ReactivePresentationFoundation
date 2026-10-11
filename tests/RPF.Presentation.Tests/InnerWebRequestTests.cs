// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.IO.Packaging;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the inner requests of pack requests that read http, https and file locations without the obsolete WebRequest.Create.</summary>
public sealed class InnerWebRequestTests
{
    /// <summary>The body that the loopback server returns for the ok route.</summary>
    private const string OkBody = "hello";

    /// <summary>The name of the part of the served package.</summary>
    private const string PartName = "/inner.txt";

    /// <summary>The header that the echo route returns.</summary>
    private const string EchoHeader = "X-Echo";

    /// <summary>The plain text content type.</summary>
    private const string TextPlain = "text/plain";

    /// <summary>The route that never answers.</summary>
    private const string SlowRoute = "/slow";

    /// <summary>The length of the generated test password.</summary>
    private const int HexLength = 32;

    /// <summary>The text of the part.</summary>
    private const string PartText = "package text";

    /// <summary>The text of the file that the file request reads.</summary>
    private const string FileContent = "<root/>";

    /// <summary>The finite wait for asynchronous work, in seconds.</summary>
    private const int WaitSeconds = 20;

    /// <summary>A timeout that ends before the slow route answers, in milliseconds.</summary>
    private const int ShortTimeoutMilliseconds = 300;

    /// <summary>The pause before a pending request is aborted, in milliseconds.</summary>
    private const int AbortDelayMilliseconds = 200;

    /// <summary>The status code of the missing route.</summary>
    private const int NotFound = 404;

    /// <summary>The password of the test credential, which differs for every run.</summary>
    private static readonly string Secret = RandomNumberGenerator.GetHexString(HexLength);

    /// <summary>The http inner request sends the headers and returns status, headers, content type and length (HttpClientWebRequest).</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task HttpRequestReadsHeadersContentTypeAndLength()
    {
        await using var server = new Server();
        var inner = server.InnerFor("/ok");
        inner.Headers.Add(EchoHeader, "sent");

        using var response = await inner.GetResponseAsync();
        using var reader = new StreamReader(response.GetResponseStream());

        await Assert.That(await reader.ReadToEndAsync()).IsEqualTo(OkBody);
        await Assert.That(response.ContentType).StartsWith(TextPlain);
        await Assert.That(response.ContentLength).IsEqualTo((long)OkBody.Length);
        await Assert.That(response.Headers["X-Test"]).IsEqualTo("yes");
        await Assert.That(response.ResponseUri).IsEqualTo(inner.RequestUri);
        await Assert.That(inner.Method).IsEqualTo("GET");
    }

    /// <summary>The request headers reach the server, and the basic credentials become an authorization header.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task HttpRequestSendsHeadersAndBasicCredentials()
    {
        await using var server = new Server();
        var inner = server.InnerFor("/echo");
        inner.Headers.Add(EchoHeader, "abc");
        inner.Credentials = new NetworkCredential("user", Secret);

        using var response = await inner.GetResponseAsync();
        using var reader = new StreamReader(response.GetResponseStream());
        var body = await reader.ReadToEndAsync();

        await Assert.That(body).StartsWith("abc|Basic ");
        await Assert.That(body).EndsWith(Convert.ToBase64String(System.Text.Encoding.ASCII.GetBytes($"user:{Secret}")));
    }

    /// <summary>An error status is a protocol error that carries the response (HttpClientWebRequest.Check).</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task HttpErrorStatusIsAProtocolError()
    {
        await using var server = new Server();
        var inner = server.InnerFor("/missing");

        var failure = await CaptureAsync(() => inner.GetResponseAsync()) as WebException;

        await Assert.That(failure).IsNotNull();
        await Assert.That(failure!.Status).IsEqualTo(WebExceptionStatus.ProtocolError);
        await Assert.That(failure.Response).IsNotNull();
        await Assert.That(failure.Message).Contains(NotFound.ToString(System.Globalization.CultureInfo.InvariantCulture));
    }

    /// <summary>A server that does not answer in time is a timeout (HttpClientWebRequest.Translate).</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task HttpTimeoutIsATimeout()
    {
        await using var server = new Server();
        var inner = server.InnerFor(SlowRoute);
        inner.Timeout = ShortTimeoutMilliseconds;

        var failure = await CaptureAsync(() => inner.GetResponseAsync()) as WebException;

        await Assert.That(failure!.Status).IsEqualTo(WebExceptionStatus.Timeout);
    }

    /// <summary>Abort cancels a pending request, which ends with the request-canceled status.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task HttpAbortCancelsThePendingRequest()
    {
        await using var server = new Server();
        var inner = server.InnerFor(SlowRoute);
        var pending = inner.GetResponseAsync();

        await Task.Delay(AbortDelayMilliseconds);
        inner.Abort();
        var failure = await CaptureAsync(() => pending) as WebException;

        await Assert.That(failure!.Status).IsEqualTo(WebExceptionStatus.RequestCanceled);
    }

    /// <summary>A server that is not listening is a connection failure.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task HttpConnectionFailureIsAConnectFailure()
    {
        var port = FreePort();
        var inner = Inner(new($"http://127.0.0.1:{port}/pkg"));

        var failure = await CaptureAsync(() => inner.GetResponseAsync()) as WebException;

        await Assert.That(failure!.Status).IsEqualTo(WebExceptionStatus.ConnectFailure);
    }

    /// <summary>The begin and end pair completes with the state that was passed, and the synchronous read gives the same response.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task HttpBeginAndEndGetResponseComplete()
    {
        await using var server = new Server();
        var inner = server.InnerFor("/ok");
        var done = new TaskCompletionSource<IAsyncResult>(TaskCreationOptions.RunContinuationsAsynchronously);

        _ = inner.BeginGetResponse(result => done.TrySetResult(result), "state");
        var finished = await done.Task.WaitAsync(TimeSpan.FromSeconds(WaitSeconds));
        using var response = inner.EndGetResponse(finished);
        var synchronous = await Task.Run(() => server.InnerFor("/ok").GetResponse());
        using var disposable = synchronous;

        await Assert.That(finished.AsyncState).IsEqualTo("state");
        await Assert.That(response.ContentLength).IsEqualTo((long)OkBody.Length);
        await Assert.That(synchronous.ContentLength).IsEqualTo((long)OkBody.Length);
    }

    /// <summary>The settings are stored, a null method is refused and the request cannot be written to.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task HttpSettingsAreStoredAndTheBodyIsRefused()
    {
        await using var server = new Server();
        var inner = server.InnerFor("/ok");
        inner.ConnectionGroupName = "group";
        inner.PreAuthenticate = true;
        inner.UseDefaultCredentials = true;

        await Assert.That(inner.ConnectionGroupName).IsEqualTo("group");
        await Assert.That(inner.PreAuthenticate).IsTrue();
        await Assert.That(inner.UseDefaultCredentials).IsTrue();
        await Assert.That(() => inner.Method = null!).Throws<ArgumentNullException>();
        await Assert.That(() => inner.GetRequestStream()).Throws<NotSupportedException>();
        await Assert.That(() => inner.ContentLength = 1).Throws<NotSupportedException>();
    }

    /// <summary>A package served over http is opened from the inner response, and the part is read (PackWebResponse.FromInnerRequest).</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task PackageOverHttpIsReadThroughTheInnerRequest()
    {
        await using var server = new Server();
        var uri = PackUriHelper.Create(new(server.Address("/pkg")), PackUriHelper.CreatePartUri(new(PartName, UriKind.Relative)));
        var request = (PackWebRequest)((IWebRequestCreate)new PackWebRequestFactory()).Create(PackTestUris.Parse(uri.AbsoluteUri));

        using var response = (PackWebResponse)await Task.Run(request.GetResponse);
        using var reader = new StreamReader(response.GetResponseStream());

        await Assert.That(await reader.ReadToEndAsync()).IsEqualTo(PartText);
        await Assert.That(response.ContentType).IsEqualTo(TextPlain);
        await Assert.That(response.InnerResponse).IsNotNull();
        await Assert.That(response.IsFromCache).IsFalse();
    }

    /// <summary>The file inner request reads length, content type from the extension, headers and the stream (FileStreamWebRequest).</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task FileRequestReadsTheFile()
    {
        var path = Path.Combine(Path.GetTempPath(), $"inner-{Guid.NewGuid():N}.xml");
        await File.WriteAllTextAsync(path, FileContent);
        try
        {
            var inner = Inner(new(path));

            using var response = await inner.GetResponseAsync();
            using var reader = new StreamReader(response.GetResponseStream());

            await Assert.That(await reader.ReadToEndAsync()).IsEqualTo(FileContent);
            await Assert.That(response.ContentLength).IsEqualTo((long)FileContent.Length);
            await Assert.That(response.ContentType).IsEqualTo("text/xml");
            await Assert.That(response.Headers["Content-Length"]).IsEqualTo(FileContent.Length.ToString(System.Globalization.CultureInfo.InvariantCulture));
            await Assert.That(response.ResponseUri).IsEqualTo(inner.RequestUri);
        }
        finally
        {
            File.Delete(path);
        }
    }

    /// <summary>A file that does not exist is a web exception that wraps the I/O failure, and an aborted or non-GET request is refused.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task FileRequestFailuresAreWebExceptions()
    {
        var missing = Inner(new(Path.Combine(Path.GetTempPath(), $"inner-missing-{Guid.NewGuid():N}.xml")));
        var aborted = Inner(new(Path.Combine(Path.GetTempPath(), $"inner-aborted-{Guid.NewGuid():N}.xml")));
        aborted.Abort();
        var post = Inner(new(Path.Combine(Path.GetTempPath(), $"inner-post-{Guid.NewGuid():N}.xml")));
        post.Method = "POST";

        var missingFailure = await CaptureAsync(() => missing.GetResponseAsync()) as WebException;
        var abortedFailure = await CaptureAsync(() => aborted.GetResponseAsync()) as WebException;
        var postFailure = await CaptureAsync(() => post.GetResponseAsync());

        await Assert.That(missingFailure!.InnerException).IsTypeOf<FileNotFoundException>();
        await Assert.That(abortedFailure!.Status).IsEqualTo(WebExceptionStatus.RequestCanceled);
        await Assert.That(postFailure).IsTypeOf<NotSupportedException>();
    }

    /// <summary>Gets the inner request that a pack request has for a package location.</summary>
    /// <param name="location">The package location.</param>
    /// <returns>The inner request.</returns>
    private static WebRequest Inner(Uri location)
    {
        var uri = PackUriHelper.Create(location, PackUriHelper.CreatePartUri(new(PartName, UriKind.Relative)));
        var request = (PackWebRequest)((IWebRequestCreate)new PackWebRequestFactory()).Create(PackTestUris.Parse(uri.AbsoluteUri));
        return request.GetInnerRequest()!;
    }

    /// <summary>Runs an asynchronous action and returns the exception it fails with.</summary>
    /// <param name="action">The action.</param>
    /// <returns>The exception, or null.</returns>
    private static async Task<Exception?> CaptureAsync(Func<Task> action)
    {
        try
        {
            await action();
            return null;
        }
        catch (Exception exception)
        {
            return exception;
        }
    }

    /// <summary>Finds a loopback port that nothing listens on.</summary>
    /// <returns>The port.</returns>
    private static int FreePort()
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        return ((IPEndPoint)listener.LocalEndpoint).Port;
    }

    /// <summary>A loopback http server with the routes that the tests read.</summary>
    private sealed class Server : IAsyncDisposable
    {
        /// <summary>The body of the ok route.</summary>
        private static readonly byte[] OkBytes = "hello"u8.ToArray();

        /// <summary>The listener.</summary>
        private readonly HttpListener _listener = new();

        /// <summary>Ends the slow route and the accept loop.</summary>
        private readonly CancellationTokenSource _stop = new();

        /// <summary>The package that the package route returns.</summary>
        private readonly byte[] _package = CreatePackageBytes();

        /// <summary>The accept loop.</summary>
        private readonly Task _loop;

        /// <summary>The port that the listener uses.</summary>
        private readonly int _port = FreePort();

        /// <summary>Initializes a new instance of the <see cref="Server"/> class and starts listening.</summary>
        public Server()
        {
            _listener.Prefixes.Add($"http://127.0.0.1:{_port}/");
            _listener.Start();
            _loop = Task.Run(AcceptAsync);
        }

        /// <summary>Gets the address of a route.</summary>
        /// <param name="path">The route.</param>
        /// <returns>The address.</returns>
        public string Address(string path) => $"http://127.0.0.1:{_port}{path}";

        /// <summary>Gets the inner request that a pack request has for a route.</summary>
        /// <param name="path">The route.</param>
        /// <returns>The inner request.</returns>
        public WebRequest InnerFor(string path) => InnerWebRequestTests.Inner(new(Address(path)));

        /// <summary>Stops the server.</summary>
        /// <returns>A task representing the shutdown.</returns>
        public async ValueTask DisposeAsync()
        {
            await _stop.CancelAsync();
            _listener.Close();
            try
            {
                await _loop;
            }
            catch (Exception exception) when (exception is HttpListenerException or ObjectDisposedException or OperationCanceledException)
            {
                // The listener was closed while it waited for a request.
            }

            _stop.Dispose();
        }

        /// <summary>Creates the in-memory package that the server returns.</summary>
        /// <returns>The package bytes.</returns>
        private static byte[] CreatePackageBytes()
        {
            var stream = new MemoryStream();
            using (var package = Package.Open(stream, FileMode.Create, FileAccess.ReadWrite))
            {
                var part = package.CreatePart(PackUriHelper.CreatePartUri(new(PartName, UriKind.Relative)), TextPlain);
                using var writer = new StreamWriter(part.GetStream());
                writer.Write(PartText);
            }

            return stream.ToArray();
        }

    /// <summary>Writes a body and closes the response.</summary>
        /// <param name="response">The response.</param>
        /// <param name="body">The body.</param>
        /// <param name="contentType">The content type.</param>
        /// <returns>A task representing the write.</returns>
        private static async Task Write(HttpListenerResponse response, byte[] body, string contentType)
        {
            response.ContentType = contentType;
            response.ContentLength64 = body.Length;
            await response.OutputStream.WriteAsync(body);
            response.Close();
        }

        /// <summary>Accepts requests until the server stops.</summary>
        /// <returns>A task representing the loop.</returns>
        private async Task AcceptAsync()
        {
            while (!_stop.IsCancellationRequested)
            {
                var context = await _listener.GetContextAsync();
                _ = Task.Run(() => HandleAsync(context));
            }
        }

        /// <summary>Answers one request.</summary>
        /// <param name="context">The request and response.</param>
        /// <returns>A task representing the answer.</returns>
        private async Task HandleAsync(HttpListenerContext context)
        {
            try
            {
                var response = context.Response;
                var path = context.Request.Url!.AbsolutePath;
                if (path == SlowRoute)
                {
                    await Task.Delay(Timeout.Infinite, _stop.Token);
                    return;
                }

                response.Headers["X-Test"] = "yes";
                var echo = $"{context.Request.Headers[EchoHeader]}|{context.Request.Headers[nameof(HttpRequestHeader.Authorization)]}";
                var (body, type) = path switch
                {
                    "/ok" => (OkBytes, TextPlain),
                    "/echo" => (System.Text.Encoding.ASCII.GetBytes(echo), TextPlain),
                    "/pkg" => (_package, "application/octet-stream"),
                    _ => (null, null),
                };
                if (body is null)
                {
                    response.StatusCode = NotFound;
                    response.Close();
                    return;
                }

                await Write(response, body, type!);
            }
            catch (Exception exception) when (exception is OperationCanceledException or HttpListenerException or ObjectDisposedException)
            {
                // The client went away or the server stopped.
            }
        }
    }
}

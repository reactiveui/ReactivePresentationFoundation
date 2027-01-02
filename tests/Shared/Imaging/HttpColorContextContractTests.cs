// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;
using System.IO;
using System.Net;
using System.Net.Security;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Security.Authentication;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Windows.Media;

namespace RPF.Media.Tests;

/// <summary>Checks HTTP color profiles against the WPF contract.</summary>
public sealed class HttpColorContextContractTests
{
    /// <summary>The fixture profile filename.</summary>
    private const string ProfileName = "sRGB-v2-nano.icc";

    /// <summary>The successful profile endpoint.</summary>
    private const string ProfilePath = "profile";

    /// <summary>Checks that construction snapshots the profile and retains the original URI.</summary>
    /// <param name="redirect">Whether the first response redirects to the profile.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ProfileIsSnapshotAndOriginalUriIsPreserved(bool redirect)
    {
        byte[] profile = await File.ReadAllBytesAsync(Path.Combine(AppContext.BaseDirectory, ProfileName));
        await using var server = new ProfileServer(profile);
        const int RedirectRequestCount = 2;
        Uri uri = server.UriFor(redirect ? "redirect" : ProfilePath);
        var context = new ColorContext(uri);
        await Assert.That(context.ProfileUri).IsSameReferenceAs(uri);
        await Assert.That((await ReadProfileAsync(context)).SequenceEqual(profile)).IsTrue();
        await Assert.That((await ReadProfileAsync(context)).SequenceEqual(profile)).IsTrue();
        await Assert.That(server.RequestCount).IsEqualTo(redirect ? RedirectRequestCount : 1);
    }

    /// <summary>Checks HTTPS profile snapshots and redirects using a separately trusted local certificate.</summary>
    /// <param name="redirect">Whether to redirect before returning the profile.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task HttpsProfileIsSnapshotAndOriginalUriIsPreserved(bool redirect)
    {
        const int RedirectRequestCount = 2;
        using var certificate = BitmapTestTls.Load(true);
        byte[] profile = await File.ReadAllBytesAsync(Path.Combine(AppContext.BaseDirectory, ProfileName));
        await using var server = new ProfileServer(profile, certificate: certificate);
        Uri uri = server.UriFor(redirect ? "redirect" : ProfilePath);
        var context = new ColorContext(uri);
        await Assert.That(context.ProfileUri).IsSameReferenceAs(uri);
        await Assert.That((await ReadProfileAsync(context)).SequenceEqual(profile)).IsTrue();
        await Assert.That((await ReadProfileAsync(context)).SequenceEqual(profile)).IsTrue();
        await Assert.That(server.RequestCount).IsEqualTo(redirect ? RedirectRequestCount : 1);
    }

    /// <summary>A rejected server certificate prevents any HTTP profile request.</summary>
    /// <param name="wrongHost">Whether to use a trusted certificate for the wrong hostname.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task UntrustedHttpsProfileIsFileNotFound(bool wrongHost)
    {
        using var certificate = wrongHost ? BitmapTestTls.Load(true) : BitmapTestTls.Untrusted();
        var accepted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        await using var server = new ProfileServer([], clientAccepted: accepted.SetResult, certificate: certificate, expectRejection: true);
        var uri = server.UriFor(ProfilePath);
        if (wrongHost)
        {
            uri = new UriBuilder(uri) { Host = "localhost" }.Uri;
        }

        var error = await Assert.That(() => new ColorContext(uri)).ThrowsExactly<FileNotFoundException>();
        await Assert.That(error!.FileName).IsEqualTo(uri.AbsolutePath);
        await Assert.That(error.InnerException).IsNull();
        await Assert.That(accepted.Task.IsCompletedSuccessfully).IsTrue();
        await Assert.That(server.RequestCount).IsZero();
    }

    /// <summary>Checks that HTTP error responses are surfaced as missing profiles.</summary>
    /// <param name="status">The HTTP status code.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(404)]
    [Arguments(500)]
    public async Task HttpErrorsAreFileNotFound(int status)
    {
        await using var server = new ProfileServer([]);
        Uri uri = server.UriFor(status.ToString(System.Globalization.CultureInfo.InvariantCulture));
        var error = await Assert.That(() => new ColorContext(uri)).ThrowsExactly<FileNotFoundException>();
        await Assert.That(error!.FileName).IsEqualTo(uri.AbsolutePath);
        await Assert.That(error!.Message).IsEqualTo($"Cannot find file '{uri.AbsolutePath}'.");
        await Assert.That(error!.InnerException).IsNull();
    }

    /// <summary>Checks that a refused connection is reported as a missing profile.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ConnectionFailureIsFileNotFound()
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        int port = ((IPEndPoint)listener.LocalEndpoint).Port;
        listener.Stop();
        var uri = new Uri($"http://127.0.0.1:{port}/unavailable.icc");
        var error = await Assert.That(() => new ColorContext(uri)).ThrowsExactly<FileNotFoundException>();
        await Assert.That(error!.FileName).IsEqualTo(uri.AbsolutePath);
        await Assert.That(error!.InnerException).IsNull();
    }

    /// <summary>Disposal leaves the listener alive until an already-started accept can observe cancellation.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task DisposalWaitsForTheAcceptLoop()
    {
        const int TimeoutSeconds = 15;
        var enteringAccept = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var continueAccept = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var server = new ProfileServer([], async () =>
        {
            _ = enteringAccept.TrySetResult();
            await continueAccept.Task;
        });
        Task? disposal = null;
        try
        {
            await enteringAccept.Task.WaitAsync(TimeSpan.FromSeconds(TimeoutSeconds));
            disposal = ((IAsyncDisposable)server).DisposeAsync().AsTask();
            _ = continueAccept.TrySetResult();
            await disposal.WaitAsync(TimeSpan.FromSeconds(TimeoutSeconds));
            await Assert.That(disposal.IsCompletedSuccessfully).IsTrue();
        }
        finally
        {
            _ = continueAccept.TrySetResult();
            if (disposal is null)
            {
                await ((IAsyncDisposable)server).DisposeAsync();
            }
        }
    }

    /// <summary>Disposal cancels a request that has not finished sending its headers.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task DisposalCancelsAnIncompleteRequest()
    {
        const int TimeoutSeconds = 15;
        var accepted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var server = new ProfileServer([], clientAccepted: () => _ = accepted.TrySetResult());
        Task? disposal = null;
        try
        {
            using var client = new TcpClient();
            await client.ConnectAsync(IPAddress.Loopback, server.UriFor(ProfilePath).Port);
            await client.GetStream().WriteAsync("GET /profile HTTP/1.1\r\n"u8.ToArray());
            await accepted.Task.WaitAsync(TimeSpan.FromSeconds(TimeoutSeconds));
            disposal = ((IAsyncDisposable)server).DisposeAsync().AsTask();
            await disposal.WaitAsync(TimeSpan.FromSeconds(TimeoutSeconds));
            await Assert.That(disposal.IsCompletedSuccessfully).IsTrue();
        }
        finally
        {
            if (disposal is null)
            {
                await ((IAsyncDisposable)server).DisposeAsync();
            }
        }
    }

    /// <summary>Checks WPF's canonical profile for an empty HTTP response.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EmptyResponseProducesCanonicalProfile()
    {
        const int ExpectedLength = 132;
        const string ExpectedHash = "ECAF29126444AF362B0095D143C63B3CAFA67BD37FE1A1619918395B4E515A95";
        await using var server = new ProfileServer([]);
        var context = new ColorContext(server.UriFor(ProfilePath));
        byte[] actual = await ReadProfileAsync(context);
        await Assert.That(actual.Length).IsEqualTo(ExpectedLength);
        await Assert.That(Convert.ToHexString(SHA256.HashData(actual))).IsEqualTo(ExpectedHash);
    }

    /// <summary>Checks that bytes beyond the declared ICC profile length are discarded.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TrailingBytesAreTrimmed()
    {
        byte[] profile = await File.ReadAllBytesAsync(Path.Combine(AppContext.BaseDirectory, ProfileName));
        byte[] response = [.. profile, .. "trailing"u8];
        await using var server = new ProfileServer(response);
        var context = new ColorContext(server.UriFor(ProfilePath));
        await Assert.That((await ReadProfileAsync(context)).SequenceEqual(profile)).IsTrue();
    }

    /// <summary>Checks the exception and HRESULT produced for a malformed or truncated HTTP profile.</summary>
    /// <param name="truncated">Whether to truncate a valid profile.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task MalformedProfileProducesComFailure(bool truncated)
    {
        byte[] profile = truncated ? (await File.ReadAllBytesAsync(Path.Combine(AppContext.BaseDirectory, ProfileName)))[..^1] : "bad!"u8.ToArray();
        await using var server = new ProfileServer(profile);
        Uri uri = server.UriFor(ProfilePath);
        var error = await Assert.That(() => new ColorContext(uri)).ThrowsExactly<COMException>();
        await Assert.That(error!.HResult).IsEqualTo(unchecked((int)0x80070000));
    }

    /// <summary>Rejects a short response claiming a profile larger than the supported bound.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OversizedDeclaredLengthProducesComFailure()
    {
        const int HeaderSize = 128;
        const uint DeclaredLength = 34_000_000;
        byte[] full = await File.ReadAllBytesAsync(Path.Combine(AppContext.BaseDirectory, ProfileName));
        byte[] header = full.AsSpan(0, HeaderSize).ToArray();
        BinaryPrimitives.WriteUInt32BigEndian(header, DeclaredLength);
        await using var server = new ProfileServer(header);
        var error = await Assert.That(() => new ColorContext(server.UriFor(ProfilePath))).ThrowsExactly<COMException>();
        await Assert.That(error!.HResult).IsEqualTo(unchecked((int)0x80070000));
    }

    /// <summary>Reads a context's independent profile stream.</summary>
    /// <param name="context">The color context.</param>
    /// <returns>The profile bytes.</returns>
    private static async Task<byte[]> ReadProfileAsync(ColorContext context)
    {
        await using Stream stream = context.OpenProfileStream();
        await using var copy = new MemoryStream();
        await stream.CopyToAsync(copy);
        return copy.ToArray();
    }

    /// <summary>A cancellable, test-owned HTTP server for profile responses.</summary>
    internal sealed class ProfileServer : IAsyncDisposable
    {
        /// <summary>Bounds stalled network reads and the lifetime of this test server.</summary>
        private static readonly TimeSpan ServerTimeout = TimeSpan.FromSeconds(15);

        /// <summary>The loopback listener.</summary>
        private readonly TcpListener _listener;

        /// <summary>The lifetime cancellation source.</summary>
        private readonly CancellationTokenSource _cancellation = new(ServerTimeout);

        /// <summary>The background listener task.</summary>
        private readonly Task _serverTask;

        /// <summary>The response body.</summary>
        private readonly byte[] _profile;

        /// <summary>Optional synchronization before accepting a request.</summary>
        private readonly Func<Task>? _beforeAccept;

        /// <summary>Optional notification after a client is accepted.</summary>
        private readonly Action? _clientAccepted;

        /// <summary>The optional TLS server certificate.</summary>
        private readonly X509Certificate2? _certificate;

        /// <summary>Whether the client should abort TLS before issuing an HTTP request.</summary>
        private readonly bool _expectRejection;

        /// <summary>The number of received requests.</summary>
        private int _requestCount;

        /// <summary>Initializes a new instance of the <see cref="ProfileServer"/> class.</summary>
        /// <param name="profile">The response body for a successful profile request.</param>
        /// <param name="beforeAccept">Optional synchronization before entering the accept call.</param>
        /// <param name="clientAccepted">Optional notification after accepting a client.</param>
        /// <param name="certificate">The server certificate, or null for HTTP.</param>
        /// <param name="expectRejection">Whether the client is expected to reject the certificate.</param>
        internal ProfileServer(byte[] profile, Func<Task>? beforeAccept = null, Action? clientAccepted = null, X509Certificate2? certificate = null, bool expectRejection = false)
        {
            _expectRejection = expectRejection;
            _profile = profile;
            _beforeAccept = beforeAccept;
            _clientAccepted = clientAccepted;
            _certificate = certificate;
            _listener = new(IPAddress.Loopback, 0);
            _listener.Start();
            _serverTask = Task.Run(ServeAsync);
        }

        /// <summary>Gets the number of HTTP requests received.</summary>
        internal int RequestCount => Volatile.Read(ref _requestCount);

        /// <summary>Builds a URI for this listener.</summary>
        /// <param name="path">The request path.</param>
        /// <returns>The loopback URI.</returns>
        internal Uri UriFor(string path) => new($"{(_certificate is null ? "http" : "https")}://127.0.0.1:{((IPEndPoint)_listener.LocalEndpoint).Port}/{path}");

        /// <inheritdoc/>
        async ValueTask IAsyncDisposable.DisposeAsync()
        {
            await _cancellation.CancelAsync();
            try
            {
                await _serverTask;
            }
            catch (OperationCanceledException) when (_cancellation.IsCancellationRequested)
            {
            }
            catch (SocketException) when (_cancellation.IsCancellationRequested)
            {
            }
            finally
            {
                ((IDisposable)_listener).Dispose();
                _cancellation.Dispose();
            }
        }

        /// <summary>Accepts requests until cancellation.</summary>
        /// <returns>The server task.</returns>
        private async Task ServeAsync()
        {
            try
            {
                while (!_cancellation.IsCancellationRequested)
                {
                    if (_beforeAccept is not null)
                    {
                        await _beforeAccept();
                    }

                    using TcpClient client = await _listener.AcceptTcpClientAsync(_cancellation.Token);
                    _clientAccepted?.Invoke();
                    try
                    {
                        await RespondAsync(client, _cancellation.Token);
                    }
                    catch (Exception error) when (_expectRejection && error is AuthenticationException or IOException)
                    {
                        // TLS providers can report a peer alert during authentication or the first read.
                        return;
                    }
                }
            }
            finally
            {
                _listener.Stop();
            }
        }

        /// <summary>Reads one request and writes its complete response.</summary>
        /// <param name="client">The accepted connection.</param>
        /// <param name="cancellationToken">The server lifetime token.</param>
        /// <returns>The response task.</returns>
        private async Task RespondAsync(TcpClient client, CancellationToken cancellationToken)
        {
            const int MaximumHeaderBytes = 16_384;
            await using NetworkStream network = client.GetStream();
            await using var tls = _certificate is null ? null : new SslStream(network, leaveInnerStreamOpen: true);
            if (tls is not null)
            {
                await tls.AuthenticateAsServerAsync(BitmapTestTls.Options(_certificate), cancellationToken);
            }

            Stream stream = tls ?? (Stream)network;
            await using var request = new MemoryStream();
            byte[] buffer = new byte[1024];
            string header = string.Empty;
            while (!header.Contains("\r\n\r\n", StringComparison.Ordinal) && request.Length < MaximumHeaderBytes)
            {
                int count = await stream.ReadAsync(buffer, cancellationToken);
                if (count == 0)
                {
                    return;
                }

                request.Write(buffer, 0, count);
                header = Encoding.ASCII.GetString(request.GetBuffer(), 0, (int)request.Length);
            }

            _ = Interlocked.Increment(ref _requestCount);
            string path = header.Split(' ')[1];
            string status = path switch
            {
                "/redirect" => "302 Found",
                "/404" => "404 Not Found",
                "/500" => "500 Internal Server Error",
                _ => "200 OK",
            };
            byte[] body = path == $"/{ProfilePath}" ? _profile : [];
            string location = path == "/redirect" ? $"Location: /{ProfilePath}\r\n" : string.Empty;
            byte[] response = Encoding.ASCII.GetBytes($"HTTP/1.1 {status}\r\n{location}Content-Length: {body.Length}\r\nConnection: close\r\n\r\n");
            await stream.WriteAsync(response, cancellationToken);
            await stream.WriteAsync(body, cancellationToken);
        }
    }
}

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Presentation;

namespace RPF.Browser.Servo.Engine.Tests;

/// <summary>Checks real HTTP payload replay and cache navigation through Servo.</summary>
[NotInParallel]
public sealed partial class ServoNavigationPayloadEngineTests
{
    /// <summary>The bounded network and native operation duration.</summary>
    private const int TimeoutSeconds = 30;

    /// <summary>The number of server requests across cached navigation and forced reload.</summary>
    private const int ExpectedNetworkRequests = 2;

    /// <summary>The completion count after the cached navigation.</summary>
    private const int CachedNavigationCount = 2;

    /// <summary>The completion count after the forced reload.</summary>
    private const int ForcedReloadCount = 3;

    /// <summary>The function exposing the committed document value.</summary>
    private const string ScriptFunction = "identify";

    /// <summary>Verifies redirect replay preserves every byte and request header.</summary>
    /// <param name="status">The preserving redirect status.</param>
    /// <param name="cancellationToken">The test cancellation token.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(307)]
    [Arguments(308)]
    public async Task PostRedirectPreservesBinaryPayload(int status, CancellationToken cancellationToken)
    {
        byte[] body = [0, 1, 127, 128, 255, 13, 10, 0];
        using var listener = new System.Net.Sockets.TcpListener(System.Net.IPAddress.Loopback, 0);
        listener.Start();
        var uri = Destination(listener);
        var native = ServoEngineThread.InvokeAsync(() => LoadPost(uri, body));
        try
        {
            var requests = await ServeRequests(listener, status, cancellationToken);
            var loaded = await native;
            foreach (var request in requests)
            {
                await Assert.That(request.Headers.StartsWith("POST ", StringComparison.Ordinal)).IsTrue();
                await Assert.That(request.Headers.Contains("X-Rpf-Payload: binary", StringComparison.OrdinalIgnoreCase)).IsTrue();
                await Assert.That(request.Body.SequenceEqual(body)).IsTrue();
            }

            await Assert.That(loaded.Source).IsEqualTo(new(uri, "/final"));
            await Assert.That(loaded.Value).IsEqualTo("response-2");
            await Assert.That(loaded.Navigated).IsEqualTo(1);
            await Assert.That(loaded.Completed).IsEqualTo(1);
        }
        finally
        {
            _ = await native;
        }
    }

    /// <summary>Verifies same-URI navigation uses cache and forced refresh fetches a new document.</summary>
    /// <param name="cancellationToken">The test cancellation token.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SameUriNavigationUsesCacheAndForcedRefreshFetchesDocument(CancellationToken cancellationToken)
    {
        using var listener = new System.Net.Sockets.TcpListener(System.Net.IPAddress.Loopback, 0);
        listener.Start();
        var uri = Destination(listener);
        var native = ServoEngineThread.InvokeAsync(() => LoadCached(uri));
        try
        {
            var requests = await ServeRequests(listener, 0, cancellationToken);
            var loaded = await native;
            await Assert.That(requests.Count).IsEqualTo(ExpectedNetworkRequests);
            await Assert.That(loaded.CachedValue).IsEqualTo("response-1");
            await Assert.That(loaded.Value).IsEqualTo("response-2");
            await Assert.That(loaded.Source).IsEqualTo(uri);
            await Assert.That(loaded.Navigated).IsEqualTo(ForcedReloadCount);
            await Assert.That(loaded.Completed).IsEqualTo(ForcedReloadCount);
            await Assert.That(requests[1].Headers.StartsWith("GET /start ", StringComparison.Ordinal)).IsTrue();
        }
        finally
        {
            _ = await native;
        }
    }

    /// <summary>Loads a binary request and observes actual lifecycle events.</summary>
    /// <param name="uri">The destination.</param>
    /// <param name="body">The binary request payload.</param>
    /// <returns>The committed document and event counts.</returns>
    private static (Uri? Source, object? Value, int Navigated, int Completed) LoadPost(Uri uri, byte[] body)
    {
        using var backend = CreateBackend();
        var navigated = 0;
        var completed = 0;
        backend.Navigated += (_, _) => ++navigated;
        backend.LoadCompleted += (_, _) => ++completed;
        backend.Navigate(new(uri, null, body, "Content-Type: application/octet-stream\r\nX-Rpf-Payload: binary\r\n"));
        PumpUntil(backend, () => completed == 1);
        return (backend.Source, backend.InvokeScript(ScriptFunction, []), navigated, completed);
    }

    /// <summary>Performs two genuine same-URI navigations followed by a forced refresh.</summary>
    /// <param name="uri">The cacheable document destination.</param>
    /// <returns>The observed documents and lifecycle counts.</returns>
    private static (Uri? Source, object? CachedValue, object? Value, int Navigated, int Completed) LoadCached(Uri uri)
    {
        using var backend = CreateBackend();
        var navigated = 0;
        var completed = 0;
        backend.Navigated += (_, _) => ++navigated;
        backend.LoadCompleted += (_, _) => ++completed;
        backend.Navigate(new(uri, null, null, null));
        PumpUntil(backend, () => completed == 1);
        backend.Navigate(new(uri, null, null, null));
        PumpUntil(backend, () => completed == CachedNavigationCount);
        var cached = backend.InvokeScript(ScriptFunction, []);
        backend.Refresh(true);
        PumpUntil(backend, () => completed == ForcedReloadCount);
        return (backend.Source, cached, backend.InvokeScript(ScriptFunction, []), navigated, completed);
    }

    /// <summary>Creates a backend against the explicitly configured real engine.</summary>
    /// <returns>The owned backend.</returns>
    private static IBrowserBackend CreateBackend()
    {
        var engine = Environment.GetEnvironmentVariable("RPF_SERVO_ENGINE_PATH");
        if (string.IsNullOrWhiteSpace(engine))
        {
            throw new InvalidOperationException("Set RPF_SERVO_ENGINE_PATH to the real Servo engine library.");
        }

        return new ServoBrowserBackendFactory(engine).CreateBackend();
    }

    /// <summary>Pumps until an event arrives or the bounded fixture fails.</summary>
    /// <param name="backend">The native backend.</param>
    /// <param name="done">A read-only event condition.</param>
    private static void PumpUntil(IBrowserBackend backend, Func<bool> done)
    {
        var started = Stopwatch.GetTimestamp();
        while (!done())
        {
            if (Stopwatch.GetElapsedTime(started) > TimeSpan.FromSeconds(TimeoutSeconds))
            {
                throw new TimeoutException("Native payload navigation did not complete.");
            }

            backend.Pump();
            _ = Thread.Yield();
        }
    }
}

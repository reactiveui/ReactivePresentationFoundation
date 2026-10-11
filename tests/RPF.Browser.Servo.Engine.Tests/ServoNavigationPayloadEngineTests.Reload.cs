// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Browser.Servo.Engine.Tests;

/// <summary>Verifies ordinary refresh preserves the actual native POST request.</summary>
public sealed partial class ServoNavigationPayloadEngineTests
{
    /// <summary>The number of actual document loads after an ordinary refresh.</summary>
    private const int ReloadCompletionCount = 2;

    /// <summary>The binary POST body, including zero bytes and non-ASCII values.</summary>
    private const string BinaryPostBodyHex = "00017F80FF0D0A00";

    /// <summary>Refresh repeats the owned POST body instead of replacing it with a GET.</summary>
    /// <param name="noCache">Whether the refresh bypasses cached responses.</param>
    /// <param name="emptyBody">Whether the request body is empty.</param>
    /// <param name="cancellationToken">The test cancellation token.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(false, true)]
    [Arguments(true, false)]
    [Arguments(true, true)]
    public async Task PostRefreshReplaysOwnedPayload(bool noCache, bool emptyBody, CancellationToken cancellationToken)
    {
        byte[] body = emptyBody ? [] : Convert.FromHexString(BinaryPostBodyHex);
        using var listener = new System.Net.Sockets.TcpListener(System.Net.IPAddress.Loopback, 0);
        listener.Start();
        var uri = Destination(listener);
        var native = ServoEngineThread.InvokeAsync(() => LoadPostAndRefresh(uri, body, noCache));
        try
        {
            var requests = await ServeRequests(listener, 0, cancellationToken);
            var loaded = await native;
            foreach (var request in requests)
            {
                await Assert.That(request.Headers.StartsWith("POST ", StringComparison.Ordinal)).IsTrue();
                await Assert.That(request.Body.SequenceEqual(body)).IsTrue();
            }

            await Assert.That(loaded.Source).IsEqualTo(uri);
            await Assert.That(loaded.InitialValue).IsEqualTo("response-1");
            await Assert.That(loaded.Value).IsEqualTo($"response-{ReloadCompletionCount}");
            await Assert.That(loaded.Navigated).IsEqualTo(ReloadCompletionCount);
            await Assert.That(loaded.Completed).IsEqualTo(ReloadCompletionCount);
        }
        finally
        {
            _ = await native;
        }
    }

    /// <summary>Captures the committed POST documents before and after ordinary refresh.</summary>
    /// <param name="uri">The loopback destination.</param>
    /// <param name="body">The independently owned binary body.</param>
    /// <param name="noCache">Whether to bypass cached responses during refresh.</param>
    /// <param name="additionalHeaders">Additional headers on the original navigation.</param>
    /// <returns>The committed documents and real lifecycle counts.</returns>
    private static (Uri? Source, object? InitialValue, object? Value, int Navigated, int Completed) LoadPostAndRefresh(
        Uri uri,
        byte[] body,
        bool noCache,
        string additionalHeaders = "")
    {
        using var backend = CreateBackend();
        var navigated = 0;
        var completed = 0;
        backend.Navigated += (_, _) => ++navigated;
        backend.LoadCompleted += (_, _) => ++completed;
        backend.Navigate(new(uri, null, body, $"Content-Type: application/octet-stream\r\nX-Rpf-Payload: binary\r\n{additionalHeaders}"));
        PumpUntil(backend, () => completed == 1);
        var initialValue = backend.InvokeScript(ScriptFunction, []);
        backend.Refresh(noCache);
        PumpUntil(backend, () => completed == ReloadCompletionCount);
        return (backend.Source, initialValue, backend.InvokeScript(ScriptFunction, []), navigated, completed);
    }
}

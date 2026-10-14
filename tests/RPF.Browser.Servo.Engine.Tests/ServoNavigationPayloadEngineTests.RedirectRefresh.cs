// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Browser.Servo.Engine.Tests;

/// <summary>Verifies effective native redirect requests remain correct after refresh.</summary>
public sealed partial class ServoNavigationPayloadEngineTests
{
    /// <summary>The number of wire requests through a redirect and refresh.</summary>
    private const int RedirectRefreshRequestCount = 3;

    /// <summary>Refresh repeats the effective redirected method, payload and headers.</summary>
    /// <param name="status">The redirect response status.</param>
    /// <param name="noCache">Whether refresh bypasses cache.</param>
    /// <param name="emptyBody">Whether the original POST is empty.</param>
    /// <param name="cancellationToken">The test cancellation token.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [MatrixDataSource]
    public async Task PostRedirectRefreshUsesEffectiveRequest(
        [Matrix(301, 302, 303, 307, 308)] int status,
        [Matrix(false, true)] bool noCache,
        [Matrix(false, true)] bool emptyBody,
        CancellationToken cancellationToken)
    {
        byte[] body = emptyBody ? [] : Convert.FromHexString(BinaryPostBodyHex);
        using var listener = new System.Net.Sockets.TcpListener(System.Net.IPAddress.Loopback, 0);
        listener.Start();
        var uri = Destination(listener);
        var native = ServoEngineThread.InvokeAsync(() => LoadPostAndRefresh(uri, body, noCache));
        try
        {
            var requests = await ServeRequests(listener, status, cancellationToken, RedirectRefreshRequestCount, noStore: true);
            var loaded = await native;
            await Assert.That(requests.Count).IsEqualTo(RedirectRefreshRequestCount);
            await Assert.That(requests[0].Headers.StartsWith("POST /start ", StringComparison.Ordinal)).IsTrue();
            await Assert.That(requests[0].Body.SequenceEqual(body)).IsTrue();
            for (var index = 1; index < requests.Count; ++index)
            {
                await AssertRedirectedRequest(requests[index], status, body);
            }

            await Assert.That(loaded.Source).IsEqualTo(new(uri, "/final"));
            await Assert.That(loaded.InitialValue).IsEqualTo("response-2");
            await Assert.That(loaded.Value).IsEqualTo("response-3");
            await Assert.That(loaded.Navigated).IsEqualTo(ReloadCompletionCount);
            await Assert.That(loaded.Completed).IsEqualTo(ReloadCompletionCount);
        }
        finally
        {
            _ = await native;
        }
    }

    /// <summary>Checks the actual final request against redirect method conversion rules.</summary>
    /// <param name="request">The wire request.</param>
    /// <param name="status">The redirect response status.</param>
    /// <param name="body">The original binary payload.</param>
    /// <returns>The assertion task.</returns>
    private static async Task AssertRedirectedRequest(CapturedRequest request, int status, byte[] body)
    {
        var preservesBody = (System.Net.HttpStatusCode)status is
            System.Net.HttpStatusCode.TemporaryRedirect or System.Net.HttpStatusCode.PermanentRedirect;
        var method = preservesBody ? "POST" : "GET";
        await Assert.That(request.Headers.StartsWith($"{method} /final ", StringComparison.Ordinal)).IsTrue();
        await Assert.That(request.Headers.Contains("X-Rpf-Payload: binary", StringComparison.OrdinalIgnoreCase)).IsTrue();
        await Assert.That(request.Headers.Contains("Content-Type:", StringComparison.OrdinalIgnoreCase)).IsEqualTo(preservesBody);
        await Assert.That(request.Body.SequenceEqual(preservesBody ? body : [])).IsTrue();
    }
}

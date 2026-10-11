// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Browser.Servo.Engine.Tests;

/// <summary>Verifies redirected navigation never restores credentials on refresh.</summary>
public sealed partial class ServoNavigationPayloadEngineTests
{
    /// <summary>A synthetic fixture credential that grants no external access.</summary>
    private const string FixtureAuthorization = "Authorization: Bearer rpf-loopback-test\r\n";

    /// <summary>Cross-origin redirects remove credentials from the effective and retained request.</summary>
    /// <param name="status">The redirect response status.</param>
    /// <param name="noCache">Whether refresh bypasses cache.</param>
    /// <param name="cancellationToken">The test cancellation token.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [MatrixDataSource]
    public async Task CrossOriginRedirectRefreshDoesNotRestoreAuthorization(
        [Matrix(302, 307)] int status,
        [Matrix(false, true)] bool noCache,
        CancellationToken cancellationToken)
    {
        var body = Convert.FromHexString(BinaryPostBodyHex);
        using var source = new System.Net.Sockets.TcpListener(System.Net.IPAddress.Loopback, 0);
        using var destination = new System.Net.Sockets.TcpListener(System.Net.IPAddress.Loopback, 0);
        source.Start();
        destination.Start();
        var uri = Destination(source);
        var finalUri = new Uri(Destination(destination), "/final");
        var native = ServoEngineThread.InvokeAsync(() => LoadPostAndRefresh(uri, body, noCache, FixtureAuthorization));
        try
        {
            var requests = await Task.WhenAll(
                ServeRequests(source, status, cancellationToken, requestCount: 1, redirectTarget: finalUri),
                ServeRequests(destination, 0, cancellationToken, noStore: true));
            var loaded = await native;
            await Assert.That(requests[0].Count).IsEqualTo(1);
            await Assert.That(requests[0][0].Headers.Contains(FixtureAuthorization, StringComparison.OrdinalIgnoreCase)).IsTrue();
            await Assert.That(requests[1].Count).IsEqualTo(ReloadCompletionCount);
            foreach (var request in requests[1])
            {
                await Assert.That(request.Headers.Contains("Authorization:", StringComparison.OrdinalIgnoreCase)).IsFalse();
                await AssertRedirectedRequest(request, status, body);
            }

            await Assert.That(loaded.Source).IsEqualTo(finalUri);
            await Assert.That(loaded.InitialValue).IsEqualTo("response-1");
            await Assert.That(loaded.Value).IsEqualTo("response-2");
            await Assert.That(loaded.Navigated).IsEqualTo(ReloadCompletionCount);
            await Assert.That(loaded.Completed).IsEqualTo(ReloadCompletionCount);
        }
        finally
        {
            _ = await native;
        }
    }
}

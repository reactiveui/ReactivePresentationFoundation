// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Browser.Servo.Engine.Tests;

/// <content>Verifies real target requests without replacing their owning document.</content>
public sealed partial class ServoNavigationPayloadEngineTests
{
    /// <summary>The unchanged root script's identity.</summary>
    private const double RootIdentityValue = 42;

    /// <summary>The largest seven-bit byte in the target payload.</summary>
    private const byte TargetSevenBitBoundary = 127;

    /// <summary>The smallest eight-bit byte in the target payload.</summary>
    private const byte TargetEightBitBoundary = 128;

    /// <summary>The largest payload byte.</summary>
    private const byte TargetMaximumByte = 255;

    /// <summary>The declared native child browsing-context name.</summary>
    private const string NamedTarget = "retained-child";

    /// <summary>The completed target event label.</summary>
    private const string TargetCompletionEvent = "complete";

    /// <summary>The target POST case without an explicitly supplied content type.</summary>
    private const int DefaultContentTypeCase = 3;

    /// <summary>Verifies native named-frame GET, empty POST and binary POST with real lifecycle events.</summary>
    /// <param name="bodyKind">The GET, empty POST, binary POST, or default content type case.</param>
    /// <param name="cancellationToken">The bounded fixture cancellation token.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(0)]
    [Arguments(1)]
    [Arguments(2)]
    [Arguments(DefaultContentTypeCase)]
    public async Task NamedFramePreservesPayloadAndRootDocument(int bodyKind, CancellationToken cancellationToken)
    {
        byte[]? body = bodyKind switch
        {
            0 => null,
            1 => [],
            _ => [0, 1, TargetSevenBitBoundary, TargetEightBitBoundary, TargetMaximumByte, CarriageReturn, LineFeed, 0],
        };
        using var listener = new System.Net.Sockets.TcpListener(System.Net.IPAddress.Loopback, 0);
        listener.Start();
        var uri = Destination(listener);
        var headerText = bodyKind == DefaultContentTypeCase ? "X-Rpf-Target: retained\r\n" : "Content-Type: application/octet-stream\r\nX-Rpf-Target: retained\r\n";
        var contentType = bodyKind == DefaultContentTypeCase ? "application/x-www-form-urlencoded" : "application/octet-stream";
        var native = ServoEngineThread.InvokeAsync(() => LoadNamedFrame(uri, body, headerText));
        try
        {
            var requests = await ServeRequests(listener, 0, cancellationToken, requestCount: 1, noStore: true);
            var snapshot = await native;
            await Assert.That(requests.Count).IsEqualTo(1);
            await Assert.That(requests[0].Headers.StartsWith(body is null ? "GET " : "POST ", StringComparison.Ordinal)).IsTrue();
            await Assert.That(requests[0].Headers.Contains("X-Rpf-Target: retained", StringComparison.OrdinalIgnoreCase)).IsTrue();
            await Assert.That(requests[0].Headers.Contains($"Content-Type: {contentType}", StringComparison.OrdinalIgnoreCase)).IsTrue();
            await Assert.That(requests[0].Body.SequenceEqual(body ?? [])).IsTrue();
            await Assert.That(snapshot.RootAfter).IsEqualTo(snapshot.RootBefore);
            await Assert.That(snapshot.Target).IsEqualTo(uri);
            await Assert.That(snapshot.RootValue).IsEqualTo(RootIdentityValue);
            await Assert.That(string.Join(',', snapshot.Events)).IsEqualTo("commit,complete");
        }
        finally
        {
            _ = await native;
        }
    }

    /// <summary>Verifies reserved root targets and their genuine same-URI forced reload.</summary>
    /// <param name="targetFrameName">The reserved host target.</param>
    /// <param name="cancellationToken">The bounded fixture cancellation token.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("_top")]
    [Arguments("_parent")]
    [Arguments("_self")]
    public async Task ReservedRootTargetRetainsReloadEvents(string targetFrameName, CancellationToken cancellationToken)
    {
        using var listener = new System.Net.Sockets.TcpListener(System.Net.IPAddress.Loopback, 0);
        listener.Start();
        var uri = Destination(listener);
        var native = ServoEngineThread.InvokeAsync(() => LoadRootTarget(uri, targetFrameName));
        try
        {
            var requests = await ServeRequests(listener, 0, cancellationToken, noStore: true);
            var snapshot = await native;
            await Assert.That(requests.Count).IsEqualTo(ExpectedNetworkRequests);
            await Assert.That(snapshot.Source).IsEqualTo(uri);
            await Assert.That(snapshot.InitialValue).IsEqualTo("response-1");
            await Assert.That(snapshot.ReloadValue).IsEqualTo("response-2");
            await Assert.That(string.Join(',', snapshot.Events)).IsEqualTo("commit,complete,commit,complete");
        }
        finally
        {
            _ = await native;
        }
    }

    /// <summary>Runs a root target and reload on its creating thread.</summary>
    /// <param name="uri">The server-observed root destination.</param>
    /// <param name="targetFrameName">The reserved root target.</param>
    /// <returns>The actual root documents and lifecycle events.</returns>
    private static RootTargetSnapshot LoadRootTarget(Uri uri, string targetFrameName)
    {
        using var backend = CreateBackend();
        var completed = 0;
        var events = new List<string>();
        backend.Navigated += (_, _) => events.Add("commit");
        backend.LoadCompleted += (_, _) =>
        {
            ++completed;
            events.Add(TargetCompletionEvent);
        };
        backend.NavigateToString("<!doctype html><p>Initial root document</p>");
        PumpUntil(backend, () => completed == 1);
        events.Clear();
        completed = 0;
        backend.Navigate(new(uri, targetFrameName, null, null));
        PumpUntil(backend, () => completed == 1);
        var first = backend.InvokeScript(ScriptFunction, []);
        backend.Refresh(true);
        PumpUntil(backend, () => completed == ExpectedNetworkRequests);
        return new(backend.Source, first, backend.InvokeScript(ScriptFunction, []), [.. events]);
    }

    /// <summary>Routes a real request into a declared iframe and records genuine target events.</summary>
    /// <param name="uri">The server-observed child destination.</param>
    /// <param name="body">The optional owned POST bytes.</param>
    /// <param name="headerText">The exact host-supplied request headers.</param>
    /// <returns>The root and target document observations.</returns>
    private static TargetSnapshot LoadNamedFrame(Uri uri, byte[]? body, string headerText)
    {
        using var backend = CreateBackend();
        var events = new List<string>();
        Uri? target = null;
        backend.Navigated += (_, args) =>
        {
            target = args.Uri;
            events.Add("commit");
        };
        backend.LoadCompleted += (_, args) =>
        {
            target = args.Uri;
            events.Add(TargetCompletionEvent);
        };
        backend.NavigateToString($$"""
            <!doctype html><script>function rootIdentity(){return 42;}</script>
            <iframe name="{{NamedTarget}}" srcdoc="<!doctype html><p>Initial child document</p>"></iframe>
            """);
        PumpUntil(backend, () => events.Contains(TargetCompletionEvent));
        var root = backend.Source;
        events.Clear();
        backend.Navigate(new(uri, NamedTarget, body, headerText));
        PumpUntil(backend, () => events.Contains(TargetCompletionEvent));
        return new(root, backend.Source, target, backend.InvokeScript("rootIdentity", []), [.. events]);
    }

    /// <summary>Stores root identity and actual target lifecycle observations.</summary>
    /// <param name="RootBefore">The owning document before target navigation.</param>
    /// <param name="RootAfter">The owning document after target completion.</param>
    /// <param name="Target">The genuine target completion URI.</param>
    /// <param name="RootValue">The still-callable root script value.</param>
    /// <param name="Events">The observed target event ordering.</param>
    private sealed record TargetSnapshot(Uri? RootBefore, Uri? RootAfter, Uri? Target, object? RootValue, string[] Events);

    /// <summary>Stores actual root target and reload observations.</summary>
    /// <param name="Source">The final root document URI.</param>
    /// <param name="InitialValue">The first real response's script value.</param>
    /// <param name="ReloadValue">The second real response's script value.</param>
    /// <param name="Events">The observed navigation event ordering.</param>
    private sealed record RootTargetSnapshot(Uri? Source, object? InitialValue, object? ReloadValue, string[] Events);
}

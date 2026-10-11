// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Browser.Servo.Engine.Tests;

/// <content>Checks root same-document history against the real HTTP and native engine boundary.</content>
public sealed partial class ServoNavigationPayloadEngineTests
{
    /// <summary>The sole full-document completion expected throughout history traversal.</summary>
    private const int HistoryDocumentLoads = 1;

    /// <summary>The retained root DOM marker.</summary>
    private const string HistoryDomMarker = "retained-root";

    /// <summary>The root URI after replacing the pushed history entry.</summary>
    private const string ReplacedHistoryPath = "/replaced";

    /// <summary>The fragment URI in the retained root document.</summary>
    private const string FragmentHistoryPath = "/replaced#fragment";

    /// <summary>Verifies history mutation and traversal retain the document without load completions.</summary>
    /// <param name="cancellationToken">The bounded fixture cancellation token.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RootHistoryMutationsAndTraversalRetainDocument(CancellationToken cancellationToken)
    {
        using var listener = new System.Net.Sockets.TcpListener(System.Net.IPAddress.Loopback, 0);
        listener.Start();
        var uri = Destination(listener);
        var native = ServoEngineThread.InvokeAsync(() => LoadRootHistory(uri));
        try
        {
            var request = await ServeHistoryDocument(listener, cancellationToken);
            var checkpoints = await native;
            string[] paths = ["/start", "/pushed", ReplacedHistoryPath, FragmentHistoryPath, ReplacedHistoryPath, "/start", ReplacedHistoryPath, FragmentHistoryPath];
            await Assert.That(request.Headers.StartsWith("GET /start ", StringComparison.Ordinal)).IsTrue();
            await Assert.That(checkpoints.Count).IsEqualTo(paths.Length);
            for (var index = 0; index < paths.Length; ++index)
            {
                var checkpoint = checkpoints[index];
                var expectedUri = new Uri(uri, paths[index]);
                await Assert.That(checkpoint.Source).IsEqualTo(expectedUri);
                await Assert.That(checkpoint.EventUri).IsEqualTo(expectedUri);
                await Assert.That(checkpoint.EventCount).IsEqualTo(index + HistoryDocumentLoads);
                await Assert.That(checkpoint.Completed).IsEqualTo(HistoryDocumentLoads);
                await Assert.That(checkpoint.Value).IsEqualTo($"{HistoryDomMarker}:{index + HistoryDocumentLoads}");
            }
        }
        finally
        {
            _ = await native;
        }
    }

    /// <summary>Runs all history operations exclusively on the native owner thread.</summary>
    /// <param name="uri">The real HTTP root destination.</param>
    /// <returns>The document state at each genuine URI event.</returns>
    private static List<HistoryCheckpoint> LoadRootHistory(Uri uri)
    {
        using var backend = CreateBackend();
        var completed = 0;
        var events = new List<Uri?>();
        backend.LoadCompleted += (_, _) => ++completed;
        backend.Navigated += (_, args) => events.Add(args.Uri);
        backend.Navigate(new(uri, null, null, null));
        PumpUntil(backend, () => completed == HistoryDocumentLoads);
        var checkpoints = new List<HistoryCheckpoint>();
        CaptureHistoryCheckpoint(backend, uri, events, () => completed, checkpoints);
        _ = backend.InvokeScript("pushRootHistory", []);
        CaptureHistoryCheckpoint(backend, new(uri, "/pushed"), events, () => completed, checkpoints);
        _ = backend.InvokeScript("replaceRootHistory", []);
        CaptureHistoryCheckpoint(backend, new(uri, ReplacedHistoryPath), events, () => completed, checkpoints);
        _ = backend.InvokeScript("fragmentRootHistory", []);
        CaptureHistoryCheckpoint(backend, new(uri, FragmentHistoryPath), events, () => completed, checkpoints);
        backend.GoBack();
        CaptureHistoryCheckpoint(backend, new(uri, ReplacedHistoryPath), events, () => completed, checkpoints);
        backend.GoBack();
        CaptureHistoryCheckpoint(backend, uri, events, () => completed, checkpoints);
        backend.GoForward();
        CaptureHistoryCheckpoint(backend, new(uri, ReplacedHistoryPath), events, () => completed, checkpoints);
        backend.GoForward();
        CaptureHistoryCheckpoint(backend, new(uri, FragmentHistoryPath), events, () => completed, checkpoints);
        return checkpoints;
    }

    /// <summary>Waits for an actual URI event and captures retained script and DOM state.</summary>
    /// <param name="backend">The native owner-thread backend.</param>
    /// <param name="uri">The expected history destination.</param>
    /// <param name="events">The observed URI events.</param>
    /// <param name="completionCount">The full-document completion counter.</param>
    /// <param name="checkpoints">The destination for immutable observations.</param>
    private static void CaptureHistoryCheckpoint(
        IBrowserBackend backend,
        Uri uri,
        List<Uri?> events,
        Func<int> completionCount,
        List<HistoryCheckpoint> checkpoints)
    {
        PumpUntil(backend, () => backend.Source == uri && events.Count > checkpoints.Count && events[^1] == uri);
        var value = backend.InvokeScript(ScriptFunction, []);
        backend.Pump();
        checkpoints.Add(new(backend.Source, events[^1], value, events.Count, completionCount()));
    }

    /// <summary>Serves one real root document with script and DOM state retained across history entries.</summary>
    /// <param name="listener">The running loopback listener.</param>
    /// <param name="cancellationToken">The test cancellation token.</param>
    /// <returns>The actual initial request.</returns>
    private static async Task<CapturedRequest> ServeHistoryDocument(
        System.Net.Sockets.TcpListener listener,
        CancellationToken cancellationToken)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(TimeoutSeconds));
        using var client = await listener.AcceptTcpClientAsync(timeout.Token);
        await using var stream = client.GetStream();
        var request = await ReadRequest(stream, timeout.Token);
        const string Body = $$"""
            <!doctype html><p id="root-marker">initial-root</p><script>
            let counter = 0;
            document.getElementById('root-marker').textContent = '{{HistoryDomMarker}}';
            function identify(){return document.getElementById('root-marker').textContent + ':' + (++counter);}
            function pushRootHistory(){history.pushState({}, '', '/pushed');}
            function replaceRootHistory(){history.replaceState({}, '', '/replaced');}
            function fragmentRootHistory(){location.hash = 'fragment';}
            </script>
            """;
        var response = $"HTTP/1.1 200 OK\r\nContent-Type: text/html\r\nCache-Control: no-store\r\nContent-Length: {Body.Length}\r\nConnection: close\r\n\r\n{Body}";
        await stream.WriteAsync(System.Text.Encoding.ASCII.GetBytes(response), timeout.Token);
        return request;
    }

    /// <summary>The immutable document and lifecycle state after a root history transition.</summary>
    /// <param name="Source">The backend root URI.</param>
    /// <param name="EventUri">The actual URI event destination.</param>
    /// <param name="Value">The retained DOM marker and script counter.</param>
    /// <param name="EventCount">The number of observed URI events.</param>
    /// <param name="Completed">The full-document completion count.</param>
    private sealed record HistoryCheckpoint(Uri? Source, Uri? EventUri, object? Value, int EventCount, int Completed);
}

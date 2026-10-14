// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Presentation;

namespace RPF.Browser.Servo.Engine.Tests;

/// <content>Checks independent native frame requests and immediate frame renaming.</content>
public sealed partial class ServoNavigationPayloadEngineTests
{
    /// <summary>The frame name shared by independent views.</summary>
    private const string SharedFrameName = "shared-child";

    /// <summary>The replacement frame name.</summary>
    private const string RenamedFrameName = "renamed-child";

    /// <summary>The first view's distinguishing request header.</summary>
    private const string FirstViewHeader = "X-Rpf-View: first";

    /// <summary>The second view's distinguishing request header.</summary>
    private const string SecondViewHeader = "X-Rpf-View: second";

    /// <summary>Verifies concurrent first request IDs remain scoped to their owning native views.</summary>
    /// <param name="cancellationToken">The bounded fixture cancellation token.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NamedFrameRequestsRemainIsolatedAcrossViews(CancellationToken cancellationToken)
    {
        using var listener = new System.Net.Sockets.TcpListener(System.Net.IPAddress.Loopback, 0);
        listener.Start();
        var uri = Destination(listener);
        var native = ServoEngineThread.InvokeAsync(() => LoadIndependentFrames(uri));
        try
        {
            var requests = await ServeRequests(listener, 0, cancellationToken, noStore: true);
            var snapshots = await native;
            await Assert.That(requests.Count).IsEqualTo(ExpectedNetworkRequests);
            await Assert.That(CountViewHeader(requests, FirstViewHeader)).IsEqualTo(1);
            await Assert.That(CountViewHeader(requests, SecondViewHeader)).IsEqualTo(1);
            await AssertFrameRetained(snapshots.First, uri, "first:2");
            await AssertFrameRetained(snapshots.Second, uri, "second:2");
        }
        finally
        {
            _ = await native;
        }
    }

    /// <summary>Verifies a script-renamed frame can be targeted immediately after the script returns.</summary>
    /// <param name="cancellationToken">The bounded fixture cancellation token.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NamedFrameRenameIsVisibleToImmediateHostNavigation(CancellationToken cancellationToken)
    {
        using var listener = new System.Net.Sockets.TcpListener(System.Net.IPAddress.Loopback, 0);
        listener.Start();
        var uri = Destination(listener);
        var native = ServoEngineThread.InvokeAsync(() => LoadRenamedFrame(uri));
        try
        {
            var requests = await ServeRequests(listener, 0, cancellationToken, requestCount: 1, noStore: true);
            var result = await native;
            await Assert.That(requests.Count).IsEqualTo(1);
            await Assert.That(result.Name).IsEqualTo(RenamedFrameName);
            await AssertFrameRetained(result.Frame, uri, "renamed:2");
        }
        finally
        {
            _ = await native;
        }
    }

    /// <summary>Counts actual requests carrying one view's distinguishing header.</summary>
    /// <param name="requests">The observed requests.</param>
    /// <param name="header">The expected header.</param>
    /// <returns>The number of matching requests.</returns>
    private static int CountViewHeader(List<CapturedRequest> requests, string header)
    {
        var count = 0;
        foreach (var request in requests)
        {
            if (request.Headers.Contains(header, StringComparison.OrdinalIgnoreCase))
            {
                ++count;
            }
        }

        return count;
    }

    /// <summary>Creates both native views and queues overlapping first requests before pumping either.</summary>
    /// <param name="uri">The actual child destination.</param>
    /// <returns>The independent view observations.</returns>
    private static (FrameObservation First, FrameObservation Second) LoadIndependentFrames(Uri uri)
    {
        using var first = CreateBackend();
        using var second = CreateBackend();
        var firstState = ObserveFrame(first);
        var secondState = ObserveFrame(second);
        first.NavigateToString(FrameRoot("first"));
        second.NavigateToString(FrameRoot("second"));
        PumpBoth(first, second, () => firstState.Completed == 1 && secondState.Completed == 1);
        CaptureFrameRoot(first, firstState);
        CaptureFrameRoot(second, secondState);
        first.Navigate(new(uri, SharedFrameName, null, $"{FirstViewHeader}\r\n"));
        second.Navigate(new(uri, SharedFrameName, null, $"{SecondViewHeader}\r\n"));
        PumpBoth(first, second, () => firstState.Completed == 1 && secondState.Completed == 1);
        CaptureFrameResult(first, firstState);
        CaptureFrameResult(second, secondState);
        return (firstState, secondState);
    }

    /// <summary>Renames the child synchronously and immediately submits the host navigation.</summary>
    /// <param name="uri">The actual child destination.</param>
    /// <returns>The primitive rename return value and frame observations.</returns>
    private static (object? Name, FrameObservation Frame) LoadRenamedFrame(Uri uri)
    {
        using var backend = CreateBackend();
        var state = ObserveFrame(backend);
        backend.NavigateToString(FrameRoot("renamed"));
        PumpUntil(backend, () => state.Completed == 1);
        CaptureFrameRoot(backend, state);
        var name = backend.InvokeScript("renameFrame", []);
        backend.Navigate(new(uri, RenamedFrameName, null, null));
        PumpUntil(backend, () => state.Completed == 1);
        CaptureFrameResult(backend, state);
        return (name, state);
    }

    /// <summary>Builds a root with a mutable script counter and declared child context.</summary>
    /// <param name="identity">The root identity.</param>
    /// <returns>The root HTML.</returns>
    private static string FrameRoot(string identity) => $$"""
        <!doctype html><script>
        let counter = 0;
        function identify(){return '{{identity}}:' + (++counter);}
        function renameFrame(){let frame = document.querySelector('iframe');frame.name = '{{RenamedFrameName}}';return frame.name;}
        </script><iframe name="{{SharedFrameName}}" srcdoc="<!doctype html><p>Initial child</p>"></iframe>
        """;

    /// <summary>Records genuine child lifecycle counts on the owning engine thread.</summary>
    /// <param name="backend">The observed backend.</param>
    /// <returns>The mutable observations.</returns>
    private static FrameObservation ObserveFrame(IBrowserBackend backend)
    {
        var state = new FrameObservation();
        backend.Navigated += (_, args) =>
        {
            ++state.Navigated;
            state.Target = args.Uri;
        };
        backend.LoadCompleted += (_, args) =>
        {
            ++state.Completed;
            state.Target = args.Uri;
        };
        return state;
    }

    /// <summary>Captures root identity and resets observations before child requests.</summary>
    /// <param name="backend">The owning backend.</param>
    /// <param name="state">The view observations.</param>
    private static void CaptureFrameRoot(IBrowserBackend backend, FrameObservation state)
    {
        state.RootBefore = backend.Source;
        state.InitialValue = backend.InvokeScript(ScriptFunction, []);
        state.Navigated = 0;
        state.Completed = 0;
        state.Target = null;
    }

    /// <summary>Captures the owning root after child completion.</summary>
    /// <param name="backend">The owning backend.</param>
    /// <param name="state">The view observations.</param>
    private static void CaptureFrameResult(IBrowserBackend backend, FrameObservation state)
    {
        state.RootAfter = backend.Source;
        state.FinalValue = backend.InvokeScript(ScriptFunction, []);
    }

    /// <summary>Pumps both native views within one explicit bounded operation.</summary>
    /// <param name="first">The first owned view.</param>
    /// <param name="second">The second owned view.</param>
    /// <param name="done">The shared completion condition.</param>
    private static void PumpBoth(IBrowserBackend first, IBrowserBackend second, Func<bool> done)
    {
        var started = Stopwatch.GetTimestamp();
        while (!done())
        {
            if (Stopwatch.GetElapsedTime(started) > TimeSpan.FromSeconds(TimeoutSeconds))
            {
                throw new TimeoutException("Independent native frame navigation did not complete.");
            }

            first.Pump();
            second.Pump();
            _ = Thread.Yield();
        }
    }

    /// <summary>Asserts retained script state and exactly one genuine child lifecycle pair.</summary>
    /// <param name="state">The observed view.</param>
    /// <param name="uri">The expected child destination.</param>
    /// <param name="value">The expected retained root counter value.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task AssertFrameRetained(FrameObservation state, Uri uri, string value)
    {
        await Assert.That(state.RootAfter).IsEqualTo(state.RootBefore);
        await Assert.That(state.InitialValue).IsEqualTo(value.Replace(":2", ":1", StringComparison.Ordinal));
        await Assert.That(state.FinalValue).IsEqualTo(value);
        await Assert.That(state.Target).IsEqualTo(uri);
        await Assert.That(state.Navigated).IsEqualTo(1);
        await Assert.That(state.Completed).IsEqualTo(1);
    }

    /// <summary>Stores per-view root identity and genuine child lifecycle observations.</summary>
    private sealed class FrameObservation
    {
        /// <summary>Gets or sets the root URI before navigation.</summary>
        public Uri? RootBefore { get; set; }

        /// <summary>Gets or sets the root URI after navigation.</summary>
        public Uri? RootAfter { get; set; }

        /// <summary>Gets or sets the genuine child event URI.</summary>
        public Uri? Target { get; set; }

        /// <summary>Gets or sets the first root script value.</summary>
        public object? InitialValue { get; set; }

        /// <summary>Gets or sets the final root script value.</summary>
        public object? FinalValue { get; set; }

        /// <summary>Gets or sets the child commit count.</summary>
        public int Navigated { get; set; }

        /// <summary>Gets or sets the child completion count.</summary>
        public int Completed { get; set; }
    }
}

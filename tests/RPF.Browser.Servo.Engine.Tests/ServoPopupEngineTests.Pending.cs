// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Browser.Servo.Engine.Tests;

/// <content>Checks unadopted popup bounds and cleanup with shared owner-thread fixture helpers.</content>
public sealed partial class ServoPopupEngineTests
{
    /// <summary>The required actual engine path variable.</summary>
    private const string EnginePathVariable = "RPF_SERVO_ENGINE_PATH";

    /// <summary>The physical viewport side length.</summary>
    private const int ViewportSize = 64;

    /// <summary>The maximum number of unadopted native children.</summary>
    private const int MaximumPendingPopups = 16;

    /// <summary>The numeric result used to verify independent child scripts.</summary>
    private const int ExpectedAnswer = 42;

    /// <summary>The initial open state followed by one closed state.</summary>
    private const int ExpectedClosureStates = 2;

    /// <summary>The two accepted children retained when policy changes.</summary>
    private const int AcceptedPairCount = 2;

    /// <summary>The script reading the current document title.</summary>
    private const string DocumentTitleScript = "document.title";

    /// <summary>The script opening one retained child reference.</summary>
    private const string OpenPopupScript = "window.popup = window.open('about:blank'); true";

    /// <summary>The deadline for each engine state transition.</summary>
    private const int TimeoutMilliseconds = 30_000;

    /// <summary>The owner-thread pump interval.</summary>
    private const int PumpIntervalMilliseconds = 10;

    /// <summary>The sampled physical pixel coordinate.</summary>
    private const int SampleCoordinate = 32;

    /// <summary>The number of channels in each tightly packed RGBA pixel.</summary>
    private const int BytesPerPixel = 4;

    /// <summary>The blue channel offset.</summary>
    private const int BlueOffset = 2;

    /// <summary>The alpha channel offset.</summary>
    private const int AlphaOffset = 3;

    /// <summary>Verifies sixteen pending native children are accepted and the next request is denied.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task WindowOpenPendingLimitDeniesSeventeenthAndAdoptionRestoresCapacity()
    {
        var result = await ServoEngineThread.InvokeAsync(static () => WithFixture(static parent =>
        {
            parent.AllowNewWindows = true;
            var acceptance = Evaluate(parent, $$"""
                window.pending = Array.from({length:{{MaximumPendingPopups}}}, () => window.open('about:blank'));
                pending.every(p => p !== null) + '|' + (window.open('about:blank') === null)
                """).Text;
            parent.Pump();
            var count = DrainPopups(parent);
            var another = Evaluate(parent, "window.open('about:blank') !== null").Boolean;
            using var child = TakePopup(parent);
            WaitForChild(parent, child);
            return (Acceptance: acceptance, Count: count, Another: another, ChildValue: Evaluate(child, "21 * 2").Number);
        }));
        await Assert.That(result.Acceptance).IsEqualTo("true|true");
        await Assert.That(result.Count).IsEqualTo(MaximumPendingPopups);
        await Assert.That(result.Another).IsTrue();
        await Assert.That(result.ChildValue).IsEqualTo(ExpectedAnswer);
    }

    /// <summary>Verifies disabling affects later requests while accepted children remain adoptable.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AllowNewWindowsDisabledDeniesLaterRequestsAndPreservesPendingChildren()
    {
        var result = await ServoEngineThread.InvokeAsync(static () => WithFixture(static parent =>
        {
            parent.AllowNewWindows = true;
            var accepted = Evaluate(parent, "window.first = window.open('about:blank'); window.second = window.open('about:blank'); first !== null && second !== null").Boolean;
            parent.AllowNewWindows = false;
            var denied = Evaluate(parent, "window.open('about:blank') === null").Boolean;
            parent.Pump();
            return (Accepted: accepted, Denied: denied, Policy: parent.AllowNewWindows, Count: DrainPopups(parent));
        }));
        await Assert.That(result.Accepted).IsTrue();
        await Assert.That(result.Denied).IsTrue();
        await Assert.That(result.Policy).IsFalse();
        await Assert.That(result.Count).IsEqualTo(AcceptedPairCount);
    }

    /// <summary>Verifies disposing the parent closes unadopted native children while preserving an adopted observer.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DisposeParentPendingChildrenClosesAllUnadoptedViews()
    {
        var result = await ServoEngineThread.InvokeAsync(static () => WithFixture(static parent =>
        {
            parent.AllowNewWindows = true;
            _ = Evaluate(parent, "window.monitor = window.open('about:blank'); true");
            using var monitor = TakePopup(parent);
            WaitForChild(parent, monitor);
            var accepted = Evaluate(parent, $$"""
                monitor.pending = Array.from({length:{{MaximumPendingPopups}}}, () => window.open('about:blank'));
                monitor.pending.every(p => p !== null)
                """).Boolean;
            parent.Dispose();
            PumpUntil([monitor], () => Evaluate(monitor, "pending.every(p => p.closed)").Boolean);
            return (Accepted: accepted, Closed: Evaluate(monitor, "pending.filter(p => p.closed).length").Number,
                MonitorClosed: monitor.IsClosed, MonitorValue: Evaluate(monitor, "'independent-monitor'").Text);
        }));
        await Assert.That(result.Accepted).IsTrue();
        await Assert.That(result.Closed).IsEqualTo(MaximumPendingPopups);
        await Assert.That(result.MonitorClosed).IsFalse();
        await Assert.That(result.MonitorValue).IsEqualTo("independent-monitor");
    }

    /// <summary>Verifies a child closed before adoption is drained without transferring an unusable view.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TryTakePopupClosedPendingChildDrainsWithoutTransfer()
    {
        var result = await ServoEngineThread.InvokeAsync(static () => WithFixture(static parent =>
        {
            parent.AllowNewWindows = true;
            _ = Evaluate(parent, "window.popup = window.open('about:blank'); popup.close(); true");
            PumpUntil([parent], () => Evaluate(parent, "popup.closed").Boolean);
            var taken = parent.TryTakePopup(ViewportSize, ViewportSize, out var child);
            try
            {
                return (Taken: taken, Empty: child is null);
            }
            finally
            {
                child?.Dispose();
            }
        }));
        await Assert.That(result.Taken).IsFalse();
        await Assert.That(result.Empty).IsTrue();
    }

    /// <summary>Loads an owned local document and disposes its owner-thread parent on every exit path.</summary>
    /// <typeparam name="T">The scenario's result type.</typeparam>
    /// <param name="operation">The owner-thread scenario.</param>
    /// <param name="timeProvider">An optional monotonic script clock.</param>
    /// <returns>The copied scenario results.</returns>
    private static T WithFixture<T>(Func<ServoBrowserSession, T> operation, TimeProvider? timeProvider = null)
    {
        var engine = Environment.GetEnvironmentVariable(EnginePathVariable);
        if (string.IsNullOrWhiteSpace(engine) || !Path.IsPathFullyQualified(engine))
        {
            throw new InvalidOperationException($"Set {EnginePathVariable} to the absolute real popup-enabled Servo engine library path.");
        }

        var directory = Path.Combine(Path.GetTempPath(), $"rpf-servo-popup-{Guid.NewGuid():N}");
        _ = Directory.CreateDirectory(directory);
        var path = Path.Combine(directory, "parent.html");
        try
        {
            File.WriteAllText(path, "<!doctype html><html><head><meta charset=\"utf-8\"><style>html,body{margin:0;width:100%;height:100%;background:#ff0000}</style></head><body></body></html>");
            using var parent = new ServoBrowserSession(engine, ViewportSize, ViewportSize, timeProvider ?? TimeProvider.System);
            var uri = new Uri(path);
            parent.Load(uri);
            PumpUntil([parent], () => parent.CurrentUri == uri && Matches(parent, SKColors.Red));
            return operation(parent);
        }
        finally
        {
            File.Delete(path);
            Directory.Delete(directory);
        }
    }

    /// <summary>Evaluates a primitive script synchronously on the session owner loop.</summary>
    /// <param name="session">The owning browser.</param>
    /// <param name="script">The JavaScript source.</param>
    /// <returns>The real primitive result.</returns>
    private static ServoScriptValue Evaluate(ServoBrowserSession session, string script) =>
        session.EvaluateJavaScript(script, TimeSpan.FromMilliseconds(TimeoutMilliseconds));

    /// <summary>Adopts one pending child with a bounded owner-thread pump.</summary>
    /// <param name="parent">The parent holding the child queue.</param>
    /// <returns>The independently owned child.</returns>
    private static ServoBrowserSession TakePopup(ServoBrowserSession parent)
    {
        ServoBrowserSession? child = null;
        try
        {
            PumpUntil([parent], () => parent.TryTakePopup(ViewportSize, ViewportSize, out child));
            return child ?? throw new InvalidOperationException("Popup adoption returned no child.");
        }
        catch
        {
            child?.Dispose();
            throw;
        }
    }

    /// <summary>Pumps both owning sessions until the inherited blank document has a real frame and body.</summary>
    /// <param name="parent">The opener session.</param>
    /// <param name="child">The independently adopted child.</param>
    private static void WaitForChild(ServoBrowserSession parent, ServoBrowserSession child) =>
        PumpUntil([parent, child], () => child.LastFrame is { Width: ViewportSize, Height: ViewportSize } &&
            Evaluate(child, "document.readyState === 'complete' && document.body !== null").Boolean);

    /// <summary>Adopts and closes every pending child with a finite queue bound.</summary>
    /// <param name="parent">The queue owner.</param>
    /// <returns>The number of transferred children.</returns>
    private static int DrainPopups(ServoBrowserSession parent)
    {
        var count = 0;
        while (count <= MaximumPendingPopups && parent.TryTakePopup(ViewportSize, ViewportSize, out var child))
        {
            using var owned = child ?? throw new InvalidOperationException("Popup adoption returned no child.");
            ++count;
        }

        return count;
    }

    /// <summary>Pumps every relevant live owner session until the bounded state predicate succeeds.</summary>
    /// <param name="sessions">The live owner-thread sessions.</param>
    /// <param name="completed">The state predicate.</param>
    private static void PumpUntil(ServoBrowserSession[] sessions, Func<bool> completed)
    {
        var started = Stopwatch.GetTimestamp();
        while (Stopwatch.GetElapsedTime(started).TotalMilliseconds < TimeoutMilliseconds)
        {
            foreach (var session in sessions)
            {
                session.Pump();
            }

            if (completed())
            {
                return;
            }

            Thread.Sleep(PumpIntervalMilliseconds);
        }

        throw new TimeoutException("The real Servo popup transition did not complete within 30 seconds.");
    }

    /// <summary>Checks a physical frame and its sampled color.</summary>
    /// <param name="session">The owning view.</param>
    /// <param name="expected">The expected background.</param>
    /// <returns>Whether a matching owned frame is present.</returns>
    private static bool Matches(ServoBrowserSession session, SKColor expected) =>
        session.LastFrame is { Width: ViewportSize, Height: ViewportSize } frame && ReadPixel(frame) == expected;

    /// <summary>Reads a pixel from a copied RGBA frame.</summary>
    /// <param name="frame">The independently owned frame.</param>
    /// <returns>The sampled color.</returns>
    private static SKColor ReadPixel(ServoFrame frame)
    {
        var pixels = new byte[frame.ByteLength];
        frame.CopyPixels(pixels);
        var index = checked(((SampleCoordinate * frame.Width) + SampleCoordinate) * BytesPerPixel);
        return new(pixels[index], pixels[index + 1], pixels[index + BlueOffset], pixels[index + AlphaOffset]);
    }

    /// <summary>Retains closure notifications without reentering the session.</summary>
    private sealed class ClosureObserver : IObserver<bool>
    {
        /// <summary>Gets the owner-thread states in delivery order.</summary>
        internal List<bool> States { get; } = [];

        /// <summary>Records an owner-thread state.</summary>
        /// <param name="value">The observed closure state.</param>
        public void OnNext(bool value) => States.Add(value);

        /// <summary>Propagates unexpected stream errors.</summary>
        /// <param name="error">The stream failure.</param>
        public void OnError(Exception error) => throw new InvalidOperationException("The closure stream failed.", error);

        /// <summary>Accepts stream completion.</summary>
        public void OnCompleted()
        {
        }
    }
}

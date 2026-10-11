// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Browser.Servo.Engine.Tests;

/// <summary>Checks real queued pointer and wheel modifier snapshots.</summary>
[NotInParallel]
public sealed class ServoPointerModifierEngineTests
{
    /// <summary>The fixture width.</summary>
    private const int ViewportWidth = 256;

    /// <summary>The fixture height.</summary>
    private const int ViewportHeight = 128;

    /// <summary>The native load completion status.</summary>
    private const int CompletedLoadStatus = 2;

    /// <summary>The engine polling interval.</summary>
    private const int PumpIntervalMilliseconds = 10;

    /// <summary>The initial pointer coordinate on both axes.</summary>
    private const int PointerCoordinate = 20;

    /// <summary>The horizontal coordinate after a queued pointer move.</summary>
    private const int MovedPointerX = 22;

    /// <summary>The first line wheel delta.</summary>
    private const int FirstWheelDelta = 3;

    /// <summary>The second line wheel delta.</summary>
    private const int SecondWheelDelta = 7;

    /// <summary>The backward wheel notch delivered through the backend.</summary>
    private const int BackwardWheelDelta = -120;

    /// <summary>The DOM identity of the secondary chord button.</summary>
    private const int SecondaryButton = 2;

    /// <summary>The expected Control modifier bit.</summary>
    private const int ControlMask = 2;

    /// <summary>The expected Alt modifier bit.</summary>
    private const int AltMask = 4;

    /// <summary>The expected Meta modifier bit.</summary>
    private const int MetaMask = 8;

    /// <summary>The expected cancellation modifier combination.</summary>
    private const int CancellationMask = 12;

    /// <summary>The pointer movement event name.</summary>
    private const string MouseMoveEvent = "mousemove";

    /// <summary>The pointer press event name.</summary>
    private const string MouseDownEvent = "mousedown";

    /// <summary>The pointer release event name.</summary>
    private const string MouseUpEvent = "mouseup";

    /// <summary>The wheel event name.</summary>
    private const string WheelEvent = "wheel";

    /// <summary>The trusted wheel arrival condition.</summary>
    private const string WheelObservedCondition = "seen.some(e=>e.type=='wheel')";

    /// <summary>The trusted pointer-release arrival condition.</summary>
    private const string MouseUpObservedCondition = "seen.some(e=>e.type==='mouseup')";

    /// <summary>The DOM snapshot script function.</summary>
    private const string SnapshotFunction = "snapshot";

    /// <summary>The page only records genuine trusted engine events.</summary>
    private const string Fixture = """
        <!doctype html><html><body style="margin:0"><div style="width:256px;height:128px" id="target" tabindex="0"></div><script>
        window.seen=[];
        for(const type of ['mousemove','mousedown','mouseup','wheel','keydown','keyup','pointercancel']) {
          document.addEventListener(type,e=>{
            seen.push({type:e.type,mask:(e.shiftKey?1:0)|(e.ctrlKey?2:0)|(e.altKey?4:0)|(e.metaKey?8:0),trusted:e.isTrusted,delta:e.deltaY});
            if(type==='wheel')e.preventDefault();
          },{passive:false});
        }
        function snapshot(){return JSON.stringify(seen)}
        function condition(predicate){return eval(predicate)}
        target.focus();window.ready=true;
        </script></body></html>
        """;

    /// <summary>The bounded native transition deadline.</summary>
    private static readonly TimeSpan TransitionTimeout = TimeSpan.FromSeconds(30);

    /// <summary>The script completion deadline.</summary>
    private static readonly TimeSpan ScriptTimeout = TimeSpan.FromSeconds(5);

    /// <summary>Legacy pointer moves cannot pass a queued button transition.</summary>
    /// <returns>The ordered DOM event assertions.</returns>
    [Test]
    public async Task LegacyMovesDoNotCrossButtonTransitions()
    {
        var json = await ServoEngineThread.InvokeAsync(static () => Observe(static session =>
        {
            session.PointerMove(PointerCoordinate, PointerCoordinate);
            session.PointerPress(PointerCoordinate, PointerCoordinate);
            session.PointerMove(MovedPointerX, PointerCoordinate);
            session.PointerRelease(MovedPointerX, PointerCoordinate);
            WaitFor(session, MouseUpObservedCondition);
        }));
        await CheckEvents(json, [MouseMoveEvent, MouseDownEvent, MouseMoveEvent, MouseUpEvent], [0, 0, 0, 0]);
    }

    /// <summary>Legacy wheel events cannot merge across a queued button transition.</summary>
    /// <returns>The ordered DOM event assertions.</returns>
    [Test]
    public async Task LegacyWheelsDoNotCrossButtonTransitions()
    {
        var json = await ServoEngineThread.InvokeAsync(static () => Observe(static session =>
        {
            session.Wheel(PointerCoordinate, PointerCoordinate, 0, FirstWheelDelta, ServoWheelDeltaMode.Line);
            session.PointerPress(PointerCoordinate, PointerCoordinate);
            session.Wheel(PointerCoordinate, PointerCoordinate, 0, SecondWheelDelta, ServoWheelDeltaMode.Line);
            session.PointerRelease(PointerCoordinate, PointerCoordinate);
            WaitFor(session, MouseUpObservedCondition);
        }));
        await CheckEvents(json, [WheelEvent, MouseDownEvent, WheelEvent, MouseUpEvent], [0, 0, 0, 0]);
    }

    /// <summary>Each flag and explicit empty flags reach the DOM without keyboard input.</summary>
    /// <param name="mask">The captured flag mask.</param>
    /// <returns>The event assertions.</returns>
    [Test]
    [Arguments(0)]
    [Arguments(1)]
    [Arguments(2)]
    [Arguments(4)]
    [Arguments(8)]
    [Arguments(15)]
    public async Task PointerAndWheelPreserveSnapshotWithoutKeyboard(int mask)
    {
        var json = await ServoEngineThread.InvokeAsync(() => Observe(session =>
        {
            var modifiers = (ServoKeyModifiers)mask;
            session.PointerMove(PointerCoordinate, PointerCoordinate, modifiers);
            session.PointerPress(PointerCoordinate, PointerCoordinate, 0, modifiers);
            session.PointerRelease(PointerCoordinate, PointerCoordinate, 0, modifiers);
            session.Wheel(PointerCoordinate, PointerCoordinate, 0, FirstWheelDelta, ServoWheelDeltaMode.Line, modifiers);
            WaitFor(session, WheelObservedCondition);
        }));
        await CheckEvents(json, [MouseMoveEvent, MouseDownEvent, MouseUpEvent, WheelEvent], [mask, mask, mask, mask]);
    }

    /// <summary>Explicit zero overrides a stale keyboard state without synthesizing key events.</summary>
    /// <returns>The DOM event assertions.</returns>
    [Test]
    public async Task ExplicitZeroOverridesStaleKeyboardModifiers()
    {
        var json = await ServoEngineThread.InvokeAsync(static () => Observe(static session =>
        {
            session.Keyboard(true, "Shift", "ShiftLeft", ServoKeyModifiers.Shift, 1, false, false);
            WaitFor(session, "seen.some(e=>e.type==='keydown')");
            _ = session.EvaluateJavaScript("void(seen=[])", ScriptTimeout);
            session.PointerMove(PointerCoordinate, PointerCoordinate, ServoKeyModifiers.None);
            session.Wheel(PointerCoordinate, PointerCoordinate, 0, FirstWheelDelta, ServoWheelDeltaMode.Line, ServoKeyModifiers.None);
            WaitFor(session, WheelObservedCondition);
        }));
        await CheckEvents(json, [MouseMoveEvent, WheelEvent], [0, 0]);
    }

    /// <summary>Interleaved keyboard input cannot merge wheel packets or alter captured masks.</summary>
    /// <returns>The ordered DOM event assertions.</returns>
    [Test]
    public async Task QueuedWheelsKeepSnapshotsAcrossKeyboardInput()
    {
        var json = await ServoEngineThread.InvokeAsync(static () => Observe(static session =>
        {
            session.Wheel(PointerCoordinate, PointerCoordinate, 0, FirstWheelDelta, ServoWheelDeltaMode.Line, ServoKeyModifiers.Shift);
            session.Keyboard(true, "Control", "ControlLeft", ServoKeyModifiers.Control, 1, false, false);
            session.Wheel(PointerCoordinate, PointerCoordinate, 0, SecondWheelDelta, ServoWheelDeltaMode.Line, ServoKeyModifiers.None);
            WaitFor(session, "seen.filter(e=>e.type==='wheel').length===2");

            // Release Control so the engine's shared keyboard state cannot leak into legacy-input tests.
            session.Keyboard(false, "Control", "ControlLeft", ServoKeyModifiers.None, 1, false, false);
            WaitFor(session, "seen.some(e=>e.type==='keyup')");
        }));
        await CheckEvents(json, [WheelEvent, "keydown", WheelEvent, "keyup"], [1, ControlMask, 0, 0]);
        using var document = System.Text.Json.JsonDocument.Parse(json);
        await Assert.That(document.RootElement[0].GetProperty("delta").GetDouble()).IsEqualTo(FirstWheelDelta);
        await Assert.That(document.RootElement[2].GetProperty("delta").GetDouble()).IsEqualTo(SecondWheelDelta);
    }

    /// <summary>Queued moves retain their positions relative to button transitions.</summary>
    /// <returns>The ordered DOM event assertions.</returns>
    [Test]
    public async Task QueuedMovesKeepSnapshotsAndButtonOrder()
    {
        var json = await ServoEngineThread.InvokeAsync(static () => Observe(static session =>
        {
            session.PointerMove(PointerCoordinate, PointerCoordinate, ServoKeyModifiers.Shift);
            session.PointerPress(PointerCoordinate, PointerCoordinate, 0, ServoKeyModifiers.Control);
            session.PointerMove(MovedPointerX, PointerCoordinate, ServoKeyModifiers.Alt);
            session.PointerRelease(MovedPointerX, PointerCoordinate, 0, ServoKeyModifiers.None);
            WaitFor(session, MouseUpObservedCondition);
        }));
        await CheckEvents(json, [MouseMoveEvent, MouseDownEvent, MouseMoveEvent, MouseUpEvent], [1, ControlMask, AltMask, 0]);
    }

    /// <summary>Cancellation records the current snapshot after modifiers change during a gesture.</summary>
    /// <returns>The cancellation assertions.</returns>
    [Test]
    public async Task CancellationUsesChangedModifierSnapshot()
    {
        var json = await ServoEngineThread.InvokeAsync(static () => Observe(static session =>
        {
            session.PointerPress(PointerCoordinate, PointerCoordinate, 0, ServoKeyModifiers.Shift);
            WaitFor(session, "seen.some(e=>e.type==='mousedown')");
            session.PointerCancel(ServoKeyModifiers.Alt | ServoKeyModifiers.Meta);
            WaitFor(session, "seen.some(e=>e.type==='pointercancel')");
        }));
        await CheckEvents(json, [MouseDownEvent, "pointercancel"], [1, CancellationMask]);
    }

    /// <summary>A released chord button leaves the remaining button available for cancellation.</summary>
    /// <returns>The actual backend DOM assertions.</returns>
    [Test]
    public async Task BackendCancelsRemainingChordWithCurrentModifiers()
    {
        var json = await ServoEngineThread.InvokeAsync(static () =>
        {
            using var backend = CreateLoadedBackend();
            backend.SendPointer(new(RPF.Presentation.BrowserPointerAction.Pressed, new(PointerCoordinate, PointerCoordinate), System.Windows.Input.ModifierKeys.Shift, 0));
            backend.SendPointer(new(RPF.Presentation.BrowserPointerAction.Pressed, new(PointerCoordinate, PointerCoordinate), System.Windows.Input.ModifierKeys.Control, SecondaryButton));
            backend.SendPointer(new(RPF.Presentation.BrowserPointerAction.Released, new(PointerCoordinate, PointerCoordinate), System.Windows.Input.ModifierKeys.None, 0));
            WaitForBackend(backend, "seen.filter(e=>e.type==='mouseup').length===1");
            backend.SendPointer(new(RPF.Presentation.BrowserPointerAction.Canceled, new(), System.Windows.Input.ModifierKeys.Alt | System.Windows.Input.ModifierKeys.Windows));
            WaitForBackend(backend, "seen.some(e=>e.type==='pointercancel')");
            return backend.InvokeScript(SnapshotFunction, []) as string ?? throw new InvalidOperationException("Expected DOM JSON.");
        });
        await CheckEvents(json, [MouseDownEvent, MouseDownEvent, MouseUpEvent, "pointercancel"], [1, ControlMask, 0, CancellationMask]);
    }

    /// <summary>Modifier snapshots do not leak between independently owned views.</summary>
    /// <returns>The actual DOM assertions for both views.</returns>
    [Test]
    public async Task BackendSnapshotsRemainIsolatedBetweenViews()
    {
        var logs = await ServoEngineThread.InvokeAsync(static () =>
        {
            using var first = CreateLoadedBackend();
            using var second = CreateLoadedBackend();
            first.SendPointer(new(RPF.Presentation.BrowserPointerAction.Moved, new(PointerCoordinate, PointerCoordinate), System.Windows.Input.ModifierKeys.Shift));
            second.SendPointer(new(RPF.Presentation.BrowserPointerAction.Moved, new(PointerCoordinate, PointerCoordinate), System.Windows.Input.ModifierKeys.None));
            _ = first.SendWheel(new(new(PointerCoordinate, PointerCoordinate), BackwardWheelDelta, false, System.Windows.Input.ModifierKeys.Windows));
            _ = second.SendWheel(new(new(PointerCoordinate, PointerCoordinate), BackwardWheelDelta, false, System.Windows.Input.ModifierKeys.Control));
            WaitForBackend(first, WheelObservedCondition);
            WaitForBackend(second, WheelObservedCondition);
            return (First: first.InvokeScript(SnapshotFunction, []) as string, Second: second.InvokeScript(SnapshotFunction, []) as string);
        });
        await CheckEvents(logs.First ?? throw new InvalidOperationException("Expected first DOM JSON."), [MouseMoveEvent, WheelEvent], [1, MetaMask]);
        await CheckEvents(logs.Second ?? throw new InvalidOperationException("Expected second DOM JSON."), [MouseMoveEvent, WheelEvent], [0, ControlMask]);
    }

    /// <summary>Creates a backend whose real document has completed loading.</summary>
    /// <returns>The loaded backend.</returns>
    private static IBrowserBackend CreateLoadedBackend()
    {
        var enginePath = Environment.GetEnvironmentVariable("RPF_SERVO_ENGINE_PATH");
        if (string.IsNullOrWhiteSpace(enginePath))
        {
            throw new InvalidOperationException("Set RPF_SERVO_ENGINE_PATH to the real Servo engine library.");
        }

        var backend = new ServoBrowserBackendFactory(enginePath).CreateBackend();
        try
        {
            backend.Resize(new(ViewportWidth, ViewportHeight), 1);
            var loaded = false;
            backend.LoadCompleted += (_, _) => loaded = true;
            backend.NavigateToString(Fixture);
            var started = Stopwatch.GetTimestamp();
            while (!loaded && Stopwatch.GetElapsedTime(started) < TransitionTimeout)
            {
                backend.Pump();
                Thread.Sleep(PumpIntervalMilliseconds);
            }

            if (!loaded)
            {
                throw new TimeoutException("The backend fixture did not finish loading.");
            }

            backend.SetFocus(true);
            WaitForBackend(backend, "window.ready===true");
            return backend;
        }
        catch
        {
            backend.Dispose();
            throw;
        }
    }

    /// <summary>Pumps a loaded backend until its DOM condition holds.</summary>
    /// <param name="backend">The actual browser backend.</param>
    /// <param name="predicate">The DOM condition.</param>
    private static void WaitForBackend(IBrowserBackend backend, string predicate)
    {
        var started = Stopwatch.GetTimestamp();
        while (Stopwatch.GetElapsedTime(started) < TransitionTimeout)
        {
            backend.Pump();
            if (backend.InvokeScript("condition", [predicate]) is true)
            {
                return;
            }

            Thread.Sleep(PumpIntervalMilliseconds);
        }

        throw new TimeoutException($"The backend DOM condition was not observed: {predicate}");
    }

    /// <summary>Compares the full trusted DOM sequence with its expected modifier masks.</summary>
    /// <param name="json">The actual DOM log.</param>
    /// <param name="types">The expected event sequence.</param>
    /// <param name="masks">The expected snapshot sequence.</param>
    /// <returns>The assertions.</returns>
    private static async Task CheckEvents(string json, string[] types, int[] masks)
    {
        using var document = System.Text.Json.JsonDocument.Parse(json);
        var events = document.RootElement;
        await Assert.That(events.GetArrayLength()).IsEqualTo(types.Length).Because(json);
        for (var index = 0; index < types.Length; index++)
        {
            await Assert.That(events[index].GetProperty("type").GetString()).IsEqualTo(types[index]).Because(json);
            await Assert.That(events[index].GetProperty("mask").GetInt32()).IsEqualTo(masks[index]).Because(json);
            await Assert.That(events[index].GetProperty("trusted").GetBoolean()).IsTrue().Because(json);
        }
    }

    /// <summary>Creates an isolated editable document on the shared engine owner thread.</summary>
    /// <param name="operation">The input scenario.</param>
    /// <returns>The actual DOM snapshot.</returns>
    private static string Observe(Action<ServoBrowserSession> operation)
    {
        var enginePath = Environment.GetEnvironmentVariable("RPF_SERVO_ENGINE_PATH");
        if (string.IsNullOrWhiteSpace(enginePath))
        {
            throw new InvalidOperationException("Set RPF_SERVO_ENGINE_PATH to the real Servo engine library.");
        }

        var fixturePath = Path.Combine(Path.GetTempPath(), $"rpf-servo-modifiers-{Guid.NewGuid():N}.html");
        try
        {
            File.WriteAllText(fixturePath, Fixture);
            using var session = new ServoBrowserSession(enginePath, ViewportWidth, ViewportHeight);
            WaitForNativeLoad(session, new("about:blank"), null);
            LoadAndWait(session, new(fixturePath));
            WaitFor(session, "window.ready===true");
            session.SetFocused(true);

            operation(session);
            return session.EvaluateJavaScript("JSON.stringify(seen)", ScriptTimeout).Text ?? throw new InvalidOperationException("The fixture must return JSON.");
        }
        finally
        {
            File.Delete(fixturePath);
        }
    }

    /// <summary>Waits for a new native load before evaluating replacement document scripts.</summary>
    /// <param name="session">The owner-thread session.</param>
    /// <param name="uri">The requested fixture URI.</param>
    private static void LoadAndWait(ServoBrowserSession session, Uri uri)
    {
        var observer = new LoadObserver();
        using var subscription = session.NativeLoadStatuses.Subscribe(observer);
        session.Load(uri);
        WaitForNativeLoad(session, uri, observer);
    }

    /// <summary>Pumps native progress without evaluating a document that is not ready.</summary>
    /// <param name="session">The owner-thread session.</param>
    /// <param name="uri">The expected committed URI.</param>
    /// <param name="observer">The new load transition, or null for startup.</param>
    private static void WaitForNativeLoad(ServoBrowserSession session, Uri uri, LoadObserver? observer)
    {
        var started = Stopwatch.GetTimestamp();
        while (Stopwatch.GetElapsedTime(started) < TransitionTimeout)
        {
            session.Pump();
            if (session.NativeLoadStatus == CompletedLoadStatus && session.CurrentUri == uri && (observer?.Completed ?? true))
            {
                return;
            }

            Thread.Sleep(PumpIntervalMilliseconds);
        }

        throw new TimeoutException($"The real Servo document did not finish loading: {uri}");
    }

    /// <summary>Pumps the real engine until a DOM condition is observed or its deadline expires.</summary>
    /// <param name="session">The owner-thread session.</param>
    /// <param name="predicate">The actual DOM condition.</param>
    private static void WaitFor(ServoBrowserSession session, string predicate)
    {
        var started = Stopwatch.GetTimestamp();
        while (Stopwatch.GetElapsedTime(started) < TransitionTimeout)
        {
            session.Pump();
            var result = session.EvaluateJavaScript(predicate, ScriptTimeout);
            if (result.Kind == ServoScriptValueKind.Boolean && result.Boolean)
            {
                return;
            }

            Thread.Sleep(PumpIntervalMilliseconds);
        }

        throw new TimeoutException($"The real Servo pointer condition was not observed: {predicate}");
    }

    /// <summary>Distinguishes a replacement load from the previous completed document.</summary>
    private sealed class LoadObserver : IObserver<int>
    {
        /// <summary>Whether the replacement load has started.</summary>
        private bool _started;

        /// <summary>Gets whether that load completed.</summary>
        public bool Completed { get; private set; }

        /// <inheritdoc/>
        public void OnNext(int value)
        {
            _started |= value is 0 or 1;
            Completed |= _started && value == CompletedLoadStatus;
        }

        /// <inheritdoc/>
        public void OnError(Exception error) => System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(error).Throw();

        /// <inheritdoc/>
        public void OnCompleted()
        {
        }
    }
}

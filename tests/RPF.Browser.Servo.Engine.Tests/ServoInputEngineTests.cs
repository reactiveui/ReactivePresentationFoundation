// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Browser.Servo.Engine.Tests;

/// <summary>Verifies actual DOM input delivery and isolation between real Servo views.</summary>
[NotInParallel]
public sealed class ServoInputEngineTests
{
    /// <summary>The viewport width containing the input.</summary>
    private const int ViewportWidth = 256;

    /// <summary>The viewport height containing the input.</summary>
    private const int ViewportHeight = 128;

    /// <summary>The pointer offset inside the input element.</summary>
    private const int InputCoordinate = 20;

    /// <summary>The horizontal wheel line delta.</summary>
    private const int WheelDeltaX = 2;

    /// <summary>The vertical wheel line delta.</summary>
    private const int WheelDeltaY = 3;

    /// <summary>The native completed-load status.</summary>
    private const int CompletedLoadStatus = 2;

    /// <summary>The delay between native input progress calls.</summary>
    private const int PumpIntervalMilliseconds = 10;

    /// <summary>The physical and logical left-arrow identity.</summary>
    private const string ArrowKey = "ArrowLeft";

    /// <summary>The input fixture records browser-generated events and editable state.</summary>
    private const string InputFixture = """
        <!doctype html><html><head><meta charset="utf-8"><style>
        html,body{margin:0;width:100%;height:100%}input{position:absolute;left:8px;top:8px;width:200px;height:40px}
        </style></head><body><input id="editor"><script>
        window.seen={};
        for(const type of ['mousemove','mousedown','mouseup','click','mouseout','wheel','keydown','keyup','input','compositionstart','compositionupdate','compositionend']) {
          document.addEventListener(type,e=>{
            const item=seen[type]||(seen[type]={count:0}); item.count++;
            item.x=e.clientX; item.y=e.clientY; item.button=e.button;
            item.dx=e.deltaX; item.dy=e.deltaY; item.mode=e.deltaMode;
            item.key=e.key; item.code=e.code; item.shift=e.shiftKey;
            item.control=e.ctrlKey; item.data=e.data;
            if(type==='wheel') e.preventDefault();
          },{passive:false});
        }
        window.inputReady=true;
        function inputState(){return JSON.stringify({seen,value:editor.value,focused:document.hasFocus(),active:document.activeElement.id})}
        function inputFocused(){return document.activeElement===editor}
        function typedText(){return editor.value}
        function typingFinished(){return !!(seen.keyup&&seen.input)}
        </script></body></html>
        """;

    /// <summary>The primitive predicate checks every forwarded input family against real DOM events.</summary>
    private const string InputDelivered = """
        (()=>{const s=seen;return !!(
          s.mousemove&&s.mousemove.x===20&&s.mousemove.y===20&&
          s.mousedown&&s.mousedown.button===0&&s.mouseup&&s.mouseup.button===0&&
          s.click&&s.click.count===1&&s.mouseout&&s.mouseout.count>0&&
          s.wheel&&s.wheel.dx===2&&s.wheel.dy===3&&s.wheel.mode===1&&
          s.keydown&&s.keydown.key==='ArrowLeft'&&s.keydown.code==='ArrowLeft'&&s.keydown.shift&&s.keydown.control&&
          s.keyup&&s.keyup.key==='ArrowLeft'&&
          s.compositionstart&&s.compositionupdate&&s.compositionupdate.data==='λ'&&
          s.compositionend&&s.compositionend.data==='λ'&&editor.value==='λ');})()
        """;

    /// <summary>The bounded page and input transition deadline.</summary>
    private static readonly TimeSpan TransitionTimeout = TimeSpan.FromSeconds(30);

    /// <summary>The bounded primitive script evaluation deadline.</summary>
    private static readonly TimeSpan ScriptTimeout = TimeSpan.FromSeconds(5);

    /// <summary>Checks input payloads, text insertion, focus, and independent state in both views.</summary>
    /// <returns>The asynchronous result assertions.</returns>
    [Test]
    public async Task InputEventsReachOnlyTheirTargetView()
    {
        var result = await ServoEngineThread.InvokeAsync(ReadInputIsolation);
        await AssertInputState(result.FirstState);
        await Assert.That(result.FirstDelivered).IsTrue().Because(result.FirstState ?? string.Empty);
        await Assert.That(result.SecondUntouched).IsTrue();
        await Assert.That(result.FirstFocused).IsTrue();
        await Assert.That(result.FirstBlurred).IsTrue();
        await AssertInputState(result.SecondState);
        await Assert.That(result.SecondDelivered).IsTrue().Because(result.SecondState ?? string.Empty);
        await Assert.That(result.FirstUnchanged).IsTrue();
    }

    /// <summary>Verifies a frontend printable key and text notification insert one character.</summary>
    /// <returns>The asynchronous typed-text assertions.</returns>
    [Test]
    public async Task PrintableKeyAndTextInsertExactlyOnce()
    {
        var result = await ServoEngineThread.InvokeAsync(ReadProviderText);
        await Assert.That(result.KeyDown).IsTrue();
        await Assert.That(result.KeyUp).IsTrue();
        await Assert.That(result.Text).IsTrue();
        await Assert.That(result.Value).IsEqualTo("a").Because(result.State ?? string.Empty);
    }

    /// <summary>Checks each delivered input payload with the full DOM snapshot on failure.</summary>
    /// <param name="state">The captured browser JSON.</param>
    /// <returns>The asynchronous payload assertions.</returns>
    private static async Task AssertInputState(string? state)
    {
        await Assert.That(state).IsNotNull();
        state ??= string.Empty;
        using var document = System.Text.Json.JsonDocument.Parse(state);
        var root = document.RootElement;
        var seen = root.GetProperty("seen");
        foreach (var type in new[] { "mousemove", "mousedown", "mouseup", "click", "mouseout", "wheel", "keydown", "keyup", "compositionstart", "compositionupdate", "compositionend" })
        {
            await Assert.That(seen.TryGetProperty(type, out _)).IsTrue().Because($"Missing {type}: {state}");
        }

        var move = seen.GetProperty("mousemove");
        var wheel = seen.GetProperty("wheel");
        var keyDown = seen.GetProperty("keydown");
        await Assert.That(move.GetProperty("x").GetDouble()).IsEqualTo(InputCoordinate).Because(state);
        await Assert.That(move.GetProperty("y").GetDouble()).IsEqualTo(InputCoordinate).Because(state);
        await Assert.That(seen.GetProperty("mousedown").GetProperty("button").GetInt32()).IsEqualTo(0).Because(state);
        await Assert.That(seen.GetProperty("mouseup").GetProperty("button").GetInt32()).IsEqualTo(0).Because(state);
        await Assert.That(seen.GetProperty("click").GetProperty("count").GetInt32()).IsEqualTo(1).Because(state);
        await Assert.That(seen.GetProperty("mouseout").GetProperty("count").GetInt32()).IsGreaterThan(0).Because(state);
        await Assert.That(wheel.GetProperty("dx").GetDouble()).IsEqualTo(WheelDeltaX).Because(state);
        await Assert.That(wheel.GetProperty("dy").GetDouble()).IsEqualTo(WheelDeltaY).Because(state);
        await Assert.That(wheel.GetProperty("mode").GetInt32()).IsEqualTo(1).Because(state);
        await Assert.That(keyDown.GetProperty("key").GetString()).IsEqualTo(ArrowKey).Because(state);
        await Assert.That(keyDown.GetProperty("code").GetString()).IsEqualTo(ArrowKey).Because(state);
        await Assert.That(keyDown.GetProperty("shift").GetBoolean()).IsTrue().Because(state);
        await Assert.That(keyDown.GetProperty("control").GetBoolean()).IsTrue().Because(state);
        await Assert.That(seen.GetProperty("keyup").GetProperty("key").GetString()).IsEqualTo(ArrowKey).Because(state);
        await Assert.That(seen.GetProperty("compositionupdate").GetProperty("data").GetString()).IsEqualTo("λ").Because(state);
        await Assert.That(seen.GetProperty("compositionend").GetProperty("data").GetString()).IsEqualTo("λ").Because(state);
        await Assert.That(root.GetProperty("value").GetString()).IsEqualTo("λ").Because(state);
    }

    /// <summary>Forwards the presentation key and text sequence to a real provider view.</summary>
    /// <returns>The provider acceptance and observed DOM text.</returns>
    private static (bool KeyDown, bool KeyUp, bool Text, string? Value, string? State) ReadProviderText()
    {
        var enginePath = Environment.GetEnvironmentVariable("RPF_SERVO_ENGINE_PATH");
        if (string.IsNullOrWhiteSpace(enginePath))
        {
            throw new InvalidOperationException("Set RPF_SERVO_ENGINE_PATH to the real Servo engine library.");
        }

        using var backend = new ServoBrowserBackendFactory(enginePath).CreateBackend();
        backend.Resize(new(ViewportWidth, ViewportHeight), 1);
        var loaded = false;
        backend.LoadCompleted += (_, _) => loaded = true;
        backend.NavigateToString(InputFixture);
        var started = Stopwatch.GetTimestamp();
        while (!loaded)
        {
            if (Stopwatch.GetElapsedTime(started) > TransitionTimeout)
            {
                throw new TimeoutException("The real provider input fixture must finish loading.");
            }

            backend.Pump();
            Thread.Sleep(PumpIntervalMilliseconds);
        }

        backend.SetFocus(true);
        backend.SendPointer(new(RPF.Presentation.BrowserPointerAction.Moved, new(InputCoordinate, InputCoordinate), 0));
        backend.SendPointer(new(RPF.Presentation.BrowserPointerAction.Pressed, new(InputCoordinate, InputCoordinate), 0));
        backend.SendPointer(new(RPF.Presentation.BrowserPointerAction.Released, new(InputCoordinate, InputCoordinate), 0));
        started = Stopwatch.GetTimestamp();
        while (backend.InvokeScript("inputFocused", []) is not true)
        {
            if (Stopwatch.GetElapsedTime(started) > TransitionTimeout)
            {
                throw new TimeoutException("The provider pointer click must focus the real input element.");
            }

            backend.Pump();
            Thread.Sleep(PumpIntervalMilliseconds);
        }

        var keyDown = backend.SendKey(new(System.Windows.Input.Key.A, System.Windows.Input.ModifierKeys.None, true, false));
        var text = backend.SendText("a");
        var keyUp = backend.SendKey(new(System.Windows.Input.Key.A, System.Windows.Input.ModifierKeys.None, false, false));
        started = Stopwatch.GetTimestamp();
        while (backend.InvokeScript("typingFinished", []) is not true)
        {
            if (Stopwatch.GetElapsedTime(started) > TransitionTimeout)
            {
                throw new TimeoutException("The provider must deliver ordinary input and the corresponding key release.");
            }

            backend.Pump();
            Thread.Sleep(PumpIntervalMilliseconds);
        }

        backend.Pump();
        return (keyDown, keyUp, text, backend.InvokeScript("typedText", []) as string, backend.InvokeScript("inputState", []) as string);
    }

    /// <summary>Creates two native sessions and captures immutable results on their owner thread.</summary>
    /// <returns>The observed DOM and focus results.</returns>
    private static InputSnapshot ReadInputIsolation()
    {
        var enginePath = Environment.GetEnvironmentVariable("RPF_SERVO_ENGINE_PATH");
        if (string.IsNullOrWhiteSpace(enginePath) || !Path.IsPathFullyQualified(enginePath))
        {
            throw new InvalidOperationException("Set RPF_SERVO_ENGINE_PATH to the absolute real Servo engine library path.");
        }

        var fixturePath = Path.Combine(Path.GetTempPath(), $"rpf-servo-input-{Guid.NewGuid():N}.html");
        try
        {
            File.WriteAllText(fixturePath, InputFixture);
            using var first = new ServoBrowserSession(enginePath, ViewportWidth, ViewportHeight);
            using var second = new ServoBrowserSession(enginePath, ViewportWidth, ViewportHeight);
            var uri = new Uri(fixturePath);
            first.Load(uri);
            second.Load(uri);
            if (!WaitFor(first, second, "window.inputReady===true", first) || !WaitFor(first, second, "window.inputReady===true", second))
            {
                throw new TimeoutException("Both real Servo input fixtures must finish loading.");
            }

            SendInput(first, second);
            var firstDelivered = WaitFor(first, second, InputDelivered, first);
            var secondUntouched = EvaluateBoolean(second, "Object.keys(seen).length===0&&editor.value===''");
            var firstFocused = EvaluateBoolean(first, "document.hasFocus()&&document.activeElement===editor");
            var firstState = first.EvaluateJavaScript("JSON.stringify(seen)+'|'+editor.value", ScriptTimeout).Text;
            var firstDiagnostics = first.EvaluateJavaScript("JSON.stringify({seen,value:editor.value,focused:document.hasFocus(),active:document.activeElement.id})", ScriptTimeout).Text;
            first.SetFocused(false);
            var firstBlurred = WaitFor(first, second, "!document.hasFocus()", first);
            SendInput(second, first);
            var secondDelivered = WaitFor(first, second, InputDelivered, second);
            var secondDiagnostics = second.EvaluateJavaScript("JSON.stringify({seen,value:editor.value,focused:document.hasFocus(),active:document.activeElement.id})", ScriptTimeout).Text;
            var firstUnchanged = first.EvaluateJavaScript("JSON.stringify(seen)+'|'+editor.value", ScriptTimeout).Text == firstState;
            return new(firstDelivered, secondUntouched, firstFocused, firstBlurred, secondDelivered, firstUnchanged, firstDiagnostics, secondDiagnostics);
        }
        finally
        {
            File.Delete(fixturePath);
        }
    }

    /// <summary>Forwards pointer, wheel, keyboard, composition and focus transitions to one view.</summary>
    /// <param name="session">The session on the current engine owner thread.</param>
    /// <param name="other">The other view that continues to receive engine pumps.</param>
    private static void SendInput(ServoBrowserSession session, ServoBrowserSession other)
    {
        session.SetFocused(true);
        session.PointerMove(InputCoordinate, InputCoordinate);
        session.PointerPress(InputCoordinate, InputCoordinate);
        session.PointerRelease(InputCoordinate, InputCoordinate);
        if (!WaitFor(session, other, "document.activeElement===editor", session))
        {
            throw new TimeoutException("The native pointer click did not focus the real input element.");
        }

        session.Wheel(InputCoordinate, InputCoordinate, WheelDeltaX, WheelDeltaY, ServoWheelDeltaMode.Line);
        session.Keyboard(true, ArrowKey, ArrowKey, ServoKeyModifiers.Shift | ServoKeyModifiers.Control, 0, false, false);
        session.Keyboard(false, ArrowKey, ArrowKey, ServoKeyModifiers.Shift | ServoKeyModifiers.Control, 0, false, false);
        session.Composition(ServoCompositionState.Start, string.Empty);
        session.Composition(ServoCompositionState.Update, "λ");
        session.Composition(ServoCompositionState.End, "λ");
        session.PointerLeave();
    }

    /// <summary>Pumps both views until the target predicate succeeds or its deadline expires.</summary>
    /// <param name="first">The first native session.</param>
    /// <param name="second">The second native session.</param>
    /// <param name="predicate">The primitive JavaScript predicate.</param>
    /// <param name="target">The view whose DOM is queried.</param>
    /// <returns>Whether the predicate succeeded before the deadline.</returns>
    private static bool WaitFor(ServoBrowserSession first, ServoBrowserSession second, string predicate, ServoBrowserSession target)
    {
        var started = Stopwatch.GetTimestamp();
        do
        {
            first.Pump();
            second.Pump();
            if (target.NativeLoadStatus == CompletedLoadStatus && EvaluateBoolean(target, predicate))
            {
                return true;
            }

            Thread.Sleep(PumpIntervalMilliseconds);
        }
        while (Stopwatch.GetElapsedTime(started) < TransitionTimeout);

        return false;
    }

    /// <summary>Reads a Boolean primitive directly from the actual browser script bridge.</summary>
    /// <param name="session">The owner-thread session.</param>
    /// <param name="script">The Boolean JavaScript expression.</param>
    /// <returns>The browser's Boolean result.</returns>
    private static bool EvaluateBoolean(ServoBrowserSession session, string script)
    {
        var value = session.EvaluateJavaScript(script, ScriptTimeout);
        return value.Kind == ServoScriptValueKind.Boolean && value.Boolean;
    }

    /// <summary>The immutable observed input isolation results.</summary>
    /// <param name="FirstDelivered">Whether the first view received all input.</param>
    /// <param name="SecondUntouched">Whether the second view remained untouched.</param>
    /// <param name="FirstFocused">Whether native focus reached the first document.</param>
    /// <param name="FirstBlurred">Whether native blur reached the first document.</param>
    /// <param name="SecondDelivered">Whether the second view independently received input.</param>
    /// <param name="FirstUnchanged">Whether later input left the first view unchanged.</param>
    /// <param name="FirstState">The first DOM event, text and focus snapshot.</param>
    /// <param name="SecondState">The second DOM event, text and focus snapshot.</param>
    private sealed record InputSnapshot(
        bool FirstDelivered,
        bool SecondUntouched,
        bool FirstFocused,
        bool FirstBlurred,
        bool SecondDelivered,
        bool FirstUnchanged,
        string? FirstState,
        string? SecondState);
}

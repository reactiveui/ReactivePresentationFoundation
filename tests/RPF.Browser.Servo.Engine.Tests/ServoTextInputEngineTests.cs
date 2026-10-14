// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Browser.Servo.Engine.Tests;

/// <summary>Verifies correlated committed text against real Servo DOM events.</summary>
[NotInParallel]
public sealed class ServoTextInputEngineTests
{
    /// <summary>The editable fixture viewport width.</summary>
    private const int ViewportWidth = 256;

    /// <summary>The editable fixture viewport height.</summary>
    private const int ViewportHeight = 128;

    /// <summary>The delay between real engine progress checks.</summary>
    private const int PumpIntervalMilliseconds = 10;

    /// <summary>The native completion notification value.</summary>
    private const int CompletedLoadStatus = 2;

    /// <summary>The repeated printable stroke identifier.</summary>
    private const ulong RepeatStroke = 2;

    /// <summary>The arrow stroke identifier.</summary>
    private const ulong ArrowStroke = 3;

    /// <summary>The deletion stroke identifier.</summary>
    private const ulong BackspaceStroke = 4;

    /// <summary>The selection shortcut stroke identifier.</summary>
    private const ulong SelectionStroke = 5;

    /// <summary>The text snapshot property.</summary>
    private const string ValueProperty = "value";

    /// <summary>The ordinary input event name.</summary>
    private const string InputEventName = "input";

    /// <summary>The physical key press event name.</summary>
    private const string KeyDownEventName = "keydown";

    /// <summary>The cancelable insertion event name.</summary>
    private const string BeforeInputEventName = "beforeinput";

    /// <summary>The arrow DOM identity.</summary>
    private const string ArrowKey = "ArrowLeft";

    /// <summary>The deletion DOM identity.</summary>
    private const string BackspaceKey = "Backspace";

    /// <summary>The editable fixture and its real keyboard and input event log.</summary>
    private const string Fixture = """
        <!doctype html><html><head><meta charset="utf-8"></head><body><input id="editor"><input id="other"><script>
        window.mode='';window.seen=[];
        for(const type of ['keydown','keypress','keyup','beforeinput','input','compositionstart','compositionupdate','compositionend']) {
          document.addEventListener(type,e=>{
            seen.push({type:e.type,key:e.key,code:e.code,data:e.data,inputType:e.inputType,composing:e.isComposing,repeat:e.repeat});
            if(e.type===mode)e.preventDefault();
          });
        }
        window.ready=true;
        </script></body></html>
        """;

    /// <summary>The bounded real engine transition deadline.</summary>
    private static readonly TimeSpan TransitionTimeout = TimeSpan.FromSeconds(30);

    /// <summary>The bounded synchronous script deadline.</summary>
    private static readonly TimeSpan ScriptTimeout = TimeSpan.FromSeconds(5);

    /// <summary>Checks one insertion per physical stroke, including text differing from the physical key.</summary>
    /// <param name="text">The layout-resolved committed text.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("a")]
    [Arguments("é")]
    [Arguments("λ🙂")]
    public async Task KeyboardAndCommittedTextInsertExactlyOnce(string text)
    {
        var state = await ServoEngineThread.InvokeAsync(() => Observe(session =>
        {
            session.KeyboardForText(true, "a", "KeyA", ServoKeyModifiers.None, 0, false, 1);
            session.CommitText(text, 1);
            session.KeyboardForText(false, "a", "KeyA", ServoKeyModifiers.None, 0, false, 1);
            WaitFor(session, "seen.some(e=>e.type==='keyup')&&seen.some(e=>e.type==='input')");
        }));
        using var document = System.Text.Json.JsonDocument.Parse(state);
        var root = document.RootElement;
        await Assert.That(root.GetProperty(ValueProperty).GetString()).IsEqualTo(text).Because(state);
        var events = root.GetProperty("seen");
        await Assert.That(CountEvents(events, InputEventName, false)).IsEqualTo(1).Because(state);
        await Assert.That(CountEvents(events, "composition", true)).IsEqualTo(0).Because(state);
        var keydown = SingleEvent(events, KeyDownEventName);
        await Assert.That(keydown.GetProperty("key").GetString()).IsEqualTo("a");
        await Assert.That(keydown.GetProperty("code").GetString()).IsEqualTo("KeyA");
        await Assert.That(keydown.GetProperty("composing").GetBoolean()).IsFalse();
        var input = SingleEvent(events, InputEventName);
        await Assert.That(input.GetProperty("inputType").GetString()).IsEqualTo("insertText");
    }

    /// <summary>Checks actual keydown, keypress and beforeinput cancellation blocks text.</summary>
    /// <param name="canceledEvent">The DOM event whose default is prevented.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(KeyDownEventName)]
    [Arguments("keypress")]
    [Arguments(BeforeInputEventName)]
    public async Task CanceledDomEventBlocksCorrelatedText(string canceledEvent)
    {
        var state = await ServoEngineThread.InvokeAsync(() => Observe(session =>
        {
            _ = session.EvaluateJavaScript($"mode='{canceledEvent}'", ScriptTimeout);
            session.KeyboardForText(true, "a", "KeyA", ServoKeyModifiers.None, 0, false, 1);
            session.CommitText("é", 1);
            session.KeyboardForText(false, "a", "KeyA", ServoKeyModifiers.None, 0, false, 1);
            WaitFor(session, "seen.some(e=>e.type==='keyup')");
        }));
        using var document = System.Text.Json.JsonDocument.Parse(state);
        await Assert.That(document.RootElement.GetProperty(ValueProperty).GetString()).IsEqualTo(string.Empty).Because(state);
        var events = document.RootElement.GetProperty("seen");
        await Assert.That(CountEvents(events, InputEventName, false)).IsEqualTo(0).Because(state);
        await Assert.That(CountEvents(events, BeforeInputEventName, false)).IsEqualTo(canceledEvent == BeforeInputEventName ? 1 : 0).Because(state);
    }

    /// <summary>Checks repeat, selection shortcuts, arrows and deletion retain their ordinary defaults.</summary>
    /// <returns>The asynchronous text assertions.</returns>
    [Test]
    public async Task RepeatsAndEditingKeysPreserveDefaults()
    {
        var state = await ServoEngineThread.InvokeAsync(static () => Observe(static session =>
        {
            session.KeyboardForText(true, "a", "KeyA", ServoKeyModifiers.None, 0, false, 1);
            session.CommitText("a", 1);
            session.KeyboardForText(true, "a", "KeyA", ServoKeyModifiers.None, 0, true, RepeatStroke);
            session.CommitText("a", RepeatStroke);
            session.KeyboardForText(false, "a", "KeyA", ServoKeyModifiers.None, 0, false, RepeatStroke);
            WaitFor(session, "editor.value==='aa'");
            session.KeyboardForText(true, ArrowKey, ArrowKey, ServoKeyModifiers.None, 0, false, ArrowStroke);
            session.KeyboardForText(false, ArrowKey, ArrowKey, ServoKeyModifiers.None, 0, false, ArrowStroke);
            session.KeyboardForText(true, BackspaceKey, BackspaceKey, ServoKeyModifiers.None, 0, false, BackspaceStroke);
            session.KeyboardForText(false, BackspaceKey, BackspaceKey, ServoKeyModifiers.None, 0, false, BackspaceStroke);
            WaitFor(session, "editor.value==='a'");
            session.KeyboardForText(true, "a", "KeyA", ServoKeyModifiers.Control, 0, false, SelectionStroke);
            session.KeyboardForText(false, "a", "KeyA", ServoKeyModifiers.Control, 0, false, SelectionStroke);
            session.CommitText("🙂");
            WaitFor(session, "editor.value==='🙂'");
        }));
        using var document = System.Text.Json.JsonDocument.Parse(state);
        await Assert.That(document.RootElement.GetProperty(ValueProperty).GetString()).IsEqualTo("🙂").Because(state);
        await Assert.That(CountRepeatedKeydowns(document.RootElement.GetProperty("seen"))).IsEqualTo(1).Because(state);
    }

    /// <summary>Checks canceled strokes do not affect a later standalone Unicode commit after focus changes.</summary>
    /// <returns>The asynchronous text assertions.</returns>
    [Test]
    public async Task FocusChangeClearsCanceledStroke()
    {
        var state = await ServoEngineThread.InvokeAsync(static () => Observe(static session =>
        {
            _ = session.EvaluateJavaScript("mode='keydown'", ScriptTimeout);
            session.KeyboardForText(true, "a", "KeyA", ServoKeyModifiers.None, 0, false, 1);
            WaitFor(session, "seen.some(e=>e.type==='keydown')");
            _ = session.EvaluateJavaScript("other.focus();editor.focus();mode='';", ScriptTimeout);
            session.CommitText("discarded", 1);
            session.CommitText("🙂");
            WaitFor(session, "editor.value==='🙂'");
        }));
        using var document = System.Text.Json.JsonDocument.Parse(state);
        await Assert.That(document.RootElement.GetProperty(ValueProperty).GetString()).IsEqualTo("🙂").Because(state);
    }

    /// <summary>Checks navigation cannot carry an old canceled stroke into the replacement document.</summary>
    /// <returns>The asynchronous text assertions.</returns>
    [Test]
    public async Task NavigationClearsCanceledStroke()
    {
        var state = await ServoEngineThread.InvokeAsync(static () => Observe(static session =>
        {
            _ = session.EvaluateJavaScript("mode='keydown'", ScriptTimeout);
            session.KeyboardForText(true, "a", "KeyA", ServoKeyModifiers.None, 0, false, 1);
            WaitFor(session, "seen.some(e=>e.type==='keydown')");
            LoadAndWait(session, session.RequestedUri ?? throw new InvalidOperationException("The fixture URI must be available."));
            WaitFor(session, "window.ready===true&&seen.length===0");
            _ = session.EvaluateJavaScript("editor.focus()", ScriptTimeout);
            session.CommitText("discarded", 1);
            session.CommitText("λ🙂");
            WaitFor(session, "editor.value==='λ🙂'");
        }));
        using var document = System.Text.Json.JsonDocument.Parse(state);
        await Assert.That(document.RootElement.GetProperty(ValueProperty).GetString()).IsEqualTo("λ🙂").Because(state);
    }

    /// <summary>Counts matching actual DOM events without allocating a secondary collection.</summary>
    /// <param name="events">The JSON event array.</param>
    /// <param name="eventType">The event name or prefix.</param>
    /// <param name="prefix">Whether to match a prefix.</param>
    /// <returns>The number of matching events.</returns>
    private static int CountEvents(JsonElement events, string eventType, bool prefix)
    {
        var count = 0;
        foreach (var item in events.EnumerateArray())
        {
            var type = item.GetProperty("type").GetString();
            if (type is not null && (prefix ? type.StartsWith(eventType, StringComparison.Ordinal) : type == eventType))
            {
                ++count;
            }
        }

        return count;
    }

    /// <summary>Counts repeated physical key presses in the actual DOM log.</summary>
    /// <param name="events">The JSON event array.</param>
    /// <returns>The repeated keydown count.</returns>
    private static int CountRepeatedKeydowns(JsonElement events)
    {
        var count = 0;
        foreach (var item in events.EnumerateArray())
        {
            if (item.GetProperty("type").GetString() == KeyDownEventName &&
                item.TryGetProperty("repeat", out var repeated) && repeated.GetBoolean())
            {
                ++count;
            }
        }

        return count;
    }

    /// <summary>Requires exactly one matching DOM event.</summary>
    /// <param name="events">The JSON event array.</param>
    /// <param name="eventType">The expected event name.</param>
    /// <returns>The matching event.</returns>
    private static JsonElement SingleEvent(JsonElement events, string eventType)
    {
        JsonElement result = default;
        var matched = false;
        foreach (var item in events.EnumerateArray())
        {
            if (item.GetProperty("type").GetString() != eventType)
            {
                continue;
            }

            if (matched)
            {
                throw new InvalidOperationException($"Expected one {eventType} event, but multiple were received.");
            }

            result = item;
            matched = true;
        }

        if (!matched)
        {
            throw new InvalidOperationException($"Expected one {eventType} event, but none were received.");
        }

        return result;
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

        var fixturePath = Path.Combine(Path.GetTempPath(), $"rpf-servo-text-{Guid.NewGuid():N}.html");
        try
        {
            File.WriteAllText(fixturePath, Fixture);
            using var session = new ServoBrowserSession(enginePath, ViewportWidth, ViewportHeight);
            WaitForNativeLoad(session, new("about:blank"), null);
            LoadAndWait(session, new(fixturePath));
            WaitFor(session, "window.ready===true");
            session.SetFocused(true);
            _ = session.EvaluateJavaScript("editor.focus()", ScriptTimeout);
            WaitFor(session, "document.activeElement===editor");
            operation(session);
            return session.EvaluateJavaScript("JSON.stringify({value:editor.value,seen})", ScriptTimeout).Text ?? throw new InvalidOperationException("The fixture must return JSON.");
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

        throw new TimeoutException($"The real Servo text condition was not observed: {predicate}");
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

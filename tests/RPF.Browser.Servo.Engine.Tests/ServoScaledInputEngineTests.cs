// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Presentation;

namespace RPF.Browser.Servo.Engine.Tests;

/// <summary>Verifies logical browser input against native device-scaled hit testing.</summary>
[NotInParallel]
public sealed partial class ServoScaledInputEngineTests
{
    /// <summary>The logical viewport dimension.</summary>
    private const int ViewSize = 128;

    /// <summary>The logical position at the center of the CSS target.</summary>
    private const int PointerPosition = 60;

    /// <summary>One wheel detent in presentation units.</summary>
    private const int WheelDetent = 120;

    /// <summary>The expected upward wheel movement in DOM line units.</summary>
    private const double ExpectedLineDelta = -3;

    /// <summary>The bounded native transition duration.</summary>
    private const int TimeoutSeconds = 30;

    /// <summary>The function returning an observed numeric payload field.</summary>
    private const string PayloadFunction = "payload";

    /// <summary>The page records actual DOM coordinates without modifying input state.</summary>
    private const string Fixture = """
        <!doctype html><html><body style="margin:0"><button id="target"
        style="position:absolute;left:40px;top:40px;width:40px;height:40px">Button</button><script>
        window.moves=0;window.clicks=0;window.wheels=0;
        const targetElement=document.getElementById('target');
        targetElement.addEventListener('mousemove',()=>moves++);
        targetElement.addEventListener('mousedown',e=>{window.downX=e.clientX;window.downY=e.clientY});
        targetElement.addEventListener('click',()=>clicks++);
        targetElement.addEventListener('wheel',e=>{wheels++;window.wheelX=e.clientX;window.wheelY=e.clientY;
          window.delta=e.deltaY;window.mode=e.deltaMode;e.preventDefault()},{passive:false});
        function hovered(){return moves>0&&targetElement.matches(':hover')}
        function clicked(){return clicks===1}
        function wheelObserved(){return wheels===1}
        function payload(name){return name==='dpr'?devicePixelRatio:window[name]}
        function diagnostic(){const r=targetElement.getBoundingClientRect();return JSON.stringify({dpr:devicePixelRatio,
          viewport:innerWidth,bounds:[r.x,r.y,r.width,r.height],hit:document.elementFromPoint(60,60)?.id,
          moves,clicks,wheels,downX:window.downX,downY:window.downY,wheelX:window.wheelX,wheelY:window.wheelY,
          readyState:document.readyState,focused:document.hasFocus(),active:document.activeElement?.id,
          hovered:targetElement.matches(':hover'),cssCursor:getComputedStyle(targetElement).cursor,domTime:performance.now()})}
        </script></body></html>
        """;

    /// <summary>Pointer and wheel coordinates remain logical at both device scales.</summary>
    /// <param name="scale">The device pixels per logical pixel.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(1)]
    [Arguments(2)]
    public async Task LogicalInputHitsCssTargetAtDeviceScale(int scale)
    {
        var result = await ServoEngineThread.InvokeAsync(() => ReadScaledInput(scale));
        var expected = new Point(PointerPosition, PointerPosition);
        await Assert.That(result.Pointer).IsEqualTo(expected);
        await Assert.That(result.Wheel).IsEqualTo(expected);
        await Assert.That(result.Delta).IsEqualTo(ExpectedLineDelta);
        await Assert.That(result.Mode).IsEqualTo((double)ServoWheelDeltaMode.Line);
        await Assert.That(result.Dpr).IsEqualTo((double)scale);
        await Assert.That(result.Handled).IsTrue();
    }

    /// <summary>Delivers logical input and captures its actual native DOM payload.</summary>
    /// <param name="scale">The device scale.</param>
    /// <returns>The observed CSS coordinates, wheel units, and pixel ratio.</returns>
    private static (Point Pointer, Point Wheel, double Delta, double Mode, double Dpr, bool Handled) ReadScaledInput(int scale)
    {
        using var backend = CreateBackend();
        using var trace = new ScaledInputTrace(backend, scale);
        backend.Resize(new(ViewSize, ViewSize), scale);
        trace.Capture("resize-returned");
        var loaded = false;
        backend.LoadCompleted += (_, _) => loaded = true;
        backend.NavigateToString(Fixture);
        trace.Capture("navigate-returned");
        PumpUntil(backend, () => loaded, trace, "load-completed");
        trace.Capture("before-focus");
        backend.SetFocus(true);
        trace.Capture("focus-returned");
        var position = new Point(PointerPosition, PointerPosition);
        trace.Capture("before-initial-move");
        backend.SendPointer(new(BrowserPointerAction.Moved, position, default));
        trace.Capture("initial-move-returned");
        PumpUntil(backend, () => backend.InvokeScript("hovered", []) is true, trace, "initial-hover");
        backend.SendPointer(new(BrowserPointerAction.Pressed, position, default));
        backend.SendPointer(new(BrowserPointerAction.Released, position, default));
        PumpUntil(backend, () => backend.InvokeScript("clicked", []) is true, trace, "click");
        var handled = backend.SendWheel(new(position, WheelDetent, false, default));
        PumpUntil(backend, () => backend.InvokeScript("wheelObserved", []) is true, trace, "wheel");
        return (
            new(ReadNumber(backend, "downX"), ReadNumber(backend, "downY")),
            new(ReadNumber(backend, "wheelX"), ReadNumber(backend, "wheelY")),
            ReadNumber(backend, "delta"),
            ReadNumber(backend, "mode"),
            ReadNumber(backend, "dpr"),
            handled);
    }

    /// <summary>Reads one observed numeric DOM field.</summary>
    /// <param name="backend">The real provider.</param>
    /// <param name="name">The captured field name.</param>
    /// <returns>The native JavaScript number.</returns>
    private static double ReadNumber(IBrowserBackend backend, string name) =>
        backend.InvokeScript(PayloadFunction, [name]) is double value ? value : throw new InvalidDataException("The real DOM payload was not numeric.");

    /// <summary>Creates the actual externally deployed engine provider.</summary>
    /// <returns>The owned provider.</returns>
    private static IBrowserBackend CreateBackend()
    {
        var engine = Environment.GetEnvironmentVariable("RPF_SERVO_ENGINE_PATH");
        if (string.IsNullOrWhiteSpace(engine))
        {
            throw new InvalidOperationException("Set RPF_SERVO_ENGINE_PATH to the real Servo engine library.");
        }

        return new ServoBrowserBackendFactory(engine).CreateBackend();
    }

    /// <summary>Pumps until a genuine DOM event arrives or reports read-only diagnostics.</summary>
    /// <param name="backend">The actual provider.</param>
    /// <param name="predicate">The observed transition predicate.</param>
    /// <param name="trace">The passive bounded recorder.</param>
    /// <param name="phase">The original transition being awaited.</param>
    private static void PumpUntil(IBrowserBackend backend, Func<bool> predicate, ScaledInputTrace trace, string phase)
    {
        var started = Stopwatch.GetTimestamp();
        trace.BeginWait(phase);
        while (!predicate())
        {
            if (Stopwatch.GetElapsedTime(started) > TimeSpan.FromSeconds(TimeoutSeconds))
            {
                throw trace.CreateTimeout(started);
            }

            trace.BeforePump();
            backend.Pump();
            trace.AfterPump();
            _ = Thread.Yield();
        }

        trace.Capture("predicate-satisfied");
    }
}

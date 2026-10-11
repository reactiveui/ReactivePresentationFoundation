// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Browser.Servo.Engine.Tests;

/// <summary>Verifies canceled gestures clear both pressed and subsequently hovered frames.</summary>
[NotInParallel]
public sealed class ServoFrameCancellationEngineTests
{
    /// <summary>The viewport width covering both independent browsing contexts.</summary>
    private const int ViewWidth = 280;

    /// <summary>The fixture viewport height.</summary>
    private const int ViewHeight = 128;

    /// <summary>A coordinate inside the pressed frame.</summary>
    private const int PressPosition = 20;

    /// <summary>A coordinate inside the subsequently hovered frame.</summary>
    private const int HoverPosition = 160;

    /// <summary>The bounded native polling interval.</summary>
    private const int PumpInterval = 10;

    /// <summary>Two real srcdoc frames exposing only event counters and read-only predicates.</summary>
    private const string Fixture = """
        <!doctype html><body style="margin:0">
        <iframe id="a" style="position:absolute;left:0;top:0;width:128px;height:128px;border:0" srcdoc="
          <body style='margin:0'><button id='target' style='width:100px;height:100px'>A</button><script>
          window.downs=0;window.cancels=0;window.leaves=0;window.moves=0;window.clicks=0;
          target.onmousedown=()=>downs++;target.onpointercancel=()=>cancels++;
          target.onmouseleave=()=>leaves++;target.onmousemove=()=>moves++;target.onclick=()=>clicks++;
          </script>"></iframe>
        <iframe id="b" style="position:absolute;left:140px;top:0;width:128px;height:128px;border:0" srcdoc="
          <body style='margin:0'><button id='target' style='width:100px;height:100px'>B</button><script>
          window.downs=0;window.cancels=0;window.leaves=0;window.moves=0;window.clicks=0;
          target.onmousedown=()=>downs++;target.onpointercancel=()=>cancels++;
          target.onmouseleave=()=>leaves++;target.onmousemove=()=>moves++;target.onclick=()=>clicks++;
          </script>"></iframe>
        <script>
          function ready(){return [a,b].every(f=>f.contentWindow.moves===0&&f.contentDocument.readyState==='complete')}
          function pressed(){return a.contentWindow.downs===1}
          function hovered(){return b.contentWindow.moves>0&&b.contentDocument.getElementById('target').matches(':hover')}
          function canceled(){return a.contentWindow.cancels===1&&b.contentWindow.leaves===1}
          function inactive(){return !a.contentDocument.getElementById('target').matches(':active')}
          function unhovered(){return !b.contentDocument.getElementById('target').matches(':hover')}
          function clickCount(){return a.contentWindow.clicks+b.contentWindow.clicks}
          function diagnostic(){return JSON.stringify([a,b].map(f=>({downs:f.contentWindow.downs,
            cancels:f.contentWindow.cancels,leaves:f.contentWindow.leaves,moves:f.contentWindow.moves})))}
        </script>
        """;

    /// <summary>The maximum duration of one native transition.</summary>
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(30);

    /// <summary>Cancellation reaches the pressed frame and clears the other hovered frame.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CancellationClearsPreviouslyHoveredFrame()
    {
        var result = await ServoEngineThread.InvokeAsync(ReadCancellation);
        await Assert.That(result.Inactive).IsTrue();
        await Assert.That(result.Unhovered).IsTrue();
        await Assert.That(result.Clicks).IsEqualTo(0);
    }

    /// <summary>Delivers a genuine gesture across two native browsing contexts.</summary>
    /// <returns>The resulting DOM styling and click counts.</returns>
    private static (bool Inactive, bool Unhovered, int Clicks) ReadCancellation()
    {
        var engine = Environment.GetEnvironmentVariable("RPF_SERVO_ENGINE_PATH");
        if (string.IsNullOrWhiteSpace(engine))
        {
            throw new InvalidOperationException("Set RPF_SERVO_ENGINE_PATH to the real Servo engine library.");
        }

        using var backend = new ServoBrowserBackendFactory(engine).CreateBackend();
        backend.Resize(new(ViewWidth, ViewHeight), 1);
        var loaded = false;
        backend.LoadCompleted += (_, _) => loaded = true;
        backend.NavigateToString(Fixture);
        WaitFor(backend, () => loaded);
        WaitFor(backend, () => backend.InvokeScript("ready", []) is true);
        backend.SetFocus(true);
        backend.SendPointer(new(RPF.Presentation.BrowserPointerAction.Moved, new(PressPosition, PressPosition), 0));
        backend.SendPointer(new(RPF.Presentation.BrowserPointerAction.Pressed, new(PressPosition, PressPosition), 0));
        WaitFor(backend, () => backend.InvokeScript("pressed", []) is true);
        backend.SendPointer(new(RPF.Presentation.BrowserPointerAction.Moved, new(HoverPosition, PressPosition), 0));
        WaitFor(backend, () => backend.InvokeScript("hovered", []) is true);
        backend.SendPointer(new(RPF.Presentation.BrowserPointerAction.Canceled, new(), 0));
        WaitFor(backend, () => backend.InvokeScript("canceled", []) is true);
        return (
            backend.InvokeScript("inactive", []) is true,
            backend.InvokeScript("unhovered", []) is true,
            Convert.ToInt32(backend.InvokeScript("clickCount", []), System.Globalization.CultureInfo.InvariantCulture));
    }

    /// <summary>Pumps until an actual native transition completes.</summary>
    /// <param name="backend">The real native provider.</param>
    /// <param name="predicate">The read-only completion predicate.</param>
    private static void WaitFor(IBrowserBackend backend, Func<bool> predicate)
    {
        var started = Stopwatch.GetTimestamp();
        do
        {
            backend.Pump();
            if (predicate())
            {
                return;
            }

            Thread.Sleep(PumpInterval);
        }
        while (Stopwatch.GetElapsedTime(started) < Timeout);

        throw new TimeoutException($"Native frame cancellation did not complete: {backend.InvokeScript("diagnostic", [])}");
    }
}

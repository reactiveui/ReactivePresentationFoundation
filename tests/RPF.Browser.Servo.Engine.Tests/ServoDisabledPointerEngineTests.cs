// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Browser.Servo.Engine.Tests;

/// <summary>Verifies cancellation clears genuine disabled HTML activation without synthetic events.</summary>
[NotInParallel]
public sealed class ServoDisabledPointerEngineTests
{
    /// <summary>The width containing both DOM controls.</summary>
    private const int ViewWidth = 200;

    /// <summary>The fixture viewport height.</summary>
    private const int ViewHeight = 100;

    /// <summary>The coordinate inside the disabled DOM control.</summary>
    private const int DisabledPosition = 20;

    /// <summary>The horizontal coordinate inside the enabled DOM control.</summary>
    private const int EnabledPosition = 120;

    /// <summary>The delay between actual engine progress checks.</summary>
    private const int PumpIntervalMilliseconds = 10;

    /// <summary>The read-only script function.</summary>
    private const string EvaluateFunction = "eval";

    /// <summary>The page records genuine events and exposes read-only predicates.</summary>
    private const string Fixture = """
        <!doctype html><html><body style="margin:0">
        <button id="disabledControl" disabled style="position:absolute;left:0;top:0;width:80px;height:80px">Disabled</button>
        <button id="enabledControl" style="position:absolute;left:90px;top:0;width:80px;height:80px">Enabled</button>
        <script>
        globalThis.disabledEvents=0;globalThis.enabledClicks=0;
        for(const type of ['mousedown','mouseup','click','pointercancel']) {
          disabledControl.addEventListener(type,()=>disabledEvents++);
        }
        enabledControl.addEventListener('click',()=>enabledClicks++);
        </script></body></html>
        """;

    /// <summary>The native load and input transition deadline.</summary>
    private static readonly TimeSpan TransitionTimeout = TimeSpan.FromSeconds(30);

    /// <summary>Canceling a disabled press clears its active state and permits the next enabled gesture.</summary>
    /// <returns>The genuine DOM assertions.</returns>
    [Test]
    public async Task DisabledPressCancellationClearsActivationWithoutEvents()
    {
        var snapshot = await ServoEngineThread.InvokeAsync(ReadCancellation);
        await Assert.That(snapshot.Inactive).IsTrue();
        await Assert.That(snapshot.DisabledEvents).IsEqualTo(0);
        await Assert.That(snapshot.EnabledClicks).IsEqualTo(1);
    }

    /// <summary>Delivers native provider input and observes actual DOM activation.</summary>
    /// <returns>The final activation and event counts.</returns>
    private static (bool Inactive, int DisabledEvents, int EnabledClicks) ReadCancellation()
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
        backend.SendPointer(new(RPF.Presentation.BrowserPointerAction.Moved, new(DisabledPosition, DisabledPosition), 0));
        WaitFor(backend, () => backend.InvokeScript(EvaluateFunction, ["disabledControl.matches(':hover')"]) is true);
        backend.SendPointer(new(RPF.Presentation.BrowserPointerAction.Pressed, new(DisabledPosition, DisabledPosition), 0));
        WaitFor(backend, () => backend.InvokeScript(EvaluateFunction, ["disabledControl.matches(':active')"]) is true);
        backend.SendPointer(new(RPF.Presentation.BrowserPointerAction.Canceled, new(), 0));
        backend.SendPointer(new(RPF.Presentation.BrowserPointerAction.Moved, new(EnabledPosition, DisabledPosition), 0));
        WaitFor(backend, () => backend.InvokeScript(EvaluateFunction, ["enabledControl.matches(':hover')"]) is true);
        var inactive = backend.InvokeScript(EvaluateFunction, ["!disabledControl.matches(':active')"]) is true;
        backend.SendPointer(new(RPF.Presentation.BrowserPointerAction.Canceled, new(), 0));
        backend.SendPointer(new(RPF.Presentation.BrowserPointerAction.Pressed, new(EnabledPosition, DisabledPosition), 0));
        backend.SendPointer(new(RPF.Presentation.BrowserPointerAction.Released, new(EnabledPosition, DisabledPosition), 0));
        WaitFor(backend, () => backend.InvokeScript(EvaluateFunction, ["enabledClicks===1"]) is true);
        var disabledEvents = Convert.ToInt32(backend.InvokeScript(EvaluateFunction, ["disabledEvents"]), System.Globalization.CultureInfo.InvariantCulture);
        var enabledClicks = Convert.ToInt32(backend.InvokeScript(EvaluateFunction, ["enabledClicks"]), System.Globalization.CultureInfo.InvariantCulture);
        return (inactive, disabledEvents, enabledClicks);
    }

    /// <summary>Pumps the engine until a read-only condition or its deadline.</summary>
    /// <param name="backend">The actual native provider.</param>
    /// <param name="condition">The read-only completion predicate.</param>
    private static void WaitFor(IBrowserBackend backend, Func<bool> condition)
    {
        var started = Stopwatch.GetTimestamp();
        do
        {
            backend.Pump();
            if (condition())
            {
                return;
            }

            Thread.Sleep(PumpIntervalMilliseconds);
        }
        while (Stopwatch.GetElapsedTime(started) < TransitionTimeout);

        throw new TimeoutException("The real disabled DOM input transition did not finish.");
    }
}

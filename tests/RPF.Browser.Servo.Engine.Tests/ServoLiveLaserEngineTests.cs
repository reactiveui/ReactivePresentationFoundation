// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Browser.Servo.Engine.Tests;

/// <summary>Exercises the live Laser showcase through Servo's native pointer input.</summary>
[NotInParallel]
public sealed class ServoLiveLaserEngineTests
{
    /// <summary>The dimensions of the native test viewport.</summary>
    private const int ViewportSize = 512;

    /// <summary>The native load status for a completed navigation.</summary>
    private const int LoadComplete = 2;

    /// <summary>The delay between native engine pumps.</summary>
    private const int PumpIntervalMilliseconds = 10;

    /// <summary>The drag starts near the center of the canvas.</summary>
    private const int DragStart = ViewportSize / 2;

    /// <summary>The horizontal endpoint of the orbit gesture.</summary>
    private const int DragEnd = DragStart + (ViewportSize / 8);

    /// <summary>The deadline for page initialization or camera movement.</summary>
    private static readonly TimeSpan TransitionTimeout = TimeSpan.FromSeconds(60);

    /// <summary>The deadline for script evaluation.</summary>
    private static readonly TimeSpan ScriptTimeout = TimeSpan.FromSeconds(5);

    /// <summary>Checks that a native horizontal drag rotates the page's actual rendered camera.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task LaserHorizontalDragRotatesRenderedCamera()
    {
        if (Environment.GetEnvironmentVariable("RPF_SERVO_LIVE_PAGE_TESTS") != "1")
        {
            Skip.Test("Set RPF_SERVO_LIVE_PAGE_TESTS=1 to test live pages with network access.");
            return;
        }

        var horizontalMovement = await ServoEngineThread.InvokeAsync(ReadCameraMovement);
        await Assert.That(horizontalMovement).IsGreaterThan(1);
    }

    /// <summary>Observes the camera position reported by the page's orbit controls.</summary>
    /// <returns>The camera's horizontal movement during the native drag.</returns>
    private static double ReadCameraMovement()
    {
        var enginePath = Environment.GetEnvironmentVariable("RPF_SERVO_ENGINE_PATH");
        if (string.IsNullOrWhiteSpace(enginePath) || !Path.IsPathFullyQualified(enginePath))
        {
            throw new InvalidOperationException("Set RPF_SERVO_ENGINE_PATH to the absolute real Servo engine library path.");
        }

        using var session = new ServoBrowserSession(enginePath, ViewportSize, ViewportSize);
        session.Load(new("https://thorium.rocks/media/lasr/lasr.html"));
        const string Ready = """
            document.querySelector('#container canvas') !== null &&
            document.querySelector('#loading_message')?.style.display === 'none'
            """;
        _ = WaitFor(session, Ready, ServoScriptValueKind.Boolean, "Laser initialization");

        const string ObserveCamera = """
            (() => {
                const controls = THREE.OrbitControls.prototype;
                const dispatch = controls.dispatchEvent;
                const drag = window.rpfLaserDrag = {};
                controls.dispatchEvent = function (event) {
                    if (event.type === 'start') drag.start = this.object.position.x;
                    if (event.type === 'end') drag.end = this.object.position.x;
                    return dispatch.call(this, event);
                };
            })()
            """;
        _ = session.EvaluateJavaScript(ObserveCamera, ScriptTimeout);

        session.SetFocused(true);
        session.PointerMove(DragStart, DragStart);
        session.PointerPress(DragStart, DragStart);
        session.PointerMove(DragEnd, DragStart);
        session.PointerRelease(DragEnd, DragStart);

        return WaitFor(
            session,
            "typeof rpfLaserDrag.end === 'number' ? Math.abs(rpfLaserDrag.end - rpfLaserDrag.start) : null",
            ServoScriptValueKind.Number,
            "Laser camera rotation").Number;
    }

    /// <summary>Pumps Servo until page initialization or the expected camera observation.</summary>
    /// <param name="session">The active native browser session.</param>
    /// <param name="script">The expression that observes page state.</param>
    /// <param name="kind">The expected observation type.</param>
    /// <param name="phase">The transition named in timeout diagnostics.</param>
    /// <returns>The first matching observation.</returns>
    private static ServoScriptValue WaitFor(ServoBrowserSession session, string script, ServoScriptValueKind kind, string phase)
    {
        var start = Stopwatch.GetTimestamp();
        while (Stopwatch.GetElapsedTime(start) < TransitionTimeout)
        {
            session.Pump();
            if (session.NativeLoadStatus == LoadComplete)
            {
                var value = session.EvaluateJavaScript(script, ScriptTimeout);
                if (value.Kind == kind && (kind != ServoScriptValueKind.Boolean || value.Boolean))
                {
                    return value;
                }
            }

            Thread.Sleep(PumpIntervalMilliseconds);
        }

        throw new TimeoutException($"Timed out waiting for {phase}. Current URI {session.CurrentUri}, native load status {session.NativeLoadStatus}.");
    }
}

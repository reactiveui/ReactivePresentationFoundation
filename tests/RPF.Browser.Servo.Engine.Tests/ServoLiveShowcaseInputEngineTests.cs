// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Browser.Servo.Engine.Tests;

/// <summary>Checks real input against the live showcase pages in the native engine.</summary>
[NotInParallel]
public sealed class ServoLiveShowcaseInputEngineTests
{
    /// <summary>The browser viewport width.</summary>
    private const int ViewportWidth = 1024;

    /// <summary>The browser viewport height.</summary>
    private const int ViewportHeight = 768;

    /// <summary>The native completed-load status.</summary>
    private const int LoadComplete = 2;

    /// <summary>The delay between engine pumps.</summary>
    private const int PumpIntervalMilliseconds = 10;

    /// <summary>The starting coordinate for the camera drag.</summary>
    private const int DragStart = 5;

    /// <summary>The horizontal endpoint for the camera drag.</summary>
    private const int DragEnd = 45;

    /// <summary>Instructions for enabling network-dependent cases.</summary>
    private const string LiveTestsMessage = "Set RPF_SERVO_LIVE_PAGE_TESTS=1 to test live pages with network access.";

    /// <summary>The deadline for a page or input transition.</summary>
    private static readonly TimeSpan TransitionTimeout = TimeSpan.FromSeconds(60);

    /// <summary>The deadline for an individual script evaluation.</summary>
    private static readonly TimeSpan ScriptTimeout = TimeSpan.FromSeconds(5);

    /// <summary>Space and G invoke Water's own pause and gravity handlers.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task WaterKeysTogglePageState()
    {
        if (!LiveTestsEnabled())
        {
            Skip.Test(LiveTestsMessage);
            return;
        }

        var result = await ServoEngineThread.InvokeAsync(ReadWaterInput);
        await Assert.That(result).IsTrue();
    }

    /// <summary>W press and release update the particle camera's own keyboard state.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ParticleKeyUpdatesCameraState()
    {
        if (!LiveTestsEnabled())
        {
            Skip.Test(LiveTestsMessage);
            return;
        }

        var result = await ServoEngineThread.InvokeAsync(ReadParticleInput);
        await Assert.That(result).IsTrue();
    }

    /// <summary>A pointer drag outside the pool rotates Water's camera.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task WaterPointerDragRotatesCamera()
    {
        if (!LiveTestsEnabled())
        {
            Skip.Test(LiveTestsMessage);
            return;
        }

        var result = await ServoEngineThread.InvokeAsync(ReadWaterPointer);
        await Assert.That(result).IsTrue();
    }

    /// <summary>Checks whether the network-dependent tests are enabled.</summary>
    /// <returns>Whether live tests were explicitly enabled.</returns>
    private static bool LiveTestsEnabled() => Environment.GetEnvironmentVariable("RPF_SERVO_LIVE_PAGE_TESTS") == "1";

    /// <summary>Drives Water's keyboard controls on the engine thread.</summary>
    /// <returns>Whether both controls changed state.</returns>
    private static bool ReadWaterInput()
    {
        using var session = CreateSession("https://thorium.rocks/media/webgl-water/");
        WaitFor(
            session,
            "typeof paused==='boolean' && typeof useSpherePhysics==='boolean' && " +
            "typeof document.onkeydown==='function' && document.getElementById('loading').textContent.trim()===''",
            "Water initialization");
        var initialPaused = Evaluate(session, "paused");
        var initialGravity = Evaluate(session, "useSpherePhysics");
        session.SetFocused(true);
        SendKey(session, true, " ", "Space");
        WaitFor(session, initialPaused ? "paused===false" : "paused===true", "Water pause key");
        SendKey(session, false, " ", "Space");
        SendKey(session, true, "g", "KeyG");
        WaitFor(session, initialGravity ? "useSpherePhysics===false" : "useSpherePhysics===true", "Water gravity key");
        SendKey(session, false, "g", "KeyG");
        return Evaluate(session, initialPaused ? "paused===false" : "paused===true") &&
            Evaluate(session, initialGravity ? "useSpherePhysics===false" : "useSpherePhysics===true");
    }

    /// <summary>Drives a camera drag using native pointer transitions.</summary>
    /// <returns>Whether the drag changed the camera angle.</returns>
    private static bool ReadWaterPointer()
    {
        using var session = CreateSession("https://thorium.rocks/media/webgl-water/");
        WaitFor(session, "typeof angleY==='number' && !!window.water && !!window.renderer && document.getElementById('loading').textContent.trim()===''", "Water initialization");
        _ = session.EvaluateJavaScript(
            "window.rpfInitialAngle=angleY;window.rpfEvents=[];['mousedown','mousemove','mouseup'].forEach(t=>" +
            "document.addEventListener(t,e=>window.rpfEvents.push([e.type,e.clientX,e.clientY,e.target.tagName]),true))", ScriptTimeout);
        session.SetFocused(true);
        session.PointerMove(DragStart, DragStart);
        session.PointerPress(DragStart, DragStart);
        session.PointerMove(DragEnd, DragStart);
        try
        {
            WaitFor(session, "angleY!==window.rpfInitialAngle", "Water camera drag");
        }
        catch (TimeoutException exception)
        {
            var diagnostics = session.EvaluateJavaScript(
                "JSON.stringify({events:window.rpfEvents,target:document.elementFromPoint(5,5)?.outerHTML.slice(0,200)," +
                "size:[gl.canvas.width,gl.canvas.height],angle:angleY})", ScriptTimeout).Text;
            throw new InvalidOperationException($"Water pointer diagnostics: {diagnostics}", exception);
        }

        session.PointerRelease(DragEnd, DragStart);
        return Evaluate(session, "angleY!==window.rpfInitialAngle");
    }

    /// <summary>Drives the particle camera keyboard controls on the engine thread.</summary>
    /// <returns>Whether the release restored its initial state.</returns>
    private static bool ReadParticleInput()
    {
        using var session = CreateSession("https://thorium.rocks/media/singing_particles/singing-particles.html");
        WaitFor(session, "typeof camera==='object' && camera!==null && !!camera.pressedKeys && camera.pressedKeys.w===false", "particle camera initialization");
        session.SetFocused(true);
        SendKey(session, true, "w", "KeyW");
        WaitFor(session, "camera.pressedKeys.w===true", "particle W press");
        SendKey(session, false, "w", "KeyW");
        WaitFor(session, "camera.pressedKeys.w===false", "particle W release");
        return Evaluate(session, "camera.pressedKeys.w===false");
    }

    /// <summary>Creates an engine session and starts a live navigation.</summary>
    /// <param name="address">The live page address.</param>
    /// <returns>The owned session.</returns>
    private static ServoBrowserSession CreateSession(string address)
    {
        var engine = Environment.GetEnvironmentVariable("RPF_SERVO_ENGINE_PATH");
        if (string.IsNullOrWhiteSpace(engine) || !Path.IsPathFullyQualified(engine))
        {
            throw new InvalidOperationException("Set RPF_SERVO_ENGINE_PATH to the absolute real Servo engine library path.");
        }

        var session = new ServoBrowserSession(engine, ViewportWidth, ViewportHeight);
        session.Load(new(address));
        return session;
    }

    /// <summary>Sends one native key transition.</summary>
    /// <param name="session">The browser session.</param>
    /// <param name="down">Whether the key is pressed.</param>
    /// <param name="key">The logical key.</param>
    /// <param name="code">The physical key code.</param>
    private static void SendKey(ServoBrowserSession session, bool down, string key, string code) =>
        session.Keyboard(down, key, code, ServoKeyModifiers.None, 0, false, false);

    /// <summary>Reads a Boolean from the page.</summary>
    /// <param name="session">The browser session.</param>
    /// <param name="script">The expression to evaluate.</param>
    /// <returns>The evaluated Boolean.</returns>
    private static bool Evaluate(ServoBrowserSession session, string script)
    {
        var result = session.EvaluateJavaScript(script, ScriptTimeout);
        return result.Kind == ServoScriptValueKind.Boolean && result.Boolean;
    }

    /// <summary>Pumps the browser until the page reaches the required state.</summary>
    /// <param name="session">The browser session.</param>
    /// <param name="predicate">The Boolean page expression.</param>
    /// <param name="phase">The transition used in timeout diagnostics.</param>
    private static void WaitFor(ServoBrowserSession session, string predicate, string phase)
    {
        var start = Stopwatch.GetTimestamp();
        while (Stopwatch.GetElapsedTime(start) < TransitionTimeout)
        {
            session.Pump();
            if (session.NativeLoadStatus == LoadComplete && Evaluate(session, predicate))
            {
                return;
            }

            Thread.Sleep(PumpIntervalMilliseconds);
        }

        throw new TimeoutException($"Timed out waiting for {phase}; current URI: {session.CurrentUri}.");
    }
}

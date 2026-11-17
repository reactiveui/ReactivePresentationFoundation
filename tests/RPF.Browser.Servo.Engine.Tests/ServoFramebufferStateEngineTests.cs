// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Browser.Servo.Engine.Tests;

/// <summary>Verifies user framebuffer state across WebGL presentation.</summary>
[NotInParallel]
public sealed partial class ServoFramebufferStateEngineTests
{
    /// <summary>The square viewport extent in pixels.</summary>
    private const int ViewportExtent = 64;

    /// <summary>The center coordinate of the viewport.</summary>
    private const int SampleCoordinate = 32;

    /// <summary>The number of channels in each frame pixel.</summary>
    private const int BytesPerPixel = 4;

    /// <summary>The native load completion status.</summary>
    private const int LoadComplete = 2;

    /// <summary>The delay between engine pumps.</summary>
    private const int PumpIntervalMilliseconds = 10;

    /// <summary>The JavaScript boolean spelling used in fixture scripts.</summary>
    private const string JavaScriptFalse = "false";

    /// <summary>The JavaScript boolean spelling used for enabled options.</summary>
    private const string JavaScriptTrue = "true";

    /// <summary>The deadline for loading and presentation.</summary>
    private static readonly TimeSpan LoadTimeout = TimeSpan.FromSeconds(30);

    /// <summary>The script evaluation deadline.</summary>
    private static readonly TimeSpan ScriptTimeout = TimeSpan.FromSeconds(5);

    /// <summary>An opaque red RGBA pixel.</summary>
    private static readonly byte[] RedPixel = [byte.MaxValue, 0, 0, byte.MaxValue];

    /// <summary>Checks that presentation preserves the caller's framebuffer and pending error.</summary>
    /// <param name="contextType">The WebGL context type.</param>
    /// <param name="antialias">Whether antialiasing is requested.</param>
    /// <param name="preserve">Whether the drawing buffer is retained.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("webgl", false, true)]
    [Arguments("webgl", true, true)]
    [Arguments("webgl2", false, true)]
    [Arguments("webgl2", true, true)]
    [Arguments("webgl", false, false)]
    [Arguments("webgl", true, false)]
    [Arguments("webgl2", false, false)]
    [Arguments("webgl2", true, false)]
    public async Task PresentationPreservesUserFramebufferAndPendingError(string contextType, bool antialias, bool preserve)
    {
        var result = await ServoEngineThread.InvokeAsync(() => ReadUserFramebufferAfterPresentation(contextType, antialias, preserve));
        await Assert.That(result.Presented).IsTrue();
        await Assert.That(result.State).IsEqualTo("true:true:1280:0,255,0,255");
    }

    /// <summary>Checks separately bound WebGL 2 read and draw framebuffers after presentation.</summary>
    /// <param name="antialias">Whether antialiasing is requested.</param>
    /// <param name="preserve">Whether the drawing buffer is retained.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false, true)]
    [Arguments(true, true)]
    [Arguments(false, false)]
    [Arguments(true, false)]
    public async Task PresentationPreservesDistinctReadAndDrawFramebuffers(bool antialias, bool preserve)
    {
        var result = await ServoEngineThread.InvokeAsync(() => ReadUserFramebufferAfterPresentation("webgl2", antialias, preserve, true));
        await Assert.That(result.Presented).IsTrue();
        await Assert.That(result.State).IsEqualTo("true:true:true:1280:0,255,0,255:0,0,255,255");
    }

    /// <summary>Checks the user framebuffer after resizing the canvas drawing buffer.</summary>
    /// <param name="contextType">The WebGL context type.</param>
    /// <param name="preserve">Whether the drawing buffer is retained.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("webgl", false)]
    [Arguments("webgl", true)]
    [Arguments("webgl2", false)]
    [Arguments("webgl2", true)]
    public async Task ResizePreservesUserFramebuffer(string contextType, bool preserve)
    {
        var result = await ServoEngineThread.InvokeAsync(() => ReadUserFramebufferAfterPresentation(contextType, false, preserve, resize: true));
        await Assert.That(result.Presented).IsTrue();
        await Assert.That(result.State).IsEqualTo("true:true:1280:0,255,0,255");
    }

    /// <summary>Checks separately bound WebGL 2 read and draw framebuffers after resize.</summary>
    /// <param name="preserve">Whether the drawing buffer is retained.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ResizePreservesDistinctReadAndDrawFramebuffers(bool preserve)
    {
        var result = await ServoEngineThread.InvokeAsync(() => ReadUserFramebufferAfterPresentation("webgl2", false, preserve, distinct: true, resize: true));
        await Assert.That(result.Presented).IsTrue();
        await Assert.That(result.State).IsEqualTo("true:true:true:1280:0,255,0,255:0,0,255,255");
    }

    /// <summary>Draws a visible default buffer, then binds a separate framebuffer before presentation.</summary>
    /// <param name="contextType">The WebGL context type.</param>
    /// <param name="antialias">Whether antialiasing is requested.</param>
    /// <param name="preserve">Whether the drawing buffer is retained.</param>
    /// <param name="distinct">Whether to bind separate WebGL 2 read and draw targets.</param>
    /// <param name="resize">Whether to resize instead of waiting for presentation.</param>
    /// <returns>The presentation result and subsequent framebuffer state.</returns>
    private static (bool Presented, string? State) ReadUserFramebufferAfterPresentation(string contextType, bool antialias, bool preserve, bool distinct = false, bool resize = false)
    {
        var enginePath = Environment.GetEnvironmentVariable("RPF_SERVO_ENGINE_PATH");
        if (string.IsNullOrWhiteSpace(enginePath) || !Path.IsPathFullyQualified(enginePath))
        {
            throw new InvalidOperationException("Set RPF_SERVO_ENGINE_PATH to the absolute real Servo engine library path.");
        }

        var path = Path.Combine(Path.GetTempPath(), $"rpf-webgl-framebuffer-{Guid.NewGuid():N}.html");
        try
        {
            File.WriteAllText(path, "<!doctype html><style>html,body{margin:0}canvas{display:block}</style><canvas id='scene' width='64' height='64'></canvas>");
            using var session = new ServoBrowserSession(enginePath, ViewportExtent, ViewportExtent);
            var uri = new Uri(path);
            session.Load(uri);
            WaitForLoad(session, uri);
            var sequence = session.LastFrame?.Sequence ?? 0;
            var setup = """
                (()=>{window.gl=document.getElementById('scene').getContext('CONTEXT_TYPE',{preserveDrawingBuffer:PRESERVE,antialias:ANTIALIAS});
                if(!gl)return 'no-context';gl.clearColor(1,0,0,1);gl.clear(gl.COLOR_BUFFER_BIT);
                window.texture=gl.createTexture();gl.bindTexture(gl.TEXTURE_2D,texture);
                gl.texImage2D(gl.TEXTURE_2D,0,gl.RGBA,64,64,0,gl.RGBA,gl.UNSIGNED_BYTE,null);
                window.framebuffer=gl.createFramebuffer();gl.bindFramebuffer(gl.FRAMEBUFFER,framebuffer);
                gl.framebufferTexture2D(gl.FRAMEBUFFER,gl.COLOR_ATTACHMENT0,gl.TEXTURE_2D,texture,0);
                if(gl.checkFramebufferStatus(gl.FRAMEBUFFER)!==gl.FRAMEBUFFER_COMPLETE)return 'incomplete';
                gl.clearColor(0,1,0,1);gl.clear(gl.COLOR_BUFFER_BIT);
                let pixel=new Uint8Array(4);gl.readPixels(32,32,1,1,gl.RGBA,gl.UNSIGNED_BYTE,pixel);
                let ready=gl.getError()+':'+Array.from(pixel).join(',');
                if(DISTINCT){window.texture2=gl.createTexture();gl.bindTexture(gl.TEXTURE_2D,texture2);
                    gl.texImage2D(gl.TEXTURE_2D,0,gl.RGBA,64,64,0,gl.RGBA,gl.UNSIGNED_BYTE,null);
                    window.framebuffer2=gl.createFramebuffer();gl.bindFramebuffer(gl.DRAW_FRAMEBUFFER,framebuffer2);
                    gl.framebufferTexture2D(gl.DRAW_FRAMEBUFFER,gl.COLOR_ATTACHMENT0,gl.TEXTURE_2D,texture2,0);
                    if(gl.checkFramebufferStatus(gl.DRAW_FRAMEBUFFER)!==gl.FRAMEBUFFER_COMPLETE)return 'incomplete-draw';}
                gl.enable(gl.SCISSOR_TEST);gl.scissor(0,0,1,1);
                gl.enable(0xdead);return ready;})()
                """.Replace("CONTEXT_TYPE", contextType, StringComparison.Ordinal)
                    .Replace("ANTIALIAS", antialias ? JavaScriptTrue : JavaScriptFalse, StringComparison.Ordinal)
                    .Replace("PRESERVE", preserve ? JavaScriptTrue : JavaScriptFalse, StringComparison.Ordinal)
                    .Replace("DISTINCT", distinct ? JavaScriptTrue : JavaScriptFalse, StringComparison.Ordinal);
            var initialized = session.EvaluateJavaScript(setup, ScriptTimeout).Text;
            return initialized != "0:0,255,0,255"
                ? (false, initialized)
                : (ObservePresentationOrResize(session, sequence, resize), ReadUserFramebufferState(session, distinct));
        }
        finally
        {
            File.Delete(path);
        }
    }

    /// <summary>Waits for presentation or issues the drawing buffer resize.</summary>
    /// <param name="session">The owning engine session.</param>
    /// <param name="sequence">The preceding frame sequence.</param>
    /// <param name="resize">Whether to resize the canvas instead of waiting.</param>
    /// <returns>Whether the requested presentation was observed, or a resize was issued.</returns>
    private static bool ObservePresentationOrResize(ServoBrowserSession session, uint sequence, bool resize)
    {
        if (!resize)
        {
            return WaitForRedFrame(session, sequence);
        }

        var width = session.EvaluateJavaScript("document.getElementById('scene').width=32;String(gl.drawingBufferWidth)", ScriptTimeout).Text;
        session.Pump();
        return width == "32";
    }

    /// <summary>Reads the current user framebuffer bindings and their pixels.</summary>
    /// <param name="session">The owning engine session.</param>
    /// <param name="distinct">Whether the test uses distinct read and draw framebuffers.</param>
    /// <returns>The encoded framebuffer state.</returns>
    private static string? ReadUserFramebufferState(ServoBrowserSession session, bool distinct)
    {
        const string ReadState = """
                (()=>{let p=new Uint8Array(4);gl.readPixels(32,32,1,1,gl.RGBA,gl.UNSIGNED_BYTE,p);
                return (gl.getParameter(gl.FRAMEBUFFER_BINDING)===framebuffer)+':'+gl.isEnabled(gl.SCISSOR_TEST)+':'+gl.getError()+':'+Array.from(p).join(',');})()
                """;
        const string ReadDistinctState = """
                (()=>{let p=new Uint8Array(4);let read=gl.getParameter(gl.READ_FRAMEBUFFER_BINDING)===framebuffer;
                let draw=gl.getParameter(gl.DRAW_FRAMEBUFFER_BINDING)===framebuffer2;let scissor=gl.isEnabled(gl.SCISSOR_TEST);
                let error=gl.getError();gl.readPixels(32,32,1,1,gl.RGBA,gl.UNSIGNED_BYTE,p);let first=Array.from(p).join(',');
                gl.disable(gl.SCISSOR_TEST);gl.clearColor(0,0,1,1);gl.clear(gl.COLOR_BUFFER_BIT);
                gl.bindFramebuffer(gl.READ_FRAMEBUFFER,framebuffer2);gl.readPixels(32,32,1,1,gl.RGBA,gl.UNSIGNED_BYTE,p);
                return read+':'+draw+':'+scissor+':'+error+':'+first+':'+Array.from(p).join(',');})()
                """;
        return session.EvaluateJavaScript(distinct ? ReadDistinctState : ReadState, ScriptTimeout).Text;
    }

    /// <summary>Waits for the local document to finish loading.</summary>
    /// <param name="session">The owning engine session.</param>
    /// <param name="fixtureUri">The requested fixture URI.</param>
    private static void WaitForLoad(ServoBrowserSession session, Uri fixtureUri)
    {
        var started = Stopwatch.GetTimestamp();
        while (session.NativeLoadStatus != LoadComplete || session.CurrentUri != fixtureUri)
        {
            if (Stopwatch.GetElapsedTime(started) >= LoadTimeout)
            {
                throw new TimeoutException("The WebGL fixture did not finish loading.");
            }

            session.Pump();
            Thread.Sleep(PumpIntervalMilliseconds);
        }
    }

    /// <summary>Waits until the actual captured frame contains the red canvas.</summary>
    /// <param name="session">The owning engine session.</param>
    /// <param name="previousSequence">The most recent captured frame before drawing.</param>
    /// <returns>Whether the red frame was presented.</returns>
    private static bool WaitForRedFrame(ServoBrowserSession session, uint previousSequence)
    {
        var started = Stopwatch.GetTimestamp();
        while (Stopwatch.GetElapsedTime(started) < LoadTimeout)
        {
            session.Pump();
            if (session.LastFrame is { Width: ViewportExtent, Height: ViewportExtent } frame && frame.Sequence > previousSequence && IsRed(frame))
            {
                return true;
            }

            Thread.Sleep(PumpIntervalMilliseconds);
        }

        return false;
    }

    /// <summary>Checks the central pixel in the owned frame.</summary>
    /// <param name="frame">The captured frame.</param>
    /// <returns>Whether the center pixel is opaque red.</returns>
    private static bool IsRed(ServoFrame frame)
    {
        var pixels = new byte[frame.ByteLength];
        frame.CopyPixels(pixels);
        const int Offset = ((SampleCoordinate * ViewportExtent) + SampleCoordinate) * BytesPerPixel;
        return pixels.AsSpan(Offset, BytesPerPixel).SequenceEqual(RedPixel);
    }
}

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Browser.Servo.Engine.Tests;

/// <summary>Checks default framebuffer routing across presentation.</summary>
public sealed partial class ServoFramebufferStateEngineTests
{
    /// <summary>Checks that NONE routing remains effective when Servo replaces the default surface.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PresentationPreservesDefaultFramebufferNoneRouting()
    {
        var result = await ServoEngineThread.InvokeAsync(static () => ReadDefaultRouting(false));
        await Assert.That(result.Presented).IsTrue();
        await Assert.That(result.State).IsEqualTo("true:true:1282:0,0,0,0:0");
    }

    /// <summary>Checks that NONE routing remains effective after a drawing buffer resize.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ResizePreservesDefaultFramebufferNoneRouting()
    {
        var result = await ServoEngineThread.InvokeAsync(static () => ReadDefaultRouting(false, resize: true));
        await Assert.That(result.Presented).IsTrue();
        await Assert.That(result.State).IsEqualTo("true:true:1282:0,0,0,0:0");
    }

    /// <summary>Draws once, selects NONE for both targets, and checks routing after presentation.</summary>
    /// <param name="preserve">Whether the drawing buffer should retain its pixels.</param>
    /// <param name="resize">Whether to resize the drawing buffer instead of presenting it.</param>
    /// <returns>The observed frame and the encoded routing result.</returns>
    internal static (bool Presented, string? State) ReadDefaultRouting(bool preserve, bool resize = false)
    {
        var enginePath = Environment.GetEnvironmentVariable("RPF_SERVO_ENGINE_PATH");
        if (string.IsNullOrWhiteSpace(enginePath) || !Path.IsPathFullyQualified(enginePath))
        {
            throw new InvalidOperationException("Set RPF_SERVO_ENGINE_PATH to the absolute real Servo engine library path.");
        }

        var path = Path.Combine(Path.GetTempPath(), $"rpf-webgl-routing-{Guid.NewGuid():N}.html");
        try
        {
            File.WriteAllText(path, "<!doctype html><style>html,body{margin:0}canvas{display:block}</style><canvas id='scene' width='64' height='64'></canvas>");
            using var session = new ServoBrowserSession(enginePath, ViewportExtent, ViewportExtent);
            var uri = new Uri(path);
            session.Load(uri);
            WaitForLoad(session, uri);
            var sequence = session.LastFrame?.Sequence ?? 0;
            var setup = """
                (()=>{window.gl=document.getElementById('scene').getContext('webgl2',{preserveDrawingBuffer:PRESERVE,antialias:false});
                if(!gl)return 'no-context';gl.clearColor(1,0,0,1);gl.clear(gl.COLOR_BUFFER_BIT);
                gl.readBuffer(gl.NONE);gl.drawBuffers([gl.NONE]);return String(gl.getError());})()
                """.Replace("PRESERVE", preserve ? JavaScriptTrue : JavaScriptFalse, StringComparison.Ordinal);
            var initialized = session.EvaluateJavaScript(setup, ScriptTimeout).Text;
            if (initialized != "0")
            {
                return (false, initialized);
            }

            var presented = resize
                ? session.EvaluateJavaScript("document.getElementById('scene').width=48;String(gl.drawingBufferWidth)", ScriptTimeout).Text == "48"
                : WaitForRedFrame(session, sequence);
            const string ReadRouting = """
                (()=>{let read=gl.getParameter(gl.READ_BUFFER)===gl.NONE,draw=gl.getParameter(gl.DRAW_BUFFER0)===gl.NONE;
                let p=new Uint8Array(4);gl.readPixels(32,32,1,1,gl.RGBA,gl.UNSIGNED_BYTE,p);let readError=gl.getError();
                gl.clearColor(0,0,1,1);gl.clear(gl.COLOR_BUFFER_BIT);gl.drawBuffers([gl.BACK]);gl.readBuffer(gl.BACK);
                gl.readPixels(32,32,1,1,gl.RGBA,gl.UNSIGNED_BYTE,p);
                return read+':'+draw+':'+readError+':'+Array.from(p).join(',')+':'+gl.getError();})()
                """;
            return (presented, session.EvaluateJavaScript(ReadRouting, ScriptTimeout).Text);
        }
        finally
        {
            File.Delete(path);
        }
    }
}

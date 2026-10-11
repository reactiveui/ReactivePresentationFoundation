// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Browser.Servo.Engine.Tests;

/// <summary>Checks combinations of default and user WebGL framebuffer bindings.</summary>
public sealed partial class ServoFramebufferStateEngineTests
{
    /// <summary>Checks mixed read and draw bindings with actual framebuffer pixels.</summary>
    /// <param name="defaultRead">Whether the default framebuffer is the read target.</param>
    /// <param name="preserve">Whether the drawing buffer is retained.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(true, false)]
    [Arguments(false, false)]
    [Arguments(true, true)]
    [Arguments(false, true)]
    public async Task PresentationPreservesMixedDefaultAndUserTargets(bool defaultRead, bool preserve)
    {
        var result = await ServoEngineThread.InvokeAsync(() => ReadMixedTargets(defaultRead, preserve));
        await Assert.That(result.Presented).IsTrue();
        await Assert.That(result.State).IsEqualTo("true:true:0,0,255,255:0");
    }

    /// <summary>Checks mixed read and draw bindings and pixel sources after resizing.</summary>
    /// <param name="defaultRead">Whether the default framebuffer is the read target.</param>
    /// <param name="preserve">Whether the drawing buffer is retained.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(true, false)]
    [Arguments(false, false)]
    [Arguments(true, true)]
    [Arguments(false, true)]
    public async Task ResizePreservesMixedDefaultAndUserTargets(bool defaultRead, bool preserve)
    {
        var result = await ServoEngineThread.InvokeAsync(() => ReadMixedTargets(defaultRead, preserve, resize: true));
        await Assert.That(result.Presented).IsTrue();
        var initial = defaultRead ? "0,0,0,0" : "0,255,0,255";
        await Assert.That(result.State).IsEqualTo($"true:true:{initial}:0,0,255,255:0");
    }

    /// <summary>Draws to the surviving draw target after the canvas is presented.</summary>
    /// <param name="defaultRead">Whether the default framebuffer is the read target.</param>
    /// <param name="preserve">Whether the drawing buffer is retained.</param>
    /// <param name="resize">Whether to resize the drawing buffer.</param>
    /// <returns>The presentation result and encoded framebuffer state.</returns>
    private static (bool Presented, string? State) ReadMixedTargets(bool defaultRead, bool preserve, bool resize = false)
    {
        var enginePath = Environment.GetEnvironmentVariable("RPF_SERVO_ENGINE_PATH");
        if (string.IsNullOrWhiteSpace(enginePath) || !Path.IsPathFullyQualified(enginePath))
        {
            throw new InvalidOperationException("Set RPF_SERVO_ENGINE_PATH to the absolute real Servo engine library path.");
        }

        var path = Path.Combine(Path.GetTempPath(), $"rpf-webgl-mixed-framebuffer-{Guid.NewGuid():N}.html");
        try
        {
            File.WriteAllText(path, "<!doctype html><style>html,body{margin:0}canvas{display:block}</style><canvas id='scene' width='64' height='64'></canvas>");
            using var session = new ServoBrowserSession(enginePath, ViewportExtent, ViewportExtent);
            var uri = new Uri(path);
            session.Load(uri);
            WaitForLoad(session, uri);
            var sequence = session.LastFrame?.Sequence ?? 0;
            var setup = """
                (()=>{window.gl=document.getElementById('scene').getContext('webgl2',{preserveDrawingBuffer:PRESERVE});
                if(!gl)return 'no-context';gl.clearColor(1,0,0,1);gl.clear(gl.COLOR_BUFFER_BIT);
                window.texture=gl.createTexture();gl.bindTexture(gl.TEXTURE_2D,texture);
                gl.texImage2D(gl.TEXTURE_2D,0,gl.RGBA,64,64,0,gl.RGBA,gl.UNSIGNED_BYTE,null);
                window.framebuffer=gl.createFramebuffer();gl.bindFramebuffer(gl.FRAMEBUFFER,framebuffer);
                gl.framebufferTexture2D(gl.FRAMEBUFFER,gl.COLOR_ATTACHMENT0,gl.TEXTURE_2D,texture,0);
                if(gl.checkFramebufferStatus(gl.FRAMEBUFFER)!==gl.FRAMEBUFFER_COMPLETE)return 'incomplete';
                gl.clearColor(0,1,0,1);gl.clear(gl.COLOR_BUFFER_BIT);
                if(DEFAULT_READ)gl.bindFramebuffer(gl.READ_FRAMEBUFFER,null);else gl.bindFramebuffer(gl.DRAW_FRAMEBUFFER,null);
                return String(gl.getError());})()
                """.Replace("DEFAULT_READ", defaultRead ? JavaScriptTrue : JavaScriptFalse, StringComparison.Ordinal)
                    .Replace("PRESERVE", preserve ? JavaScriptTrue : JavaScriptFalse, StringComparison.Ordinal);
            var initialized = session.EvaluateJavaScript(setup, ScriptTimeout).Text;
            if (initialized != "0")
            {
                return (false, initialized);
            }

            var presented = ObservePresentationOrResize(session, sequence, resize);
            var check = """
                (()=>{let read=gl.getParameter(gl.READ_FRAMEBUFFER_BINDING)===(DEFAULT_READ?null:framebuffer);
                let draw=gl.getParameter(gl.DRAW_FRAMEBUFFER_BINDING)===(DEFAULT_READ?framebuffer:null);
                let initial=new Uint8Array(4);if(RESIZE)gl.readPixels(16,16,1,1,gl.RGBA,gl.UNSIGNED_BYTE,initial);
                gl.disable(gl.SCISSOR_TEST);gl.clearColor(0,0,1,1);gl.clear(gl.COLOR_BUFFER_BIT);
                gl.bindFramebuffer(gl.READ_FRAMEBUFFER,DEFAULT_READ?framebuffer:null);
                let p=new Uint8Array(4);gl.readPixels(16,16,1,1,gl.RGBA,gl.UNSIGNED_BYTE,p);
                return read+':'+draw+':'+(RESIZE?Array.from(initial).join(',')+':':'')+Array.from(p).join(',')+':'+gl.getError();})()
                """.Replace("DEFAULT_READ", defaultRead ? JavaScriptTrue : JavaScriptFalse, StringComparison.Ordinal)
                    .Replace("RESIZE", resize ? JavaScriptTrue : JavaScriptFalse, StringComparison.Ordinal);
            return (presented, session.EvaluateJavaScript(check, ScriptTimeout).Text);
        }
        finally
        {
            File.Delete(path);
        }
    }
}

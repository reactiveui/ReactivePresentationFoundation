// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Browser.Servo.Engine.Tests;

/// <summary>Checks default framebuffer routing across presentation.</summary>
public sealed partial class ServoFramebufferStateEngineTests
{
    /// <summary>Checks independent read and draw routing and pixel validation after presentation.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task WebGl2UsesIndependentReadAndDrawTargets()
    {
        var result = await ServoEngineThread.InvokeAsync(ReadIndependentRouting);
        await Assert.That(result.Presented).IsTrue();
        await Assert.That(result.State).IsEqualTo("true:true:true:true:0,255,0,255:0:1282:1282,1282:0,0,0,1286:0,255,0,255,7,7,7,7:0:0:1282");
    }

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

    /// <summary>Exercises distinct default and user framebuffer routing.</summary>
    /// <returns>The presentation result and observed state.</returns>
    internal static (bool Presented, string? State) ReadIndependentRouting()
    {
        var enginePath = Environment.GetEnvironmentVariable("RPF_SERVO_ENGINE_PATH");
        if (string.IsNullOrWhiteSpace(enginePath) || !Path.IsPathFullyQualified(enginePath))
        {
            throw new InvalidOperationException("Set RPF_SERVO_ENGINE_PATH to the absolute real Servo engine library path.");
        }

        var path = Path.Combine(Path.GetTempPath(), $"rpf-webgl-independent-routing-{Guid.NewGuid():N}.html");
        try
        {
            File.WriteAllText(path, "<!doctype html><canvas id='scene' width='64' height='64'></canvas>");
            using var session = new ServoBrowserSession(enginePath, ViewportExtent, ViewportExtent);
            var uri = new Uri(path);
            session.Load(uri);
            WaitForLoad(session, uri);
            var sequence = session.LastFrame?.Sequence ?? 0;
            const string Setup = """
                (()=>{window.gl=document.getElementById('scene').getContext('webgl2',{antialias:false});
                if(!gl)return 'no-context';gl.clearColor(1,0,0,1);gl.clear(gl.COLOR_BUFFER_BIT);return String(gl.getError());})()
                """;
            var initialized = session.EvaluateJavaScript(Setup, ScriptTimeout).Text;
            if (initialized != "0")
            {
                return (false, initialized);
            }

            var presented = WaitForRedFrame(session, sequence);
            const string Check = """
                (()=>{gl.readBuffer(gl.BACK);gl.drawBuffers([gl.NONE]);let a=gl.getParameter(gl.DRAW_BUFFER0)===gl.NONE;
                gl.readBuffer(gl.NONE);gl.drawBuffers([gl.BACK]);let b=gl.getParameter(gl.DRAW_BUFFER0)===gl.BACK;
                let fb=gl.createFramebuffer(),tex=gl.createTexture();gl.bindTexture(gl.TEXTURE_2D,tex);
                gl.texImage2D(gl.TEXTURE_2D,0,gl.RGBA8,1,1,0,gl.RGBA,gl.UNSIGNED_BYTE,null);
                gl.bindFramebuffer(gl.FRAMEBUFFER,fb);gl.framebufferTexture2D(gl.FRAMEBUFFER,gl.COLOR_ATTACHMENT0,gl.TEXTURE_2D,tex,0);
                gl.clearColor(0,1,0,1);gl.clear(gl.COLOR_BUFFER_BIT);
                gl.bindFramebuffer(gl.DRAW_FRAMEBUFFER,null);gl.drawBuffers([gl.NONE]);
                let c=gl.getParameter(gl.DRAW_BUFFER0)===gl.NONE,p=new Uint8Array(4);
                gl.readPixels(0,0,1,1,gl.RGBA,gl.UNSIGNED_BYTE,p);let e=gl.getError();
                gl.bindFramebuffer(gl.READ_FRAMEBUFFER,null);gl.readBuffer(gl.NONE);
                gl.bindFramebuffer(gl.DRAW_FRAMEBUFFER,fb);let d=gl.getParameter(gl.DRAW_BUFFER0)===gl.COLOR_ATTACHMENT0;
                gl.readPixels(0,0,1,1,gl.RGBA,gl.UNSIGNED_BYTE,new Uint8Array(4));let f=gl.getError();
                let noneTex=gl.createTexture();gl.bindTexture(gl.TEXTURE_2D,noneTex);gl.texImage2D(gl.TEXTURE_2D,0,gl.RGBA,1,1,0,gl.RGBA,gl.UNSIGNED_BYTE,null);
                gl.copyTexImage2D(gl.TEXTURE_2D,0,gl.RGBA,0,0,1,1,0);let n=gl.getError();
                gl.copyTexSubImage2D(gl.TEXTURE_2D,0,0,0,0,0,1,1);let o=gl.getError();
                gl.readBuffer(gl.BACK);let incomplete=gl.createFramebuffer();gl.bindFramebuffer(gl.DRAW_FRAMEBUFFER,incomplete);
                gl.readPixels(0,0,1,1,gl.RGBA,gl.UNSIGNED_BYTE,new Uint8Array(4));let g=gl.getError();
                let copy=gl.createTexture();gl.bindTexture(gl.TEXTURE_2D,copy);
                gl.copyTexImage2D(gl.TEXTURE_2D,0,gl.RGBA,0,0,1,1,0);let h=gl.getError();gl.copyTexSubImage2D(gl.TEXTURE_2D,0,0,0,0,0,1,1);let i=gl.getError();
                gl.bindFramebuffer(gl.READ_FRAMEBUFFER,incomplete);gl.bindFramebuffer(gl.DRAW_FRAMEBUFFER,fb);
                gl.readPixels(0,0,1,1,gl.RGBA,gl.UNSIGNED_BYTE,new Uint8Array(4));let j=gl.getError();
                gl.bindFramebuffer(gl.READ_FRAMEBUFFER,fb);gl.bindFramebuffer(gl.DRAW_FRAMEBUFFER,null);
                let clipped=new Uint8Array([7,7,7,7,7,7,7,7]);gl.readPixels(0,0,2,1,gl.RGBA,gl.UNSIGNED_BYTE,clipped);let k=gl.getError();
                gl.copyTexImage2D(gl.TEXTURE_2D,0,gl.RGBA,0,0,1,1,0);let m=gl.getError();gl.readBuffer(gl.NONE);gl.copyTexSubImage2D(gl.TEXTURE_2D,0,0,0,0,0,1,1);let l=gl.getError();
                return [a,b,c,d,Array.from(p).join(','),e,f,[n,o].join(','),[g,h,i,j].join(','),Array.from(clipped).join(','),k,m,l].join(':');})()
                """;
            return (presented, session.EvaluateJavaScript(Check, ScriptTimeout).Text);
        }
        finally
        {
            File.Delete(path);
        }
    }
}

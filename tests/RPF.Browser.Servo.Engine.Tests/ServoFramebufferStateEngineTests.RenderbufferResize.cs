// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Browser.Servo.Engine.Tests;

/// <summary>Checks attached renderbuffer storage updates.</summary>
public sealed partial class ServoFramebufferStateEngineTests
{
    /// <summary>Refreshes framebuffer completeness when attached storage changes size.</summary>
    /// <param name="webGl2">Whether to use WebGL 2 rather than WebGL 1.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task RenderbufferStorageUpdatesFramebufferStatus(bool webGl2)
    {
        var result = await ServoEngineThread.InvokeAsync(() => ReadRenderbufferResize(webGl2));
        await Assert.That(result).IsEqualTo("true:true:true:255,0,0,255:0");
    }

    /// <summary>Changes an attached renderbuffer from one pixel to empty and back.</summary>
    /// <param name="webGl2">Whether to request WebGL 2.</param>
    /// <returns>The status sequence, rendered pixel, and WebGL error.</returns>
    private static string? ReadRenderbufferResize(bool webGl2)
    {
        var enginePath = Environment.GetEnvironmentVariable("RPF_SERVO_ENGINE_PATH");
        if (string.IsNullOrWhiteSpace(enginePath) || !Path.IsPathFullyQualified(enginePath))
        {
            throw new InvalidOperationException("Set RPF_SERVO_ENGINE_PATH to the absolute real Servo engine library path.");
        }

        var path = Path.Combine(Path.GetTempPath(), $"rpf-webgl-renderbuffer-resize-{Guid.NewGuid():N}.html");
        try
        {
            File.WriteAllText(path, "<!doctype html><canvas id='scene' width='64' height='64'></canvas>");
            using var session = new ServoBrowserSession(enginePath, ViewportExtent, ViewportExtent);
            var uri = new Uri(path);
            session.Load(uri);
            WaitForLoad(session, uri);
            var check = """
                (()=>{let gl=document.getElementById('scene').getContext(__WEBGL2__?'webgl2':'webgl',{antialias:false});
                if(!gl)return 'no-context';let rb=gl.createRenderbuffer();gl.bindRenderbuffer(gl.RENDERBUFFER,rb);
                gl.renderbufferStorage(gl.RENDERBUFFER,gl.RGBA4,1,1);let fb=gl.createFramebuffer();gl.bindFramebuffer(gl.FRAMEBUFFER,fb);
                gl.framebufferRenderbuffer(gl.FRAMEBUFFER,gl.COLOR_ATTACHMENT0,gl.RENDERBUFFER,rb);
                let before=gl.checkFramebufferStatus(gl.FRAMEBUFFER)===gl.FRAMEBUFFER_COMPLETE;
                gl.renderbufferStorage(gl.RENDERBUFFER,gl.RGBA4,0,0);
                let empty=gl.checkFramebufferStatus(gl.FRAMEBUFFER)===gl.FRAMEBUFFER_INCOMPLETE_ATTACHMENT;
                gl.renderbufferStorage(gl.RENDERBUFFER,gl.RGBA4,1,1);
                let restored=gl.checkFramebufferStatus(gl.FRAMEBUFFER)===gl.FRAMEBUFFER_COMPLETE;
                gl.clearColor(1,0,0,1);gl.clear(gl.COLOR_BUFFER_BIT);let pixel=new Uint8Array(4);
                gl.readPixels(0,0,1,1,gl.RGBA,gl.UNSIGNED_BYTE,pixel);
                return [before,empty,restored,Array.from(pixel).join(','),gl.getError()].join(':');})()
                """.Replace("__WEBGL2__", webGl2 ? JavaScriptTrue : JavaScriptFalse, StringComparison.Ordinal);
            return session.EvaluateJavaScript(check, ScriptTimeout).Text;
        }
        finally
        {
            File.Delete(path);
        }
    }
}

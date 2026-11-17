// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Browser.Servo.Engine.Tests;

/// <summary>Checks attachment removal against independently bound framebuffer targets.</summary>
public sealed partial class ServoFramebufferStateEngineTests
{
    /// <summary>Detaches only from the requested read or draw framebuffer.</summary>
    /// <param name="readTarget">Whether to detach through the read target.</param>
    /// <param name="texture">Whether to detach a texture instead of a renderbuffer.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(false, true)]
    [Arguments(true, false)]
    [Arguments(true, true)]
    public async Task DetachmentUsesTheRequestedFramebufferTarget(bool readTarget, bool texture)
    {
        var result = await ServoEngineThread.InvokeAsync(() => ReadDetachmentTarget(readTarget, texture));
        await Assert.That(result).IsEqualTo("0:true:0,255,0,255:0");
    }

    /// <summary>Removes one attachment while preserving the other framebuffer's pixels.</summary>
    /// <param name="readTarget">Whether to detach through the read target.</param>
    /// <param name="texture">Whether the attachment is a texture.</param>
    /// <returns>The detach error, selected status, other pixel and read error.</returns>
    private static string? ReadDetachmentTarget(bool readTarget, bool texture)
    {
        var enginePath = Environment.GetEnvironmentVariable("RPF_SERVO_ENGINE_PATH");
        if (string.IsNullOrWhiteSpace(enginePath) || !Path.IsPathFullyQualified(enginePath))
        {
            throw new InvalidOperationException("Set RPF_SERVO_ENGINE_PATH to the absolute real Servo engine library path.");
        }

        var path = Path.Combine(Path.GetTempPath(), $"rpf-webgl-detachment-target-{Guid.NewGuid():N}.html");
        try
        {
            File.WriteAllText(path, "<!doctype html><canvas id='scene' width='64' height='64'></canvas>");
            using var session = new ServoBrowserSession(enginePath, ViewportExtent, ViewportExtent);
            var uri = new Uri(path);
            session.Load(uri);
            WaitForLoad(session, uri);
            var check = """
                (()=>{let gl=document.getElementById('scene').getContext('webgl2',{antialias:false});
                if(!gl)return 'no-context';let useRead=__READ__,useTexture=__TEXTURE__;
                const setup=(f,green)=>{gl.bindFramebuffer(gl.FRAMEBUFFER,f);let o;
                    if(useTexture){o=gl.createTexture();gl.bindTexture(gl.TEXTURE_2D,o);
                        gl.texImage2D(gl.TEXTURE_2D,0,gl.RGBA8,1,1,0,gl.RGBA,gl.UNSIGNED_BYTE,null);
                        gl.framebufferTexture2D(gl.FRAMEBUFFER,gl.COLOR_ATTACHMENT0,gl.TEXTURE_2D,o,0);}
                    else{o=gl.createRenderbuffer();gl.bindRenderbuffer(gl.RENDERBUFFER,o);gl.renderbufferStorage(gl.RENDERBUFFER,gl.RGBA8,1,1);
                        gl.framebufferRenderbuffer(gl.FRAMEBUFFER,gl.COLOR_ATTACHMENT0,gl.RENDERBUFFER,o);}
                    gl.clearColor(green?0:1,green?1:0,0,1);gl.clear(gl.COLOR_BUFFER_BIT);};
                let f=gl.createFramebuffer(),other=gl.createFramebuffer();setup(f,false);setup(other,true);
                let selected=useRead?gl.READ_FRAMEBUFFER:gl.DRAW_FRAMEBUFFER,opposite=useRead?gl.DRAW_FRAMEBUFFER:gl.READ_FRAMEBUFFER;
                gl.bindFramebuffer(selected,f);gl.bindFramebuffer(opposite,f);gl.bindFramebuffer(opposite,other);
                if(useTexture)gl.framebufferTexture2D(selected,gl.COLOR_ATTACHMENT0,gl.TEXTURE_2D,null,0);
                else gl.framebufferRenderbuffer(selected,gl.COLOR_ATTACHMENT0,gl.RENDERBUFFER,null);
                let error=gl.getError(),missing=gl.checkFramebufferStatus(selected)===gl.FRAMEBUFFER_INCOMPLETE_MISSING_ATTACHMENT;
                gl.bindFramebuffer(gl.FRAMEBUFFER,other);let pixel=new Uint8Array(4);gl.readPixels(0,0,1,1,gl.RGBA,gl.UNSIGNED_BYTE,pixel);
                return [error,missing,Array.from(pixel).join(','),gl.getError()].join(':');})()
                """.Replace("__READ__", readTarget ? JavaScriptTrue : JavaScriptFalse, StringComparison.Ordinal)
                    .Replace("__TEXTURE__", texture ? JavaScriptTrue : JavaScriptFalse, StringComparison.Ordinal);
            return session.EvaluateJavaScript(check, ScriptTimeout).Text;
        }
        finally
        {
            File.Delete(path);
        }
    }
}

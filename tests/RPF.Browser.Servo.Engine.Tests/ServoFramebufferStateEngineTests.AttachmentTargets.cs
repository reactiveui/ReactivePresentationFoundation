// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Browser.Servo.Engine.Tests;

/// <summary>Checks attachment commands against independently bound framebuffer targets.</summary>
public sealed partial class ServoFramebufferStateEngineTests
{
    /// <summary>Attaches to the requested target even after that framebuffer's other binding changed.</summary>
    /// <param name="readTarget">Whether to attach through the read target.</param>
    /// <param name="texture">Whether to attach a texture instead of a renderbuffer.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(false, true)]
    [Arguments(true, false)]
    [Arguments(true, true)]
    public async Task AttachmentUsesTheRequestedFramebufferTarget(bool readTarget, bool texture)
    {
        var result = await ServoEngineThread.InvokeAsync(() => ReadAttachmentTarget(readTarget, texture));
        await Assert.That(result).IsEqualTo("0:true:255,0,0,255:0:true:0");
    }

    /// <summary>Attaches and renders with different read and draw framebuffer bindings.</summary>
    /// <param name="readTarget">Whether to attach through the read target.</param>
    /// <param name="texture">Whether the attachment is a texture.</param>
    /// <returns>Errors, completeness, pixel and untouched framebuffer state.</returns>
    private static string? ReadAttachmentTarget(bool readTarget, bool texture)
    {
        var enginePath = Environment.GetEnvironmentVariable("RPF_SERVO_ENGINE_PATH");
        if (string.IsNullOrWhiteSpace(enginePath) || !Path.IsPathFullyQualified(enginePath))
        {
            throw new InvalidOperationException("Set RPF_SERVO_ENGINE_PATH to the absolute real Servo engine library path.");
        }

        var path = Path.Combine(Path.GetTempPath(), $"rpf-webgl-attachment-target-{Guid.NewGuid():N}.html");
        try
        {
            File.WriteAllText(path, "<!doctype html><canvas id='scene' width='64' height='64'></canvas>");
            using var session = new ServoBrowserSession(enginePath, ViewportExtent, ViewportExtent);
            var uri = new Uri(path);
            session.Load(uri);
            WaitForLoad(session, uri);
            var check = """
                (()=>{let gl=document.getElementById('scene').getContext('webgl2',{antialias:false});
                if(!gl)return 'no-context';let useRead=__READ__,useTexture=__TEXTURE__,object;
                if(useTexture){object=gl.createTexture();gl.bindTexture(gl.TEXTURE_2D,object);
                    gl.texImage2D(gl.TEXTURE_2D,0,gl.RGBA8,1,1,0,gl.RGBA,gl.UNSIGNED_BYTE,null);}
                else{object=gl.createRenderbuffer();gl.bindRenderbuffer(gl.RENDERBUFFER,object);
                    gl.renderbufferStorage(gl.RENDERBUFFER,gl.RGBA8,1,1);}
                let f=gl.createFramebuffer(),other=gl.createFramebuffer();
                let selected=useRead?gl.READ_FRAMEBUFFER:gl.DRAW_FRAMEBUFFER,opposite=useRead?gl.DRAW_FRAMEBUFFER:gl.READ_FRAMEBUFFER;
                gl.bindFramebuffer(selected,f);gl.bindFramebuffer(opposite,f);gl.bindFramebuffer(opposite,other);
                if(useTexture)gl.framebufferTexture2D(selected,gl.COLOR_ATTACHMENT0,gl.TEXTURE_2D,object,0);
                else gl.framebufferRenderbuffer(selected,gl.COLOR_ATTACHMENT0,gl.RENDERBUFFER,object);
                let attachError=gl.getError(),complete=gl.checkFramebufferStatus(selected)===gl.FRAMEBUFFER_COMPLETE;
                gl.bindFramebuffer(gl.FRAMEBUFFER,f);gl.clearColor(1,0,0,1);gl.clear(gl.COLOR_BUFFER_BIT);
                let pixel=new Uint8Array(4);gl.readPixels(0,0,1,1,gl.RGBA,gl.UNSIGNED_BYTE,pixel);let readError=gl.getError();
                gl.bindFramebuffer(gl.FRAMEBUFFER,other);let missing=gl.checkFramebufferStatus(gl.FRAMEBUFFER)===gl.FRAMEBUFFER_INCOMPLETE_MISSING_ATTACHMENT;
                return [attachError,complete,Array.from(pixel).join(','),readError,missing,gl.getError()].join(':');})()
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

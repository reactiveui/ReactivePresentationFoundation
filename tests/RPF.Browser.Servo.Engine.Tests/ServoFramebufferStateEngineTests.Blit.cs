// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Browser.Servo.Engine.Tests;

/// <summary>Checks default framebuffer blit validation.</summary>
public sealed partial class ServoFramebufferStateEngineTests
{
    /// <summary>Allows an antialiased default read target while rejecting an antialiased default draw target.</summary>
    /// <param name="texture">Whether the destination uses a texture rather than a renderbuffer.</param>
    /// <param name="immutable">Whether the destination texture uses immutable storage.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(true, false)]
    [Arguments(true, true)]
    [Arguments(false, false)]
    public async Task AntialiasedDefaultReadFramebufferCanBlitToUserFramebuffer(bool texture, bool immutable)
    {
        var result = await ServoEngineThread.InvokeAsync(() => ReadDefaultBlit(texture, immutable));
        await Assert.That(result).IsEqualTo("true:0:0:1282:1282:255,0,0,255:0:1282");
    }

    /// <summary>Accepts matching depth-stencil renderbuffer and texture attachments in a blit.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DepthStencilBlitRecognizesTextureAttachmentFormat()
    {
        var result = await ServoEngineThread.InvokeAsync(ReadDepthStencilBlit);
        await Assert.That(result).IsEqualTo("true:true:0");
    }

    /// <summary>Blits matching depth and stencil from a renderbuffer to a texture.</summary>
    /// <returns>Framebuffer completeness and the WebGL error.</returns>
    private static string? ReadDepthStencilBlit()
    {
        var enginePath = Environment.GetEnvironmentVariable("RPF_SERVO_ENGINE_PATH");
        if (string.IsNullOrWhiteSpace(enginePath) || !Path.IsPathFullyQualified(enginePath))
        {
            throw new InvalidOperationException("Set RPF_SERVO_ENGINE_PATH to the absolute real Servo engine library path.");
        }

        var path = Path.Combine(Path.GetTempPath(), $"rpf-webgl-depth-blit-{Guid.NewGuid():N}.html");
        try
        {
            File.WriteAllText(path, "<!doctype html><canvas id='scene' width='64' height='64'></canvas>");
            using var session = new ServoBrowserSession(enginePath, ViewportExtent, ViewportExtent);
            var uri = new Uri(path);
            session.Load(uri);
            WaitForLoad(session, uri);
            const string Check = """
                (()=>{let gl=document.getElementById('scene').getContext('webgl2',{antialias:false});if(!gl)return 'no-context';
                let src=gl.createFramebuffer();gl.bindFramebuffer(gl.FRAMEBUFFER,src);let sr=gl.createRenderbuffer();gl.bindRenderbuffer(gl.RENDERBUFFER,sr);
                gl.renderbufferStorage(gl.RENDERBUFFER,gl.DEPTH24_STENCIL8,16,16);gl.framebufferRenderbuffer(gl.FRAMEBUFFER,gl.DEPTH_STENCIL_ATTACHMENT,gl.RENDERBUFFER,sr);
                gl.drawBuffers([gl.NONE]);gl.readBuffer(gl.NONE);let a=gl.checkFramebufferStatus(gl.FRAMEBUFFER)===gl.FRAMEBUFFER_COMPLETE;
                let dst=gl.createFramebuffer();gl.bindFramebuffer(gl.FRAMEBUFFER,dst);let dt=gl.createTexture();gl.bindTexture(gl.TEXTURE_2D,dt);
                gl.texImage2D(gl.TEXTURE_2D,0,gl.DEPTH24_STENCIL8,16,16,0,gl.DEPTH_STENCIL,gl.UNSIGNED_INT_24_8,null);
                gl.framebufferTexture2D(gl.FRAMEBUFFER,gl.DEPTH_STENCIL_ATTACHMENT,gl.TEXTURE_2D,dt,0);
                gl.drawBuffers([gl.NONE]);gl.readBuffer(gl.NONE);let b=gl.checkFramebufferStatus(gl.FRAMEBUFFER)===gl.FRAMEBUFFER_COMPLETE;
                gl.bindFramebuffer(gl.READ_FRAMEBUFFER,src);gl.bindFramebuffer(gl.DRAW_FRAMEBUFFER,dst);
                gl.blitFramebuffer(0,0,16,16,0,0,16,16,gl.DEPTH_BUFFER_BIT|gl.STENCIL_BUFFER_BIT,gl.NEAREST);
                return [a,b,gl.getError()].join(':');})()
                """;
            return session.EvaluateJavaScript(Check, ScriptTimeout).Text;
        }
        finally
        {
            File.Delete(path);
        }
    }

    /// <summary>Blits red pixels from the default framebuffer, then attempts the inverse blit.</summary>
    /// <param name="texture">Whether the destination attachment is a texture.</param>
    /// <param name="immutable">Whether the destination texture uses immutable storage.</param>
    /// <returns>The observed context, errors and destination pixel.</returns>
    private static string? ReadDefaultBlit(bool texture, bool immutable)
    {
        var enginePath = Environment.GetEnvironmentVariable("RPF_SERVO_ENGINE_PATH");
        if (string.IsNullOrWhiteSpace(enginePath) || !Path.IsPathFullyQualified(enginePath))
        {
            throw new InvalidOperationException("Set RPF_SERVO_ENGINE_PATH to the absolute real Servo engine library path.");
        }

        var path = Path.Combine(Path.GetTempPath(), $"rpf-webgl-default-blit-{Guid.NewGuid():N}.html");
        try
        {
            File.WriteAllText(path, "<!doctype html><canvas id='scene' width='64' height='64'></canvas>");
            using var session = new ServoBrowserSession(enginePath, ViewportExtent, ViewportExtent);
            var uri = new Uri(path);
            session.Load(uri);
            WaitForLoad(session, uri);
            var check = """
                (()=>{let gl=document.getElementById('scene').getContext('webgl2',{antialias:true,alpha:true});
                if(!gl)return 'no-context';let aa=gl.getContextAttributes().antialias;
                gl.clearColor(1,0,0,1);gl.clear(gl.COLOR_BUFFER_BIT);let initial=gl.getError();
                let f=gl.createFramebuffer();gl.bindFramebuffer(gl.DRAW_FRAMEBUFFER,f);
                if(USE_TEXTURE){let t=gl.createTexture();gl.bindTexture(gl.TEXTURE_2D,t);
                    if(IMMUTABLE)gl.texStorage2D(gl.TEXTURE_2D,1,gl.RGBA8,64,64);else gl.texImage2D(gl.TEXTURE_2D,0,gl.RGBA8,64,64,0,gl.RGBA,gl.UNSIGNED_BYTE,null);
                    gl.texSubImage2D(gl.TEXTURE_2D,0,0,0,1,1,gl.RGBA,gl.UNSIGNED_BYTE,new Uint8Array([0,0,0,0]));
                    gl.framebufferTexture2D(gl.DRAW_FRAMEBUFFER,gl.COLOR_ATTACHMENT0,gl.TEXTURE_2D,t,0);}
                else{let r=gl.createRenderbuffer();gl.bindRenderbuffer(gl.RENDERBUFFER,r);gl.renderbufferStorage(gl.RENDERBUFFER,gl.RGBA8,64,64);
                    gl.framebufferRenderbuffer(gl.DRAW_FRAMEBUFFER,gl.COLOR_ATTACHMENT0,gl.RENDERBUFFER,r);}
                gl.blitFramebuffer(0,0,64,64,0,0,64,64,gl.COLOR_BUFFER_BIT,gl.NEAREST);let first=gl.getError();
                gl.blitFramebuffer(0,0,64,64,0,0,32,32,gl.COLOR_BUFFER_BIT,gl.NEAREST);let scaled=gl.getError();
                gl.blitFramebuffer(0,0,32,32,1,1,33,33,gl.COLOR_BUFFER_BIT,gl.NEAREST);let offset=gl.getError();
                gl.bindFramebuffer(gl.READ_FRAMEBUFFER,f);let p=new Uint8Array(4);gl.readPixels(32,32,1,1,gl.RGBA,gl.UNSIGNED_BYTE,p);let read=gl.getError();
                gl.bindFramebuffer(gl.DRAW_FRAMEBUFFER,null);gl.blitFramebuffer(0,0,64,64,0,0,64,64,gl.COLOR_BUFFER_BIT,gl.NEAREST);
                return [aa,initial,first,scaled,offset,Array.from(p).join(','),read,gl.getError()].join(':');})()
                """.Replace("USE_TEXTURE", texture ? JavaScriptTrue : JavaScriptFalse, StringComparison.Ordinal)
                    .Replace("IMMUTABLE", immutable ? JavaScriptTrue : JavaScriptFalse, StringComparison.Ordinal);
            return session.EvaluateJavaScript(check, ScriptTimeout).Text;
        }
        finally
        {
            File.Delete(path);
        }
    }
}

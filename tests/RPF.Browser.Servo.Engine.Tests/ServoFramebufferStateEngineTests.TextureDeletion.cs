// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Browser.Servo.Engine.Tests;

/// <summary>Checks framebuffer attachments when textures are deleted.</summary>
public sealed partial class ServoFramebufferStateEngineTests
{
    /// <summary>Detaches a deleted texture from both bound targets, preserving unbound targets.</summary>
    /// <param name="kind">Zero for 2D, one for 3D, and two for a 2D array texture.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(0)]
    [Arguments(1)]
    [Arguments(2)]
    public async Task TextureDeletionUpdatesBoundFramebuffers(int kind)
    {
        var result = await ServoEngineThread.InvokeAsync(() => ReadTextureDeletion(kind));
        await Assert.That(result).IsEqualTo("true:true:true:true:true:true:true:0,255,0,255:0");
    }

    /// <summary>Preserves a deleted image on an unbound WebGL 1 framebuffer.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task WebGl1TextureDeletionPreservesUnboundFramebuffer()
    {
        var result = await ServoEngineThread.InvokeAsync(ReadWebGl1TextureDeletion);
        await Assert.That(result).IsEqualTo("true:true:true:true:0,255,0,255:0");
    }

    /// <summary>Checks a deleted texture on a bound and an unbound framebuffer.</summary>
    /// <returns>The attachment states, pixel and WebGL error.</returns>
    private static string? ReadWebGl1TextureDeletion()
    {
        var enginePath = Environment.GetEnvironmentVariable("RPF_SERVO_ENGINE_PATH");
        if (string.IsNullOrWhiteSpace(enginePath) || !Path.IsPathFullyQualified(enginePath))
        {
            throw new InvalidOperationException("Set RPF_SERVO_ENGINE_PATH to the absolute real Servo engine library path.");
        }

        var path = Path.Combine(Path.GetTempPath(), $"rpf-webgl1-delete-texture-{Guid.NewGuid():N}.html");
        try
        {
            File.WriteAllText(path, "<!doctype html><canvas id='scene' width='64' height='64'></canvas>");
            using var session = new ServoBrowserSession(enginePath, ViewportExtent, ViewportExtent);
            var uri = new Uri(path);
            session.Load(uri);
            WaitForLoad(session, uri);
            const string Check = """
                (()=>{let gl=document.getElementById('scene').getContext('webgl',{antialias:false});
                if(!gl)return 'no-context';let t=gl.createTexture();gl.bindTexture(gl.TEXTURE_2D,t);
                gl.texImage2D(gl.TEXTURE_2D,0,gl.RGBA,1,1,0,gl.RGBA,gl.UNSIGNED_BYTE,null);
                let first=gl.createFramebuffer(),second=gl.createFramebuffer();
                for(let f of [first,second]){gl.bindFramebuffer(gl.FRAMEBUFFER,f);gl.framebufferTexture2D(gl.FRAMEBUFFER,gl.COLOR_ATTACHMENT0,gl.TEXTURE_2D,t,0);}
                gl.deleteTexture(t);let none=gl.getFramebufferAttachmentParameter(gl.FRAMEBUFFER,gl.COLOR_ATTACHMENT0,gl.FRAMEBUFFER_ATTACHMENT_OBJECT_TYPE)===gl.NONE;
                let missing=gl.checkFramebufferStatus(gl.FRAMEBUFFER)===gl.FRAMEBUFFER_INCOMPLETE_MISSING_ATTACHMENT;
                gl.bindFramebuffer(gl.FRAMEBUFFER,first);
                let retained=gl.getFramebufferAttachmentParameter(gl.FRAMEBUFFER,gl.COLOR_ATTACHMENT0,gl.FRAMEBUFFER_ATTACHMENT_OBJECT_NAME)===t;
                let complete=gl.checkFramebufferStatus(gl.FRAMEBUFFER)===gl.FRAMEBUFFER_COMPLETE;
                gl.clearColor(0,1,0,1);gl.clear(gl.COLOR_BUFFER_BIT);let pixel=new Uint8Array(4);gl.readPixels(0,0,1,1,gl.RGBA,gl.UNSIGNED_BYTE,pixel);
                return [none,missing,retained,complete,Array.from(pixel).join(','),gl.getError()].join(':');})()
                """;
            return session.EvaluateJavaScript(Check, ScriptTimeout).Text;
        }
        finally
        {
            File.Delete(path);
        }
    }

    /// <summary>Deletes a texture shared by read, draw, and unbound framebuffers.</summary>
    /// <param name="kind">The texture target index.</param>
    /// <returns>Observed attachment and completeness states.</returns>
    private static string? ReadTextureDeletion(int kind)
    {
        var enginePath = Environment.GetEnvironmentVariable("RPF_SERVO_ENGINE_PATH");
        if (string.IsNullOrWhiteSpace(enginePath) || !Path.IsPathFullyQualified(enginePath))
        {
            throw new InvalidOperationException("Set RPF_SERVO_ENGINE_PATH to the absolute real Servo engine library path.");
        }

        var path = Path.Combine(Path.GetTempPath(), $"rpf-webgl-delete-texture-{Guid.NewGuid():N}.html");
        try
        {
            File.WriteAllText(path, "<!doctype html><canvas id='scene' width='64' height='64'></canvas>");
            using var session = new ServoBrowserSession(enginePath, ViewportExtent, ViewportExtent);
            var uri = new Uri(path);
            session.Load(uri);
            WaitForLoad(session, uri);
            var check = """
                (()=>{let gl=document.getElementById('scene').getContext('webgl2',{antialias:false});
                if(!gl)return 'no-context';let kind=__KIND__,target=[gl.TEXTURE_2D,gl.TEXTURE_3D,gl.TEXTURE_2D_ARRAY][kind];
                let t=gl.createTexture();gl.bindTexture(target,t);
                if(kind===0)gl.texImage2D(target,0,gl.RGBA8,2,2,0,gl.RGBA,gl.UNSIGNED_BYTE,null);
                else gl.texImage3D(target,0,gl.RGBA8,2,2,2,0,gl.RGBA,gl.UNSIGNED_BYTE,null);
                let attach=()=>{if(kind===0)gl.framebufferTexture2D(gl.FRAMEBUFFER,gl.COLOR_ATTACHMENT0,gl.TEXTURE_2D,t,0);
                    else gl.framebufferTextureLayer(gl.FRAMEBUFFER,gl.COLOR_ATTACHMENT0,t,0,1);};
                let read=gl.createFramebuffer(),draw=gl.createFramebuffer(),other=gl.createFramebuffer();
                for(let f of [read,draw,other]){gl.bindFramebuffer(gl.FRAMEBUFFER,f);attach();}
                gl.bindFramebuffer(gl.READ_FRAMEBUFFER,read);gl.bindFramebuffer(gl.DRAW_FRAMEBUFFER,draw);gl.deleteTexture(t);
                let readNone=gl.getFramebufferAttachmentParameter(gl.READ_FRAMEBUFFER,gl.COLOR_ATTACHMENT0,gl.FRAMEBUFFER_ATTACHMENT_OBJECT_TYPE)===gl.NONE;
                let drawNone=gl.getFramebufferAttachmentParameter(gl.DRAW_FRAMEBUFFER,gl.COLOR_ATTACHMENT0,gl.FRAMEBUFFER_ATTACHMENT_OBJECT_TYPE)===gl.NONE;
                let readMissing=gl.checkFramebufferStatus(gl.READ_FRAMEBUFFER)===gl.FRAMEBUFFER_INCOMPLETE_MISSING_ATTACHMENT;
                let drawMissing=gl.checkFramebufferStatus(gl.DRAW_FRAMEBUFFER)===gl.FRAMEBUFFER_INCOMPLETE_MISSING_ATTACHMENT;
                gl.bindFramebuffer(gl.FRAMEBUFFER,other);
                let otherRetains=gl.getFramebufferAttachmentParameter(gl.FRAMEBUFFER,gl.COLOR_ATTACHMENT0,gl.FRAMEBUFFER_ATTACHMENT_OBJECT_NAME)===t;
                let otherComplete=gl.checkFramebufferStatus(gl.FRAMEBUFFER)===gl.FRAMEBUFFER_COMPLETE;
                gl.clearColor(0,1,0,1);gl.clear(gl.COLOR_BUFFER_BIT);let pixel=new Uint8Array(4);gl.readPixels(0,0,1,1,gl.RGBA,gl.UNSIGNED_BYTE,pixel);
                return [readNone,drawNone,readMissing,drawMissing,otherRetains,otherComplete,!gl.isTexture(t),Array.from(pixel).join(','),gl.getError()].join(':');})()
                """.Replace("__KIND__", kind.ToString(System.Globalization.CultureInfo.InvariantCulture), StringComparison.Ordinal);
            return session.EvaluateJavaScript(check, ScriptTimeout).Text;
        }
        finally
        {
            File.Delete(path);
        }
    }
}

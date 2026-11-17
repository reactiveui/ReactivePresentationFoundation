// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Browser.Servo.Engine.Tests;

/// <summary>Checks framebuffer attachments backed by layered textures.</summary>
public sealed partial class ServoFramebufferStateEngineTests
{
    /// <summary>Attaches, renders, checks bounds, and detaches a texture layer.</summary>
    /// <param name="array">Whether to use a 2D array instead of a 3D texture.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task FramebufferTextureLayerTracksAttachment(bool array)
    {
        var result = await ServoEngineThread.InvokeAsync(() => ReadLayerAttachment(array));
        await Assert.That(result).IsEqualTo("0:true:true:255,0,0,255:0:0:true:0:0:true:true:0");
    }

    /// <summary>Refreshes each framebuffer when a shared texture loses and regains a layer.</summary>
    /// <param name="array">Whether to use a 2D array instead of a 3D texture.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task SharedLayerFramebuffersTrackImageDepth(bool array)
    {
        var result = await ServoEngineThread.InvokeAsync(() => ReadSharedLayerAttachment(array));
        await Assert.That(result).IsEqualTo("true:true:true:true:true:true:0");
    }

    /// <summary>Redefines a shared image while distinct read and draw framebuffers stay bound.</summary>
    /// <param name="array">Whether to use a 2D array texture.</param>
    /// <returns>The completeness states and the WebGL error.</returns>
    private static string? ReadSharedLayerAttachment(bool array)
    {
        var enginePath = Environment.GetEnvironmentVariable("RPF_SERVO_ENGINE_PATH");
        if (string.IsNullOrWhiteSpace(enginePath) || !Path.IsPathFullyQualified(enginePath))
        {
            throw new InvalidOperationException("Set RPF_SERVO_ENGINE_PATH to the absolute real Servo engine library path.");
        }

        var path = Path.Combine(Path.GetTempPath(), $"rpf-webgl-shared-layer-{Guid.NewGuid():N}.html");
        try
        {
            File.WriteAllText(path, "<!doctype html><canvas id='scene' width='64' height='64'></canvas>");
            using var session = new ServoBrowserSession(enginePath, ViewportExtent, ViewportExtent);
            var uri = new Uri(path);
            session.Load(uri);
            WaitForLoad(session, uri);
            var check = """
                (()=>{let gl=document.getElementById('scene').getContext('webgl2',{antialias:false});
                if(!gl)return 'no-context';let target=__ARRAY__?gl.TEXTURE_2D_ARRAY:gl.TEXTURE_3D;
                let texture=gl.createTexture();gl.bindTexture(target,texture);
                const image=depth=>gl.texImage3D(target,0,gl.RGBA8,2,2,depth,0,gl.RGBA,gl.UNSIGNED_BYTE,null);image(2);
                let first=gl.createFramebuffer(),second=gl.createFramebuffer();gl.bindFramebuffer(gl.FRAMEBUFFER,first);
                gl.framebufferTextureLayer(gl.FRAMEBUFFER,gl.COLOR_ATTACHMENT0,texture,0,1);
                let a=gl.checkFramebufferStatus(gl.FRAMEBUFFER)===gl.FRAMEBUFFER_COMPLETE;
                gl.bindFramebuffer(gl.FRAMEBUFFER,second);gl.framebufferTextureLayer(gl.FRAMEBUFFER,gl.COLOR_ATTACHMENT0,texture,0,1);
                let b=gl.checkFramebufferStatus(gl.FRAMEBUFFER)===gl.FRAMEBUFFER_COMPLETE;gl.bindFramebuffer(gl.READ_FRAMEBUFFER,first);
                image(1);let c=gl.checkFramebufferStatus(gl.READ_FRAMEBUFFER)===gl.FRAMEBUFFER_INCOMPLETE_ATTACHMENT;
                let d=gl.checkFramebufferStatus(gl.DRAW_FRAMEBUFFER)===gl.FRAMEBUFFER_INCOMPLETE_ATTACHMENT;
                image(2);let e=gl.checkFramebufferStatus(gl.READ_FRAMEBUFFER)===gl.FRAMEBUFFER_COMPLETE;
                let f=gl.checkFramebufferStatus(gl.DRAW_FRAMEBUFFER)===gl.FRAMEBUFFER_COMPLETE;
                return [a,b,c,d,e,f,gl.getError()].join(':');})()
                """.Replace("__ARRAY__", array ? JavaScriptTrue : JavaScriptFalse, StringComparison.Ordinal);
            return session.EvaluateJavaScript(check, ScriptTimeout).Text;
        }
        finally
        {
            File.Delete(path);
        }
    }

    /// <summary>Exercises a valid layer, an out-of-image layer, and a detached layer.</summary>
    /// <param name="array">Whether to use a 2D array texture.</param>
    /// <returns>Attachment, status, pixel and error observations.</returns>
    private static string? ReadLayerAttachment(bool array)
    {
        var enginePath = Environment.GetEnvironmentVariable("RPF_SERVO_ENGINE_PATH");
        if (string.IsNullOrWhiteSpace(enginePath) || !Path.IsPathFullyQualified(enginePath))
        {
            throw new InvalidOperationException("Set RPF_SERVO_ENGINE_PATH to the absolute real Servo engine library path.");
        }

        var path = Path.Combine(Path.GetTempPath(), $"rpf-webgl-layer-{Guid.NewGuid():N}.html");
        try
        {
            File.WriteAllText(path, "<!doctype html><canvas id='scene' width='64' height='64'></canvas>");
            using var session = new ServoBrowserSession(enginePath, ViewportExtent, ViewportExtent);
            var uri = new Uri(path);
            session.Load(uri);
            WaitForLoad(session, uri);
            var check = """
                (()=>{let gl=document.getElementById('scene').getContext('webgl2',{antialias:false});
                if(!gl)return 'no-context';let target=__ARRAY__?gl.TEXTURE_2D_ARRAY:gl.TEXTURE_3D;
                let texture=gl.createTexture();gl.bindTexture(target,texture);
                gl.texImage3D(target,0,gl.RGBA8,2,2,2,0,gl.RGBA,gl.UNSIGNED_BYTE,null);
                let framebuffer=gl.createFramebuffer();gl.bindFramebuffer(gl.FRAMEBUFFER,framebuffer);
                gl.framebufferTextureLayer(gl.FRAMEBUFFER,gl.COLOR_ATTACHMENT0,texture,0,1);
                let attachError=gl.getError(),complete=gl.checkFramebufferStatus(gl.FRAMEBUFFER)===gl.FRAMEBUFFER_COMPLETE;
                let layer=gl.getFramebufferAttachmentParameter(gl.FRAMEBUFFER,gl.COLOR_ATTACHMENT0,gl.FRAMEBUFFER_ATTACHMENT_TEXTURE_LAYER)===1;
                gl.clearColor(1,0,0,1);gl.clear(gl.COLOR_BUFFER_BIT);let pixel=new Uint8Array(4);
                gl.readPixels(0,0,1,1,gl.RGBA,gl.UNSIGNED_BYTE,pixel);let readError=gl.getError();
                gl.framebufferTextureLayer(gl.FRAMEBUFFER,gl.COLOR_ATTACHMENT0,texture,0,2);
                let boundsError=gl.getError(),incomplete=gl.checkFramebufferStatus(gl.FRAMEBUFFER)===gl.FRAMEBUFFER_INCOMPLETE_ATTACHMENT;
                let statusError=gl.getError();gl.framebufferTextureLayer(gl.FRAMEBUFFER,gl.COLOR_ATTACHMENT0,null,0,0);
                let detachError=gl.getError(),missing=gl.checkFramebufferStatus(gl.FRAMEBUFFER)===gl.FRAMEBUFFER_INCOMPLETE_MISSING_ATTACHMENT;
                let none=gl.getFramebufferAttachmentParameter(gl.FRAMEBUFFER,gl.COLOR_ATTACHMENT0,gl.FRAMEBUFFER_ATTACHMENT_OBJECT_TYPE)===gl.NONE;
                return [attachError,complete,layer,Array.from(pixel).join(','),readError,boundsError,incomplete,statusError,detachError,missing,none,gl.getError()].join(':');})()
                """.Replace("__ARRAY__", array ? JavaScriptTrue : JavaScriptFalse, StringComparison.Ordinal);
            return session.EvaluateJavaScript(check, ScriptTimeout).Text;
        }
        finally
        {
            File.Delete(path);
        }
    }
}

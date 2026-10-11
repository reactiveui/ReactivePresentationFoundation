// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Browser.Servo.Engine.Tests;

/// <summary>Checks depth and stencil texture layer identity.</summary>
public sealed partial class ServoFramebufferStateEngineTests
{
    /// <summary>Requires depth and stencil to refer to the same layer.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DepthAndStencilMustUseTheSameLayer()
    {
        var result = await ServoEngineThread.InvokeAsync(ReadLayerDepthStencilIdentity);
        await Assert.That(result).IsEqualTo("0:true:1282:true:0");
    }

    /// <summary>Changes distinct depth and stencil layers to the same image.</summary>
    /// <returns>The status and errors before and after the change.</returns>
    private static string? ReadLayerDepthStencilIdentity()
    {
        var enginePath = Environment.GetEnvironmentVariable("RPF_SERVO_ENGINE_PATH");
        if (string.IsNullOrWhiteSpace(enginePath) || !Path.IsPathFullyQualified(enginePath))
        {
            throw new InvalidOperationException("Set RPF_SERVO_ENGINE_PATH to the absolute real Servo engine library path.");
        }

        var path = Path.Combine(Path.GetTempPath(), $"rpf-webgl-layer-depth-{Guid.NewGuid():N}.html");
        try
        {
            File.WriteAllText(path, "<!doctype html><canvas id='scene' width='64' height='64'></canvas>");
            using var session = new ServoBrowserSession(enginePath, ViewportExtent, ViewportExtent);
            var uri = new Uri(path);
            session.Load(uri);
            WaitForLoad(session, uri);
            const string Check = """
                (()=>{let gl=document.getElementById('scene').getContext('webgl2',{antialias:false});
                if(!gl)return 'no-context';let texture=gl.createTexture();gl.bindTexture(gl.TEXTURE_2D_ARRAY,texture);
                gl.texStorage3D(gl.TEXTURE_2D_ARRAY,1,gl.DEPTH24_STENCIL8,2,2,2);
                let framebuffer=gl.createFramebuffer();gl.bindFramebuffer(gl.FRAMEBUFFER,framebuffer);
                gl.framebufferTextureLayer(gl.FRAMEBUFFER,gl.DEPTH_ATTACHMENT,texture,0,0);
                gl.framebufferTextureLayer(gl.FRAMEBUFFER,gl.STENCIL_ATTACHMENT,texture,0,1);
                gl.drawBuffers([gl.NONE]);gl.readBuffer(gl.NONE);let setup=gl.getError();
                let unsupported=gl.checkFramebufferStatus(gl.FRAMEBUFFER)===gl.FRAMEBUFFER_UNSUPPORTED;
                gl.getFramebufferAttachmentParameter(gl.FRAMEBUFFER,gl.DEPTH_STENCIL_ATTACHMENT,gl.FRAMEBUFFER_ATTACHMENT_OBJECT_TYPE);
                let differentError=gl.getError();
                gl.framebufferTextureLayer(gl.FRAMEBUFFER,gl.STENCIL_ATTACHMENT,texture,0,0);
                let complete=gl.checkFramebufferStatus(gl.FRAMEBUFFER)===gl.FRAMEBUFFER_COMPLETE;
                return [setup,unsupported,differentError,complete,gl.getError()].join(':');})()
                """;
            return session.EvaluateJavaScript(Check, ScriptTimeout).Text;
        }
        finally
        {
            File.Delete(path);
        }
    }
}

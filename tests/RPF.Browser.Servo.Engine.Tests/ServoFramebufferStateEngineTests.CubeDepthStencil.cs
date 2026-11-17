// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Browser.Servo.Engine.Tests;

/// <summary>Checks depth and stencil attachment image identity.</summary>
public sealed partial class ServoFramebufferStateEngineTests
{
    /// <summary>Requires depth and stencil attachments to reference the same cube image.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CubeDepthAndStencilMustUseTheSameFace()
    {
        var result = await ServoEngineThread.InvokeAsync(ReadCubeDepthStencilIdentity);
        await Assert.That(result).IsEqualTo("true:1282:true:0");
    }

    /// <summary>Changes distinct depth and stencil cube faces to the same image.</summary>
    /// <returns>The status and errors before and after the change.</returns>
    private static string? ReadCubeDepthStencilIdentity()
    {
        var enginePath = Environment.GetEnvironmentVariable("RPF_SERVO_ENGINE_PATH");
        if (string.IsNullOrWhiteSpace(enginePath) || !Path.IsPathFullyQualified(enginePath))
        {
            throw new InvalidOperationException("Set RPF_SERVO_ENGINE_PATH to the absolute real Servo engine library path.");
        }

        var path = Path.Combine(Path.GetTempPath(), $"rpf-webgl-cube-depth-{Guid.NewGuid():N}.html");
        try
        {
            File.WriteAllText(path, "<!doctype html><canvas id='scene' width='64' height='64'></canvas>");
            using var session = new ServoBrowserSession(enginePath, ViewportExtent, ViewportExtent);
            var uri = new Uri(path);
            session.Load(uri);
            WaitForLoad(session, uri);
            const string Check = """
                (()=>{let gl=document.getElementById('scene').getContext('webgl2',{antialias:false});
                if(!gl)return 'no-context';let texture=gl.createTexture();gl.bindTexture(gl.TEXTURE_CUBE_MAP,texture);
                for(let i=0;i<6;i++)gl.texImage2D(gl.TEXTURE_CUBE_MAP_POSITIVE_X+i,0,gl.DEPTH24_STENCIL8,2,2,0,gl.DEPTH_STENCIL,gl.UNSIGNED_INT_24_8,null);
                let framebuffer=gl.createFramebuffer();gl.bindFramebuffer(gl.FRAMEBUFFER,framebuffer);
                gl.framebufferTexture2D(gl.FRAMEBUFFER,gl.DEPTH_ATTACHMENT,gl.TEXTURE_CUBE_MAP_POSITIVE_X,texture,0);
                gl.framebufferTexture2D(gl.FRAMEBUFFER,gl.STENCIL_ATTACHMENT,gl.TEXTURE_CUBE_MAP_NEGATIVE_X,texture,0);
                gl.drawBuffers([gl.NONE]);gl.readBuffer(gl.NONE);
                let unsupported=gl.checkFramebufferStatus(gl.FRAMEBUFFER)===gl.FRAMEBUFFER_UNSUPPORTED;
                gl.getFramebufferAttachmentParameter(gl.FRAMEBUFFER,gl.DEPTH_STENCIL_ATTACHMENT,gl.FRAMEBUFFER_ATTACHMENT_OBJECT_TYPE);
                let differentError=gl.getError();
                gl.framebufferTexture2D(gl.FRAMEBUFFER,gl.STENCIL_ATTACHMENT,gl.TEXTURE_CUBE_MAP_POSITIVE_X,texture,0);
                let complete=gl.checkFramebufferStatus(gl.FRAMEBUFFER)===gl.FRAMEBUFFER_COMPLETE;
                return [unsupported,differentError,complete,gl.getError()].join(':');})()
                """;
            return session.EvaluateJavaScript(Check, ScriptTimeout).Text;
        }
        finally
        {
            File.Delete(path);
        }
    }
}

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Browser.Servo.Engine.Tests;

/// <summary>Checks invalid texture layer attachments.</summary>
public sealed partial class ServoFramebufferStateEngineTests
{
    /// <summary>Rejects a deleted texture without replacing the current attachment.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DeletedLayerTextureDoesNotReplaceAttachment()
    {
        var result = await ServoEngineThread.InvokeAsync(ReadDeletedLayerAttachment);
        await Assert.That(result).IsEqualTo("1282:true:true:0");
    }

    /// <summary>Attempts to attach a deleted texture over a valid one.</summary>
    /// <returns>The error and the retained attachment state.</returns>
    private static string? ReadDeletedLayerAttachment()
    {
        var enginePath = Environment.GetEnvironmentVariable("RPF_SERVO_ENGINE_PATH");
        if (string.IsNullOrWhiteSpace(enginePath) || !Path.IsPathFullyQualified(enginePath))
        {
            throw new InvalidOperationException("Set RPF_SERVO_ENGINE_PATH to the absolute real Servo engine library path.");
        }

        var path = Path.Combine(Path.GetTempPath(), $"rpf-webgl-layer-invalid-{Guid.NewGuid():N}.html");
        try
        {
            File.WriteAllText(path, "<!doctype html><canvas id='scene' width='64' height='64'></canvas>");
            using var session = new ServoBrowserSession(enginePath, ViewportExtent, ViewportExtent);
            var uri = new Uri(path);
            session.Load(uri);
            WaitForLoad(session, uri);
            const string Check = """
                (()=>{let gl=document.getElementById('scene').getContext('webgl2',{antialias:false});
                if(!gl)return 'no-context';const make=()=>{let t=gl.createTexture();gl.bindTexture(gl.TEXTURE_3D,t);
                    gl.texImage3D(gl.TEXTURE_3D,0,gl.RGBA8,2,2,2,0,gl.RGBA,gl.UNSIGNED_BYTE,null);return t;};
                let current=make(),deleted=make(),framebuffer=gl.createFramebuffer();gl.bindFramebuffer(gl.FRAMEBUFFER,framebuffer);
                gl.framebufferTextureLayer(gl.FRAMEBUFFER,gl.COLOR_ATTACHMENT0,current,0,0);gl.deleteTexture(deleted);
                gl.framebufferTextureLayer(gl.FRAMEBUFFER,gl.COLOR_ATTACHMENT0,deleted,0,0);let error=gl.getError();
                let retained=gl.getFramebufferAttachmentParameter(gl.FRAMEBUFFER,gl.COLOR_ATTACHMENT0,gl.FRAMEBUFFER_ATTACHMENT_OBJECT_NAME)===current;
                let complete=gl.checkFramebufferStatus(gl.FRAMEBUFFER)===gl.FRAMEBUFFER_COMPLETE;
                return [error,retained,complete,gl.getError()].join(':');})()
                """;
            return session.EvaluateJavaScript(Check, ScriptTimeout).Text;
        }
        finally
        {
            File.Delete(path);
        }
    }
}

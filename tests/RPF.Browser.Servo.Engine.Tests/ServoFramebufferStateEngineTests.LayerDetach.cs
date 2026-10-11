// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Browser.Servo.Engine.Tests;

/// <summary>Checks shared layered texture detach behavior.</summary>
public sealed partial class ServoFramebufferStateEngineTests
{
    /// <summary>Detaching one framebuffer leaves the other tracking texture changes.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DetachingSharedLayerKeepsOtherFramebufferCurrent()
    {
        var result = await ServoEngineThread.InvokeAsync(ReadSharedLayerDetach);
        await Assert.That(result).IsEqualTo("true:true:true:true:0");
    }

    /// <summary>Detaches the draw target and changes the shared read texture's depth.</summary>
    /// <returns>The framebuffer states, object query and WebGL error.</returns>
    private static string? ReadSharedLayerDetach()
    {
        var enginePath = Environment.GetEnvironmentVariable("RPF_SERVO_ENGINE_PATH");
        if (string.IsNullOrWhiteSpace(enginePath) || !Path.IsPathFullyQualified(enginePath))
        {
            throw new InvalidOperationException("Set RPF_SERVO_ENGINE_PATH to the absolute real Servo engine library path.");
        }

        var path = Path.Combine(Path.GetTempPath(), $"rpf-webgl-layer-detach-{Guid.NewGuid():N}.html");
        try
        {
            File.WriteAllText(path, "<!doctype html><canvas id='scene' width='64' height='64'></canvas>");
            using var session = new ServoBrowserSession(enginePath, ViewportExtent, ViewportExtent);
            var uri = new Uri(path);
            session.Load(uri);
            WaitForLoad(session, uri);
            const string Check = """
                (()=>{let gl=document.getElementById('scene').getContext('webgl2',{antialias:false});
                if(!gl)return 'no-context';let texture=gl.createTexture();gl.bindTexture(gl.TEXTURE_3D,texture);
                const image=depth=>gl.texImage3D(gl.TEXTURE_3D,0,gl.RGBA8,2,2,depth,0,gl.RGBA,gl.UNSIGNED_BYTE,null);image(2);
                let first=gl.createFramebuffer(),second=gl.createFramebuffer();gl.bindFramebuffer(gl.FRAMEBUFFER,first);
                gl.framebufferTextureLayer(gl.FRAMEBUFFER,gl.COLOR_ATTACHMENT0,texture,0,1);
                gl.bindFramebuffer(gl.FRAMEBUFFER,second);gl.framebufferTextureLayer(gl.FRAMEBUFFER,gl.COLOR_ATTACHMENT0,texture,0,1);
                gl.bindFramebuffer(gl.READ_FRAMEBUFFER,first);gl.framebufferTextureLayer(gl.DRAW_FRAMEBUFFER,gl.COLOR_ATTACHMENT0,null,0,0);
                let missing=gl.checkFramebufferStatus(gl.DRAW_FRAMEBUFFER)===gl.FRAMEBUFFER_INCOMPLETE_MISSING_ATTACHMENT;
                let none=gl.getFramebufferAttachmentParameter(gl.DRAW_FRAMEBUFFER,gl.COLOR_ATTACHMENT0,gl.FRAMEBUFFER_ATTACHMENT_OBJECT_TYPE)===gl.NONE;
                image(1);let incomplete=gl.checkFramebufferStatus(gl.READ_FRAMEBUFFER)===gl.FRAMEBUFFER_INCOMPLETE_ATTACHMENT;
                image(2);let complete=gl.checkFramebufferStatus(gl.READ_FRAMEBUFFER)===gl.FRAMEBUFFER_COMPLETE;
                return [missing,none,incomplete,complete,gl.getError()].join(':');})()
                """;
            return session.EvaluateJavaScript(Check, ScriptTimeout).Text;
        }
        finally
        {
            File.Delete(path);
        }
    }
}

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Browser.Servo.Engine.Tests;

/// <summary>Checks texture-layer API boundary validation.</summary>
public sealed partial class ServoFramebufferStateEngineTests
{
    /// <summary>Accepts inclusive implementation limits and rejects values beyond them.</summary>
    /// <param name="array">Whether to use a 2D array rather than a 3D texture.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task FramebufferTextureLayerHonorsLimits(bool array)
    {
        var result = await ServoEngineThread.InvokeAsync(() => ReadLayerLimits(array));
        await Assert.That(result).IsEqualTo("0:true:0:true:1281:1281:1281:1281:true:0:true:0");
    }

    /// <summary>Tests accepted and rejected image levels and layer indices.</summary>
    /// <param name="array">Whether to use a 2D array texture.</param>
    /// <returns>Errors and status at the specified boundaries.</returns>
    private static string? ReadLayerLimits(bool array)
    {
        var enginePath = Environment.GetEnvironmentVariable("RPF_SERVO_ENGINE_PATH");
        if (string.IsNullOrWhiteSpace(enginePath) || !Path.IsPathFullyQualified(enginePath))
        {
            throw new InvalidOperationException("Set RPF_SERVO_ENGINE_PATH to the absolute real Servo engine library path.");
        }

        var path = Path.Combine(Path.GetTempPath(), $"rpf-webgl-layer-limits-{Guid.NewGuid():N}.html");
        try
        {
            File.WriteAllText(path, "<!doctype html><canvas id='scene' width='64' height='64'></canvas>");
            using var session = new ServoBrowserSession(enginePath, ViewportExtent, ViewportExtent);
            var uri = new Uri(path);
            session.Load(uri);
            WaitForLoad(session, uri);
            var check = """
                (()=>{let gl=document.getElementById('scene').getContext('webgl2',{antialias:false});
                if(!gl)return 'no-context';let array=__ARRAY__,target=array?gl.TEXTURE_2D_ARRAY:gl.TEXTURE_3D;
                let maxSize=gl.getParameter(array?gl.MAX_TEXTURE_SIZE:gl.MAX_3D_TEXTURE_SIZE);
                let maxLayer=gl.getParameter(array?gl.MAX_ARRAY_TEXTURE_LAYERS:gl.MAX_3D_TEXTURE_SIZE),maxLevel=Math.floor(Math.log2(maxSize));
                let texture=gl.createTexture();gl.bindTexture(target,texture);gl.texImage3D(target,0,gl.RGBA8,1,1,1,0,gl.RGBA,gl.UNSIGNED_BYTE,null);
                let framebuffer=gl.createFramebuffer();gl.bindFramebuffer(gl.FRAMEBUFFER,framebuffer);
                const attach=(level,layer)=>gl.framebufferTextureLayer(gl.FRAMEBUFFER,gl.COLOR_ATTACHMENT0,texture,level,layer);
                attach(maxLevel,0);let a=gl.getError(),b=gl.checkFramebufferStatus(gl.FRAMEBUFFER)===gl.FRAMEBUFFER_INCOMPLETE_ATTACHMENT;
                attach(0,maxLayer-1);let c=gl.getError(),d=gl.checkFramebufferStatus(gl.FRAMEBUFFER)===gl.FRAMEBUFFER_INCOMPLETE_ATTACHMENT;
                attach(-1,0);let e=gl.getError();attach(maxLevel+1,0);let f=gl.getError();
                attach(0,-1);let g=gl.getError();attach(0,maxLayer);let h=gl.getError();
                let unchanged=gl.getFramebufferAttachmentParameter(gl.FRAMEBUFFER,gl.COLOR_ATTACHMENT0,gl.FRAMEBUFFER_ATTACHMENT_TEXTURE_LAYER)===maxLayer-1;
                gl.framebufferTextureLayer(gl.FRAMEBUFFER,gl.COLOR_ATTACHMENT0,null,0,0);
                let i=gl.getError(),j=gl.checkFramebufferStatus(gl.FRAMEBUFFER)===gl.FRAMEBUFFER_INCOMPLETE_MISSING_ATTACHMENT;
                return [a,b,c,d,e,f,g,h,unchanged,i,j,gl.getError()].join(':');})()
                """.Replace("__ARRAY__", array ? JavaScriptTrue : JavaScriptFalse, StringComparison.Ordinal);
            return session.EvaluateJavaScript(check, ScriptTimeout).Text;
        }
        finally
        {
            File.Delete(path);
        }
    }
}

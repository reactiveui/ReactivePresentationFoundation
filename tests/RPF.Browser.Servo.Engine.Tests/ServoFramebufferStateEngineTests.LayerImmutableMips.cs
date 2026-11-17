// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Browser.Servo.Engine.Tests;

/// <summary>Checks layered immutable texture storage.</summary>
public sealed partial class ServoFramebufferStateEngineTests
{
    /// <summary>Does not invent mip levels beyond immutable texture storage.</summary>
    /// <param name="array">Whether to use a 2D array rather than a 3D texture.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task GeneratedMipmapsRespectImmutableLevelCount(bool array)
    {
        var result = await ServoEngineThread.InvokeAsync(() => ReadPartialImmutableMipmaps(array));
        await Assert.That(result).IsEqualTo("0:0:true:0");
    }

    /// <summary>Generates mipmaps for storage containing only its base level.</summary>
    /// <param name="array">Whether to use a 2D array texture.</param>
    /// <returns>The errors and framebuffer status for an unallocated level.</returns>
    private static string? ReadPartialImmutableMipmaps(bool array)
    {
        var enginePath = Environment.GetEnvironmentVariable("RPF_SERVO_ENGINE_PATH");
        if (string.IsNullOrWhiteSpace(enginePath) || !Path.IsPathFullyQualified(enginePath))
        {
            throw new InvalidOperationException("Set RPF_SERVO_ENGINE_PATH to the absolute real Servo engine library path.");
        }

        var path = Path.Combine(Path.GetTempPath(), $"rpf-webgl-layer-partial-{Guid.NewGuid():N}.html");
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
                let texture=gl.createTexture();gl.bindTexture(target,texture);gl.texStorage3D(target,1,gl.RGBA8,4,4,2);
                gl.generateMipmap(target);let setup=gl.getError(),framebuffer=gl.createFramebuffer();gl.bindFramebuffer(gl.FRAMEBUFFER,framebuffer);
                gl.framebufferTextureLayer(gl.FRAMEBUFFER,gl.COLOR_ATTACHMENT0,texture,1,0);let attach=gl.getError();
                let incomplete=gl.checkFramebufferStatus(gl.FRAMEBUFFER)===gl.FRAMEBUFFER_INCOMPLETE_ATTACHMENT;
                return [setup,attach,incomplete,gl.getError()].join(':');})()
                """.Replace("__ARRAY__", array ? JavaScriptTrue : JavaScriptFalse, StringComparison.Ordinal);
            return session.EvaluateJavaScript(check, ScriptTimeout).Text;
        }
        finally
        {
            File.Delete(path);
        }
    }
}

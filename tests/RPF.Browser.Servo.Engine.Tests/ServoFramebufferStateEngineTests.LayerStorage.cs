// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Browser.Servo.Engine.Tests;

/// <summary>Checks layered immutable texture storage.</summary>
public sealed partial class ServoFramebufferStateEngineTests
{
    /// <summary>Keeps array layer counts constant and reduces 3D depth in mipmaps.</summary>
    /// <param name="array">Whether to use a 2D array rather than a 3D texture.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ImmutableLayerStorageUsesTargetMipDepth(bool array)
    {
        var result = await ServoEngineThread.InvokeAsync(() => ReadImmutableLayerDepth(array));
        await Assert.That(result).IsEqualTo("0:true:0");
    }

    /// <summary>Tracks the layers of generated mipmaps for each texture target.</summary>
    /// <param name="array">Whether to use a 2D array rather than a 3D texture.</param>
    /// <param name="width">The width and height of the base image.</param>
    /// <param name="depth">The depth or array layer count of the base image.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false, 4, 2)]
    [Arguments(true, 4, 2)]
    [Arguments(false, 2, 4)]
    [Arguments(true, 2, 4)]
    [Arguments(false, 3, 3)]
    [Arguments(true, 3, 3)]
    public async Task GeneratedLayerMipmapsUseTargetDepth(bool array, int width, int depth)
    {
        var result = await ServoEngineThread.InvokeAsync(() => ReadGeneratedLayerDepth(array, width, depth));
        await Assert.That(result).IsEqualTo("0:true:true:0");
    }

    /// <summary>Attaches generated mip levels with differing layer counts.</summary>
    /// <param name="array">Whether to use a 2D array texture.</param>
    /// <param name="width">The width and height of the base image.</param>
    /// <param name="depth">The depth or array layer count of the base image.</param>
    /// <returns>The errors and expected status of each generated image.</returns>
    private static string? ReadGeneratedLayerDepth(bool array, int width, int depth)
    {
        var enginePath = Environment.GetEnvironmentVariable("RPF_SERVO_ENGINE_PATH");
        if (string.IsNullOrWhiteSpace(enginePath) || !Path.IsPathFullyQualified(enginePath))
        {
            throw new InvalidOperationException("Set RPF_SERVO_ENGINE_PATH to the absolute real Servo engine library path.");
        }

        var path = Path.Combine(Path.GetTempPath(), $"rpf-webgl-layer-mipmap-{Guid.NewGuid():N}.html");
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
                let texture=gl.createTexture();gl.bindTexture(target,texture);
                gl.texImage3D(target,0,gl.RGBA8,__WIDTH__,__WIDTH__,__DEPTH__,0,gl.RGBA,gl.UNSIGNED_BYTE,null);gl.generateMipmap(target);
                let setup=gl.getError(),framebuffer=gl.createFramebuffer();gl.bindFramebuffer(gl.FRAMEBUFFER,framebuffer);
                gl.framebufferTextureLayer(gl.FRAMEBUFFER,gl.COLOR_ATTACHMENT0,texture,1,1);
                let first=gl.checkFramebufferStatus(gl.FRAMEBUFFER)===((array||__DEPTH__>=4)?gl.FRAMEBUFFER_COMPLETE:gl.FRAMEBUFFER_INCOMPLETE_ATTACHMENT);
                gl.framebufferTextureLayer(gl.FRAMEBUFFER,gl.COLOR_ATTACHMENT0,texture,2,0);
                let last=gl.checkFramebufferStatus(gl.FRAMEBUFFER)===((__WIDTH__<4&&(array||__DEPTH__<4))?gl.FRAMEBUFFER_INCOMPLETE_ATTACHMENT:gl.FRAMEBUFFER_COMPLETE);
                return [setup,first,last,gl.getError()].join(':');})()
                """.Replace("__ARRAY__", array ? JavaScriptTrue : JavaScriptFalse, StringComparison.Ordinal)
                    .Replace("__WIDTH__", width.ToString(System.Globalization.CultureInfo.InvariantCulture), StringComparison.Ordinal)
                    .Replace("__DEPTH__", depth.ToString(System.Globalization.CultureInfo.InvariantCulture), StringComparison.Ordinal);
            return session.EvaluateJavaScript(check, ScriptTimeout).Text;
        }
        finally
        {
            File.Delete(path);
        }
    }

    /// <summary>Attaches layer one of the second mip level.</summary>
    /// <param name="array">Whether to use a 2D array texture.</param>
    /// <returns>The call error, expected completeness and query error.</returns>
    private static string? ReadImmutableLayerDepth(bool array)
    {
        var enginePath = Environment.GetEnvironmentVariable("RPF_SERVO_ENGINE_PATH");
        if (string.IsNullOrWhiteSpace(enginePath) || !Path.IsPathFullyQualified(enginePath))
        {
            throw new InvalidOperationException("Set RPF_SERVO_ENGINE_PATH to the absolute real Servo engine library path.");
        }

        var path = Path.Combine(Path.GetTempPath(), $"rpf-webgl-layer-storage-{Guid.NewGuid():N}.html");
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
                let texture=gl.createTexture();gl.bindTexture(target,texture);gl.texStorage3D(target,2,gl.RGBA8,2,2,2);
                let framebuffer=gl.createFramebuffer();gl.bindFramebuffer(gl.FRAMEBUFFER,framebuffer);
                gl.framebufferTextureLayer(gl.FRAMEBUFFER,gl.COLOR_ATTACHMENT0,texture,1,1);
                let error=gl.getError(),status=gl.checkFramebufferStatus(gl.FRAMEBUFFER);
                let expected=status===(array?gl.FRAMEBUFFER_COMPLETE:gl.FRAMEBUFFER_INCOMPLETE_ATTACHMENT);
                return [error,expected,gl.getError()].join(':');})()
                """.Replace("__ARRAY__", array ? JavaScriptTrue : JavaScriptFalse, StringComparison.Ordinal);
            return session.EvaluateJavaScript(check, ScriptTimeout).Text;
        }
        finally
        {
            File.Delete(path);
        }
    }
}

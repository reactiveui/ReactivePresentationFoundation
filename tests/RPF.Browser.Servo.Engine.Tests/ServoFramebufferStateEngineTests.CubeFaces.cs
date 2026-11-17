// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Browser.Servo.Engine.Tests;

/// <summary>Checks framebuffer attachments backed by individual cube-map faces.</summary>
public sealed partial class ServoFramebufferStateEngineTests
{
    /// <summary>Rejects an attachment when the other cube-map faces are undefined.</summary>
    /// <param name="faceOffset">The cube face index starting at positive X.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(0)]
    [Arguments(1)]
    [Arguments(2)]
    [Arguments(3)]
    [Arguments(4)]
    [Arguments(5)]
    public async Task FramebufferRejectsIncompleteCube(int faceOffset)
    {
        var result = await ServoEngineThread.InvokeAsync(() => ReadCubeFace(faceOffset));
        await Assert.That(result).IsEqualTo("false:true:true:1286:0,0,0,0:1286");
    }

    /// <summary>Checks a cube with all faces defined as a backend rendering control.</summary>
    /// <returns>The asynchronous assertions.</returns>
    /// <param name="faceOffset">The cube face index starting at positive X.</param>
    [Test]
    [Arguments(0)]
    [Arguments(1)]
    [Arguments(2)]
    [Arguments(3)]
    [Arguments(4)]
    [Arguments(5)]
    public async Task FramebufferRendersCompleteCube(int faceOffset)
    {
        var result = await ServoEngineThread.InvokeAsync(() => ReadCubeFace(faceOffset, completeCube: true));
        await Assert.That(result).IsEqualTo("true:false:true:0:255,0,0,255:0");
    }

    /// <summary>Recomputes framebuffer completeness when a different cube face changes.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FramebufferTracksCubeCompletenessChanges()
    {
        var result = await ServoEngineThread.InvokeAsync(ReadCubeCompletenessTransition);
        await Assert.That(result).IsEqualTo("true:true:true:true:true:true:0");
    }

    /// <summary>Changes and restores one cube face while another face remains attached.</summary>
    /// <returns>The observed framebuffer states and WebGL error.</returns>
    private static string? ReadCubeCompletenessTransition()
    {
        var enginePath = Environment.GetEnvironmentVariable("RPF_SERVO_ENGINE_PATH");
        if (string.IsNullOrWhiteSpace(enginePath) || !Path.IsPathFullyQualified(enginePath))
        {
            throw new InvalidOperationException("Set RPF_SERVO_ENGINE_PATH to the absolute real Servo engine library path.");
        }

        var path = Path.Combine(Path.GetTempPath(), $"rpf-webgl-cube-transition-{Guid.NewGuid():N}.html");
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
                for(let i=0;i<6;i++)gl.texImage2D(gl.TEXTURE_CUBE_MAP_POSITIVE_X+i,0,gl.RGBA8,2,2,0,gl.RGBA,gl.UNSIGNED_BYTE,null);
                let framebuffer=gl.createFramebuffer();gl.bindFramebuffer(gl.FRAMEBUFFER,framebuffer);
                gl.framebufferTexture2D(gl.FRAMEBUFFER,gl.COLOR_ATTACHMENT0,gl.TEXTURE_CUBE_MAP_NEGATIVE_X,texture,0);
                let initial=gl.checkFramebufferStatus(gl.FRAMEBUFFER)===gl.FRAMEBUFFER_COMPLETE;
                let second=gl.createFramebuffer();gl.bindFramebuffer(gl.FRAMEBUFFER,second);
                gl.framebufferTexture2D(gl.FRAMEBUFFER,gl.COLOR_ATTACHMENT0,gl.TEXTURE_CUBE_MAP_NEGATIVE_X,texture,0);
                let secondInitial=gl.checkFramebufferStatus(gl.FRAMEBUFFER)===gl.FRAMEBUFFER_COMPLETE;
                gl.bindFramebuffer(gl.READ_FRAMEBUFFER,framebuffer);
                gl.texImage2D(gl.TEXTURE_CUBE_MAP_POSITIVE_Y,0,gl.RGBA8,0,0,0,gl.RGBA,gl.UNSIGNED_BYTE,null);
                let incomplete=gl.checkFramebufferStatus(gl.DRAW_FRAMEBUFFER)===gl.FRAMEBUFFER_INCOMPLETE_ATTACHMENT;
                let firstIncomplete=gl.checkFramebufferStatus(gl.READ_FRAMEBUFFER)===gl.FRAMEBUFFER_INCOMPLETE_ATTACHMENT;
                gl.texImage2D(gl.TEXTURE_CUBE_MAP_POSITIVE_Y,0,gl.RGBA8,2,2,0,gl.RGBA,gl.UNSIGNED_BYTE,null);
                let restored=gl.checkFramebufferStatus(gl.READ_FRAMEBUFFER)===gl.FRAMEBUFFER_COMPLETE;
                let secondRestored=gl.checkFramebufferStatus(gl.DRAW_FRAMEBUFFER)===gl.FRAMEBUFFER_COMPLETE;
                return [initial,secondInitial,incomplete,firstIncomplete,restored,secondRestored,gl.getError()].join(':');})()
                """;
            return session.EvaluateJavaScript(Check, ScriptTimeout).Text;
        }
        finally
        {
            File.Delete(path);
        }
    }

    /// <summary>Attaches a cube face, clears it, and reads its pixel.</summary>
    /// <param name="faceOffset">The selected face offset.</param>
    /// <param name="completeCube">Whether to define every face before attachment.</param>
    /// <returns>Completeness, attachment query, errors and the rendered pixel.</returns>
    private static string? ReadCubeFace(int faceOffset, bool completeCube = false)
    {
        var enginePath = Environment.GetEnvironmentVariable("RPF_SERVO_ENGINE_PATH");
        if (string.IsNullOrWhiteSpace(enginePath) || !Path.IsPathFullyQualified(enginePath))
        {
            throw new InvalidOperationException("Set RPF_SERVO_ENGINE_PATH to the absolute real Servo engine library path.");
        }

        var path = Path.Combine(Path.GetTempPath(), $"rpf-webgl-cube-face-{Guid.NewGuid():N}.html");
        try
        {
            File.WriteAllText(path, "<!doctype html><canvas id='scene' width='64' height='64'></canvas>");
            using var session = new ServoBrowserSession(enginePath, ViewportExtent, ViewportExtent);
            var uri = new Uri(path);
            session.Load(uri);
            WaitForLoad(session, uri);
            var check = """
                (()=>{let gl=document.getElementById('scene').getContext('webgl2',{antialias:false});
                if(!gl)return 'no-context';let face=gl.TEXTURE_CUBE_MAP_POSITIVE_X+__FACE_INDEX__;
                let texture=gl.createTexture();gl.bindTexture(gl.TEXTURE_CUBE_MAP,texture);
                if(__COMPLETE_CUBE__)for(let i=0;i<6;i++)gl.texImage2D(gl.TEXTURE_CUBE_MAP_POSITIVE_X+i,0,gl.RGBA8,2,2,0,gl.RGBA,gl.UNSIGNED_BYTE,null);
                gl.texImage2D(face,0,gl.RGBA8,2,2,0,gl.RGBA,gl.UNSIGNED_BYTE,null);
                let framebuffer=gl.createFramebuffer();gl.bindFramebuffer(gl.FRAMEBUFFER,framebuffer);
                gl.framebufferTexture2D(gl.FRAMEBUFFER,gl.COLOR_ATTACHMENT0,face,texture,0);
                let status=gl.checkFramebufferStatus(gl.FRAMEBUFFER),complete=status===gl.FRAMEBUFFER_COMPLETE;
                let incomplete=status===gl.FRAMEBUFFER_INCOMPLETE_ATTACHMENT;
                let attached=gl.getFramebufferAttachmentParameter(gl.FRAMEBUFFER,gl.COLOR_ATTACHMENT0,gl.FRAMEBUFFER_ATTACHMENT_TEXTURE_CUBE_MAP_FACE)===face;
                gl.clearColor(1,0,0,1);gl.clear(gl.COLOR_BUFFER_BIT);let clear=gl.getError();
                let pixel=new Uint8Array(4);gl.readPixels(0,0,1,1,gl.RGBA,gl.UNSIGNED_BYTE,pixel);
                return [complete,incomplete,attached,clear,Array.from(pixel).join(','),gl.getError()].join(':');})()
                """.Replace("__FACE_INDEX__", faceOffset.ToString(System.Globalization.CultureInfo.InvariantCulture), StringComparison.Ordinal)
                    .Replace("__COMPLETE_CUBE__", completeCube ? JavaScriptTrue : JavaScriptFalse, StringComparison.Ordinal);
            return session.EvaluateJavaScript(check, ScriptTimeout).Text;
        }
        finally
        {
            File.Delete(path);
        }
    }
}

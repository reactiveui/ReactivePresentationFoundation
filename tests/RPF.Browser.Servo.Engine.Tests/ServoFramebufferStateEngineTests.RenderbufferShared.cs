// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Browser.Servo.Engine.Tests;

/// <summary>Checks storage changes shared between renderbuffer attachments.</summary>
public sealed partial class ServoFramebufferStateEngineTests
{
    /// <summary>Updates both read and draw framebuffer completeness when storage changes.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RenderbufferStorageUpdatesSharedFramebuffers()
    {
        var result = await ServoEngineThread.InvokeAsync(ReadSharedRenderbufferResize);
        await Assert.That(result).IsEqualTo("true:true:true:true:true:true:0");
    }

    /// <summary>Keeps the remaining framebuffer current after detaching a shared renderbuffer.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DetachedRenderbufferStillUpdatesOtherFramebuffer()
    {
        var result = await ServoEngineThread.InvokeAsync(ReadDetachedRenderbufferResize);
        await Assert.That(result).IsEqualTo("true:true:true:0");
    }

    /// <summary>Detaches the draw target before changing shared renderbuffer storage.</summary>
    /// <returns>Detached, incomplete, restored, and error observations.</returns>
    private static string? ReadDetachedRenderbufferResize()
    {
        var enginePath = Environment.GetEnvironmentVariable("RPF_SERVO_ENGINE_PATH");
        if (string.IsNullOrWhiteSpace(enginePath) || !Path.IsPathFullyQualified(enginePath))
        {
            throw new InvalidOperationException("Set RPF_SERVO_ENGINE_PATH to the absolute real Servo engine library path.");
        }

        var path = Path.Combine(Path.GetTempPath(), $"rpf-webgl-detached-renderbuffer-{Guid.NewGuid():N}.html");
        try
        {
            File.WriteAllText(path, "<!doctype html><canvas id='scene' width='64' height='64'></canvas>");
            using var session = new ServoBrowserSession(enginePath, ViewportExtent, ViewportExtent);
            var uri = new Uri(path);
            session.Load(uri);
            WaitForLoad(session, uri);
            const string Check = """
                (()=>{let gl=document.getElementById('scene').getContext('webgl2',{antialias:false});
                if(!gl)return 'no-context';let rb=gl.createRenderbuffer();gl.bindRenderbuffer(gl.RENDERBUFFER,rb);
                gl.renderbufferStorage(gl.RENDERBUFFER,gl.RGBA4,1,1);let read=gl.createFramebuffer(),draw=gl.createFramebuffer();
                for(let f of [read,draw]){gl.bindFramebuffer(gl.FRAMEBUFFER,f);gl.framebufferRenderbuffer(gl.FRAMEBUFFER,gl.COLOR_ATTACHMENT0,gl.RENDERBUFFER,rb);}
                gl.bindFramebuffer(gl.READ_FRAMEBUFFER,read);gl.framebufferRenderbuffer(gl.DRAW_FRAMEBUFFER,gl.COLOR_ATTACHMENT0,gl.RENDERBUFFER,null);
                let missing=gl.checkFramebufferStatus(gl.DRAW_FRAMEBUFFER)===gl.FRAMEBUFFER_INCOMPLETE_MISSING_ATTACHMENT;
                gl.renderbufferStorage(gl.RENDERBUFFER,gl.RGBA4,0,0);
                let incomplete=gl.checkFramebufferStatus(gl.READ_FRAMEBUFFER)===gl.FRAMEBUFFER_INCOMPLETE_ATTACHMENT;
                gl.renderbufferStorage(gl.RENDERBUFFER,gl.RGBA4,1,1);
                let complete=gl.checkFramebufferStatus(gl.READ_FRAMEBUFFER)===gl.FRAMEBUFFER_COMPLETE;
                return [missing,incomplete,complete,gl.getError()].join(':');})()
                """;
            return session.EvaluateJavaScript(Check, ScriptTimeout).Text;
        }
        finally
        {
            File.Delete(path);
        }
    }

    /// <summary>Changes storage while separate read and draw framebuffers share it.</summary>
    /// <returns>Completeness before, during and after the storage change.</returns>
    private static string? ReadSharedRenderbufferResize()
    {
        var enginePath = Environment.GetEnvironmentVariable("RPF_SERVO_ENGINE_PATH");
        if (string.IsNullOrWhiteSpace(enginePath) || !Path.IsPathFullyQualified(enginePath))
        {
            throw new InvalidOperationException("Set RPF_SERVO_ENGINE_PATH to the absolute real Servo engine library path.");
        }

        var path = Path.Combine(Path.GetTempPath(), $"rpf-webgl-shared-renderbuffer-{Guid.NewGuid():N}.html");
        try
        {
            File.WriteAllText(path, "<!doctype html><canvas id='scene' width='64' height='64'></canvas>");
            using var session = new ServoBrowserSession(enginePath, ViewportExtent, ViewportExtent);
            var uri = new Uri(path);
            session.Load(uri);
            WaitForLoad(session, uri);
            const string Check = """
                (()=>{let gl=document.getElementById('scene').getContext('webgl2',{antialias:false});
                if(!gl)return 'no-context';let rb=gl.createRenderbuffer();gl.bindRenderbuffer(gl.RENDERBUFFER,rb);
                gl.renderbufferStorage(gl.RENDERBUFFER,gl.RGBA4,1,1);let read=gl.createFramebuffer(),draw=gl.createFramebuffer();
                for(let f of [read,draw]){gl.bindFramebuffer(gl.FRAMEBUFFER,f);gl.framebufferRenderbuffer(gl.FRAMEBUFFER,gl.COLOR_ATTACHMENT0,gl.RENDERBUFFER,rb);}
                gl.bindFramebuffer(gl.READ_FRAMEBUFFER,read);
                const status=target=>gl.checkFramebufferStatus(target),complete=gl.FRAMEBUFFER_COMPLETE,incomplete=gl.FRAMEBUFFER_INCOMPLETE_ATTACHMENT;
                let a=status(gl.READ_FRAMEBUFFER)===complete,b=status(gl.DRAW_FRAMEBUFFER)===complete;
                gl.renderbufferStorage(gl.RENDERBUFFER,gl.RGBA4,0,0);
                let c=status(gl.READ_FRAMEBUFFER)===incomplete,d=status(gl.DRAW_FRAMEBUFFER)===incomplete;
                gl.renderbufferStorage(gl.RENDERBUFFER,gl.RGBA4,1,1);
                let e=status(gl.READ_FRAMEBUFFER)===complete,f=status(gl.DRAW_FRAMEBUFFER)===complete;
                return [a,b,c,d,e,f,gl.getError()].join(':');})()
                """;
            return session.EvaluateJavaScript(Check, ScriptTimeout).Text;
        }
        finally
        {
            File.Delete(path);
        }
    }
}

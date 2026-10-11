// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Browser.Servo.Engine.Tests;

/// <summary>Checks unbound framebuffers sharing renderbuffer storage.</summary>
public sealed partial class ServoFramebufferStateEngineTests
{
    /// <summary>Refreshes attachments even when their framebuffers are unbound.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RenderbufferStorageUpdatesUnboundFramebuffers()
    {
        var result = await ServoEngineThread.InvokeAsync(ReadUnboundRenderbufferResize);
        await Assert.That(result).IsEqualTo("true:true:0");
    }

    /// <summary>Changes shared storage while neither framebuffer is bound.</summary>
    /// <returns>The incomplete and restored states and WebGL error.</returns>
    private static string? ReadUnboundRenderbufferResize()
    {
        var enginePath = Environment.GetEnvironmentVariable("RPF_SERVO_ENGINE_PATH");
        if (string.IsNullOrWhiteSpace(enginePath) || !Path.IsPathFullyQualified(enginePath))
        {
            throw new InvalidOperationException("Set RPF_SERVO_ENGINE_PATH to the absolute real Servo engine library path.");
        }

        var path = Path.Combine(Path.GetTempPath(), $"rpf-webgl-unbound-renderbuffer-{Guid.NewGuid():N}.html");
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
                gl.renderbufferStorage(gl.RENDERBUFFER,gl.RGBA4,1,1);let first=gl.createFramebuffer(),second=gl.createFramebuffer();
                for(let f of [first,second]){gl.bindFramebuffer(gl.FRAMEBUFFER,f);gl.framebufferRenderbuffer(gl.FRAMEBUFFER,gl.COLOR_ATTACHMENT0,gl.RENDERBUFFER,rb);}
                gl.bindFramebuffer(gl.FRAMEBUFFER,null);gl.renderbufferStorage(gl.RENDERBUFFER,gl.RGBA4,0,0);
                gl.bindFramebuffer(gl.FRAMEBUFFER,first);let incomplete=gl.checkFramebufferStatus(gl.FRAMEBUFFER)===gl.FRAMEBUFFER_INCOMPLETE_ATTACHMENT;
                gl.bindFramebuffer(gl.FRAMEBUFFER,null);gl.renderbufferStorage(gl.RENDERBUFFER,gl.RGBA4,1,1);
                gl.bindFramebuffer(gl.FRAMEBUFFER,second);let complete=gl.checkFramebufferStatus(gl.FRAMEBUFFER)===gl.FRAMEBUFFER_COMPLETE;
                return [incomplete,complete,gl.getError()].join(':');})()
                """;
            return session.EvaluateJavaScript(Check, ScriptTimeout).Text;
        }
        finally
        {
            File.Delete(path);
        }
    }
}

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Browser.Servo.Engine.Tests;

/// <summary>Checks default framebuffer blit validation.</summary>
public sealed partial class ServoFramebufferStateEngineTests
{
    /// <summary>Rejects blit rectangle coordinate arithmetic overflow with INVALID_VALUE.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BlitRectangleOverflowReturnsInvalidValue()
    {
        var result = await ServoEngineThread.InvokeAsync(ReadBlitOverflow);
        await Assert.That(result).IsEqualTo("1281:1281:1281:1281");
    }

    /// <summary>Checks overflow in each source and destination rectangle extent.</summary>
    /// <returns>The WebGL errors for the four rectangle extents.</returns>
    private static string? ReadBlitOverflow()
    {
        var enginePath = Environment.GetEnvironmentVariable("RPF_SERVO_ENGINE_PATH");
        if (string.IsNullOrWhiteSpace(enginePath) || !Path.IsPathFullyQualified(enginePath))
        {
            throw new InvalidOperationException("Set RPF_SERVO_ENGINE_PATH to the absolute real Servo engine library path.");
        }

        var path = Path.Combine(Path.GetTempPath(), $"rpf-webgl-blit-overflow-{Guid.NewGuid():N}.html");
        try
        {
            File.WriteAllText(path, "<!doctype html><canvas id='scene' width='64' height='64'></canvas>");
            using var session = new ServoBrowserSession(enginePath, ViewportExtent, ViewportExtent);
            var uri = new Uri(path);
            session.Load(uri);
            WaitForLoad(session, uri);
            const string Check = """
                (()=>{let gl=document.getElementById('scene').getContext('webgl2',{antialias:false});
                if(!gl)return 'no-context';let a=-2147483648,b=2147483647,errors=[];
                for(let r of [[a,0,b,1,0,0,1,1],[0,a,1,b,0,0,1,1],[0,0,1,1,a,0,b,1],[0,0,1,1,0,a,1,b]]){
                    gl.blitFramebuffer(...r,gl.COLOR_BUFFER_BIT,gl.NEAREST);errors.push(gl.getError());}
                return errors.join(':');})()
                """;
            return session.EvaluateJavaScript(Check, ScriptTimeout).Text;
        }
        finally
        {
            File.Delete(path);
        }
    }
}

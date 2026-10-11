// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Browser.Servo.Engine.Tests;

/// <summary>Verifies actual WebGL context creation and GPU pixel readback in the real engine.</summary>
[NotInParallel]
public sealed class ServoWebGlEngineTests
{
    /// <summary>The offscreen fixture extent.</summary>
    private const int ViewportExtent = 64;

    /// <summary>The native load completion status.</summary>
    private const int CompletedLoadStatus = 2;

    /// <summary>The delay between native progress calls.</summary>
    private const int PumpIntervalMilliseconds = 10;

    /// <summary>The primitive script distinguishes unsupported contexts, GL errors, and actual pixels.</summary>
    private const string ReadWebGlPixels = """
        (()=>{
          const canvas=document.createElement('canvas');canvas.width=2;canvas.height=2;
          document.body.appendChild(canvas);
          const gl=canvas.getContext('CONTEXT_TYPE',{alpha:false,antialias:false});
          if(!gl)return 'no-CONTEXT_TYPE-context';
          gl.viewport(0,0,2,2);gl.clearColor(1,0,0,1);gl.clear(gl.COLOR_BUFFER_BIT);
          const pixel=new Uint8Array(4);
          gl.readPixels(0,0,1,1,gl.RGBA,gl.UNSIGNED_BYTE,pixel);
          return gl.getError()+':'+Array.from(pixel).join(',');
        })()
        """;

    /// <summary>The bounded local-page load deadline.</summary>
    private static readonly TimeSpan LoadTimeout = TimeSpan.FromSeconds(30);

    /// <summary>The bounded script completion deadline.</summary>
    private static readonly TimeSpan ScriptTimeout = TimeSpan.FromSeconds(5);

    /// <summary>Requires a working real context, an error-free clear, and opaque red RGBA readback.</summary>
    /// <param name="contextType">The canvas context to request.</param>
    /// <returns>The asynchronous primitive result assertions.</returns>
    [Test]
    [Arguments("webgl")]
    [Arguments("webgl2")]
    public async Task WebGlClearReadsBackOpaqueRedPixel(string contextType)
    {
        var value = await ServoEngineThread.InvokeAsync(() => ReadRealWebGlPixel(contextType));
        await Assert.That(value.Kind).IsEqualTo(ServoScriptValueKind.Text);
        await Assert.That(value.Text).IsEqualTo("0:255,0,0,255");
    }

    /// <summary>Loads a local page and evaluates real WebGL on the engine owner thread.</summary>
    /// <param name="contextType">The canvas context to request.</param>
    /// <returns>The engine's primitive readback result.</returns>
    private static ServoScriptValue ReadRealWebGlPixel(string contextType)
    {
        var enginePath = Environment.GetEnvironmentVariable("RPF_SERVO_ENGINE_PATH");
        if (string.IsNullOrWhiteSpace(enginePath) || !Path.IsPathFullyQualified(enginePath))
        {
            throw new InvalidOperationException("Set RPF_SERVO_ENGINE_PATH to the absolute real Servo engine library path.");
        }

        var fixturePath = Path.Combine(Path.GetTempPath(), $"rpf-servo-webgl-{Guid.NewGuid():N}.html");
        try
        {
            File.WriteAllText(fixturePath, "<!doctype html><html><head><meta charset=\"utf-8\"></head><body></body></html>");
            using var session = new ServoBrowserSession(enginePath, ViewportExtent, ViewportExtent);
            session.Load(new(fixturePath));
            var started = Stopwatch.GetTimestamp();
            while (session.NativeLoadStatus != CompletedLoadStatus)
            {
                if (Stopwatch.GetElapsedTime(started) >= LoadTimeout)
                {
                    throw new TimeoutException("The real Servo WebGL fixture did not finish loading.");
                }

                session.Pump();
                Thread.Sleep(PumpIntervalMilliseconds);
            }

            return session.EvaluateJavaScript(ReadWebGlPixels.Replace("CONTEXT_TYPE", contextType, StringComparison.Ordinal), ScriptTimeout);
        }
        finally
        {
            File.Delete(fixturePath);
        }
    }
}

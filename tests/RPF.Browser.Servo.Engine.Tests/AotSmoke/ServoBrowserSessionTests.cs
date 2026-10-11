// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Browser.Servo.AotSmoke;

/// <summary>Exercises real engine callbacks and owned frames in a native executable.</summary>
public sealed class ServoBrowserSessionTests
{
    /// <summary>The physical viewport dimension.</summary>
    private const int Dimension = 64;

    /// <summary>The number of bytes in an RGBA pixel.</summary>
    private const int BytesPerPixel = 4;

    /// <summary>The completed native load status.</summary>
    private const int CompletedLoadStatus = 2;

    /// <summary>The short delay between native loop pumps.</summary>
    private const int PumpIntervalMilliseconds = 10;

    /// <summary>The maximum duration of a local fixture load.</summary>
    private static readonly TimeSpan LoadTimeout = TimeSpan.FromSeconds(30);

    /// <summary>Checks real rendering and scripting after Native AOT publication.</summary>
    /// <returns>The asynchronous assertions after deterministic native cleanup.</returns>
    [Test]
    public async Task NativeAotPreservesCallbacksFramesAndOwnerThreadShutdown()
    {
        var result = CaptureAndShutdown();
        await Assert.That(RuntimeFeature.IsDynamicCodeSupported).IsFalse();
        await Assert.That(result.ScriptText).IsEqualTo("bridge\0世界");
        await Assert.That(result.Pixels.Length).IsEqualTo(Dimension * Dimension * BytesPerPixel);
        await Assert.That(result.Pixels[0]).IsEqualTo(byte.MaxValue);
        await Assert.That(result.Pixels[1]).IsEqualTo((byte)0);
        await Assert.That(result.Pixels[2]).IsEqualTo((byte)0);
        await Assert.That(result.Pixels[3]).IsEqualTo(byte.MaxValue);
        await Assert.That(result.RejectedLiveShutdown).IsTrue();
    }

    /// <summary>Runs every native operation synchronously on the same owner thread.</summary>
    /// <returns>Managed data retained beyond session and runtime destruction.</returns>
    private static Snapshot CaptureAndShutdown()
    {
        var enginePath = Environment.GetEnvironmentVariable("RPF_SERVO_ENGINE_PATH");
        ArgumentException.ThrowIfNullOrWhiteSpace(enginePath);
        ServoFrame frame;
        string text;
        var rejected = false;
        try
        {
            using var session = new ServoBrowserSession(enginePath, Dimension, Dimension);
            try
            {
                ServoBrowserSession.ShutdownCurrentThreadRuntime();
            }
            catch (InvalidOperationException)
            {
                rejected = true;
            }

            session.Load(new("data:text/html,%3Cstyle%3Ehtml,body%7Bmargin:0;background:%23ff0000%7D%3C/style%3E"));
            var started = Stopwatch.GetTimestamp();
            while (session.LastFrame is not { } candidate || session.NativeLoadStatus != CompletedLoadStatus || !IsRed(candidate))
            {
                if (Stopwatch.GetElapsedTime(started) > LoadTimeout)
                {
                    throw new TimeoutException("The real Servo engine did not render the Native AOT fixture.");
                }

                session.Pump();
                Thread.Sleep(PumpIntervalMilliseconds);
            }

            frame = session.LastFrame ?? throw new InvalidOperationException("The rendered frame disappeared.");
            text = session.EvaluateJavaScript("'bridge\\u0000世界'", LoadTimeout).Text;
        }
        finally
        {
            ServoBrowserSession.ShutdownCurrentThreadRuntime();
        }

        var pixels = new byte[frame.ByteLength];
        frame.CopyPixels(pixels);
        return new(text, pixels, rejected);
    }

    /// <summary>Waits for fixture pixels rather than an initial blank engine frame.</summary>
    /// <param name="frame">The current owned frame.</param>
    /// <returns>Whether the first pixel is the fixture's opaque red.</returns>
    private static bool IsRed(ServoFrame frame)
    {
        var pixels = new byte[frame.ByteLength];
        frame.CopyPixels(pixels);
        return pixels.Length >= BytesPerPixel && pixels[0] == byte.MaxValue && pixels[1] == 0 && pixels[2] == 0 && pixels[3] == byte.MaxValue;
    }

    /// <summary>Retains only independently owned managed results.</summary>
    /// <param name="ScriptText">The decoded primitive script result.</param>
    /// <param name="Pixels">The frame copied after runtime shutdown.</param>
    /// <param name="RejectedLiveShutdown">Whether shutdown rejected a live view.</param>
    private sealed record Snapshot(string ScriptText, byte[] Pixels, bool RejectedLiveShutdown);
}

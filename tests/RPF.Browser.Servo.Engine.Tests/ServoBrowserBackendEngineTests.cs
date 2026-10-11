// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Browser.Servo.Engine.Tests;

/// <summary>Checks independent provider views and synchronous script callbacks against the real engine.</summary>
public sealed class ServoBrowserBackendEngineTests
{
    /// <summary>The fixture viewport width.</summary>
    private const int ViewportWidth = 128;

    /// <summary>The fixture viewport height.</summary>
    private const int ViewportHeight = 96;

    /// <summary>The fixture script function name.</summary>
    private const string ScriptFunction = "identify";

    /// <summary>The maximum fixture load duration.</summary>
    private static readonly TimeSpan LoadTimeout = TimeSpan.FromSeconds(30);

    /// <summary>Verifies scripts called from load callbacks and independent navigation state.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task TwoBackendsHaveIndependentScriptsAndReentrantCallbacks()
    {
        var result = await ServoEngineThread.InvokeAsync(CaptureViews);
        await Assert.That(result.First).IsEqualTo("first-after-navigation:hello\0世界");
        await Assert.That(result.Second).IsEqualTo("second");
        await Assert.That(result.Reentrant).IsEqualTo("first:callback");
        await Assert.That(result.HasFirstFrame).IsTrue();
        await Assert.That(result.HasSecondFrame).IsTrue();
    }

    /// <summary>Exercises both views on the shared native owner thread.</summary>
    /// <returns>The script results and frame availability.</returns>
    private static (object? First, object? Second, object? Reentrant, bool HasFirstFrame, bool HasSecondFrame) CaptureViews()
    {
        var enginePath = Environment.GetEnvironmentVariable("RPF_SERVO_ENGINE_PATH");
        if (string.IsNullOrWhiteSpace(enginePath))
        {
            throw new InvalidOperationException("Set RPF_SERVO_ENGINE_PATH to the real Servo engine library.");
        }

        var factory = new ServoBrowserBackendFactory(enginePath);
        using var first = factory.CreateBackend();
        using var second = factory.CreateBackend();
        var firstLoaded = false;
        var secondLoaded = false;
        var firstNavigatedFromCallback = false;
        object? reentrant = null;
        first.Resize(new(ViewportWidth, ViewportHeight), 1);
        second.Resize(new(ViewportWidth, ViewportHeight), 1);
        first.LoadCompleted += (_, _) =>
        {
            if (!firstNavigatedFromCallback)
            {
                reentrant = first.InvokeScript(ScriptFunction, ["callback"]);
                firstNavigatedFromCallback = true;
                first.NavigateToString("<!doctype html><script>function identify(s){return 'first-after-navigation:'+s}</script><body style='background:green'>next</body>");
                return;
            }

            firstLoaded = true;
        };
        second.LoadCompleted += (_, _) => secondLoaded = true;
        first.NavigateToString("<!doctype html><meta charset=utf-8><script>function identify(s){return 'first:'+s}</script><body style='background:red'>first</body>");
        second.NavigateToString("<!doctype html><script>function identify(){return 'second'}</script><body style='background:blue'>second</body>");
        var started = Stopwatch.GetTimestamp();
        while (!firstLoaded || !secondLoaded || first.Frame is null || second.Frame is null)
        {
            if (Stopwatch.GetElapsedTime(started) > LoadTimeout)
            {
                throw new TimeoutException("Both real browser backend fixtures must finish loading and publish frames.");
            }

            first.Pump();
            second.Pump();
            Thread.Sleep(1);
        }

        return (first.InvokeScript(ScriptFunction, ["hello\0世界"]), second.InvokeScript(ScriptFunction, []), reentrant, first.Frame is not null, second.Frame is not null);
    }
}

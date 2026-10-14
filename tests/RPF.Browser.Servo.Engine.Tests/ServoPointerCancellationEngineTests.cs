// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Browser.Servo.Engine.Tests;

/// <summary>Verifies cancellation against actual Servo DOM activation.</summary>
[NotInParallel]
public sealed class ServoPointerCancellationEngineTests
{
    /// <summary>The fixture viewport dimension.</summary>
    private const int ViewSize = 128;

    /// <summary>The coordinate inside the DOM button.</summary>
    private const int PointerPosition = 20;

    /// <summary>The bounded polling interval.</summary>
    private const int PumpInterval = 10;

    /// <summary>The RGBA channels in the native frame.</summary>
    private const int PixelChannels = 4;

    /// <summary>The coordinate outside the button used to identify the rendered document.</summary>
    private const int BackgroundCoordinate = 110;

    /// <summary>The red channel of the distinct fixture background.</summary>
    private const byte BackgroundRed = 0x12;

    /// <summary>The green channel of the distinct fixture background.</summary>
    private const byte BackgroundGreen = 0x34;

    /// <summary>The blue channel of the distinct fixture background.</summary>
    private const byte BackgroundBlue = 0x56;

    /// <summary>The page defines only event observers and read-only predicates.</summary>
    private const string Fixture = """
        <!doctype html><html><body style="margin:0;background:#123456"><button id="target" style="width:100px;height:100px">Button</button><script>
        window.clicks=0;window.downs=0;window.moves=0;window.cancels=0;
        target.addEventListener('click',()=>clicks++);
        target.addEventListener('mousedown',()=>downs++);
        target.addEventListener('mousemove',()=>moves++);
        target.addEventListener('pointercancel',()=>cancels++);
        function hovered(){return moves>0&&target.matches(':hover')}
        function pressed(){return downs===1}
        function cancellationProcessed(){return cancels===1}
        function clicked(){return clicks>0}
        function count(){return clicks}
        function inactive(){return !target.matches(':active')}
        function diagnostic(){const r=target.getBoundingClientRect();return JSON.stringify({ready:document.readyState,
          bounds:[r.x,r.y,r.width,r.height],hit:document.elementFromPoint(20,20)?.id,downs,moves,cancels,
          active:target.matches(':active'),hover:target.matches(':hover')})}
        </script></body></html>
        """;

    /// <summary>The bounded input transition deadline.</summary>
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(30);

    /// <summary>Canceled input never clicks and the following normal gesture clicks exactly once.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CancellationPreventsClickAndNextGestureActivatesOnce()
    {
        var result = await ServoEngineThread.InvokeAsync(ReadCancellation);
        await Assert.That(result.CanceledClicks).IsEqualTo(0);
        await Assert.That(result.CanceledInactive).IsTrue();
        await Assert.That(result.NormalClicks).IsEqualTo(1);
    }

    /// <summary>Delivers provider input and captures DOM counts on its owner thread.</summary>
    /// <returns>The click count after cancellation and normal activation.</returns>
    private static (int CanceledClicks, bool CanceledInactive, int NormalClicks) ReadCancellation()
    {
        var enginePath = Environment.GetEnvironmentVariable("RPF_SERVO_ENGINE_PATH");
        if (string.IsNullOrWhiteSpace(enginePath))
        {
            throw new InvalidOperationException("Set RPF_SERVO_ENGINE_PATH to the real Servo engine library.");
        }

        using var backend = new ServoBrowserBackendFactory(enginePath).CreateBackend();
        backend.Resize(new(ViewSize, ViewSize), 1);
        var loaded = false;
        backend.LoadCompleted += (_, _) => loaded = true;
        backend.NavigateToString(Fixture);
        WaitFor(backend, () => loaded);
        var pixels = new byte[ViewSize * ViewSize * PixelChannels];
        WaitFor(backend, () => HasRenderedFixture(backend, pixels));
        backend.SetFocus(true);
        backend.SendPointer(new(RPF.Presentation.BrowserPointerAction.Moved, new(PointerPosition, PointerPosition), 0));
        WaitFor(backend, () => backend.InvokeScript("hovered", []) is true);
        backend.SendPointer(new(RPF.Presentation.BrowserPointerAction.Pressed, new(PointerPosition, PointerPosition), 0));
        WaitFor(backend, () => backend.InvokeScript("pressed", []) is true);
        backend.SendPointer(new(RPF.Presentation.BrowserPointerAction.Canceled, new(), 0));
        backend.SendPointer(new(RPF.Presentation.BrowserPointerAction.Moved, new(PointerPosition, PointerPosition), 0));
        WaitFor(backend, () => backend.InvokeScript("cancellationProcessed", []) is true);
        var canceled = Convert.ToInt32(backend.InvokeScript("count", []), System.Globalization.CultureInfo.InvariantCulture);
        var inactive = backend.InvokeScript("inactive", []) is true;
        backend.SendPointer(new(RPF.Presentation.BrowserPointerAction.Pressed, new(PointerPosition, PointerPosition), 0));
        backend.SendPointer(new(RPF.Presentation.BrowserPointerAction.Released, new(PointerPosition, PointerPosition), 0));
        WaitFor(backend, () => backend.InvokeScript("clicked", []) is true);
        var normal = Convert.ToInt32(backend.InvokeScript("count", []), System.Globalization.CultureInfo.InvariantCulture);
        return (canceled, inactive, normal);
    }

    /// <summary>Waits for actual document pixels before input can hit its painted scene.</summary>
    /// <param name="backend">The native provider.</param>
    /// <param name="pixels">The reusable frame buffer.</param>
    /// <returns>Whether this document has been rendered.</returns>
    private static bool HasRenderedFixture(IBrowserBackend backend, byte[] pixels)
    {
        if (backend.Frame is not RgbaBitmapSource { PixelWidth: ViewSize, PixelHeight: ViewSize } frame)
        {
            return false;
        }

        frame.CopyPixels(pixels);
        const int Offset = ((BackgroundCoordinate * ViewSize) + BackgroundCoordinate) * PixelChannels;
        const int BlueOffset = 2;
        const int AlphaOffset = 3;
        return pixels[Offset] == BackgroundRed && pixels[Offset + 1] == BackgroundGreen &&
            pixels[Offset + BlueOffset] == BackgroundBlue && pixels[Offset + AlphaOffset] == byte.MaxValue;
    }

    /// <summary>Pumps native input until an observable transition completes.</summary>
    /// <param name="backend">The actual engine provider.</param>
    /// <param name="predicate">The read-only completion predicate.</param>
    private static void WaitFor(IBrowserBackend backend, Func<bool> predicate)
    {
        var started = Stopwatch.GetTimestamp();
        do
        {
            backend.Pump();
            if (predicate())
            {
                return;
            }

            Thread.Sleep(PumpInterval);
        }
        while (Stopwatch.GetElapsedTime(started) < Timeout);

        throw new TimeoutException($"The real DOM pointer transition did not finish: {backend.InvokeScript("diagnostic", [])}");
    }
}

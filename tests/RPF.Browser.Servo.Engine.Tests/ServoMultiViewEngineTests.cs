// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Browser.Servo.Engine.Tests;

/// <summary>Checks real Servo engine reuse and frame ownership across multiple views.</summary>
[NotInParallel]
public sealed class ServoMultiViewEngineTests
{
    /// <summary>The RedPageName fixture filename.</summary>
    private const string RedPageName = "red.html";

    /// <summary>The BluePageName fixture filename.</summary>
    private const string BluePageName = "blue.html";

    /// <summary>The GreenPageName fixture filename.</summary>
    private const string GreenPageName = "green.html";

    /// <summary>The PurplePageName fixture filename.</summary>
    private const string PurplePageName = "purple.html";

    /// <summary>The actual engine library environment variable.</summary>
    private const string EnginePathVariable = "RPF_SERVO_ENGINE_PATH";

    /// <summary>The physical viewport width.</summary>
    private const int ViewportWidth = 128;

    /// <summary>The physical viewport height.</summary>
    private const int ViewportHeight = 96;

    /// <summary>The deadline for each real rendering transition.</summary>
    private const int TimeoutMilliseconds = 30_000;

    /// <summary>The delay between owner-thread engine pumps.</summary>
    private const int PumpIntervalMilliseconds = 10;

    /// <summary>The size of each tightly packed RGBA pixel.</summary>
    private const int BytesPerPixel = 4;

    /// <summary>The sampled physical pixel column.</summary>
    private const int SampleX = 64;

    /// <summary>The sampled physical pixel row.</summary>
    private const int SampleY = 48;

    /// <summary>The blue channel offset within an RGBA pixel.</summary>
    private const int BlueChannelOffset = 2;

    /// <summary>The alpha channel offset within an RGBA pixel.</summary>
    private const int AlphaChannelOffset = 3;

    /// <summary>The number of repeated disposals with a capture in flight.</summary>
    private const int DisposalIterations = 3;

    /// <summary>Verifies that closing one real view leaves another usable and the engine reusable.</summary>
    /// <returns>A task representing the asynchronous assertions over copied engine results.</returns>
    [Test]
    public async Task DisposingOneViewKeepsOtherViewAndEngineReusable()
    {
        var snapshot = await ServoEngineThread.InvokeAsync(RunMultiViewScenario);
        await Assert.That(snapshot.InitialRed).IsEqualTo(SKColors.Red);
        await Assert.That(snapshot.InitialBlue).IsEqualTo(SKColors.Blue);
        await Assert.That(snapshot.RuntimeShutdownRejected).IsTrue();
        await Assert.That(snapshot.FramesAreDistinct).IsTrue();
        await Assert.That(snapshot.SurvivingViewGreen).IsEqualTo(SKColors.Lime);
        await Assert.That(snapshot.SurvivingViewFrameSurvivedDisposal).IsTrue();
        await Assert.That(snapshot.ReopenedViewPurple).IsEqualTo(SKColors.Magenta);
    }

    /// <summary>Creates actual views and observes rendering across disposal and reopening.</summary>
    /// <returns>The independently copied colors and ownership results.</returns>
    private static MultiViewSnapshot RunMultiViewScenario()
    {
        var enginePath = Environment.GetEnvironmentVariable(EnginePathVariable);
        if (string.IsNullOrWhiteSpace(enginePath) || !Path.IsPathFullyQualified(enginePath))
        {
            throw new InvalidOperationException($"Set {EnginePathVariable} to the absolute real engine library path.");
        }

        var directory = Path.Combine(Path.GetTempPath(), $"rpf-servo-multiview-{Guid.NewGuid():N}");
        _ = Directory.CreateDirectory(directory);
        try
        {
            File.WriteAllText(Path.Combine(directory, RedPageName), CreatePage("#ff0000"));
            File.WriteAllText(Path.Combine(directory, BluePageName), CreatePage("#0000ff"));
            File.WriteAllText(Path.Combine(directory, GreenPageName), CreatePage("#00ff00"));
            File.WriteAllText(Path.Combine(directory, PurplePageName), CreatePage("#ff00ff"));
            return CaptureViews(enginePath, directory);
        }
        finally
        {
            foreach (var filename in new[] { RedPageName, BluePageName, GreenPageName, PurplePageName })
            {
                File.Delete(Path.Combine(directory, filename));
            }

            Directory.Delete(directory);
        }
    }

    /// <summary>Closes one view during capture, updates its live sibling, and reuses the runtime after both close.</summary>
    /// <param name="enginePath">The actual engine path.</param>
    /// <param name="directory">The fixture directory.</param>
    /// <returns>The observed colors and independently retained pixel results.</returns>
    private static MultiViewSnapshot CaptureViews(string enginePath, string directory)
    {
        using var first = new ServoBrowserSession(enginePath, ViewportWidth, ViewportHeight);
        using var second = new ServoBrowserSession(enginePath, ViewportWidth, ViewportHeight);
        first.Load(new(Path.Combine(directory, RedPageName)));
        second.Load(new(Path.Combine(directory, BluePageName)));
        var shutdownRejected = TryShutdownRuntimeWithLiveViews();
        var (redFrame, blueFrame) = PumpUntilBothColors(first, second);
        var redPixels = CopyPixels(redFrame);
        var bluePixels = CopyPixels(blueFrame);
        first.Resize(ViewportWidth + 1, ViewportHeight);
        first.Pump();
        first.Dispose();
        second.Load(new(Path.Combine(directory, GreenPageName)));
        var greenFrame = PumpUntilColor(second, SKColors.Lime);
        var greenPixels = CopyPixels(greenFrame);
        second.Dispose();
        var distinct = !ReferenceEquals(redFrame, blueFrame) && !redPixels.AsSpan().SequenceEqual(bluePixels) &&
            redPixels.AsSpan().SequenceEqual(CopyPixels(redFrame)) && bluePixels.AsSpan().SequenceEqual(CopyPixels(blueFrame));
        var preserved = greenPixels.AsSpan().SequenceEqual(CopyPixels(greenFrame));
        ClosePendingViews(enginePath, new(Path.Combine(directory, RedPageName)));
        using var reopened = new ServoBrowserSession(enginePath, ViewportWidth, ViewportHeight);
        reopened.Load(new(Path.Combine(directory, PurplePageName)));
        var purpleFrame = PumpUntilColor(reopened, SKColors.Magenta);
        return new(ReadPixel(redFrame), ReadPixel(blueFrame), shutdownRejected, distinct, ReadPixel(greenFrame), preserved, ReadPixel(purpleFrame));
    }

    /// <summary>Observes that live views prevent shutdown of their owner-thread runtime.</summary>
    /// <returns>True when shutdown throws the expected exception.</returns>
    private static bool TryShutdownRuntimeWithLiveViews()
    {
        try
        {
            ServoBrowserSession.ShutdownCurrentThreadRuntime();
            return false;
        }
        catch (InvalidOperationException)
        {
            return true;
        }
    }

    /// <summary>Repeats disposal while a real screenshot request is pending.</summary>
    /// <param name="enginePath">The actual engine library path.</param>
    /// <param name="uri">The red fixture URI.</param>
    private static void ClosePendingViews(string enginePath, Uri uri)
    {
        for (var iteration = 0; iteration < DisposalIterations; iteration++)
        {
            using var closingView = new ServoBrowserSession(enginePath, ViewportWidth, ViewportHeight);
            closingView.Load(uri);
            _ = PumpUntilColor(closingView, SKColors.Red);
            closingView.Resize(ViewportWidth + 1, ViewportHeight);
            closingView.Pump();
        }
    }

    /// <summary>Creates a page with a solid background.</summary>
    /// <param name="color">The CSS background color.</param>
    /// <returns>The standalone HTML.</returns>
    private static string CreatePage(string color) => $$"""
        <!doctype html><html><head><meta charset="utf-8"><style>
        html,body{margin:0;width:100%;height:100%;background:{{color}}}
        </style></head><body></body></html>
        """;

    /// <summary>Pumps two live views until each renders its distinct fixture.</summary>
    /// <param name="first">The red view.</param>
    /// <param name="second">The blue view.</param>
    /// <returns>The independently owned frames.</returns>
    private static (ServoFrame Red, ServoFrame Blue) PumpUntilBothColors(ServoBrowserSession first, ServoBrowserSession second)
    {
        var start = Stopwatch.GetTimestamp();
        ServoFrame? red = null;
        ServoFrame? blue = null;
        while (Stopwatch.GetElapsedTime(start).TotalMilliseconds < TimeoutMilliseconds)
        {
            first.Pump();
            second.Pump();
            red ??= MatchingFrame(first, SKColors.Red);
            blue ??= MatchingFrame(second, SKColors.Blue);
            if (red is not null && blue is not null)
            {
                return (red, blue);
            }

            Thread.Sleep(PumpIntervalMilliseconds);
        }

        throw new TimeoutException("The two Servo views did not both render their expected colors.");
    }

    /// <summary>Pumps a live view until its actual background matches.</summary>
    /// <param name="session">The owning session.</param>
    /// <param name="expected">The expected background color.</param>
    /// <returns>The matching independently owned frame.</returns>
    private static ServoFrame PumpUntilColor(ServoBrowserSession session, SKColor expected)
    {
        var start = Stopwatch.GetTimestamp();
        while (Stopwatch.GetElapsedTime(start).TotalMilliseconds < TimeoutMilliseconds)
        {
            session.Pump();
            var frame = MatchingFrame(session, expected);
            if (frame is not null)
            {
                return frame;
            }

            Thread.Sleep(PumpIntervalMilliseconds);
        }

        throw new TimeoutException($"Servo did not render expected color {expected}.");
    }

    /// <summary>Reads a current frame with matching dimensions and background.</summary>
    /// <param name="session">The owning session.</param>
    /// <param name="expected">The expected background.</param>
    /// <returns>The matching frame or null.</returns>
    private static ServoFrame? MatchingFrame(ServoBrowserSession session, SKColor expected)
    {
        var frame = session.LastFrame;
        return frame is { Width: ViewportWidth, Height: ViewportHeight } && ReadPixel(frame) == expected ? frame : null;
    }

    /// <summary>Reads a fixture pixel from an owned frame.</summary>
    /// <param name="frame">The frame to read.</param>
    /// <returns>The unpremultiplied color.</returns>
    private static SKColor ReadPixel(ServoFrame frame)
    {
        var pixels = CopyPixels(frame);
        var offset = checked(((SampleY * frame.Width) + SampleX) * BytesPerPixel);
        return new(pixels[offset], pixels[offset + 1], pixels[offset + BlueChannelOffset], pixels[offset + AlphaChannelOffset]);
    }

    /// <summary>Copies pixels without retaining native memory.</summary>
    /// <param name="frame">The owned frame.</param>
    /// <returns>The copied pixels.</returns>
    private static byte[] CopyPixels(ServoFrame frame)
    {
        var pixels = new byte[frame.ByteLength];
        frame.CopyPixels(pixels);
        return pixels;
    }

    /// <summary>Retains real rendering and ownership results for asynchronous assertions.</summary>
    /// <param name="InitialRed">The first view's initial pixel.</param>
    /// <param name="InitialBlue">The second view's initial pixel.</param>
    /// <param name="RuntimeShutdownRejected">Whether live views prevented runtime shutdown.</param>
    /// <param name="FramesAreDistinct">Whether the buffers contain distinct colors.</param>
    /// <param name="SurvivingViewGreen">The surviving view's updated pixel.</param>
    /// <param name="SurvivingViewFrameSurvivedDisposal">Whether its owned buffer survives disposal.</param>
    /// <param name="ReopenedViewPurple">The reopened view's pixel.</param>
    private sealed record MultiViewSnapshot(
        SKColor InitialRed,
        SKColor InitialBlue,
        bool RuntimeShutdownRejected,
        bool FramesAreDistinct,
        SKColor SurvivingViewGreen,
        bool SurvivingViewFrameSurvivedDisposal,
        SKColor ReopenedViewPurple);
}

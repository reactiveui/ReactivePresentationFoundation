// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Browser.Servo.Engine.Tests;

/// <summary>Verifies live pixels independently of a page's permanent screenshot readiness gate.</summary>
[NotInParallel]
public sealed class ServoLiveFrameEngineTests
{
    /// <summary>The actual engine library environment variable.</summary>
    private const string EnginePathVariable = "RPF_SERVO_ENGINE_PATH";

    /// <summary>The first view's local fixture filename.</summary>
    private const string RedPageName = "live-red.html";

    /// <summary>The second view's initial local fixture filename.</summary>
    private const string BluePageName = "live-blue.html";

    /// <summary>The second view's navigation fixture filename.</summary>
    private const string MagentaPageName = "live-magenta.html";

    /// <summary>The initial physical viewport width.</summary>
    private const int ViewportWidth = 128;

    /// <summary>The initial physical viewport height.</summary>
    private const int ViewportHeight = 96;

    /// <summary>The additional width requested during live resizing.</summary>
    private const int ResizeWidthIncrement = 16;

    /// <summary>The native load completion status.</summary>
    private const int CompletedLoadStatus = 2;

    /// <summary>The bounded deadline for each actual load or frame transition.</summary>
    private const int TimeoutMilliseconds = 30_000;

    /// <summary>The bounded deadline for synchronous owner-thread script evaluation.</summary>
    private const int ScriptTimeoutMilliseconds = 5_000;

    /// <summary>The delay between native progress calls.</summary>
    private const int PumpIntervalMilliseconds = 10;

    /// <summary>The size of a tightly packed RGBA pixel.</summary>
    private const int BytesPerPixel = 4;

    /// <summary>The sampled physical pixel column.</summary>
    private const int SampleX = 64;

    /// <summary>The sampled physical pixel row.</summary>
    private const int SampleY = 48;

    /// <summary>The green channel offset within an RGBA pixel.</summary>
    private const int GreenChannelOffset = 1;

    /// <summary>The blue channel offset within an RGBA pixel.</summary>
    private const int BlueChannelOffset = 2;

    /// <summary>The alpha channel offset within an RGBA pixel.</summary>
    private const int AlphaChannelOffset = 3;

    /// <summary>The script observing the page's screenshot readiness gate.</summary>
    private const string ReadPermanentGate = "document.documentElement.classList.contains('test-wait')";

    /// <summary>Requires live rendering, scripts, resize, navigation, and sibling disposal with gated pages.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task LiveFramesRemainUsableWhileScreenshotReadinessIsPermanentlyBlocked()
    {
        var snapshot = await ServoEngineThread.InvokeAsync(RunLiveFrameScenario);
        await AssertFrame(snapshot.FirstInitial, SKColors.Red, ViewportWidth, ViewportHeight);
        await AssertFrame(snapshot.SecondInitial, SKColors.Blue, ViewportWidth, ViewportHeight);
        await AssertFrame(snapshot.FirstUpdated, SKColors.Lime, ViewportWidth, ViewportHeight);
        await AssertFrame(snapshot.FirstResized, SKColors.Lime, ViewportWidth + ResizeWidthIncrement, ViewportHeight);
        await AssertFrame(snapshot.SecondNavigated, SKColors.Magenta, ViewportWidth, ViewportHeight);
        await AssertFrame(snapshot.SecondSurviving, SKColors.Yellow, ViewportWidth, ViewportHeight);
    }

    /// <summary>Checks copied dimensions, opaque RGBA color, load completion, and the retained gate.</summary>
    /// <param name="snapshot">The owner-thread observations.</param>
    /// <param name="color">The expected actual RGBA pixel.</param>
    /// <param name="width">The exact physical viewport width.</param>
    /// <param name="height">The exact physical viewport height.</param>
    /// <returns>A task representing the asynchronous assertions.</returns>
    private static async Task AssertFrame(FrameSnapshot snapshot, SKColor color, int width, int height)
    {
        await Assert.That(snapshot.Color).IsEqualTo(color);
        await Assert.That(snapshot.TopColor).IsEqualTo(SKColors.White);
        await Assert.That(snapshot.BottomColor).IsEqualTo(SKColors.Cyan);
        await Assert.That(snapshot.Width).IsEqualTo(width);
        await Assert.That(snapshot.Height).IsEqualTo(height);
        await Assert.That(snapshot.LoadStatus).IsEqualTo(CompletedLoadStatus);
        await Assert.That(snapshot.Gate.Kind).IsEqualTo(ServoScriptValueKind.Boolean);
        await Assert.That(snapshot.Gate.Boolean).IsTrue();
    }

    /// <summary>Creates independently authored local fixtures and performs all engine work on its owner thread.</summary>
    /// <returns>The copied rendering observations for each transition.</returns>
    private static LiveFrameSnapshot RunLiveFrameScenario()
    {
        var enginePath = Environment.GetEnvironmentVariable(EnginePathVariable);
        if (string.IsNullOrWhiteSpace(enginePath) || !Path.IsPathFullyQualified(enginePath))
        {
            throw new InvalidOperationException($"Set {EnginePathVariable} to the absolute real engine library path.");
        }

        var directory = Path.Combine(Path.GetTempPath(), $"rpf-servo-live-frame-{Guid.NewGuid():N}");
        _ = Directory.CreateDirectory(directory);
        try
        {
            File.WriteAllText(Path.Combine(directory, RedPageName), CreatePage("#ff0000"));
            File.WriteAllText(Path.Combine(directory, BluePageName), CreatePage("#0000ff"));
            File.WriteAllText(Path.Combine(directory, MagentaPageName), CreatePage("#ff00ff"));
            return CaptureLiveFrames(enginePath, directory);
        }
        finally
        {
            File.Delete(Path.Combine(directory, RedPageName));
            File.Delete(Path.Combine(directory, BluePageName));
            File.Delete(Path.Combine(directory, MagentaPageName));
            Directory.Delete(directory);
        }
    }

    /// <summary>Observes live frames while every loaded document permanently retains its screenshot gate.</summary>
    /// <param name="enginePath">The absolute actual engine library path.</param>
    /// <param name="directory">The local fixture directory.</param>
    /// <returns>The immutable observations returned to the TUnit assertion thread.</returns>
    private static LiveFrameSnapshot CaptureLiveFrames(string enginePath, string directory)
    {
        using var first = new ServoBrowserSession(enginePath, ViewportWidth, ViewportHeight);
        using var second = new ServoBrowserSession(enginePath, ViewportWidth, ViewportHeight);
        first.Load(new(Path.Combine(directory, RedPageName)));
        second.Load(new(Path.Combine(directory, BluePageName)));
        PumpUntilLoaded(first, "first red fixture");
        PumpUntilLoaded(second, "second blue fixture");
        var red = CaptureFrame(first, SKColors.Red, ViewportWidth, ViewportHeight, "initial red frame");
        var blue = CaptureFrame(second, SKColors.Blue, ViewportWidth, ViewportHeight, "initial blue frame");
        ChangeBackground(first, "#00ff00");
        var green = CaptureFrame(first, SKColors.Lime, ViewportWidth, ViewportHeight, "script-updated green frame");
        const int ResizedWidth = ViewportWidth + ResizeWidthIncrement;
        first.Resize(ResizedWidth, green.Height);
        var resized = CaptureFrame(first, SKColors.Lime, ResizedWidth, green.Height, "resized green frame");
        second.Load(new(Path.Combine(directory, MagentaPageName)));
        PumpUntilLoaded(second, "second magenta navigation");
        var magenta = CaptureFrame(second, SKColors.Magenta, ViewportWidth, ViewportHeight, "navigated magenta frame");
        first.Dispose();
        ChangeBackground(second, "#ffff00");
        var yellow = CaptureFrame(second, SKColors.Yellow, ViewportWidth, ViewportHeight, "surviving yellow frame");
        return new(red, blue, green, resized, magenta, yellow);
    }

    /// <summary>Creates a solid-color document that never removes its screenshot readiness gate.</summary>
    /// <param name="color">The CSS background color.</param>
    /// <returns>The standalone local HTML document.</returns>
    private static string CreatePage(string color) => $$"""
        <!doctype html><html class="test-wait"><head><meta charset="utf-8"><style>
        html,body{margin:0;width:100%;height:100%;background:{{color}}}
        .top,.bottom{position:fixed;left:0;width:100%;height:8px}
        .top{top:0;background:#ffffff}.bottom{bottom:0;background:#00ffff}
        </style></head><body><div class="top"></div><div class="bottom"></div></body></html>
        """;

    /// <summary>Changes both solid backgrounds through the actual document's JavaScript context.</summary>
    /// <param name="session">The owner-thread session.</param>
    /// <param name="color">The replacement CSS background color.</param>
    private static void ChangeBackground(ServoBrowserSession session, string color)
    {
        _ = session.EvaluateJavaScript(
            $$"""
            document.documentElement.style.backgroundColor='{{color}}';
            document.body.style.backgroundColor='{{color}}';
            """,
            TimeSpan.FromMilliseconds(ScriptTimeoutMilliseconds));
    }

    /// <summary>Waits for document loading without requiring screenshot completion.</summary>
    /// <param name="session">The owner-thread session.</param>
    /// <param name="stage">The transition described by a timeout.</param>
    private static void PumpUntilLoaded(ServoBrowserSession session, string stage)
    {
        var start = Stopwatch.GetTimestamp();
        while (session.NativeLoadStatus != CompletedLoadStatus || session.CurrentUri != session.RequestedUri)
        {
            if (Stopwatch.GetElapsedTime(start).TotalMilliseconds >= TimeoutMilliseconds)
            {
                throw new TimeoutException($"Servo did not complete {stage}; NativeLoadStatus={session.NativeLoadStatus}; CurrentUri={session.CurrentUri}.");
            }

            session.Pump();
            Thread.Sleep(PumpIntervalMilliseconds);
        }
    }

    /// <summary>Copies a matching actual frame and observes the retained screenshot gate.</summary>
    /// <param name="session">The owner-thread session.</param>
    /// <param name="color">The expected RGBA color.</param>
    /// <param name="width">The required physical width.</param>
    /// <param name="height">The required physical height.</param>
    /// <param name="stage">The transition described by a timeout.</param>
    /// <returns>The copied frame observations.</returns>
    private static FrameSnapshot CaptureFrame(ServoBrowserSession session, SKColor color, int width, int height, string stage)
    {
        var gate = session.EvaluateJavaScript(ReadPermanentGate, TimeSpan.FromMilliseconds(ScriptTimeoutMilliseconds));
        var start = Stopwatch.GetTimestamp();
        while (Stopwatch.GetElapsedTime(start).TotalMilliseconds < TimeoutMilliseconds)
        {
            session.Pump();
            var frame = session.LastFrame;
            if (frame is not null && MatchesFrame(frame, color, width, height))
            {
                return new(ReadPixel(frame), ReadPixel(frame, 0), ReadPixel(frame, frame.Height - 1), frame.Width, frame.Height, session.NativeLoadStatus, gate);
            }

            Thread.Sleep(PumpIntervalMilliseconds);
        }

        var observed = session.LastFrame;
        var actual = observed is null ? "no frame" : $"{observed.Width}x{observed.Height}, pixel={ReadPixel(observed)}";
        var permanentGate = gate.Kind == ServoScriptValueKind.Boolean && gate.Boolean;
        throw new TimeoutException(
            $"Servo did not produce {stage}: expected {width}x{height}, pixel={color}; actual {actual}; NativeLoadStatus={session.NativeLoadStatus}; test-wait={permanentGate}.");
    }

    /// <summary>Checks dimensions before reading the solid-color fixture pixel.</summary>
    /// <param name="frame">The latest owned frame.</param>
    /// <param name="color">The expected RGBA color.</param>
    /// <param name="width">The required physical width.</param>
    /// <param name="height">The required physical height.</param>
    /// <returns>Whether the frame contains the expected color at the exact dimensions.</returns>
    private static bool MatchesFrame(ServoFrame frame, SKColor color, int width, int height) =>
        frame.Width == width && frame.Height == height && ReadPixel(frame) == color;

    /// <summary>Copies a fixture pixel without retaining native memory.</summary>
    /// <param name="frame">The independently owned RGBA frame.</param>
    /// <returns>The actual four-channel pixel color.</returns>
    private static SKColor ReadPixel(ServoFrame frame) => ReadPixel(frame, SampleY);

    /// <summary>Copies an RGBA pixel at a selected row to check vertical frame orientation.</summary>
    /// <param name="frame">The independently owned RGBA frame.</param>
    /// <param name="sampleY">The physical row within the frame.</param>
    /// <returns>The actual four-channel pixel color.</returns>
    private static SKColor ReadPixel(ServoFrame frame, int sampleY)
    {
        var pixels = new byte[frame.ByteLength];
        frame.CopyPixels(pixels);
        var offset = checked(((sampleY * frame.Width) + SampleX) * BytesPerPixel);
        return new(pixels[offset], pixels[offset + GreenChannelOffset], pixels[offset + BlueChannelOffset], pixels[offset + AlphaChannelOffset]);
    }

    /// <summary>Retains copied frame metadata and document state for asynchronous assertions.</summary>
    /// <param name="Color">The actual RGBA pixel.</param>
    /// <param name="TopColor">The white top-edge orientation marker.</param>
    /// <param name="BottomColor">The cyan bottom-edge orientation marker.</param>
    /// <param name="Width">The physical frame width.</param>
    /// <param name="Height">The physical frame height.</param>
    /// <param name="LoadStatus">The document's native load status.</param>
    /// <param name="Gate">The document's permanent gate observation.</param>
    private sealed record FrameSnapshot(SKColor Color, SKColor TopColor, SKColor BottomColor, int Width, int Height, int LoadStatus, ServoScriptValue Gate);

    /// <summary>Retains each independently observed live rendering transition.</summary>
    /// <param name="FirstInitial">The first view's red frame.</param>
    /// <param name="SecondInitial">The second view's blue frame.</param>
    /// <param name="FirstUpdated">The first view's JavaScript-updated green frame.</param>
    /// <param name="FirstResized">The first view's green frame at the exact resized dimensions.</param>
    /// <param name="SecondNavigated">The second view's new magenta document frame.</param>
    /// <param name="SecondSurviving">The surviving second view's JavaScript-updated yellow frame.</param>
    private sealed record LiveFrameSnapshot(
        FrameSnapshot FirstInitial,
        FrameSnapshot SecondInitial,
        FrameSnapshot FirstUpdated,
        FrameSnapshot FirstResized,
        FrameSnapshot SecondNavigated,
        FrameSnapshot SecondSurviving);
}

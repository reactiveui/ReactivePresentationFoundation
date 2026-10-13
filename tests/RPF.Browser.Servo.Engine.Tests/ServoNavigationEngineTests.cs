// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Browser.Servo.Engine.Tests;

/// <summary>Verifies real engine history, reload and physical viewport operations.</summary>
[NotInParallel]
public sealed class ServoNavigationEngineTests
{
    /// <summary>The engine library environment variable.</summary>
    private const string EnginePathVariable = "RPF_SERVO_ENGINE_PATH";

    /// <summary>The initial physical viewport width.</summary>
    private const int InitialWidth = 128;

    /// <summary>The initial physical viewport height.</summary>
    private const int InitialHeight = 96;

    /// <summary>The resized physical viewport width.</summary>
    private const int ResizedWidth = 160;

    /// <summary>The resized physical viewport height.</summary>
    private const int ResizedHeight = 120;

    /// <summary>The timeout for each asynchronous engine transition.</summary>
    private const int TimeoutMilliseconds = 30_000;

    /// <summary>The short delay between owner-thread event loop pumps.</summary>
    private const int PumpIntervalMilliseconds = 10;

    /// <summary>The number of bytes in one RGBA pixel.</summary>
    private const int BytesPerPixel = 4;

    /// <summary>The blue channel position in an RGBA pixel.</summary>
    private const int BlueChannelOffset = 2;

    /// <summary>The alpha channel position in an RGBA pixel.</summary>
    private const int AlphaChannelOffset = 3;

    /// <summary>The physical pixel within the DPI-scaled square.</summary>
    private const int DpiInsideCoordinate = 48;

    /// <summary>The physical pixel outside the DPI-scaled square.</summary>
    private const int DpiOutsideCoordinate = 80;

    /// <summary>The doubled device scale.</summary>
    private const double DoubledScale = 2;

    /// <summary>The fixture's CSS square size.</summary>
    private const int SquareSize = 32;

    /// <summary>Verifies history traversal, reload, current URI, resize and DPI using actual page pixels.</summary>
    /// <returns>The asynchronous assertions after the owner-thread operations finish.</returns>
    [Test]
    public async Task HistoryReloadResizeAndDpiUseActualEngineState()
    {
        var snapshot = await ServoEngineThread.InvokeAsync(RunNavigationScenario);
        await Assert.That(snapshot.CanGoBack).IsTrue();
        await Assert.That(snapshot.CanGoForwardAfterBack).IsTrue();
        await Assert.That(snapshot.CanGoForwardAtEnd).IsFalse();
        await Assert.That(snapshot.RequestedUri).IsEqualTo(snapshot.SecondUri);
        await Assert.That(snapshot.UriAfterBack).IsEqualTo(snapshot.FirstUri);
        await Assert.That(snapshot.UriAfterForward).IsEqualTo(snapshot.SecondUri);
        await Assert.That(snapshot.ResizeFrame.Width).IsEqualTo(ResizedWidth);
        await Assert.That(snapshot.ResizeFrame.Height).IsEqualTo(ResizedHeight);
        await Assert.That(ReadPixel(snapshot.ResizeFrame, DpiInsideCoordinate, DpiInsideCoordinate)).IsEqualTo(SKColors.Blue);
        await Assert.That(ReadPixel(snapshot.ResizeFrame, DpiOutsideCoordinate, DpiOutsideCoordinate)).IsEqualTo(SKColors.Lime);
        await Assert.That(snapshot.ResizeFrame.Sequence).IsGreaterThan(snapshot.ReloadSequence);
    }

    /// <summary>Runs all native operations synchronously on their creating thread.</summary>
    /// <returns>The independently owned final frame and observed navigation states.</returns>
    private static NavigationSnapshot RunNavigationScenario()
    {
        var engine = Environment.GetEnvironmentVariable(EnginePathVariable);
        if (string.IsNullOrWhiteSpace(engine) || !Path.IsPathFullyQualified(engine))
        {
            throw new InvalidOperationException($"Set {EnginePathVariable} to the real extension-enabled Servo engine library.");
        }

        var directory = Path.Combine(Path.GetTempPath(), $"rpf-servo-navigation-{Guid.NewGuid():N}");
        _ = Directory.CreateDirectory(directory);
        var firstPath = Path.Combine(directory, "first.html");
        var secondPath = Path.Combine(directory, "second.html");
        try
        {
            File.WriteAllText(firstPath, CreatePage("#ff0000"));
            File.WriteAllText(secondPath, CreatePage("#ffff00"));
            return CaptureScenario(engine, new(firstPath), new(secondPath), secondPath);
        }
        finally
        {
            File.Delete(firstPath);
            File.Delete(secondPath);
            Directory.Delete(directory);
        }
    }

    /// <summary>Creates a page with a colored background and a fixed CSS-sized blue square.</summary>
    /// <param name="background">The fixture background color.</param>
    /// <returns>The standalone HTML fixture.</returns>
    private static string CreatePage(string background) => $$"""
        <!doctype html><html><head><meta charset="utf-8"><style>
        html,body{margin:0;width:100%;height:100%;background:{{background}}}
        div{position:absolute;width:{{SquareSize}}px;height:{{SquareSize}}px;background:#0000ff}
        </style></head><body><div></div></body></html>
        """;

    /// <summary>Traverses actual engine history, reloads changed file content and changes physical size and DPI.</summary>
    /// <param name="engine">The actual engine path.</param>
    /// <param name="first">The first fixture URI.</param>
    /// <param name="second">The second fixture URI.</param>
    /// <param name="secondPath">The second fixture file to update before reload.</param>
    /// <returns>The owned frame and observed navigation state.</returns>
    private static NavigationSnapshot CaptureScenario(string engine, Uri first, Uri second, string secondPath)
    {
        using var session = new ServoBrowserSession(engine, InitialWidth, InitialHeight);
        session.Load(first);
        var firstFrame = PumpUntil(session, first, InitialWidth, InitialHeight, SKColors.Red, 0);
        session.Load(second);
        var secondFrame = PumpUntil(session, second, InitialWidth, InitialHeight, SKColors.Yellow, firstFrame.Sequence);
        var canGoBack = session.CanGoBack;
        session.GoBack();
        var backFrame = PumpUntil(session, first, InitialWidth, InitialHeight, SKColors.Red, secondFrame.Sequence);
        var afterBack = session.CurrentUri;
        var canGoForward = session.CanGoForward;
        session.GoForward();
        var forwardFrame = PumpUntil(session, second, InitialWidth, InitialHeight, SKColors.Yellow, backFrame.Sequence);
        var afterForward = session.CurrentUri;
        var forwardAtEnd = session.CanGoForward;
        File.WriteAllText(secondPath, CreatePage("#00ff00"));
        session.Reload();
        var reloadFrame = PumpUntil(session, second, InitialWidth, InitialHeight, SKColors.Lime, forwardFrame.Sequence);
        session.Resize(ResizedWidth, ResizedHeight, DoubledScale);
        var resizeFrame = PumpUntil(session, second, ResizedWidth, ResizedHeight, SKColors.Lime, reloadFrame.Sequence);
        return new(first, second, session.RequestedUri, afterBack, afterForward, canGoBack, canGoForward, forwardAtEnd, reloadFrame.Sequence, resizeFrame);
    }

    /// <summary>Pumps until a fresh frame, current URI and actual page color agree.</summary>
    /// <param name="session">The owner-thread session.</param>
    /// <param name="uri">The expected committed URI.</param>
    /// <param name="width">The physical frame width.</param>
    /// <param name="height">The physical frame height.</param>
    /// <param name="color">The background color.</param>
    /// <param name="previousSequence">The frame sequence before the operation.</param>
    /// <returns>The independently owned matching frame.</returns>
    private static ServoFrame PumpUntil(ServoBrowserSession session, Uri uri, int width, int height, SKColor color, uint previousSequence)
    {
        var start = Stopwatch.GetTimestamp();
        while (Stopwatch.GetElapsedTime(start).TotalMilliseconds < TimeoutMilliseconds)
        {
            session.Pump();
            var frame = session.LastFrame;
            if (frame is not null && frame.Width == width && frame.Height == height && frame.Sequence > previousSequence && session.CurrentUri == uri &&
                ReadPixel(frame, width - 1, height - 1) == color)
            {
                return frame;
            }

            Thread.Sleep(PumpIntervalMilliseconds);
        }

        throw new TimeoutException($"No matching Servo frame for {uri}, {width}x{height}, {color}. Current URI: {session.CurrentUri}; frame: {session.LastFrame?.Width}x{session.LastFrame?.Height}.");
    }

    /// <summary>Reads an independently owned frame pixel.</summary>
    /// <param name="frame">The actual frame.</param>
    /// <param name="x">The physical pixel column.</param>
    /// <param name="y">The physical pixel row.</param>
    /// <returns>The unpremultiplied color.</returns>
    private static SKColor ReadPixel(ServoFrame frame, int x, int y)
    {
        var pixels = new byte[frame.ByteLength];
        frame.CopyPixels(pixels);
        var index = checked(((y * frame.Width) + x) * BytesPerPixel);
        return new(pixels[index], pixels[index + 1], pixels[index + BlueChannelOffset], pixels[index + AlphaChannelOffset]);
    }

    /// <summary>Retains native results until asynchronous assertions begin.</summary>
    /// <param name="FirstUri">The first fixture URI.</param>
    /// <param name="SecondUri">The second fixture URI.</param>
    /// <param name="RequestedUri">The last explicit requested URI.</param>
    /// <param name="UriAfterBack">The actual URI after backward traversal.</param>
    /// <param name="UriAfterForward">The actual URI after forward traversal.</param>
    /// <param name="CanGoBack">The back state after the second page.</param>
    /// <param name="CanGoForwardAfterBack">The forward state after backward traversal.</param>
    /// <param name="CanGoForwardAtEnd">The forward state at the end of history.</param>
    /// <param name="ReloadSequence">The sequence of the reloaded frame.</param>
    /// <param name="ResizeFrame">The owned resized frame.</param>
    private sealed record NavigationSnapshot(
        Uri FirstUri,
        Uri SecondUri,
        Uri? RequestedUri,
        Uri? UriAfterBack,
        Uri? UriAfterForward,
        bool CanGoBack,
        bool CanGoForwardAfterBack,
        bool CanGoForwardAtEnd,
        uint ReloadSequence,
        ServoFrame ResizeFrame);
}

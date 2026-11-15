// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Browser.Servo.Engine.Tests;

/// <summary>Checks the managed Servo session against an externally supplied browser engine.</summary>
public sealed class ServoBrowserSessionEngineTests
{
    /// <summary>The environment variable containing the real Servo engine library path.</summary>
    private const string EnginePathVariable = "RPF_SERVO_ENGINE_PATH";

    /// <summary>The width of the captured viewport.</summary>
    private const int ViewportWidth = 128;

    /// <summary>The height of the captured viewport.</summary>
    private const int ViewportHeight = 96;

    /// <summary>The rendered blue square dimension.</summary>
    private const int SquareDimension = 32;

    /// <summary>The native status indicating that the requested load completed.</summary>
    private const int LoadCompletedStatus = 2;

    /// <summary>The maximum time allowed for the engine to load the local fixture.</summary>
    private const int LoadTimeoutMilliseconds = 30_000;

    /// <summary>The short interval between synchronous engine pumps.</summary>
    private const int PumpIntervalMilliseconds = 10;

    /// <summary>The RGBA byte count for a single pixel.</summary>
    private const int BytesPerPixel = 4;

    /// <summary>The sample coordinate inside the blue square.</summary>
    private const int BlueSampleCoordinate = 8;

    /// <summary>The sample x coordinate on the red background.</summary>
    private const int RedSampleX = 80;

    /// <summary>The sample y coordinate on the red background.</summary>
    private const int RedSampleY = 60;

    /// <summary>The blue fixture pixel in RGBA order.</summary>
    private static readonly byte[] BluePixel = [0, 0, byte.MaxValue, byte.MaxValue];

    /// <summary>The red fixture pixel in RGBA order.</summary>
    private static readonly byte[] RedPixel = [byte.MaxValue, 0, 0, byte.MaxValue];

    /// <summary>The local HTML fixture rendered by the real engine.</summary>
    private static readonly string HtmlFixture = $$"""
        <!doctype html>
        <html><head><meta charset="utf-8"><style>
        html,body{margin:0;width:100%;height:100%;background:#ff0000}
        .square{position:absolute;left:0;top:0;width:{{SquareDimension}}px;height:{{SquareDimension}}px;background:#0000ff}
        </style></head><body><div class="square"></div></body></html>
        """;

    /// <summary>Verifies navigation, completed loading, rendered pixels, and frame ownership.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task LocalHtmlFixtureLoadsAndPublishesOwnedRgbaFrame()
    {
        var snapshot = await ServoEngineThread.InvokeAsync(ReadRenderedFixture);
        await Assert.That(snapshot.RequestedUri).IsEqualTo(snapshot.FixtureUri);
        await Assert.That(snapshot.RenderedBlue).IsEqualTo(SKColors.Blue);
        await Assert.That(snapshot.RenderedRed).IsEqualTo(SKColors.Red);
        await Assert.That(snapshot.NativeLoadStatus).IsEqualTo(LoadCompletedStatus);
        await Assert.That(snapshot.Width).IsEqualTo(ViewportWidth);
        await Assert.That(snapshot.Height).IsEqualTo(ViewportHeight);
        await Assert.That(snapshot.Sequence).IsGreaterThan(0U);
        await Assert.That(snapshot.Pixels.Length).IsEqualTo(ViewportWidth * ViewportHeight * BytesPerPixel);
        if (snapshot.Pixels.Length != ViewportWidth * ViewportHeight * BytesPerPixel)
        {
            return;
        }

        await Assert.That(ReadPixel(snapshot.Pixels, BlueSampleCoordinate, BlueSampleCoordinate)).IsEquivalentTo(BluePixel, TUnit.Assertions.Enums.CollectionOrdering.Matching);
        await Assert.That(ReadPixel(snapshot.Pixels, RedSampleX, RedSampleY)).IsEquivalentTo(RedPixel, TUnit.Assertions.Enums.CollectionOrdering.Matching);
    }

    /// <summary>Loads and pumps the fixture on one thread, then copies its frame after session disposal.</summary>
    /// <returns>The requested URI, raw status, dimensions, and owned pixel copy.</returns>
    private static EngineSnapshot ReadRenderedFixture()
    {
        var enginePath = Environment.GetEnvironmentVariable(EnginePathVariable);
        if (string.IsNullOrWhiteSpace(enginePath) || !Path.IsPathFullyQualified(enginePath))
        {
            throw new InvalidOperationException($"Set {EnginePathVariable} to the absolute path of the real Servo engine library to run this integration test.");
        }

        var fixturePath = Path.Combine(Path.GetTempPath(), $"rpf-servo-fixture-{Guid.NewGuid():N}.html");
        try
        {
            File.WriteAllText(fixturePath, HtmlFixture);
            return CaptureEngine(enginePath, new(fixturePath));
        }
        finally
        {
            File.Delete(fixturePath);
        }
    }

    /// <summary>Captures requested URI, status, dimensions, and pixels from one session thread.</summary>
    /// <param name="enginePath">The absolute path to the real Servo engine library.</param>
    /// <param name="fixtureUri">The URI of the local HTML fixture.</param>
    /// <returns>The captured engine values and a pixel copy made after disposal.</returns>
    private static EngineSnapshot CaptureEngine(string enginePath, Uri fixtureUri)
    {
        Uri? requestedUri;
        int loadStatus;
        ServoFrame? ownedFrame;
        using (var session = new ServoBrowserSession(enginePath, ViewportWidth, ViewportHeight))
        {
            session.Load(fixtureUri);
            ownedFrame = PumpUntilFixturePixels(session);
            requestedUri = session.RequestedUri;
            loadStatus = session.NativeLoadStatus;
        }

        var pixels = CopyFrame(ownedFrame);
        var rendered = RenderFrame(ownedFrame);
        return new(fixtureUri, requestedUri, loadStatus, ownedFrame?.Width ?? 0, ownedFrame?.Height ?? 0, ownedFrame?.Sequence ?? 0, pixels, rendered.Blue, rendered.Red);
    }

    /// <summary>Pumps synchronously until the completed page has the expected viewport and colors.</summary>
    /// <param name="session">The session owned by the calling thread.</param>
    /// <returns>The latest frame when the deadline expires, or the matching frame when ready.</returns>
    private static ServoFrame? PumpUntilFixturePixels(ServoBrowserSession session)
    {
        var startTimestamp = Stopwatch.GetTimestamp();
        while (Stopwatch.GetElapsedTime(startTimestamp).TotalMilliseconds < LoadTimeoutMilliseconds)
        {
            session.Pump();
            var frame = session.LastFrame;
            if (frame is { Width: ViewportWidth, Height: ViewportHeight } && session.NativeLoadStatus == LoadCompletedStatus && HasFixturePixels(frame))
            {
                return frame;
            }

            Thread.Sleep(PumpIntervalMilliseconds);
        }

        return session.LastFrame;
    }

    /// <summary>Copies the owned frame into bytes after the native session has closed.</summary>
    /// <param name="frame">The managed frame retained from the session.</param>
    /// <returns>The pixel bytes, or an empty array when no frame arrived.</returns>
    private static byte[] CopyFrame(ServoFrame? frame)
    {
        if (frame is null)
        {
            return [];
        }

        var pixels = new byte[frame.ByteLength];
        frame.CopyPixels(pixels);
        return pixels;
    }

    /// <summary>Draws the actual engine frame inside an RPF window's visual tree after session disposal.</summary>
    /// <param name="frame">The independently owned engine frame.</param>
    /// <returns>The two samples captured through the RPF drawing pipeline.</returns>
    private static (SKColor Blue, SKColor Red) RenderFrame(ServoFrame? frame)
    {
        var window = new Window
        {
            Width = ViewportWidth,
            Height = ViewportHeight,
            Visibility = Visibility.Visible,
            Content = new ServoFramePresenter { Frame = frame },
        };
        window.Measure(new(ViewportWidth, ViewportHeight));
        window.Arrange(new(0, 0, ViewportWidth, ViewportHeight));
        using var bitmap = new SKBitmap(ViewportWidth, ViewportHeight);
        using var canvas = new SKCanvas(bitmap);
        canvas.Clear(SKColors.White);
        new SkiaVisualRenderer().Render(window, canvas);
        return (bitmap.GetPixel(BlueSampleCoordinate, BlueSampleCoordinate), bitmap.GetPixel(RedSampleX, RedSampleY));
    }

    /// <summary>Checks the two fixture samples in a frame.</summary>
    /// <param name="frame">The frame to inspect.</param>
    /// <returns>True when the opaque blue square and red background are present.</returns>
    private static bool HasFixturePixels(ServoFrame frame)
    {
        var pixels = CopyFrame(frame);
        return PixelMatches(pixels, BlueSampleCoordinate, BlueSampleCoordinate, BluePixel) &&
            PixelMatches(pixels, RedSampleX, RedSampleY, RedPixel);
    }

    /// <summary>Checks a pixel against its expected RGBA channels.</summary>
    /// <param name="pixels">The tightly packed frame bytes.</param>
    /// <param name="x">The horizontal pixel coordinate.</param>
    /// <param name="y">The vertical pixel coordinate.</param>
    /// <param name="expected">The expected RGBA pixel.</param>
    /// <returns>True when all four channels match.</returns>
    private static bool PixelMatches(byte[] pixels, int x, int y, byte[] expected) =>
        pixels.AsSpan(checked(((y * ViewportWidth) + x) * BytesPerPixel), BytesPerPixel).SequenceEqual(expected);

    /// <summary>Reads one RGBA pixel from the tightly packed viewport.</summary>
    /// <param name="pixels">The copied RGBA viewport.</param>
    /// <param name="x">The horizontal pixel coordinate.</param>
    /// <param name="y">The vertical pixel coordinate.</param>
    /// <returns>The four channel values for that pixel.</returns>
    private static byte[] ReadPixel(byte[] pixels, int x, int y)
    {
        var pixel = new byte[BytesPerPixel];
        pixels.AsSpan(checked(((y * ViewportWidth) + x) * BytesPerPixel), BytesPerPixel).CopyTo(pixel);
        return pixel;
    }

    /// <summary>An immutable snapshot captured from the engine before asynchronous assertions begin.</summary>
    /// <param name="FixtureUri">The local HTML fixture URI.</param>
    /// <param name="RequestedUri">The URI recorded by the managed session.</param>
    /// <param name="NativeLoadStatus">The raw native load status.</param>
    /// <param name="Width">The captured frame width.</param>
    /// <param name="Height">The captured frame height.</param>
    /// <param name="Sequence">The captured frame sequence.</param>
    /// <param name="Pixels">The copied RGBA frame bytes.</param>
    /// <param name="RenderedBlue">The blue sample rendered by the RPF window.</param>
    /// <param name="RenderedRed">The red sample rendered by the RPF window.</param>
    private sealed record EngineSnapshot(Uri FixtureUri, Uri? RequestedUri, int NativeLoadStatus, int Width, int Height, uint Sequence, byte[] Pixels, SKColor RenderedBlue, SKColor RenderedRed);
}

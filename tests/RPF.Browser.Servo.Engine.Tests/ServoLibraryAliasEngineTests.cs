// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Browser.Servo.Engine.Tests;

/// <summary>Checks that engine library aliases share one persistent Servo runtime.</summary>
[NotInParallel]
public sealed class ServoLibraryAliasEngineTests
{
    /// <summary>The red fixture filename.</summary>
    private const string RedPageName = "red.html";

    /// <summary>The blue fixture filename.</summary>
    private const string BluePageName = "blue.html";

    /// <summary>The green fixture filename.</summary>
    private const string GreenPageName = "green.html";

    /// <summary>The environment variable containing the original engine path.</summary>
    private const string EnginePathVariable = "RPF_SERVO_ENGINE_PATH";

    /// <summary>The environment variable containing the hard-linked engine alias path.</summary>
    private const string EngineAliasPathVariable = "RPF_SERVO_ENGINE_ALIAS_PATH";

    /// <summary>The physical viewport width.</summary>
    private const int ViewportWidth = 128;

    /// <summary>The physical viewport height.</summary>
    private const int ViewportHeight = 96;

    /// <summary>The deadline for a real rendering transition.</summary>
    private const int TimeoutMilliseconds = 30_000;

    /// <summary>The delay between owner-thread engine pumps.</summary>
    private const int PumpIntervalMilliseconds = 10;

    /// <summary>The size of each tightly packed RGBA pixel.</summary>
    private const int BytesPerPixel = 4;

    /// <summary>The sampled physical pixel column.</summary>
    private const int SampleX = 64;

    /// <summary>The sampled physical pixel row.</summary>
    private const int SampleY = 48;

    /// <summary>The red channel offset within an RGBA pixel.</summary>
    private const int RedChannelOffset = 0;

    /// <summary>The green channel offset within an RGBA pixel.</summary>
    private const int GreenChannelOffset = 1;

    /// <summary>The blue channel offset within an RGBA pixel.</summary>
    private const int BlueChannelOffset = 2;

    /// <summary>The alpha channel offset within an RGBA pixel.</summary>
    private const int AlphaChannelOffset = 3;

    /// <summary>Verifies distinct real pages render through aliased paths and remain reusable.</summary>
    /// <returns>A task representing asynchronous assertions over copied frame data.</returns>
    [Test]
    public async Task AliasedEnginePathsSharePersistentRuntimeAndCanReopen()
    {
        var snapshot = await CaptureAliasScenarioAsync();
        await Assert.That(ReadPixel(snapshot.OriginalRedPixels)).IsEqualTo(SKColors.Red);
        await Assert.That(ReadPixel(snapshot.AliasBluePixels)).IsEqualTo(SKColors.Blue);
        await Assert.That(snapshot.InitialBuffersAreDistinct).IsTrue();
        await Assert.That(ReadPixel(snapshot.ReopenedAliasGreenPixels)).IsEqualTo(SKColors.Lime);
        await Assert.That(snapshot.OriginalRedPixelsAreRetained).IsTrue();
        await Assert.That(snapshot.AliasBluePixelsAreRetained).IsTrue();
    }

    /// <summary>Runs the native scenario on the persistent Servo owner thread.</summary>
    /// <returns>Copied pixels and ownership observations for asynchronous assertions.</returns>
    private static Task<AliasSnapshot> CaptureAliasScenarioAsync() =>
        ServoEngineThread.InvokeAsync(RunAliasScenario);

    /// <summary>Creates fixture pages and runs the aliased engine path scenario.</summary>
    /// <returns>The captured results independent of native frame memory.</returns>
    private static AliasSnapshot RunAliasScenario()
    {
        var enginePath = ReadRequiredEnginePath(EnginePathVariable);
        var engineAliasPath = ReadRequiredEnginePath(EngineAliasPathVariable);
        if (string.Equals(enginePath, engineAliasPath, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException($"{EngineAliasPathVariable} must be a distinct hard-link path.");
        }

        var directory = Path.Combine(Path.GetTempPath(), $"rpf-servo-alias-{Guid.NewGuid():N}");
        _ = Directory.CreateDirectory(directory);
        try
        {
            File.WriteAllText(Path.Combine(directory, RedPageName), CreatePage("#ff0000"));
            File.WriteAllText(Path.Combine(directory, BluePageName), CreatePage("#0000ff"));
            File.WriteAllText(Path.Combine(directory, GreenPageName), CreatePage("#00ff00"));
            return CaptureAliasedViews(enginePath, engineAliasPath, directory);
        }
        finally
        {
            foreach (var filename in new[] { RedPageName, BluePageName, GreenPageName })
            {
                File.Delete(Path.Combine(directory, filename));
            }

            Directory.Delete(directory);
        }
    }

    /// <summary>Requires an absolute path to an existing engine library.</summary>
    /// <param name="variableName">The environment variable to read.</param>
    /// <returns>The configured engine library path.</returns>
    private static string ReadRequiredEnginePath(string variableName)
    {
        var path = Environment.GetEnvironmentVariable(variableName);
        if (string.IsNullOrWhiteSpace(path) || !Path.IsPathFullyQualified(path) || !File.Exists(path))
        {
            throw new InvalidOperationException($"Set {variableName} to an absolute path of an existing engine library.");
        }

        return path;
    }

    /// <summary>Opens both engine-path sessions, closes them, and reopens the alias path.</summary>
    /// <param name="enginePath">The original engine library path.</param>
    /// <param name="engineAliasPath">The hard-link alias path.</param>
    /// <param name="directory">The temporary fixture directory.</param>
    /// <returns>The observed colors and retained frame buffers.</returns>
    private static AliasSnapshot CaptureAliasedViews(string enginePath, string engineAliasPath, string directory)
    {
        var redUri = new Uri(Path.Combine(directory, RedPageName));
        var blueUri = new Uri(Path.Combine(directory, BluePageName));
        var greenUri = new Uri(Path.Combine(directory, GreenPageName));
        byte[] redPixels;
        byte[] bluePixels;
        ServoFrame redFrame;
        ServoFrame blueFrame;
        using (var original = new ServoBrowserSession(enginePath, ViewportWidth, ViewportHeight))
        using (var alias = new ServoBrowserSession(engineAliasPath, ViewportWidth, ViewportHeight))
        {
            original.Load(redUri);
            alias.Load(blueUri);
            (redFrame, blueFrame) = PumpUntilBothColors(original, alias);
            redPixels = CopyPixels(redFrame);
            bluePixels = CopyPixels(blueFrame);
        }

        using var reopenedAlias = new ServoBrowserSession(engineAliasPath, ViewportWidth, ViewportHeight);
        reopenedAlias.Load(greenUri);
        var greenPixels = CopyPixels(PumpUntilColor(reopenedAlias, SKColors.Lime));
        return new(
            redPixels,
            bluePixels,
            greenPixels,
            !redPixels.AsSpan().SequenceEqual(bluePixels),
            redPixels.AsSpan().SequenceEqual(CopyPixels(redFrame)),
            bluePixels.AsSpan().SequenceEqual(CopyPixels(blueFrame)));
    }

    /// <summary>Pumps both sessions until each renders its expected fixture color.</summary>
    /// <param name="original">The original engine-path session.</param>
    /// <param name="alias">The hard-link engine-path session.</param>
    /// <returns>The matching frames with native ownership retained by each session.</returns>
    private static (ServoFrame Red, ServoFrame Blue) PumpUntilBothColors(ServoBrowserSession original, ServoBrowserSession alias)
    {
        var start = Stopwatch.GetTimestamp();
        ServoFrame? red = null;
        ServoFrame? blue = null;
        while (Stopwatch.GetElapsedTime(start).TotalMilliseconds < TimeoutMilliseconds)
        {
            original.Pump();
            alias.Pump();
            red ??= MatchingFrame(original, SKColors.Red);
            blue ??= MatchingFrame(alias, SKColors.Blue);
            if (red is not null && blue is not null)
            {
                return (red, blue);
            }

            Thread.Sleep(PumpIntervalMilliseconds);
        }

        throw new TimeoutException("The aliased Servo sessions did not both render their expected colors.");
    }

    /// <summary>Pumps a session until its actual background matches.</summary>
    /// <param name="session">The session to pump.</param>
    /// <param name="expected">The expected background color.</param>
    /// <returns>The matching frame owned by the session.</returns>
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

    /// <summary>Returns the current frame when its dimensions and sampled color match.</summary>
    /// <param name="session">The session whose latest frame is inspected.</param>
    /// <param name="expected">The expected background color.</param>
    /// <returns>The matching frame or null.</returns>
    private static ServoFrame? MatchingFrame(ServoBrowserSession session, SKColor expected)
    {
        var frame = session.LastFrame;
        return frame is { Width: ViewportWidth, Height: ViewportHeight } && ReadPixel(frame) == expected ? frame : null;
    }

    /// <summary>Reads a fixture pixel from an owned Servo frame.</summary>
    /// <param name="frame">The owned frame to inspect.</param>
    /// <returns>The sampled color.</returns>
    private static SKColor ReadPixel(ServoFrame frame) => ReadPixel(CopyPixels(frame));

    /// <summary>Reads the sampled color from a copied RGBA buffer.</summary>
    /// <param name="pixels">The copied pixel buffer.</param>
    /// <returns>The sampled color.</returns>
    private static SKColor ReadPixel(byte[] pixels)
    {
        const int offset = checked(((SampleY * ViewportWidth) + SampleX) * BytesPerPixel);
        return new(
            pixels[offset + RedChannelOffset],
            pixels[offset + GreenChannelOffset],
            pixels[offset + BlueChannelOffset],
            pixels[offset + AlphaChannelOffset]);
    }

    /// <summary>Copies a frame without retaining native memory.</summary>
    /// <param name="frame">The owned frame.</param>
    /// <returns>The copied pixel buffer.</returns>
    private static byte[] CopyPixels(ServoFrame frame)
    {
        var pixels = new byte[frame.ByteLength];
        frame.CopyPixels(pixels);
        return pixels;
    }

    /// <summary>Creates a fixture page with a solid background.</summary>
    /// <param name="color">The CSS background color.</param>
    /// <returns>The standalone HTML page.</returns>
    private static string CreatePage(string color) => $$"""
        <!doctype html><html><head><meta charset="utf-8"><style>
        html,body{margin:0;width:100%;height:100%;background:{{color}}}
        </style></head><body></body></html>
        """;

    /// <summary>Retains results copied before closing the native sessions.</summary>
    /// <param name="OriginalRedPixels">Pixels rendered by the original path.</param>
    /// <param name="AliasBluePixels">Pixels rendered by the alias path.</param>
    /// <param name="ReopenedAliasGreenPixels">Pixels rendered after reopening the alias.</param>
    /// <param name="InitialBuffersAreDistinct">Whether the initial page buffers differ.</param>
    /// <param name="OriginalRedPixelsAreRetained">Whether the original copied buffer remains readable.</param>
    /// <param name="AliasBluePixelsAreRetained">Whether the alias copied buffer remains readable.</param>
    private sealed record AliasSnapshot(
        byte[] OriginalRedPixels,
        byte[] AliasBluePixels,
        byte[] ReopenedAliasGreenPixels,
        bool InitialBuffersAreDistinct,
        bool OriginalRedPixelsAreRetained,
        bool AliasBluePixelsAreRetained);
}

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;

namespace RPF.App.Smoke.Tests;

/// <summary>Runs the packaged SDK fixture in a separate process with its normal main thread.</summary>
public sealed class WpfApplicationTests
{
    /// <summary>Checks native startup, XAML layout, routed click, bound text, pixels and graceful shutdown.</summary>
    /// <param name="cancellationToken">Cancellation of the test run.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task PackagedApplicationRendersAndUpdatesBinding(CancellationToken cancellationToken)
    {
        const int shutdownTimeoutSeconds = 30;
        const int expectedExitCode = 17;
        var app = Environment.GetEnvironmentVariable("RPF_SMOKE_APP");
        if (string.IsNullOrEmpty(app))
        {
            Skip.Test("Build the SDK fixture using dotnet run tools/Build.cs -- smoke first.");
            return;
        }

        var directory = Environment.GetEnvironmentVariable("RPF_SMOKE_OUTPUT")
            ?? Path.GetDirectoryName(app) ?? throw new InvalidOperationException("An absolute application path is required.");
        _ = Directory.CreateDirectory(directory);
        var output = Path.Combine(directory, $"smoke-{Guid.NewGuid():N}");
        using var process = new Process
        {
            StartInfo = new("dotnet")
            {
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true,
            },
        };
        process.StartInfo.ArgumentList.Add(app);
        process.StartInfo.Environment["RPF_SMOKE_REPORT"] = output;
        process.StartInfo.Environment["RPF_SMOKE_EXIT_CODE"] = expectedExitCode.ToString(CultureInfo.InvariantCulture);
        _ = process.Start();
        var stdout = process.StandardOutput.ReadToEndAsync(cancellationToken);
        var stderr = process.StandardError.ReadToEndAsync(cancellationToken);
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(shutdownTimeoutSeconds));
        try
        {
            await process.WaitForExitAsync(timeout.Token);
        }
        finally
        {
            if (!process.HasExited)
            {
                process.Kill(entireProcessTree: true);
                await process.WaitForExitAsync(CancellationToken.None);
            }
        }

        var diagnostics = await stdout + await stderr;
        await Assert.That(ProcessExitObservation.ExitedWithCode(process, expectedExitCode)).IsTrue().Because(diagnostics);
        await Assert.That(File.Exists(output)).IsTrue().Because(diagnostics);
        var report = await File.ReadAllTextAsync(output, cancellationToken);
        await Assert.That(report).Contains("before=Clicks: 0");
        await Assert.That(report).Contains("after=Clicks: 1");
        await VerifyRenderedImage(output, cancellationToken);
    }

    /// <summary>Checks the fixture image dimensions, known colors and visible bound glyphs.</summary>
    /// <param name="output">The fixture report path.</param>
    /// <param name="cancellationToken">Cancellation of the test run.</param>
    /// <returns>A task representing the asynchronous verification.</returns>
    private static async Task VerifyRenderedImage(string output, CancellationToken cancellationToken)
    {
        const int minimumPngBytes = 100;
        const int pngWidthOffset = 16;
        const int pngHeightOffset = 20;
        const int pngDimensionBytes = 4;
        const int fixtureWidth = 480;
        const int fixtureHeight = 320;
        const int accentSampleX = 100;
        const int accentSampleY = 250;
        const int labelTop = 60;
        const int labelBottom = 100;
        const int labelLeft = 65;
        const int labelRight = 200;
        const int glyphRedThreshold = 50;
        const int minimumGlyphPixels = 10;
        var png = await File.ReadAllBytesAsync($"{output}.png", cancellationToken);
        await Assert.That(png.Length).IsGreaterThan(minimumPngBytes);
        await Assert.That(BinaryPrimitives.ReadInt32BigEndian(png.AsSpan(pngWidthOffset, pngDimensionBytes))).IsEqualTo(fixtureWidth);
        await Assert.That(BinaryPrimitives.ReadInt32BigEndian(png.AsSpan(pngHeightOffset, pngDimensionBytes))).IsEqualTo(fixtureHeight);
        using var bitmap = SKBitmap.Decode(png) ?? throw new InvalidOperationException("The fixture image could not be decoded.");
        await Assert.That(bitmap.GetPixel(0, 0)).IsEqualTo(new(0x18, 0x20, 0x2a));
        await Assert.That(bitmap.GetPixel(accentSampleX, accentSampleY)).IsEqualTo(new(0x4b, 0xb4, 0xd2));
        var textPixels = 0;
        for (var y = labelTop; y < labelBottom; y++)
        {
            for (var x = labelLeft; x < labelRight; x++)
            {
                if (bitmap.GetPixel(x, y).Red < glyphRedThreshold)
                {
                    textPixels++;
                }
            }
        }

        await Assert.That(textPixels).IsGreaterThan(minimumGlyphPixels).Because("The bound label must contain visible rendered glyphs.");
    }
}

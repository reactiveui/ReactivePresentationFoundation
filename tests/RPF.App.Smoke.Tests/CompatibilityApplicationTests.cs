// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.App.Smoke.Tests;

/// <summary>Verifies the unchanged control library and application through normal startup.</summary>
public sealed class CompatibilityApplicationTests
{
    /// <summary>Checks resources, styles, templates, item bindings, input and dynamic updates.</summary>
    /// <param name="cancellationToken">Cancellation of the test run.</param>
    /// <returns>The asynchronous verification.</returns>
    [Test]
    public async Task PackagedApplicationLoadsReusableControls(CancellationToken cancellationToken)
    {
        const int ShutdownTimeoutSeconds = 30;
        var app = Environment.GetEnvironmentVariable("RPF_COMPATIBILITY_APP");
        if (app is null)
        {
            Skip.Test("Build the compatibility fixture using the repository smoke command.");
            return;
        }

        await VerifyPortableDistribution(app, cancellationToken);
        var directory = Environment.GetEnvironmentVariable("RPF_SMOKE_OUTPUT")
            ?? Path.GetDirectoryName(app) ?? throw new InvalidOperationException("An absolute application path is required.");
        _ = Directory.CreateDirectory(directory);
        var output = Path.Combine(directory, $"compatibility-{Guid.NewGuid():N}");
        using var process = new Process
        {
            StartInfo = ApplicationLauncher.Create(app),
        };
        process.StartInfo.Environment["RPF_SMOKE_REPORT"] = output;
        _ = process.Start();
        var stdout = process.StandardOutput.ReadToEndAsync(cancellationToken);
        var stderr = process.StandardError.ReadToEndAsync(cancellationToken);
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(ShutdownTimeoutSeconds));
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
        await Assert.That(ProcessExitObservation.ExitedWithCode(process, 0)).IsTrue().Because(diagnostics);
        await Assert.That(File.Exists(output)).IsTrue().Because(diagnostics);
        var report = await File.ReadAllTextAsync(output, cancellationToken);
        foreach (var expected in new[]
        {
            "before=Changes: 0", "after=Changes: 1", "resource=True", "implicit-style=True",
            "explicit-style=True", "template=True", "items=2", "item-titles=2", "checked=True", "checkbox-clicks=1", "dynamic-resource=True",
            "canvas-offsets=True", "canvas-movement=True", "canvas-size=True", "dock-attached=True", "dock-last-child-fill=True", "canvas-binding=True", "canvas-clipping=True", "uniform-grid=True",
        })
        {
            await Assert.That(report).Contains(expected);
        }

        await VerifyImage(output);
    }

    /// <summary>Checks that the default portable publish omits optional native dependencies and symbols.</summary>
    /// <param name="app">The published application path.</param>
    /// <param name="cancellationToken">Cancellation of the test run.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task VerifyPortableDistribution(string app, CancellationToken cancellationToken)
    {
        var directory = Path.GetDirectoryName(app) ?? throw new InvalidOperationException("The publish directory is required.");
        if (OperatingSystem.IsMacOS())
        {
            // A bundle keeps its assemblies and libraries beside the folder of the executable.
            directory = Path.Combine(Path.GetDirectoryName(directory) ?? directory, "MonoBundle");
            await Assert.That(File.Exists(Path.Combine(directory, "RPF.Platform.dll"))).IsTrue();
            await Assert.That(File.Exists(Path.Combine(directory, "RPF.Native.dll"))).IsFalse();
            return;
        }

        if (!File.Exists(Path.Combine(directory, "RPF.Platform.dll")))
        {
            return;
        }

        await Assert.That(File.Exists(Path.Combine(directory, "libSkiaSharp.pdb"))).IsFalse();
        await Assert.That(File.Exists(Path.Combine(directory, "RPF.Native.dll"))).IsFalse();
        var dependencies = await File.ReadAllTextAsync(Path.ChangeExtension(app, ".deps.json"), cancellationToken);
        await Assert.That(dependencies).DoesNotContain("RPF.Native/");
    }

    /// <summary>Checks the screenshot contains the rendered library colors.</summary>
    /// <param name="output">The report path.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task VerifyImage(string output)
    {
        const int ImageWidth = 480;
        const int ImageHeight = 360;
        const int MinimumColoredPixels = 1000;
        using var bitmap = SKBitmap.Decode($"{output}.png") ?? throw new InvalidOperationException("The compatibility image could not be decoded.");
        await Assert.That(bitmap.Width).IsEqualTo(ImageWidth);
        await Assert.That(bitmap.Height).IsEqualTo(ImageHeight);
        var visiblePixels = 0;
        for (var y = 0; y < bitmap.Height; y++)
        {
            for (var x = 0; x < bitmap.Width; x++)
            {
                var pixel = bitmap.GetPixel(x, y);
                if (pixel.Red != pixel.Green || pixel.Green != pixel.Blue)
                {
                    visiblePixels++;
                }
            }
        }

        await Assert.That(visiblePixels).IsGreaterThan(MinimumColoredPixels).Because("The library resources and templates must produce visible colored pixels.");
    }
}

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.App.Smoke.Tests;

/// <summary>Verifies complete sample applications using their normal startup path.</summary>
public sealed class AdvancedApplicationTests
{
    /// <summary>Checks live editing, nested data, templates, resources and rendered glyphs.</summary>
    /// <param name="applicationVariable">The environment variable containing the published application.</param>
    /// <param name="cancellationToken">Cancellation of the test run.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("RPF_GALLERY_APP")]
    [Arguments("RPF_TASKBOARD_APP")]
    public async Task PublishedApplicationUpdatesBoundVisuals(string applicationVariable, CancellationToken cancellationToken)
    {
        const int ShutdownTimeoutSeconds = 30;
        const int GalleryWidth = 820;
        const int GalleryHeight = 680;
        const int BoardWidth = 900;
        const int BoardHeight = 720;
        var app = Environment.GetEnvironmentVariable(applicationVariable);
        if (app is null)
        {
            Skip.Test("Build the advanced fixtures using the repository smoke command.");
            return;
        }

        var directory = Environment.GetEnvironmentVariable("RPF_SMOKE_OUTPUT")
            ?? Path.GetDirectoryName(app) ?? throw new InvalidOperationException("The application path is required.");
        _ = Directory.CreateDirectory(directory);
        var output = Path.Combine(directory, $"advanced-{Guid.NewGuid():N}");
        using var process = new Process
        {
            StartInfo = new("dotnet") { RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false, CreateNoWindow = true },
        };
        process.StartInfo.ArgumentList.Add(app);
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
        await Assert.That(process.ExitCode).IsEqualTo(0).Because(diagnostics);
        await Assert.That(File.Exists(output)).IsTrue().Because(diagnostics);
        var report = await File.ReadAllTextAsync(output, cancellationToken);
        var gallery = applicationVariable == "RPF_GALLERY_APP";
        foreach (var expected in ExpectedReportLines(gallery))
        {
            await Assert.That(report).Contains(expected);
        }

        await VerifyImage(output, gallery ? GalleryWidth : BoardWidth, gallery ? GalleryHeight : BoardHeight);
    }

    /// <summary>Lists the observable application states required by each fixture.</summary>
    /// <param name="gallery">Whether to verify the gallery rather than task board.</param>
    /// <returns>The expected report lines.</returns>
    private static string[] ExpectedReportLines(bool gallery) =>
        gallery
            ? new[]
            {
                "initial-items=3", "unicode-bound=True", "selection-collapsed=True", "checkbox-bound=True",
                "template-trigger=True", "template-rollback=True", "added-items=4", "summary=Entries: 4",
                "implicit-style=True", "dynamic-resource=True", "layout=True", "item-glyphs=1",
                "focus-style=True", "focus-style-rollback=True",
                "unicode-backspace=True",
                "initial-preview-brush=True",
                "editor-binding=True", "preview-binding=True", "action-binding=True",
                "binding-diagnostics=Editor.Text TwoWay/PropertyChanged; Preview.Text bound=True; Action.IsEnabled bound=True; binding preserved=True",
            }
            : new[]
            {
                "projects=2", "initial-cards=3", "added-cards=4", "summary-after-add=Projects: 2; tasks: 4; open: 3",
                "filtered-cards=3", "completed-statuses=0", "nested-two-way=True",
                "summary-after-complete=Projects: 2; tasks: 4; open: 2", "converted-completed=2", "merged-theme=True", "layout=True",
            };

    /// <summary>Checks themed surfaces and distinct bright glyphs are rendered into the screenshot.</summary>
    /// <param name="output">The report path.</param>
    /// <param name="width">The expected screenshot width.</param>
    /// <param name="height">The expected screenshot height.</param>
    /// <returns>A task representing the asynchronous verification.</returns>
    private static async Task VerifyImage(string output, int width, int height)
    {
        const int ImageInset = 25;
        const int ColorSeparation = 10;
        const int BrightThreshold = 180;
        const int MinimumColoredPixels = 1000;
        const int MinimumBrightPixels = 50;
        const int MinimumHeadingGlyphPixels = 20;
        using var bitmap = SKBitmap.Decode($"{output}.png") ?? throw new InvalidOperationException("The sample screenshot is missing.");
        await Assert.That(bitmap.Width).IsEqualTo(width);
        await Assert.That(bitmap.Height).IsEqualTo(height);
        var colored = 0;
        var bright = 0;
        var headingGlyphs = 0;
        for (var y = ImageInset; y < height - ImageInset; y++)
        {
            for (var x = ImageInset; x < width - ImageInset; x++)
            {
                var pixel = bitmap.GetPixel(x, y);
                if (pixel.Blue > pixel.Red + ColorSeparation && pixel.Green > pixel.Red + ColorSeparation)
                {
                    colored++;
                }

                if (pixel.Red > BrightThreshold && pixel.Green > BrightThreshold && pixel.Blue > BrightThreshold)
                {
                    bright++;
                }

                if (IsHeadingGlyph(x, y, pixel))
                {
                    headingGlyphs++;
                }
            }
        }

        await Assert.That(colored).IsGreaterThan(MinimumColoredPixels);
        await Assert.That(bright).IsGreaterThan(MinimumBrightPixels);
        await Assert.That(headingGlyphs).IsGreaterThan(MinimumHeadingGlyphPixels).Because("The colored heading glyphs must render above the card and editor surfaces.");
    }

    /// <summary>Identifies cyan title pixels above the white editors and colored panels.</summary>
    /// <param name="x">The horizontal pixel offset.</param>
    /// <param name="y">The vertical pixel offset.</param>
    /// <param name="pixel">The decoded pixel color.</param>
    /// <returns>Whether the pixel belongs to the colored title region.</returns>
    private static bool IsHeadingGlyph(int x, int y, SKColor pixel)
    {
        const int HeadingRight = 700;
        const int HeadingBottom = 100;
        const int GlyphColorSeparation = 50;
        return x < HeadingRight && y < HeadingBottom && pixel.Green > pixel.Red + GlyphColorSeparation && pixel.Blue > pixel.Red + GlyphColorSeparation;
    }
}

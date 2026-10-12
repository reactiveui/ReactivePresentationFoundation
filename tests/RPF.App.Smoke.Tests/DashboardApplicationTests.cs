// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.App.Smoke.Tests;

/// <summary>Verifies shared live telemetry across separately hosted dashboard windows.</summary>
public sealed class DashboardApplicationTests
{
    /// <summary>Checks normal application startup, data updates, editing and shutdown.</summary>
    /// <param name="cancellationToken">Cancellation of the test run.</param>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task PublishedDashboardSharesLiveState(CancellationToken cancellationToken)
    {
        const int TimeoutSeconds = 30;
        var application = Environment.GetEnvironmentVariable("RPF_DASHBOARD_APP");
        if (application is null)
        {
            Skip.Test("Publish the dashboard through the repository smoke command.");
            return;
        }

        var directory = Environment.GetEnvironmentVariable("RPF_SMOKE_OUTPUT") ?? Path.GetDirectoryName(application)
            ?? throw new InvalidOperationException("The dashboard output directory is required.");
        _ = Directory.CreateDirectory(directory);
        var report = Path.Combine(directory, $"dashboard-{Guid.NewGuid():N}.txt");
        using var process = new Process
        {
            StartInfo = new("dotnet") { RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false, CreateNoWindow = true },
        };
        process.StartInfo.ArgumentList.Add(application);
        process.StartInfo.Environment["RPF_SMOKE_REPORT"] = report;
        _ = process.Start();
        var stdout = process.StandardOutput.ReadToEndAsync(cancellationToken);
        var stderr = process.StandardError.ReadToEndAsync(cancellationToken);
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(TimeoutSeconds));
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
        await Assert.That(File.Exists(report)).IsTrue().Because(diagnostics);
        var contents = await File.ReadAllTextAsync(report, cancellationToken);
        foreach (var expected in new[]
        {
            "live-updates=True", "windows=4", "shared-data=True", "pause=True", "operator=True", "filter=True",
            "alarms=True", "acknowledge=True", "layout=True", "catalog-editor=True", "catalog-slider=True", "catalog-pause=True", "catalog-control=True",
            "catalog-radio=True", "catalog-collapse=True", "catalog-header=True", "catalog-headered-template=True",
            "rich-layout=True", "rich-image=True", "rich-hyperlink=True", "rich-ribbon=True", "rich-future-input=True", "rich-caret-format=True",
            "rich-stream-Text=True", "rich-stream-Rich Text Format=True", "rich-stream-Xaml=True", "rich-stream-XamlPackage=True",
            "rich-clipboard=True",
        })
        {
            await Assert.That(contents).Contains(expected);
        }
    }
}

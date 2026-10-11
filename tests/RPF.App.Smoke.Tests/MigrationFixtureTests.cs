// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.App.Smoke.Tests;

/// <summary>Checks the shared migration window with application-level resources.</summary>
public sealed class MigrationFixtureTests
{
    /// <summary>Checks merged application resources and the routed click update.</summary>
    /// <param name="cancellationToken">Cancellation of the test run.</param>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task FixtureLoadsApplicationResources(CancellationToken cancellationToken)
    {
        const int ShutdownTimeoutSeconds = 30;
        var application = Environment.GetEnvironmentVariable("RPF_MIGRATION_FIXTURE_APP");
        if (application is null)
        {
            Skip.Test("Build the migration fixture with its smoke probe.");
            return;
        }

        var report = Path.Combine(Path.GetTempPath(), $"rpf-migration-{Guid.NewGuid():N}");
        using var process = new Process
        {
            StartInfo = new("dotnet") { RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false },
        };
        process.StartInfo.ArgumentList.Add(application);
        process.StartInfo.Environment["RPF_SMOKE_REPORT"] = report;
        _ = process.Start();
        var stdout = process.StandardOutput.ReadToEndAsync(cancellationToken);
        var stderr = process.StandardError.ReadToEndAsync(cancellationToken);
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(ShutdownTimeoutSeconds));
        try
        {
            await process.WaitForExitAsync(timeout.Token);
            var diagnostics = await stdout + await stderr;
            await Assert.That(ProcessExitObservation.ExitedWithCode(process, 0)).IsTrue().Because(diagnostics);
            await Assert.That(File.Exists(report)).IsTrue().Because(diagnostics);
            var contents = await File.ReadAllTextAsync(report, cancellationToken);
            await Assert.That(contents).Contains("application-resources=True").Because(diagnostics);
            await Assert.That(contents).Contains("before=Presses: 0").Because(diagnostics);
            await Assert.That(contents).Contains("after=Presses: 1").Because(diagnostics);
        }
        finally
        {
            if (!process.HasExited)
            {
                process.Kill(entireProcessTree: true);
                await process.WaitForExitAsync(CancellationToken.None);
            }

            File.Delete(report);
        }
    }
}

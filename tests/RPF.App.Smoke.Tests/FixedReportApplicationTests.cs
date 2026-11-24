// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.App.Smoke.Tests;

/// <summary>Checks the showcase's fixed-document and sequence workspace.</summary>
[NotInParallel]
public sealed class FixedReportApplicationTests
{
    /// <summary>The maximum time allowed for the instrumented application.</summary>
    private const int TimeoutSeconds = 90;

    /// <summary>The instrumented application reports accessible reading order, selection and find.</summary>
    /// <param name="cancellationToken">Cancellation of the test run.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FixedReportExercisesDocumentsAndAccessibleText(CancellationToken cancellationToken)
    {
        var application = Environment.GetEnvironmentVariable("RPF_FIXED_REPORT_APP");
        if (!OperatingSystem.IsLinux() || application is null)
        {
            Skip.Test("Build the instrumented fixed report and set RPF_FIXED_REPORT_APP on Linux.");
            return;
        }

        var directory = Directory.CreateTempSubdirectory("rpf-fixed-report-");
        try
        {
            var report = Path.Combine(directory.FullName, "report.txt");
            using var process = new Process
            {
                StartInfo = new("dotnet") { RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false, CreateNoWindow = true },
            };
            process.StartInfo.ArgumentList.Add(application);
            process.StartInfo.Environment["RPF_FIXED_REPORT_REPORT"] = report;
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
            await Assert.That(ProcessExitObservation.ExitedWithCode(process, 0)).IsTrue().Because(diagnostics);
            await Assert.That(File.Exists(report)).IsTrue().Because(diagnostics);
            var output = await File.ReadAllTextAsync(report, cancellationToken);
            await Assert.That(output).Contains("document=True");
            await Assert.That(output).Contains("sequence=True");
            await Assert.That(output).Contains("reading-order=True");
            await Assert.That(output).Contains("selection=True");
            await Assert.That(output).Contains("sequence-selection=True");
            await Assert.That(output).Contains("word-selection=True");
            await Assert.That(output).Contains("find=True");
            await Assert.That(output).Contains("copy=True");
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }
}

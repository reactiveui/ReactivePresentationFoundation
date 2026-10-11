// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.App.Smoke.Tests;

/// <summary>Checks the showcase's open and save file-dialog laboratory.</summary>
[NotInParallel]
public sealed class FileDialogApplicationTests
{
    /// <summary>Maximum time for the instrumented application.</summary>
    private const int TimeoutSeconds = 90;

    /// <summary>The lab reports validation, cancellation and accepted open/save selections.</summary>
    /// <param name="cancellationToken">Cancellation of the test run.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FileLabValidatesAndExercisesOpenAndSave(CancellationToken cancellationToken)
    {
        var application = Environment.GetEnvironmentVariable("RPF_FILE_LAB_APP");
        if (!OperatingSystem.IsLinux() || application is null)
        {
            Skip.Test("Build the instrumented file lab and set RPF_FILE_LAB_APP on Linux.");
            return;
        }

        var directory = Directory.CreateTempSubdirectory("rpf-file-lab-");
        try
        {
            await File.WriteAllTextAsync(Path.Combine(directory.FullName, "source.txt"), "fixture", cancellationToken);
            await File.WriteAllTextAsync(Path.Combine(directory.FullName, "vanishing.txt"), "temporary", cancellationToken);
            var contents = await RunApplicationAsync(application, directory.FullName, cancellationToken);
            await Assert.That(contents).Contains("options=True");
            await Assert.That(contents).Contains("filter-selected=True");
            await Assert.That(contents).Contains("invalid-filter=True");
            await Assert.That(contents).Contains("invalid-index=True");
            await Assert.That(contents).Contains("invalid-clears-selection=True");
            await Assert.That(contents).Contains("native-dialogs=9");
            await Assert.That(contents).Contains("prompts=3");
            await Assert.That(contents).Contains("cancelled=True");
            await Assert.That(contents).Contains("accepted=True");
            await Assert.That(contents).Contains("veto=True");
            await Assert.That(contents).Contains("handler-failure=True");
            await Assert.That(contents).Contains("streams=True");
            await Assert.That(await File.ReadAllTextAsync(Path.Combine(directory.FullName, "output.txt"), cancellationToken)).IsEqualTo("replacement");
            await Assert.That(await File.ReadAllTextAsync(Path.Combine(directory.FullName, "source.txt"), cancellationToken)).IsEqualTo("fixture");
            await Assert.That(File.Exists(Path.Combine(directory.FullName, "new-prompt.txt"))).IsFalse();
            await Assert.That(File.Exists(Path.Combine(directory.FullName, "vanishing.txt"))).IsFalse();
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }

    /// <summary>Runs the instrumented showcase with a private file fixture.</summary>
    /// <param name="application">The showcase application DLL.</param>
    /// <param name="directory">The temporary fixture directory.</param>
    /// <param name="cancellationToken">Cancellation of the test run.</param>
    /// <returns>The probe report.</returns>
    private static async Task<string> RunApplicationAsync(string application, string directory, CancellationToken cancellationToken)
    {
        var report = Path.Combine(directory, "report.txt");
        using var process = new Process
        {
            StartInfo = new("dotnet") { RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false, CreateNoWindow = true },
        };
        process.StartInfo.ArgumentList.Add(application);
        process.StartInfo.Environment["RPF_FILE_LAB_REPORT"] = report;
        process.StartInfo.Environment["RPF_FILE_LAB_ROOT"] = directory;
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
        return await File.ReadAllTextAsync(report, cancellationToken);
    }
}

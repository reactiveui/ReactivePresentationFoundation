// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.App.Smoke.Tests;

/// <summary>Checks the dashboard folder lab with a real native chooser.</summary>
public sealed class FolderDialogApplicationTests
{
    /// <summary>Opens the lab and checks the result after cancelling its native chooser.</summary>
    /// <param name="cancellationToken">Cancellation of the test run.</param>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task FolderLabReportsNativeCancellation(CancellationToken cancellationToken)
    {
        const int TimeoutSeconds = 90;
        var application = Environment.GetEnvironmentVariable("RPF_FOLDER_LAB_APP");
        if (application is null)
        {
            Skip.Test("Publish the dashboard with the folder lab probe and set RPF_FOLDER_LAB_APP.");
            return;
        }

        var directory = Environment.GetEnvironmentVariable("RPF_SMOKE_OUTPUT") ?? Path.GetTempPath();
        _ = Directory.CreateDirectory(directory);
        var report = Path.Combine(directory, $"folder-lab-{Guid.NewGuid():N}.txt");
        using var process = new Process
        {
            StartInfo = new("dotnet") { RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false, CreateNoWindow = true },
        };
        process.StartInfo.ArgumentList.Add(application);
        process.StartInfo.Environment["RPF_FOLDER_LAB_REPORT"] = report;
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
        await Assert.That(contents).Contains("launcher=True").Because(diagnostics);
        await Assert.That(contents).Contains("native-cancel=True").Because(diagnostics);
        await Assert.That(!OperatingSystem.IsLinux() || contents.Contains("gtk-native-seen=True", StringComparison.Ordinal)).IsTrue().Because(diagnostics);
    }
}

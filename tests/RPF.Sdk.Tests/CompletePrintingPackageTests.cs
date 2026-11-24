// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Sdk.Tests;

/// <summary>Checks that selected WPF contract packages build from clean intermediate output.</summary>
[NotInParallel]
public sealed class CompletePrintingPackageTests
{
    /// <summary>The maximum time for a clean package build.</summary>
    private const int TimeoutMinutes = 10;

    /// <summary>Packing restores and includes the complete assembly without a prior solution restore.</summary>
    /// <param name="project">The package project name.</param>
    /// <param name="assembly">The complete assembly filename.</param>
    /// <param name="cancellationToken">The test cancellation token.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("RPF.ReachFramework", "ReachFramework.dll")]
    [Arguments("RPF.System.Printing", "System.Printing.dll")]
    [Arguments("RPF.PresentationUI", "PresentationUI.dll")]
    public async Task CleanPackIncludesCompleteAssembly(string project, string assembly, CancellationToken cancellationToken)
    {
        var root = FindRoot();
        var directory = Directory.CreateTempSubdirectory("rpf-printing-pack-");
        try
        {
            var output = Path.Combine(directory.FullName, "packages");
            using var process = new Process
            {
                StartInfo = new("dotnet") { WorkingDirectory = root, UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true, CreateNoWindow = true },
            };
            foreach (var argument in new[]
            {
                "pack", Path.Combine(root, "src", project, $"{project}.csproj"), "-c", "Release", "--artifacts-path", directory.FullName,
                "-o", output, "--disable-build-servers", "-p:TargetFrameworks=net10.0", "-p:MinVerVersionOverride=0.1.0-test", "-m:1", "-v:quiet",
            })
            {
                process.StartInfo.ArgumentList.Add(argument);
            }

            _ = process.Start();
            var stdout = process.StandardOutput.ReadToEndAsync(cancellationToken);
            var stderr = process.StandardError.ReadToEndAsync(cancellationToken);
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeout.CancelAfter(TimeSpan.FromMinutes(TimeoutMinutes));
            try
            {
#if NET11_0_OR_GREATER
                var status = await process.WaitForExitStatusAsync(timeout.Token);
                var diagnostics = await stdout + await stderr;
                await Assert.That(status.Canceled).IsFalse().Because(diagnostics);
                await Assert.That(status.Signal).IsNull().Because(diagnostics);
                await Assert.That(status.ExitCode).IsEqualTo(0).Because(diagnostics);
#else
                await process.WaitForExitAsync(timeout.Token);
                var diagnostics = await stdout + await stderr;
                await Assert.That(process.ExitCode).IsEqualTo(0).Because(diagnostics);
#endif
            }
            finally
            {
                if (!process.HasExited)
                {
                    process.Kill(entireProcessTree: true);
                    await process.WaitForExitAsync(CancellationToken.None);
                }
            }

            var packages = Directory.GetFiles(output, $"{project}.*.nupkg");
            await Assert.That(packages.Length).IsEqualTo(1);
            await using var archive = await ZipFile.OpenReadAsync(packages[0], cancellationToken);
            await Assert.That(archive.GetEntry($"lib/net10.0/{assembly}")).IsNotNull();
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }

    /// <summary>Finds the repository containing the package projects.</summary>
    /// <returns>The repository directory.</returns>
    private static string FindRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "RPF.slnx")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName ?? throw new DirectoryNotFoundException("RPF.slnx was not found.");
    }
}

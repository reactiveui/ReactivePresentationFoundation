// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics;
using System.Runtime.CompilerServices;

namespace RPF.Build.Tasks.Tests;

/// <summary>Checks public API enforcement in a real C# build.</summary>
public sealed class PublicApiBaselineTests
{
    /// <summary>The maximum time allowed for the isolated build.</summary>
    private const int BuildTimeoutMinutes = 2;

    /// <summary>A library fixture that inherits the repository analyzer setup.</summary>
    private const string FixtureProject = """
        <Project Sdk="Microsoft.NET.Sdk">
          <PropertyGroup>
            <TargetFrameworks />
            <TargetFramework>net11.0</TargetFramework>
          </PropertyGroup>
        </Project>
        """;

    /// <summary>Rejects a library build that has no baseline for its target framework.</summary>
    /// <param name="cancellationToken">Cancels the test and its build process.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task BuildWithoutBaselineReportsMissingBaseline(CancellationToken cancellationToken)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromMinutes(BuildTimeoutMinutes));
        var workspace = Directory.CreateTempSubdirectory("rpf-public-api-");
        try
        {
            const string projectFile = "PublicApiFixture.csproj";
            await File.WriteAllTextAsync(Path.Combine(workspace.FullName, projectFile), FixtureProject, timeout.Token);
            var root = RepositoryRoot();
            var startInfo = new ProcessStartInfo(Environment.GetEnvironmentVariable("DOTNET_HOST_PATH") ?? "dotnet", [
                "build", projectFile, "--nologo", "-v:q", "-nodeReuse:false",
                $"-p:DirectoryBuildPropsPath={Path.Combine(root, "src", "Directory.Build.props")}",
                $"-p:DirectoryPackagesPropsPath={Path.Combine(root, "Directory.Packages.props")}",
                "-p:MinVerVersionOverride=0.1.0",
            ])
            {
                WorkingDirectory = workspace.FullName,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true,
            };
            using var process = new Process { StartInfo = startInfo };
            _ = process.Start();
            var stdout = process.StandardOutput.ReadToEndAsync(timeout.Token);
            var stderr = process.StandardError.ReadToEndAsync(timeout.Token);
            ProcessExitStatus status;
            try
            {
                status = await process.WaitForExitStatusAsync(timeout.Token);
            }
            catch (OperationCanceledException)
            {
                if (!process.HasExited)
                {
                    process.Kill(entireProcessTree: true);
                }

                throw;
            }

            var output = await stdout + await stderr;
            await Assert.That(status.Signal).IsNull().Because(output);
            await Assert.That(status.ExitCode).IsEqualTo(1).Because(output);
            await Assert.That(output).Contains("error PAS0004");
        }
        finally
        {
            workspace.Delete(recursive: true);
        }
    }

    /// <summary>Finds the checkout that owns the build settings under test.</summary>
    /// <param name="sourceFile">The path to this test's source file.</param>
    /// <returns>The checkout root.</returns>
    private static string RepositoryRoot([CallerFilePath] string sourceFile = "") =>
        Path.GetFullPath(Path.Combine(Path.GetDirectoryName(sourceFile)!, "..", ".."));
}

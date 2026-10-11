// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Text.Json;

namespace RPF.Build.Tasks.Tests;

/// <summary>Checks centrally managed versions through real project evaluation.</summary>
public sealed class CentralPackageVersionTests
{
    /// <summary>The maximum duration of each MSBuild evaluation.</summary>
    private const int EvaluationTimeoutMinutes = 2;

    /// <summary>Owners and nonowners select exactly one intended package version for both frameworks.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SystemWindowsExtensionsVersionMatchesProjectAndFramework()
    {
        foreach (var (project, expected) in new[]
        {
            ("RPF.System.Xaml", "[10.0.13]"),
            ("RPF.WindowsBase", "[10.0.13]"),
            ("RPF.WindowsBase.Facade", "[11.0.0]"),
            ("RPF.PresentationCore", "[11.0.0]"),
        })
        {
            foreach (var framework in new[] { "net10.0", "net11.0" })
            {
                var versions = await EvaluateVersionsAsync(project, framework);
                await Assert.That(versions.Length).IsEqualTo(1);
                await Assert.That(versions[0]).IsEqualTo(expected);
            }
        }
    }

    /// <summary>Evaluates the actual project and extracts MSBuild's selected package items.</summary>
    /// <param name="project">The real project name.</param>
    /// <param name="framework">The target framework to evaluate.</param>
    /// <param name="sourceFile">The source file used to locate the checkout.</param>
    /// <returns>The selected versions.</returns>
    private static async Task<string?[]> EvaluateVersionsAsync(string project, string framework, [CallerFilePath] string sourceFile = "")
    {
        var root = Path.GetFullPath(Path.Combine(Path.GetDirectoryName(sourceFile)!, "..", ".."));
        using var process = new Process
        {
            StartInfo = new(Environment.GetEnvironmentVariable("DOTNET_HOST_PATH") ?? "dotnet")
            {
                WorkingDirectory = root,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true,
            },
        };
        foreach (var argument in new[]
        {
            "msbuild", Path.Combine(root, "src", project, $"{project}.csproj"), "-nologo", "-m:1", "-nodeReuse:false",
            "-getItem:PackageVersion", $"-p:TargetFramework={framework}",
        })
        {
            process.StartInfo.ArgumentList.Add(argument);
        }

        process.StartInfo.Environment["DOTNET_PROCESSOR_COUNT"] = "1";
        _ = process.Start();
        var stdout = process.StandardOutput.ReadToEndAsync();
        var stderr = process.StandardError.ReadToEndAsync();
        using var timeout = new CancellationTokenSource(TimeSpan.FromMinutes(EvaluationTimeoutMinutes));
        ProcessExitStatus status;
        try
        {
            status = await process.WaitForExitStatusAsync(timeout.Token);
        }
        catch (OperationCanceledException)
        {
            process.Kill(entireProcessTree: true);
            throw;
        }

        var output = await stdout;
        var error = await stderr;
        await Assert.That(status.Signal).IsNull().Because($"MSBuild was terminated for {project}/{framework}: {error}\n{output}");
        await Assert.That(status.ExitCode).IsEqualTo(0).Because($"MSBuild failed for {project}/{framework}: {error}\n{output}");
        using var document = JsonDocument.Parse(output);
        var versions = new List<string?>();
        foreach (var item in document.RootElement.GetProperty("Items").GetProperty("PackageVersion").EnumerateArray())
        {
            if (item.GetProperty("Identity").GetString() == "System.Windows.Extensions")
            {
                versions.Add(item.GetProperty(nameof(Version)).GetString());
            }
        }

        return [.. versions];
    }
}

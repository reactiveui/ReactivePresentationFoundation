// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.CompilerServices;
using System.Text.Json;

namespace RPF.Sdk.Tests;

/// <summary>Checks that test probe sources belong only to their designated MSBuild project.</summary>
public sealed class ProbeSourceScopingTests
{
    /// <summary>Evaluates real shared targets with the same global properties for an owner and a referenced project.</summary>
    /// <param name="cancellationToken">Cancellation of the test run.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task GlobalProbeIsIncludedOnlyInItsOwner(CancellationToken cancellationToken)
    {
        var root = Directory.CreateTempSubdirectory("rpf-probe-scope-").FullName;
        try
        {
            File.Copy(Path.Combine(SourceRoot(), "Directory.Build.targets"), Path.Combine(root, "Directory.Build.targets"));
            await File.WriteAllTextAsync(Path.Combine(root, "Directory.Build.props"), "<Project />", cancellationToken);
            var owner = await CreateProjectAsync(root, "Owner", cancellationToken);
            var dependency = await CreateProjectAsync(root, "Dependency", cancellationToken);
            var probe = Path.Combine(root, "Probe.cs");
            await File.WriteAllTextAsync(probe, "// Test probe", cancellationToken);

            var ownerItems = await GetCompileItemsAsync(root, owner, probe, owner, cancellationToken);
            var dependencyItems = await GetCompileItemsAsync(root, dependency, probe, owner, cancellationToken);
            var unprobedItems = await GetCompileItemsAsync(root, owner, null, null, cancellationToken);

            await Assert.That(CountProbe(ownerItems, probe)).IsEqualTo(1);
            await Assert.That(CountProbe(dependencyItems, probe)).IsEqualTo(0);
            await Assert.That(CountProbe(unprobedItems, probe)).IsEqualTo(0);
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    /// <summary>Writes a minimal SDK project under the copied shared targets.</summary>
    /// <param name="root">The isolated source root.</param>
    /// <param name="name">The project name.</param>
    /// <param name="cancellationToken">Cancellation of fixture creation.</param>
    /// <returns>The absolute project path.</returns>
    private static async Task<string> CreateProjectAsync(string root, string name, CancellationToken cancellationToken)
    {
        var directory = Path.Combine(root, name);
        _ = Directory.CreateDirectory(directory);
        var project = Path.Combine(directory, $"{name}.csproj");
        await File.WriteAllTextAsync(project, "<Project Sdk=\"Microsoft.NET.Sdk\"><PropertyGroup><TargetFramework>net10.0</TargetFramework></PropertyGroup></Project>", cancellationToken);
        return project;
    }

    /// <summary>Asks MSBuild to evaluate compile items without restoring or building projects.</summary>
    /// <param name="root">The isolated source root.</param>
    /// <param name="project">The project to evaluate.</param>
    /// <param name="probe">The optional global probe source.</param>
    /// <param name="owner">The optional global owner project.</param>
    /// <param name="cancellationToken">Cancellation of evaluation.</param>
    /// <returns>The MSBuild evaluation output.</returns>
    private static async Task<string> GetCompileItemsAsync(string root, string project, string? probe, string? owner, CancellationToken cancellationToken)
    {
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
        process.StartInfo.ArgumentList.Add("msbuild");
        process.StartInfo.ArgumentList.Add(project);
        process.StartInfo.ArgumentList.Add("-nologo");
        process.StartInfo.ArgumentList.Add("-getItem:Compile");
        if (probe is not null)
        {
            process.StartInfo.ArgumentList.Add($"-p:RPFTestProbeSource={probe}");
            process.StartInfo.ArgumentList.Add($"-p:RPFTestProbeProject={owner}");
        }

        _ = process.Start();
        var stdout = process.StandardOutput.ReadToEndAsync(cancellationToken);
        var stderr = process.StandardError.ReadToEndAsync(cancellationToken);
        try
        {
#if NET11_0_OR_GREATER
            var status = await process.WaitForExitStatusAsync(cancellationToken);
            var succeeded = status.Signal is null && !status.Canceled && status.ExitCode == 0;
            var termination = $"Exit code: {status.ExitCode}, signal: {status.Signal}, canceled: {status.Canceled}. ";
#else
            await process.WaitForExitAsync(cancellationToken);
            var succeeded = process.ExitCode == 0;
            var termination = $"Exit code: {process.ExitCode}. ";
#endif
            var output = await stdout;
            var error = await stderr;
            await Assert.That(succeeded).IsTrue().Because(termination + error + output);
            return output;
        }
        finally
        {
            if (!process.HasExited)
            {
                process.Kill(entireProcessTree: true);
                await process.WaitForExitAsync(CancellationToken.None);
            }
        }
    }

    /// <summary>Counts the exact probe path in evaluated compile items.</summary>
    /// <param name="output">The JSON returned by MSBuild.</param>
    /// <param name="probe">The expected absolute source path.</param>
    /// <returns>The number of matching items.</returns>
    private static int CountProbe(string output, string probe)
    {
        using var document = JsonDocument.Parse(output);
        var items = document.RootElement.GetProperty("Items").GetProperty("Compile");
        var comparison = OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
        var count = 0;
        foreach (var item in items.EnumerateArray())
        {
            if (string.Equals(item.GetProperty("FullPath").GetString(), probe, comparison))
            {
                count++;
            }
        }

        return count;
    }

    /// <summary>Finds the source root even when test binaries use isolated output directories.</summary>
    /// <param name="sourceFile">The compiler-supplied path to this test.</param>
    /// <returns>The repository root.</returns>
    private static string SourceRoot([CallerFilePath] string sourceFile = "")
        => Path.GetFullPath(Path.Combine(Path.GetDirectoryName(sourceFile)!, "..", ".."));
}

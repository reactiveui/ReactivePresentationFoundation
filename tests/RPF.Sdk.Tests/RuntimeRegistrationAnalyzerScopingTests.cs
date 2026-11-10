// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;

namespace RPF.Sdk.Tests;

/// <summary>Checks selection of the runtime registration generator for source and package consumers.</summary>
public sealed class RuntimeRegistrationAnalyzerScopingTests
{
    /// <summary>The repository-wide MSBuild targets file name.</summary>
    private const string BuildTargetsFile = "Directory.Build.targets";

    /// <summary>The generator restores its own framework when a consumer selects a Windows target globally.</summary>
    /// <param name="framework">The consumer target framework.</param>
    /// <param name="cancellationToken">Cancellation of the restore.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("net10.0-windows")]
    [Arguments("net11.0-windows")]
    public async Task GeneratorRestoreKeepsItsFramework(string framework, CancellationToken cancellationToken)
    {
        var root = SourceRoot();
        var intermediate = Directory.CreateTempSubdirectory("rpf-generator-restore-").FullName;
        try
        {
            var project = Path.Combine(root, "src", "RPF.Aot.Generators", "RPF.Aot.Generators.csproj");
            var output = Path.EndsInDirectorySeparator(intermediate) ? intermediate : intermediate + Path.DirectorySeparatorChar;
            await RunAsync(
                root,
                ["restore", project, $"-p:TargetFramework={framework}", $"-p:TargetFrameworks={framework}",
                    $"-p:BaseIntermediateOutputPath={output}", $"-p:MSBuildProjectExtensionsPath={output}"],
                cancellationToken);
            using var assets = JsonDocument.Parse(await File.ReadAllTextAsync(Path.Combine(intermediate, "project.assets.json"), cancellationToken));
            await Assert.That(assets.RootElement.GetProperty("targets").TryGetProperty("netstandard2.0", out _)).IsTrue();
        }
        finally
        {
            Directory.Delete(intermediate, recursive: true);
        }
    }

    /// <summary>Exactly one generator is selected according to the analyzer assets actually delivered by NuGet.</summary>
    /// <param name="packageMode">Whether the package is absent, included, excludes analyzers, or has no analyzer.</param>
    /// <param name="cancellationToken">Cancellation of the test run.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("none")]
    [Arguments("included")]
    [Arguments("excluded")]
    [Arguments("no-analyzer")]
    public async Task ResolvedPackageAnalyzerSelectsGenerator(string packageMode, CancellationToken cancellationToken)
    {
        var root = Directory.CreateTempSubdirectory("rpf-generator-scope-").FullName;
        try
        {
            File.Copy(Path.Combine(SourceRoot(), BuildTargetsFile), Path.Combine(root, BuildTargetsFile));
            await File.WriteAllTextAsync(Path.Combine(root, "Directory.Build.props"), "<Project />", cancellationToken);
            var generator = await CreateProjectAsync(root, "src/RPF.Aot.Generators/RPF.Aot.Generators.csproj", string.Empty, cancellationToken);
            var owner = await CreateProjectAsync(root, "build/tasks/SystemWindowsExtensionsOwner/SystemWindowsExtensionsOwner.csproj", string.Empty, cancellationToken);
            await File.WriteAllTextAsync(Path.Combine(Path.GetDirectoryName(owner)!, BuildTargetsFile), "<Project />", cancellationToken);
            var package = packageMode switch
            {
                "included" or "no-analyzer" => "<PackageReference Include=\"RPF.WindowsBase.Canonical\" Version=\"1.0.0\" />",
                "excluded" => "<PackageReference Include=\"RPF.WindowsBase.Canonical\" Version=\"1.0.0\" ExcludeAssets=\"analyzers\" />",
                _ => string.Empty,
            };
            var consumer = await CreateProjectAsync(root, "Consumer/Consumer.csproj", package, cancellationToken);
            var feed = Path.Combine(root, "feed");
            _ = Directory.CreateDirectory(feed);
            CreatePackage(feed, packageMode != "no-analyzer");
            var cache = Path.Combine(root, "packages");
            await RunAsync(root, ["restore", consumer, "--source", feed, $"-p:RestorePackagesPath={cache}", "--disable-parallel"], cancellationToken);
            var output = await RunAsync(
                root,
                ["msbuild", consumer, "-nologo", "-target:RPFSelectRuntimeRegistrationGenerator", "-getItem:ProjectReference,ResolvedAnalyzers,Analyzer", $"-p:RestorePackagesPath={cache}"],
                cancellationToken);

            var sourceReferences = CountReference(output, generator);
            var packageAnalyzers = CountPackageAnalyzers(output);
            await Assert.That(sourceReferences + packageAnalyzers).IsEqualTo(1).Because(output);
            if (packageMode == "included")
            {
                await Assert.That(packageAnalyzers).IsEqualTo(1).Because(output);
            }
            else if (packageMode is "none" or "no-analyzer")
            {
                await Assert.That(sourceReferences).IsEqualTo(1).Because(output);
            }
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    /// <summary>Writes a minimal project under the copied repository targets.</summary>
    /// <param name="root">The isolated source root.</param>
    /// <param name="relativePath">The relative project path.</param>
    /// <param name="items">Additional XML project items.</param>
    /// <param name="cancellationToken">Cancellation of fixture creation.</param>
    /// <returns>The absolute project path.</returns>
    private static async Task<string> CreateProjectAsync(string root, string relativePath, string items, CancellationToken cancellationToken)
    {
        var project = Path.GetFullPath(Path.Combine(root, relativePath));
        _ = Directory.CreateDirectory(Path.GetDirectoryName(project)!);
        var xml = $"<Project Sdk=\"Microsoft.NET.Sdk\"><PropertyGroup><TargetFramework>net11.0</TargetFramework></PropertyGroup><ItemGroup>{items}</ItemGroup></Project>";
        await File.WriteAllTextAsync(project, xml, cancellationToken);
        return project;
    }

    /// <summary>Creates a local package whose analyzer asset is resolved without running an analyzer.</summary>
    /// <param name="feed">The isolated NuGet feed.</param>
    /// <param name="includeAnalyzer">Whether the package contains the analyzer asset.</param>
    private static void CreatePackage(string feed, bool includeAnalyzer)
    {
        using var archive = ZipFile.Open(Path.Combine(feed, "RPF.WindowsBase.Canonical.1.0.0.nupkg"), ZipArchiveMode.Create);
        using (var writer = new StreamWriter(archive.CreateEntry("RPF.WindowsBase.Canonical.nuspec").Open(), Encoding.UTF8))
        {
            writer.Write("<package><metadata><id>RPF.WindowsBase.Canonical</id><version>1.0.0</version><authors>RPF</authors>" +
                "<description>Analyzer selection fixture</description></metadata></package>");
        }

        if (!includeAnalyzer)
        {
            return;
        }

        using var stream = archive.CreateEntry("analyzers/dotnet/cs/RPF.Aot.Generators.dll").Open();
        stream.WriteByte(0);
    }

    /// <summary>Runs dotnet in the isolated root and checks its exit status.</summary>
    /// <param name="root">The isolated source root.</param>
    /// <param name="arguments">The individual process arguments.</param>
    /// <param name="cancellationToken">Cancellation of the process.</param>
    /// <returns>The standard output.</returns>
    private static async Task<string> RunAsync(string root, string[] arguments, CancellationToken cancellationToken)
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
        foreach (var argument in arguments)
        {
            process.StartInfo.ArgumentList.Add(argument);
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

    /// <summary>Counts the exact generator project reference in MSBuild output.</summary>
    /// <param name="output">The JSON returned by MSBuild.</param>
    /// <param name="project">The expected absolute project path.</param>
    /// <returns>The number of matching references.</returns>
    private static int CountReference(string output, string project)
    {
        using var document = JsonDocument.Parse(output);
        var items = document.RootElement.GetProperty("Items").GetProperty("ProjectReference");
        var comparison = OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
        var count = 0;
        foreach (var item in items.EnumerateArray())
        {
            if (string.Equals(item.GetProperty("FullPath").GetString(), project, comparison))
            {
                count++;
            }
        }

        return count;
    }

    /// <summary>Counts the canonical package's generator among the resolved analyzer items.</summary>
    /// <param name="output">The JSON returned by MSBuild.</param>
    /// <returns>The number of matching analyzers.</returns>
    private static int CountPackageAnalyzers(string output)
    {
        using var document = JsonDocument.Parse(output);
        var items = document.RootElement.GetProperty("Items").GetProperty("Analyzer");
        var count = 0;
        foreach (var item in items.EnumerateArray())
        {
            if (item.TryGetProperty("NuGetPackageId", out var package) &&
                string.Equals(package.GetString(), "RPF.WindowsBase.Canonical", StringComparison.OrdinalIgnoreCase) &&
                string.Equals(item.GetProperty("Filename").GetString(), "RPF.Aot.Generators", StringComparison.OrdinalIgnoreCase))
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

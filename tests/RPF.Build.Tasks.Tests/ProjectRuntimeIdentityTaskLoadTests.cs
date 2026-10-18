// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Text.Json.Nodes;
using static RPF.Build.Tasks.Tests.ProjectRuntimeIdentityTestSupport;

namespace RPF.Build.Tasks.Tests;

/// <summary>Loads the production task through real MSBuild in fresh source roots.</summary>
public sealed class ProjectRuntimeIdentityTaskLoadTests
{
    /// <summary>The ownership task project directory and artifacts project name.</summary>
    private const string OwnerProjectName = "SystemWindowsExtensionsOwner";

    /// <summary>The layout with an explicit artifacts root.</summary>
    private const string ExplicitLayout = "explicit";

    /// <summary>The artifacts output directory name.</summary>
    private const string ArtifactsDirectoryName = "artifacts";

    /// <summary>The production task assembly filename.</summary>
    private const string TaskAssemblyFileName = "RPF.System.Xaml.Build.dll";

    /// <summary>The maximum duration of an isolated MSBuild invocation.</summary>
    private const int BuildTimeoutMinutes = 2;

    /// <summary>Builds and loads the ownership task without a preexisting task DLL.</summary>
    /// <param name="layout">The artifacts configuration source, or legacy layout.</param>
    /// <param name="buildReferences">Whether normal project-reference builds supply the task.</param>
    /// <returns>The asynchronous build and assertions.</returns>
    [Test]
    [Arguments("legacy", true)]
    [Arguments(ExplicitLayout, true)]
    [Arguments("implicit", true)]
    [Arguments("props", true)]
    [Arguments("legacy", false)]
    [Arguments(ExplicitLayout, false)]
    [Arguments("implicit", false)]
    [Arguments("props", false)]
    public async Task CleanBuildLoadsTaskAndRepairsRealReferenceIdentity(string layout, bool buildReferences)
    {
        using ProjectRuntimeIdentityTestSupport files = new();
        var owner = Path.Combine(files.DirectoryPath, "build", "tasks", OwnerProjectName);
        await PrepareSourceAsync(files.DirectoryPath, owner, layout);
        var pathReport = Path.Combine(files.DirectoryPath, "loaded-task.txt");
        var document = Document();
        await File.WriteAllTextAsync(files.DependencyFile, document.ToJsonString());
        var expected = document.DeepClone().AsObject();
        SetExpected(Asset(expected), ReferencePath(RuntimeFile));
        var arguments = CreateArguments(files.DirectoryPath, files.DependencyFile, pathReport, layout, buildReferences);
        Check(!TaskAssemblyExists(files.DirectoryPath), "The fixture must start without a task DLL.");
        await RunMSBuildAsync(files.DirectoryPath, arguments);
        var actual = JsonNode.Parse(await File.ReadAllTextAsync(files.DependencyFile));
        Check(JsonNode.DeepEquals(expected, actual), "The MSBuild-loaded task did not repair the actual reference versions.");
        var taskPath = (await File.ReadAllTextAsync(pathReport)).Trim();
        Check(File.Exists(taskPath), $"MSBuild registered a missing task assembly: {taskPath}");
        CheckTaskPaths(files.DirectoryPath, owner, layout, taskPath);
        await CheckExistingTaskAsync(files.DirectoryPath, arguments, taskPath, buildReferences);
    }

    /// <summary>Copies only source and writes an isolated consumer project.</summary>
    /// <param name="directory">The isolated source root.</param>
    /// <param name="owner">The copied ownership task project directory.</param>
    /// <param name="layout">The artifacts configuration source, or legacy layout.</param>
    /// <returns>The asynchronous fixture preparation.</returns>
    private static async Task PrepareSourceAsync(string directory, string owner, string layout)
    {
        var root = SourceRoot();
        _ = Directory.CreateDirectory(owner);
        foreach (var input in Directory.EnumerateFiles(Path.Combine(root, "build", "tasks", OwnerProjectName)))
        {
            File.Copy(input, Path.Combine(owner, Path.GetFileName(input)));
        }

        // Copy source only: a task DLL from the developer checkout cannot mask the regression.
        File.Copy(Path.Combine(root, "Directory.Build.targets"), Path.Combine(directory, "Directory.Build.targets"));
        File.Copy(Path.Combine(root, "global.json"), Path.Combine(directory, "global.json"));
        await File.WriteAllTextAsync(
            Path.Combine(directory, "Directory.Build.props"),
            layout == "props" ? "<Project><PropertyGroup><UseArtifactsOutput>true</UseArtifactsOutput></PropertyGroup></Project>" : "<Project />");
        await File.WriteAllTextAsync(Path.Combine(directory, "Directory.Packages.props"), "<Project />");
        await File.WriteAllTextAsync(Path.Combine(directory, "NuGet.Config"), "<configuration><packageSources><clear /></packageSources></configuration>");
        var consumer = Path.Combine(directory, "Consumer");
        _ = Directory.CreateDirectory(consumer);
        await File.WriteAllTextAsync(Path.Combine(consumer, "Consumer.csproj"), """
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup>
                <TargetFramework>net10.0</TargetFramework>
                <IsPackable>false</IsPackable>
              </PropertyGroup>
              <Target Name="LoadTaskProbe" DependsOnTargets="Build">
                <RPF.System.Xaml.Build.RepairProjectRuntimeIdentity
                    DependencyFile="$(ProbeDependencyFile)" References="$(ProbeReference)" />
                <WriteLinesToFile File="$(ProbeTaskPathFile)" Lines="$(_RPFProjectRuntimeIdentityTaskAssembly)" Overwrite="true" />
              </Target>
            </Project>
            """);
    }

    /// <summary>Creates the same real MSBuild probe for each layout and reference mode.</summary>
    /// <param name="directory">The isolated source root.</param>
    /// <param name="dependencyFile">The synthetic dependency document path.</param>
    /// <param name="pathReport">The registered task path report.</param>
    /// <param name="layout">The artifacts configuration source, or legacy layout.</param>
    /// <param name="buildReferences">Whether normal project-reference builds supply the task.</param>
    /// <returns>The individual SDK arguments.</returns>
    private static List<string> CreateArguments(string directory, string dependencyFile, string pathReport, string layout, bool buildReferences)
    {
        var arguments = new List<string>
        {
            "msbuild", Path.Combine(directory, "Consumer", "Consumer.csproj"), "-restore", "-t:LoadTaskProbe", "-nologo", "-m:1", "-nodeReuse:false",
            "-p:Configuration=Release", "-p:UseSharedCompilation=false",
            $"-p:ProbeDependencyFile={dependencyFile}",
            $"-p:ProbeReference={ReferencePath(RuntimeFile)}",
            $"-p:ProbeTaskPathFile={pathReport}",
        };
        if (layout is ExplicitLayout or "implicit")
        {
            arguments.Add("-p:UseArtifactsOutput=true");
        }

        if (layout == ExplicitLayout)
        {
            arguments.Add($"-p:ArtifactsPath={Path.Combine(directory, ArtifactsDirectoryName)}");
        }

        if (!buildReferences)
        {
            arguments.Add("-p:BuildProjectReferences=false");
        }

        return arguments;
    }

    /// <summary>Checks whether source preparation accidentally supplied a task DLL.</summary>
    /// <param name="directory">The isolated source root.</param>
    /// <returns>Whether a task assembly already exists.</returns>
    private static bool TaskAssemblyExists(string directory)
    {
        using var assemblies = Directory.EnumerateFiles(directory, TaskAssemblyFileName, SearchOption.AllDirectories).GetEnumerator();
        return assemblies.MoveNext();
    }

    /// <summary>Checks task registration and the owner's restored intermediate root.</summary>
    /// <param name="directory">The isolated source root.</param>
    /// <param name="owner">The copied ownership task project directory.</param>
    /// <param name="layout">The artifacts configuration source, or legacy layout.</param>
    /// <param name="taskPath">The actual registered task assembly path.</param>
    private static void CheckTaskPaths(string directory, string owner, string layout, string taskPath)
    {
        var artifactRoot = layout == ExplicitLayout ? Path.Combine(directory, ArtifactsDirectoryName) : Path.Combine(owner, ArtifactsDirectoryName);
        var expectedTaskPath = layout == "legacy"
            ? Path.Combine(owner, "bin", "Release", "net8.0", TaskAssemblyFileName)
            : Path.Combine(artifactRoot, "bin", OwnerProjectName, "release", TaskAssemblyFileName);
        Check(Path.GetFullPath(taskPath) == expectedTaskPath, $"Unexpected registered task path: {taskPath}");
        var ownerAssets = layout is "legacy" or "props"
            ? Path.Combine(owner, "obj", "project.assets.json")
            : Path.Combine(artifactRoot, "obj", OwnerProjectName, "project.assets.json");
        Check(File.Exists(ownerAssets), $"The owner's restored intermediate root changed: {ownerAssets}");
    }

    /// <summary>Checks that preparing an existing task preserves its assembly timestamp.</summary>
    /// <param name="directory">The isolated source root.</param>
    /// <param name="arguments">The successful probe arguments to reuse.</param>
    /// <param name="taskPath">The actual registered task assembly path.</param>
    /// <param name="buildReferences">Whether the probe enabled project-reference builds.</param>
    /// <returns>The asynchronous preparation and assertion.</returns>
    private static async Task CheckExistingTaskAsync(string directory, List<string> arguments, string taskPath, bool buildReferences)
    {
        // With references already resolved, the existing-file guard must preserve the loaded task.
        var timestamp = DateTime.UnixEpoch.AddDays(1);
        File.SetLastWriteTimeUtc(taskPath, timestamp);
        _ = arguments.Remove("-restore");
        arguments[arguments.IndexOf("-t:LoadTaskProbe")] = "-t:RPFPrepareProjectRuntimeIdentityTask";
        if (buildReferences)
        {
            arguments.Add("-p:BuildProjectReferences=false");
        }

        await RunMSBuildAsync(directory, arguments);
        Check(File.GetLastWriteTimeUtc(taskPath) == timestamp, "Preparing an existing task unnecessarily rebuilt its assembly.");
    }

    /// <summary>Runs the selected SDK with bounded, captured output and no command shell.</summary>
    /// <param name="directory">The isolated source root.</param>
    /// <param name="arguments">The individual SDK arguments.</param>
    /// <returns>The asynchronous process completion.</returns>
    private static async Task RunMSBuildAsync(string directory, IEnumerable<string> arguments)
    {
        using var process = new Process
        {
            StartInfo = new(Environment.GetEnvironmentVariable("DOTNET_HOST_PATH") ?? "dotnet")
            {
                WorkingDirectory = directory,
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

        process.StartInfo.Environment["DOTNET_PROCESSOR_COUNT"] = "1";
        _ = process.Start();
        var stdout = process.StandardOutput.ReadToEndAsync();
        var stderr = process.StandardError.ReadToEndAsync();
        using var timeout = new CancellationTokenSource(TimeSpan.FromMinutes(BuildTimeoutMinutes));
        try
        {
            var status = await process.WaitForExitStatusAsync(timeout.Token);
            var diagnostics = await stdout + await stderr;
            Check(status.Signal is null && !status.Canceled && status.ExitCode == 0, diagnostics);
        }
        finally
        {
            if (!process.HasExited)
            {
                process.Kill(entireProcessTree: true);
                _ = await process.WaitForExitStatusAsync(CancellationToken.None);
            }
        }
    }

    /// <summary>Finds source independently of the test assembly's artifacts directory.</summary>
    /// <param name="sourceFile">The compiler-provided source path.</param>
    /// <returns>The source checkout root.</returns>
    private static string SourceRoot([CallerFilePath] string sourceFile = "")
        => Path.GetFullPath(Path.Combine(Path.GetDirectoryName(sourceFile)!, "..", ".."));
}

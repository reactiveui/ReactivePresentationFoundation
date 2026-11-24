// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Sdk.Tests;

/// <summary>Checks central version authority while preserving SDK package selection.</summary>
public sealed partial class SdkTests
{
    /// <summary>The repository package authority file name.</summary>
    private const string CentralPackageFile = "Directory.Packages.props";

    /// <summary>The isolated CPM fixture properties.</summary>
    private const string CentralSdkProperties = "<ManagePackageVersionsCentrally>true</ManagePackageVersionsCentrally><RPFVersion>1.2.3</RPFVersion>";

    /// <summary>The ignored tool workspace directory name.</summary>
    private const string ToolWorkspaceDirectory = ".claude";

    /// <summary>The root and source package files expected in the search fixture.</summary>
    private const int ExpectedSourcePackageFileCount = 2;

    /// <summary>Keeps the PresentationUI dependency available in the release cohort.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PresentationUiIsPackagedWithTheCentralReleaseVersion()
    {
        const string packageId = "RPF.PresentationUI";
        var root = FindRoot();
        var found = false;
        foreach (var id in RPF.BuildTools.PackageProjectMap.PackageIds)
        {
            found |= id == packageId;
        }

        await Assert.That(found).IsTrue();
        var projectPath = RPF.BuildTools.PackageProjectMap.GetProjectPath(packageId);
        await Assert.That(projectPath).IsEqualTo("src/RPF.PresentationUI/RPF.PresentationUI.csproj");
        var project = XDocument.Load(Path.Combine(root, projectPath));
        var properties = project.Root?.Element("PropertyGroup");
        await Assert.That(properties?.Element("PackageId")?.Value).IsEqualTo(packageId);
        await Assert.That(properties?.Element("AssemblyName")?.Value).IsEqualTo("PresentationUI");
        await Assert.That(properties?.Element("IsPackable")?.Value).IsEqualTo("true");
    }

    /// <summary>Prevents nested source package authorities and per-project package version overrides.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RepositoryUsesOneCentralPackageAuthority()
    {
        var root = FindRoot();
        var packageFiles = FindSourcePackageFiles(root);
        await Assert.That(packageFiles.Count).IsEqualTo(1);
        await Assert.That(packageFiles[0]).IsEqualTo(Path.Combine(root, CentralPackageFile));
        var authority = XDocument.Load(packageFiles[0]);
        var overridePolicy = authority.Root?.Element("PropertyGroup")?.Element("CentralPackageVersionOverrideEnabled")?.Value;
        await Assert.That(overridePolicy).IsEqualTo("false");
    }

    /// <summary>Excludes the root tool workspace while inspecting nested source directories.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SourcePackageSearchExcludesOnlyRootToolWorkspace()
    {
        var root = Path.Combine(Path.GetTempPath(), "RPF", Guid.NewGuid().ToString("N"));
        var workspace = Path.Combine(root, ToolWorkspaceDirectory, "worktrees", "checkout");
        var source = Path.Combine(root, "src", ToolWorkspaceDirectory);
        _ = Directory.CreateDirectory(workspace);
        _ = Directory.CreateDirectory(source);
        try
        {
            var rootPackage = Path.Combine(root, CentralPackageFile);
            var sourcePackage = Path.Combine(source, CentralPackageFile);
            await File.WriteAllTextAsync(rootPackage, string.Empty);
            await File.WriteAllTextAsync(sourcePackage, string.Empty);
            await File.WriteAllTextAsync(Path.Combine(workspace, CentralPackageFile), string.Empty);

            var packageFiles = FindSourcePackageFiles(root);
            await Assert.That(packageFiles.Count).IsEqualTo(ExpectedSourcePackageFileCount);
            await Assert.That(packageFiles.Contains(rootPackage)).IsTrue();
            await Assert.That(packageFiles.Contains(sourcePackage)).IsTrue();
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    /// <summary>Ensures every SDK-injected package in the repository uses central version metadata.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RepositoryCentralVersionsCoverConfiguredSdkPackages()
    {
        var authority = XDocument.Load(Path.Combine(FindRoot(), CentralPackageFile));
        var versions = new System.Text.StringBuilder();
        foreach (var item in authority.Descendants("PackageVersion"))
        {
            if (item.Attribute("Include")?.Value.StartsWith("RPF.", StringComparison.Ordinal) == true)
            {
                _ = versions.Append(item.ToString());
            }
        }

        var result = await EvaluateAsync(
            PortableWinExeProperties + CentralSdkProperties +
            "<RPFEnableLinuxDbus>true</RPFEnableLinuxDbus><RPFEnableLinuxAtSpi>true</RPFEnableLinuxAtSpi><RPFIncludeNativeGeometry>true</RPFIncludeNativeGeometry>",
            items: versions.ToString());
        await Assert.That(result.ExitCode).IsEqualTo(0);
        await Assert.That(result.Output).Contains("RPF.Linux.DBus||");
        await Assert.That(result.Output).Contains("RPF.Linux.AtSpi||");
        await Assert.That(result.Output).Contains("RPF.Native||");
        await Assert.That(result.Output).DoesNotContain("||1.2.3");
    }

    /// <summary>Requires every package produced by the build catalog to use the shared release version.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RepositoryCentralVersionsCoverEveryPackagedIdentity()
    {
        var authority = XDocument.Load(Path.Combine(FindRoot(), CentralPackageFile));

        foreach (var packageId in RPF.BuildTools.PackageProjectMap.PackageIds)
        {
            var matchingEntryCount = 0;
            string? version = null;
            foreach (var item in authority.Descendants("PackageVersion"))
            {
                if (string.Equals(item.Attribute("Include")?.Value, packageId, StringComparison.OrdinalIgnoreCase))
                {
                    matchingEntryCount++;
                    version = item.Attribute(nameof(Version))?.Value;
                }
            }

            await Assert.That(matchingEntryCount)
                .IsEqualTo(1)
                .Because($"Packaged identity '{packageId}' must have exactly one PackageVersion entry in {CentralPackageFile}; found {matchingEntryCount}.");

            await Assert.That(version)
                .IsEqualTo("$(RPFPackageVersion)")
                .Because($"Packaged identity '{packageId}' must use Version=\"$(RPFPackageVersion)\" in {CentralPackageFile}.");
        }
    }

    /// <summary>Uses central metadata for selected packages and SDK defaults for unlisted packages.</summary>
    /// <param name="backend">The configured backend.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("Portable")]
    [Arguments("WindowsWpf")]
    public async Task CentralVersionsTakePrecedenceOverSdkDefaults(string backend)
    {
        var result = await EvaluateAsync(
            $"<UseWPF>true</UseWPF><RPFBackend>{backend}</RPFBackend><OutputType>Exe</OutputType>" +
            CentralSdkProperties,
            items: "<PackageVersion Include=\"RPF.Reactive\" Version=\"9.8.7\" />" +
                "<PackageVersion Include=\"RPF.Wpf.Skia\" Version=\"9.8.7\" />");
        await Assert.That(result.ExitCode).IsEqualTo(0);
        await Assert.That(result.Output).Contains("RPF.Reactive||");
        await Assert.That(result.Output).DoesNotContain("RPF.Reactive||1.2.3");
        if (backend == "Portable")
        {
            await Assert.That(result.Output).Contains("RPF.Wpf.Skia||");
            await Assert.That(result.Output).DoesNotContain("RPF.Wpf.Skia||1.2.3");
            await Assert.That(result.Output).Contains("RPF.Baml||1.2.3");
        }
        else
        {
            await Assert.That(result.Output).DoesNotContain("RPF.Wpf.Skia");
            await Assert.That(result.Output).DoesNotContain("RPF.Baml");
        }
    }

    /// <summary>Honors optional SDK selections without replacing their centrally managed versions.</summary>
    /// <param name="enabled">Whether optional Linux integrations and geometry are selected.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task CentralVersionsPreserveOptionalPackageSelection(bool enabled)
    {
        var result = await EvaluateAsync(
            PortableWinExeProperties + CentralSdkProperties +
            $"<RPFEnableLinuxDbus>{enabled}</RPFEnableLinuxDbus><RPFEnableLinuxAtSpi>{enabled}</RPFEnableLinuxAtSpi><RPFIncludeNativeGeometry>{enabled}</RPFIncludeNativeGeometry>",
            items: "<PackageVersion Include=\"RPF.Linux.DBus\" Version=\"9.8.7\" />" +
                "<PackageVersion Include=\"RPF.Linux.AtSpi\" Version=\"9.8.7\" />" +
                "<PackageVersion Include=\"RPF.Native\" Version=\"9.8.7\" />");
        await Assert.That(result.ExitCode).IsEqualTo(0);
        foreach (var package in new[] { "RPF.Linux.DBus", "RPF.Linux.AtSpi", "RPF.Native" })
        {
            if (enabled)
            {
                await Assert.That(result.Output).Contains($"{package}||");
                await Assert.That(result.Output).DoesNotContain($"{package}||1.2.3");
            }
            else
            {
                await Assert.That(result.Output).DoesNotContain(package);
            }
        }
    }

    /// <summary>Uses one central cohort for stable and prerelease production configurations.</summary>
    /// <param name="version">The explicit release cohort.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("1.2.3")]
    [Arguments("2.0.0-preview.5")]
    public async Task CentralReleaseCohortAppliesToEveryFirstPartyPackage(string version)
    {
        var root = FindRoot();
        var directory = Path.Combine(Path.GetTempPath(), "RPF", Guid.NewGuid().ToString("N"));
        _ = Directory.CreateDirectory(directory);
        try
        {
            var project = Path.Combine(directory, "Cohort.proj");
            var authority = Path.Combine(root, CentralPackageFile);
            await File.WriteAllTextAsync(project, $"""
                <Project>
                  <Import Project="{authority}" />
                  <Target Name="ReportCohort">
                    <Error Condition="'%(PackageVersion.Identity)' != '' and
                                      $([System.String]::Copy('%(PackageVersion.Identity)').StartsWith('RPF.')) and
                                      '%(PackageVersion.Version)' != '$(RPFPackageVersion)'"
                           Text="First-party package cohort drifted." />
                    <Message Importance="high" Text="cohort=$(RPFPackageVersion)" />
                  </Target>
                </Project>
                """);
            using var process = CreateEvaluationProcess(root, project, [$"MinVerVersionOverride={version}"], target: "ReportCohort");
            _ = process.Start();
            var output = process.StandardOutput.ReadToEndAsync();
            var error = process.StandardError.ReadToEndAsync();
            await Assert.That(await WaitForNormalExitAsync(process)).IsEqualTo(0);
            await Assert.That(await output + await error).Contains($"cohort={version}");
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    /// <summary>Finds package authority files in the repository source tree.</summary>
    /// <param name="root">The repository root.</param>
    /// <returns>The package authority paths.</returns>
    private static List<string> FindSourcePackageFiles(string root)
    {
        var pending = new Stack<string>();
        pending.Push(root);
        var packageFiles = new List<string>();
        while (pending.TryPop(out var directory))
        {
            packageFiles.AddRange(Directory.EnumerateFiles(directory, CentralPackageFile));
            foreach (var child in Directory.EnumerateDirectories(directory))
            {
                var name = Path.GetFileName(child);
                if (!(directory == root && name == ToolWorkspaceDirectory) && IsSourcePackageDirectory(child, name))
                {
                    pending.Push(child);
                }
            }
        }

        return packageFiles;
    }

    /// <summary>Excludes generated outputs and linked directories from source policy checks.</summary>
    /// <param name="path">The directory path.</param>
    /// <param name="name">The directory name.</param>
    /// <returns>Whether to inspect the directory.</returns>
    private static bool IsSourcePackageDirectory(string path, string name) =>
        name is not (".git" or "bin" or "obj" or "artifacts") &&
        (File.GetAttributes(path) & FileAttributes.ReparsePoint) == 0;
}

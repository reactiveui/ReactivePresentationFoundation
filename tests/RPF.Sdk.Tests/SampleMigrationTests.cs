// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Sdk.Tests;

/// <summary>Checks that shared WPF samples remain SDK-only migrations.</summary>
public sealed class SampleMigrationTests
{
    /// <summary>Ensures live samples and their injected probes consume the SDK-owned portable symbol.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task PortableSamplesUseSdkOwnedCompilationSymbol()
    {
        var root = FindRoot();
        var staleFiles = new List<string>();
        foreach (var directoryName in new[] { "samples", "scripts" })
        {
            var directory = Path.Combine(root, directoryName);
            foreach (var path in Directory.EnumerateFiles(directory, "*", SearchOption.AllDirectories))
            {
                if (Path.GetExtension(path) is not (".cs" or ".csproj"))
                {
                    continue;
                }

                var content = await File.ReadAllTextAsync(path);
                if (!content.Contains("RPF_PORTABLE_PROBE", StringComparison.Ordinal))
                {
                    continue;
                }

                staleFiles.Add(Path.GetRelativePath(root, path));
            }
        }

        await Assert.That(staleFiles).IsEmpty();
    }

    /// <summary>Ensures every recorded Microsoft WPF project differs from its RPF project only by SDK selection.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task BackendSelectableSamplesChangeOnlyProjectSdk()
    {
        const string ValidationDirectory = "validation";
        var mismatches = new List<string>();
        foreach (var directory in new[]
        {
            "samples", Path.Combine(ValidationDirectory, "WpfSdkSwitch"),
            Path.Combine(ValidationDirectory, "CompatibilityApp"), Path.Combine(ValidationDirectory, "RPF.MigrationSample"),
            Path.Combine(ValidationDirectory, "DesktopControlLab"),
        })
        {
            foreach (var baselinePath in Directory.EnumerateFiles(Path.Combine(FindRoot(), directory), "*.csproj.before", SearchOption.AllDirectories))
            {
                if (GetMigrationMismatch(baselinePath) is { } mismatch)
                {
                    mismatches.Add(mismatch);
                }
            }
        }

        await Assert.That(mismatches).IsEmpty();
    }

    /// <summary>Checks packed SDK versions are accepted while other project changes remain visible.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task VersionedSdkStillRequiresAnSdkOnlyChange()
    {
        var directory = Path.Combine(Path.GetTempPath(), $"rpf-sdk-switch-{Guid.NewGuid():N}");
        _ = Directory.CreateDirectory(directory);
        try
        {
            var project = Path.Combine(directory, "Fixture.csproj");
            var baseline = $"{project}.before";
            await File.WriteAllTextAsync(baseline, "<Project Sdk=\"Microsoft.NET.Sdk\"><PropertyGroup><UseWPF>true</UseWPF></PropertyGroup></Project>");
            await File.WriteAllTextAsync(project, "<Project Sdk=\"ReactiveUI.RPF.Sdk/0.1.0\"><PropertyGroup><UseWPF>true</UseWPF></PropertyGroup></Project>");
            await Assert.That(GetMigrationMismatch(baseline)).IsNull();

            await File.WriteAllTextAsync(project, "<Project Sdk=\"ReactiveUI.RPF.Sdk/0.1.0\"><PropertyGroup><UseWPF>false</UseWPF></PropertyGroup></Project>");
            await Assert.That(GetMigrationMismatch(baseline)).IsNotNull();
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    /// <summary>Returns a description when a sample project contains changes beyond SDK selection.</summary>
    /// <param name="baselinePath">The Microsoft WPF baseline project path.</param>
    /// <returns>The mismatch description, or <see langword="null" /> when the pair matches.</returns>
    private static string? GetMigrationMismatch(string baselinePath)
    {
        var projectPath = baselinePath[..^".before".Length];
        if (!File.Exists(projectPath))
        {
            return $"Missing RPF project for {Path.GetRelativePath(FindRoot(), baselinePath)}";
        }

        var baseline = XDocument.Load(baselinePath);
        var project = XDocument.Load(projectPath);
        var root = baseline.Root;
        if (root?.Attribute("Sdk")?.Value != "Microsoft.NET.Sdk")
        {
            return $"Invalid Microsoft SDK baseline: {Path.GetRelativePath(FindRoot(), baselinePath)}";
        }

        var sdk = project.Root?.Attribute("Sdk")?.Value;
        if (!IsRpfSdk(sdk))
        {
            return $"Invalid RPF SDK declaration: {Path.GetRelativePath(FindRoot(), projectPath)}";
        }

        root.SetAttributeValue("Sdk", sdk);
        return XNode.DeepEquals(baseline, project)
            ? null
            : $"Project changes exceed SDK selection: {Path.GetRelativePath(FindRoot(), projectPath)}";
    }

    /// <summary>Accepts the unversioned SDK or a version resolved by the packaging step.</summary>
    /// <param name="sdk">The SDK declaration.</param>
    /// <returns>Whether the declaration names the RPF SDK.</returns>
    private static bool IsRpfSdk(string? sdk) =>
        sdk == "ReactiveUI.RPF.Sdk" || (sdk?.StartsWith("ReactiveUI.RPF.Sdk/", StringComparison.Ordinal) == true && sdk.Length > "ReactiveUI.RPF.Sdk/".Length);

    /// <summary>Finds the repository root containing the RPF solution.</summary>
    /// <returns>The repository root path.</returns>
    private static string FindRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            if (File.Exists(Path.Combine(directory.FullName, "RPF.slnx")))
            {
                return directory.FullName;
            }

            directory = directory.Parent;
        }

        throw new DirectoryNotFoundException("RPF.slnx was not found.");
    }
}

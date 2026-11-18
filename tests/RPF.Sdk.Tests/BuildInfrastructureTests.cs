// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Sdk.Tests;

/// <summary>Checks repository-wide build infrastructure contracts.</summary>
public sealed class BuildInfrastructureTests
{
    /// <summary>Checks that every external dashboard source is copied into the native WPF baseline.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task NativeDashboardBaselineIncludesLinkedSources()
    {
        var root = FindRoot();
        var destination = Path.Combine(Path.GetTempPath(), $"rpf-dashboard-baseline-{Guid.NewGuid():N}");
        try
        {
            RPF.BuildTools.DashboardNativeSources.Copy(root, destination);
            var samples = Path.Combine(root, "samples");
            var projectDirectory = Path.Combine(samples, "OperationsDashboard", "OperationsDashboard.App");
            var document = XDocument.Load(Path.Combine(projectDirectory, "OperationsDashboard.App.csproj.before"));
            foreach (var include in ExternalIncludes(document))
            {
                var source = Path.GetFullPath(Path.Combine(projectDirectory, include));
                var directory = Path.GetDirectoryName(source) ?? throw new InvalidDataException("Linked source has no directory.");
                var files = Directory.GetFiles(directory, Path.GetFileName(source));
                await Assert.That(files).IsNotEmpty();
                foreach (var file in files)
                {
                    var copy = Path.Combine(destination, Path.GetRelativePath(samples, file));
                    await Assert.That(File.Exists(copy)).IsTrue().Because($"Missing native baseline source: {file}");
                    await Assert.That(await File.ReadAllTextAsync(copy)).IsEqualTo(await File.ReadAllTextAsync(file));
                }
            }

            var nativeProject = Path.Combine(destination, "CompatibilityControls", "CompatibilityControls.csproj");
            await Assert.That(XDocument.Load(nativeProject).Root?.Attribute("Sdk")?.Value).IsEqualTo("Microsoft.NET.Sdk");
            await Assert.That(File.Exists(Path.Combine(destination, "CompatibilityControls", "Themes", "Colors.xaml"))).IsTrue();
        }
        finally
        {
            if (Directory.Exists(destination))
            {
                Directory.Delete(destination, recursive: true);
            }
        }
    }

    /// <summary>Ensures generated source output remains valid when the SDK supplies an absolute intermediate path.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task EventApiGeneratorUsesResolvedIntermediatePath()
    {
        var document = XDocument.Load(Path.Combine(FindRoot(), "Directory.Build.targets"));
        var target = FindGeneratorTarget(document)
            ?? throw new InvalidDataException("RPFGenerateWpfEventApi was not found.");
        var propertyGroup = target.Element("PropertyGroup");
        var output = propertyGroup?.Element("RPFGeneratedWpfEventApi")?.Value ?? string.Empty;
        var command = target.Element("Exec")?.Attribute("Command")?.Value ?? string.Empty;

        await Assert.That(output).Contains("System.IO.Path]::GetFullPath");
        await Assert.That(output).Contains("$(IntermediateOutputPath)WpfEventApi.g.cs");
        await Assert.That(command).Contains("$(RPFGeneratedWpfEventApi)");
        await Assert.That(command).DoesNotContain("$(MSBuildProjectDirectory)/$(RPFGeneratedWpfEventApi)");
    }

    /// <summary>Ensures validation builds can isolate file-based generator caches.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task EventApiGeneratorAllowsIsolatedCacheRoot()
    {
        var document = XDocument.Load(Path.Combine(FindRoot(), "Directory.Build.targets"));
        var target = FindGeneratorTarget(document)
            ?? throw new InvalidDataException("RPFGenerateWpfEventApi was not found.");
        var propertyGroup = target.Element("PropertyGroup");
        var generatorRoot = propertyGroup?.Element("RPFWpfGeneratorRoot")?.Value ?? string.Empty;
        var generatorDirectory = propertyGroup?.Element("RPFWpfGeneratorDirectory")?.Value ?? string.Empty;

        await Assert.That(generatorRoot).Contains("artifacts/generators");
        await Assert.That(generatorDirectory).StartsWith("$(RPFWpfGeneratorRoot)/");
    }

    /// <summary>Ensures template source mapping follows an arbitrarily relocated generated output.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task EventApiGeneratorResolvesRelocatedTemplatePath()
    {
        var root = FindRoot();
        var generator = await File.ReadAllTextAsync(Path.Combine(root, "tools", "GenerateWpfEventApi.cs"));
        var template = await File.ReadAllTextAsync(Path.Combine(root, "schema", "browser-core-api.cs.template"));

        await Assert.That(generator).Contains("Path.GetRelativePath(Path.GetDirectoryName(destination)!, templatePath)");
        await Assert.That(generator).Contains("Replace(TemplatePathToken, templateSourcePath, StringComparison.Ordinal)");
        await Assert.That(template).Contains("#line 53 \"{{RPF_TEMPLATE_PATH}}\"");
        await Assert.That(template).DoesNotContain("../../../../../schema/browser-core-api.cs.template");
    }

    /// <summary>Finds linked compile and XAML inputs outside the dashboard tree.</summary>
    /// <param name="document">The native WPF project.</param>
    /// <returns>The external source patterns.</returns>
    private static IEnumerable<string> ExternalIncludes(XDocument document)
    {
        foreach (var element in document.Descendants())
        {
            if (element.Name.LocalName is not ("Compile" or "Page"))
            {
                continue;
            }

            foreach (var include in (element.Attribute("Include")?.Value ?? string.Empty).Split(';', StringSplitOptions.RemoveEmptyEntries))
            {
                if (include.StartsWith("../../", StringComparison.Ordinal))
                {
                    yield return include;
                }
            }
        }
    }

    /// <summary>Finds the generated event API build target.</summary>
    /// <param name="document">The repository build targets document.</param>
    /// <returns>The target element, or <see langword="null" /> when it is missing.</returns>
    private static XElement? FindGeneratorTarget(XDocument document)
    {
        foreach (var element in document.Root?.Elements("Target") ?? [])
        {
            if (element.Attribute("Name")?.Value == "RPFGenerateWpfEventApi")
            {
                return element;
            }
        }

        return null;
    }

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

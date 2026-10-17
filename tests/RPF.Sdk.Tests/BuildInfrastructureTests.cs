// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Sdk.Tests;

/// <summary>Checks repository-wide build infrastructure contracts.</summary>
public sealed class BuildInfrastructureTests
{
    /// <summary>Ensures generated source output remains valid when the SDK supplies an absolute intermediate path.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task EventApiGeneratorUsesResolvedIntermediatePath()
    {
        var document = XDocument.Load(Path.Combine(FindRoot(), "Directory.Build.targets"));
        var target = FindGeneratorTarget(document)
            ?? throw new InvalidDataException("RPFGenerateWpfEventApi was not found.");
        var output = target.Element("PropertyGroup")?.Element("RPFGeneratedWpfEventApi")?.Value ?? string.Empty;
        var command = target.Element("Exec")?.Attribute("Command")?.Value ?? string.Empty;

        await Assert.That(output).Contains("System.IO.Path]::GetFullPath");
        await Assert.That(output).Contains("$(IntermediateOutputPath)WpfEventApi.g.cs");
        await Assert.That(command).Contains("$(RPFGeneratedWpfEventApi)");
        await Assert.That(command).DoesNotContain("$(MSBuildProjectDirectory)/$(RPFGeneratedWpfEventApi)");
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

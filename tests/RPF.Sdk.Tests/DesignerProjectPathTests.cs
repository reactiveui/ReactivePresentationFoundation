// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Designer.Host;

namespace RPF.Sdk.Tests;

/// <summary>Checks that project metadata cannot redirect designer scratch cleanup.</summary>
public sealed class DesignerProjectPathTests
{
    /// <summary>A broken sibling feature does not prevent a page from resolving its own local resources.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NestedPageRetainsLocalResourcesWhenProjectCompilationFails()
    {
        var project = Directory.CreateTempSubdirectory("rpf-designer-feature-").FullName;
        try
        {
            var folder = Directory.CreateDirectory(Path.Combine(project, "Feature")).FullName;
            await File.WriteAllTextAsync(Path.Combine(project, "Probe.csproj"), "<Project />");
            await File.WriteAllTextAsync(Path.Combine(project, "Broken.cs"), "#error unrelated feature");
            await File.WriteAllTextAsync(Path.Combine(folder, "Model.cs"), "namespace Feature; public sealed class Model { }");
            const string xaml = """
                <UserControl xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                             xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
                             xmlns:local="clr-namespace:Feature" x:Class="Feature.Preview">
                  <UserControl.Resources><ResourceDictionary><local:Model x:Key="Model" /></ResourceDictionary></UserControl.Resources>
                  <Grid />
                </UserControl>
                """;
            var response = new DesignerSession().Handle(new RenderRequest
            {
                Xaml = xaml,
                ProjectDirectory = project,
                FilePath = Path.Combine(folder, "Preview.xaml"),
            });

            await Assert.That(response.Ok).IsTrue();
            await Assert.That(response.RootType).IsEqualTo("UserControl");
        }
        finally
        {
            Directory.Delete(project, recursive: true);
        }
    }

    /// <summary>A project-controlled assembly name cannot escape the designer scratch directory.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AssemblyNameTraversalCannotDeleteAnotherDirectory()
    {
        var project = Directory.CreateTempSubdirectory("rpf-designer-project-").FullName;
        var victimName = $"rpf-designer-victim-{Guid.NewGuid():N}-0";
        const int suffixLength = 2;
        var assemblyName = string.Join(Path.DirectorySeparatorChar, "..", "..", "..", "..", victimName[..^suffixLength]);
        var oldScratchRoot = Path.Combine(Path.GetTempPath(), "rpf-designer", Environment.ProcessId.ToString(System.Globalization.CultureInfo.InvariantCulture));
        var victim = Path.GetFullPath(Path.Combine(oldScratchRoot, $"1-{assemblyName}-0"));
        if (!string.Equals(victim, Path.Combine(Path.GetTempPath(), victimName), StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("The synthetic victim path must stay directly beneath the temporary directory.");
        }

        _ = Directory.CreateDirectory(victim);
        var sentinel = Path.Combine(victim, "keep.txt");
        await File.WriteAllTextAsync(sentinel, "preserve");

        try
        {
            var projectFile = Path.Combine(project, "Probe.csproj");
            await File.WriteAllTextAsync(projectFile, $"<Project><PropertyGroup><AssemblyName>{assemblyName}</AssemblyName></PropertyGroup></Project>");

            const string xaml = """
                <Window xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                        xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
                        x:Class="Probe.Window" />
                """;
            _ = new DesignerSession().Handle(new RenderRequest
            {
                Xaml = xaml,
                ProjectDirectory = project,
                FilePath = Path.Combine(project, "Preview.xaml"),
            });

            await Assert.That(File.Exists(sentinel)).IsTrue();
            await Assert.That(await File.ReadAllTextAsync(sentinel)).IsEqualTo("preserve");
        }
        finally
        {
            Directory.Delete(project, recursive: true);
            if (Directory.Exists(victim))
            {
                Directory.Delete(victim, recursive: true);
            }
        }
    }
}

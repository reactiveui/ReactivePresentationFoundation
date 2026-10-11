// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Sdk.Tests;

/// <summary>Checks enum owners using the SDK's real evaluation reports.</summary>
public sealed partial class SdkTests
{
    /// <summary>The admitted package and project owners, including all seven theme owners.</summary>
    private static readonly string[] NextEnumOwners =
    [
        "UIAutomationClient", "UIAutomationProvider", "ReachFramework", "System.Printing",
        "PresentationFramework.Aero", "PresentationFramework.Aero2", "PresentationFramework.AeroLite",
        "PresentationFramework.Classic", "PresentationFramework.Luna", "PresentationFramework.Royale", "PresentationFramework.Fluent",
    ];

    /// <summary>Requires exactly one reference and the correct version metadata for each new owner.</summary>
    /// <param name="source">Whether source project references are selected.</param>
    /// <param name="central">Whether package versions are managed centrally.</param>
    /// <param name="output">The evaluated project output type.</param>
    /// <returns>A task completing after owner selection assertions.</returns>
    [Test]
    [Arguments(true, false, "Library")]
    [Arguments(true, true, "Library")]
    [Arguments(true, false, "Exe")]
    [Arguments(true, true, "Exe")]
    [Arguments(false, false, "Library")]
    [Arguments(false, true, "Library")]
    [Arguments(false, false, "Exe")]
    [Arguments(false, true, "Exe")]
    public async Task NextEnumOwnersAreSelectedExactlyOnce(bool source, bool central, string output)
    {
        var result = await EvaluateAsync(
            $"<UseWPF>true</UseWPF><RPFBackend>Portable</RPFBackend><OutputType>{output}</OutputType>" +
            $"<ManagePackageVersionsCentrally>{central}</ManagePackageVersionsCentrally>" +
            (source ? string.Empty : "<RPFVersion>1.2.3</RPFVersion>") +
            "<RPFSourcePlatformProject>$(MSBuildProjectDirectory)/absent-platform.csproj</RPFSourcePlatformProject>");
        await Assert.That(result.ExitCode).IsEqualTo(0);
        var versions = OwnerReport(result.Output, "versions=");
        var projects = OwnerReport(result.Output, "projects=");
        foreach (string owner in NextEnumOwners)
        {
            string id = $"RPF.{owner}";
            var packages = SelectOwnerEntries(versions, id, false);
            var references = SelectOwnerEntries(projects, SourceProject(owner), true);

            await Assert.That(packages.Count).IsEqualTo(source ? 0 : 1);
            await Assert.That(references.Count).IsEqualTo(source ? 1 : 0);
            if (!source)
            {
                await Assert.That(packages[0]).IsEqualTo(central ? $"{id}||1.2.3" : $"{id}|1.2.3|");
            }
        }

        await Assert.That(SelectOwnerEntries(projects, "RPF.ReachFramework", true).Count).IsEqualTo(0);
        await Assert.That(SelectOwnerEntries(projects, "RPF.System.Printing", true).Count).IsEqualTo(0);
    }

    /// <summary>Excludes every new owner outside portable WPF, including native design-time evaluation.</summary>
    /// <param name="properties">The evaluated project properties.</param>
    /// <returns>A task completing after owner exclusion assertions.</returns>
    [Test]
    [Arguments("<UseWPF>true</UseWPF><RPFBackend>WindowsWpf</RPFBackend>")]
    [Arguments("<UseWPF>true</UseWPF><RPFBackend>WindowsWpf</RPFBackend><DesignTimeBuild>true</DesignTimeBuild>")]
    [Arguments("<RPFBackend>Portable</RPFBackend>")]
    public async Task NextEnumOwnersAreExcludedOutsidePortableWpf(string properties)
    {
        var result = await EvaluateAsync($"{properties}<OutputType>Library</OutputType><RPFVersion>1.2.3</RPFVersion>");
        await Assert.That(result.ExitCode).IsEqualTo(0);
        foreach (string owner in NextEnumOwners)
        {
            await Assert.That(result.Output).DoesNotContain($"RPF.{owner}");
        }
    }

    /// <summary>Names the project a source checkout references for an owner.</summary>
    /// <param name="owner">The canonical assembly name of the owner.</param>
    /// <returns>The project name; the printing owners use the projects that build the complete assemblies.</returns>
    private static string SourceProject(string owner) => owner is "ReachFramework" or "System.Printing" ? $"RPF.{owner}.Full" : $"RPF.{owner}";

    /// <summary>Selects package reports or project paths for one canonical owner.</summary>
    /// <param name="entries">The evaluated reference entries.</param>
    /// <param name="id">The canonical package or project name.</param>
    /// <param name="projectPaths">Whether entries contain project paths.</param>
    /// <returns>The matching owner entries.</returns>
    private static List<string> SelectOwnerEntries(IEnumerable<string> entries, string id, bool projectPaths)
    {
        var matches = new List<string>();
        var expected = projectPaths ? $"{id}.csproj" : id;
        foreach (var entry in entries)
        {
            var name = projectPaths ? Path.GetFileName(entry) : entry.Split('|')[0];
            if (name == expected)
            {
                matches.Add(entry);
            }
        }

        return matches;
    }
}

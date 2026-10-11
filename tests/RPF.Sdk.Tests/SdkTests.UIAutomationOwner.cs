// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Sdk.Tests;

/// <summary>Checks portable UI Automation ownership against real MSBuild evaluation.</summary>
public sealed partial class SdkTests
{
    /// <summary>Requires one portable owner using the existing SDK's real MSBuild evaluation.</summary>
    /// <param name="source">Whether repository source substitution is selected.</param>
    /// <param name="central">Whether package versions are centrally managed.</param>
    /// <param name="output">The application output kind.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(true, false, "Library")]
    [Arguments(true, true, "Library")]
    [Arguments(true, false, "Exe")]
    [Arguments(true, true, "Exe")]
    [Arguments(false, false, "Library")]
    [Arguments(false, true, "Library")]
    [Arguments(false, false, "Exe")]
    [Arguments(false, true, "Exe")]
    public async Task UIAutomationOwnerIsSelectedExactlyOnce(bool source, bool central, string output)
    {
        // Evaluation tests do not require an unrelated native window binary.
        var result = await EvaluateAsync(
            $"<UseWPF>true</UseWPF><RPFBackend>Portable</RPFBackend><OutputType>{output}</OutputType>" +
            $"<ManagePackageVersionsCentrally>{central}</ManagePackageVersionsCentrally>" +
            (source ? string.Empty : "<RPFVersion>1.2.3</RPFVersion>") +
            "<RPFSourcePlatformProject>$(MSBuildProjectDirectory)/absent-platform.csproj</RPFSourcePlatformProject>");
        await Assert.That(result.ExitCode).IsEqualTo(0);
        var packages = new List<string>();
        foreach (var item in OwnerReport(result.Output, "versions="))
        {
            if (item.Split('|')[0] == "RPF.UIAutomationTypes")
            {
                packages.Add(item);
            }
        }

        var projects = new List<string>();
        foreach (var item in OwnerReport(result.Output, "projects="))
        {
            if (Path.GetFileName(item) == "RPF.UIAutomationTypes.csproj")
            {
                projects.Add(item);
            }
        }

        await Assert.That(packages.Count).IsEqualTo(source ? 0 : 1);
        await Assert.That(projects.Count).IsEqualTo(source ? 1 : 0);
        if (source)
        {
            return;
        }

        await Assert.That(packages[0]).IsEqualTo(central ? "RPF.UIAutomationTypes||1.2.3" : "RPF.UIAutomationTypes|1.2.3|");
    }

    /// <summary>Keeps native WPF and non-WPF consumers outside the portable owner closure.</summary>
    /// <param name="properties">The real SDK backend selection.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("<UseWPF>true</UseWPF><RPFBackend>WindowsWpf</RPFBackend>")]
    [Arguments("<UseWPF>true</UseWPF><RPFBackend>WindowsWpf</RPFBackend><DesignTimeBuild>true</DesignTimeBuild>")]
    [Arguments("<RPFBackend>Portable</RPFBackend>")]
    public async Task UIAutomationOwnerIsExcludedOutsidePortableWpf(string properties)
    {
        var result = await EvaluateAsync($"{properties}<OutputType>Library</OutputType><RPFVersion>1.2.3</RPFVersion>");
        await Assert.That(result.ExitCode).IsEqualTo(0);
        await Assert.That(result.Output).DoesNotContain("RPF.UIAutomationTypes");
    }

    /// <summary>Reads one existing evaluation report as individual MSBuild items.</summary>
    /// <param name="output">The real evaluator's output.</param>
    /// <param name="prefix">The exact report prefix.</param>
    /// <returns>The reported items.</returns>
    private static string[] OwnerReport(string output, string prefix)
    {
        string? report = null;
        foreach (var line in output.Split('\n'))
        {
            var trimmed = line.Trim();
            if (!trimmed.StartsWith(prefix, StringComparison.Ordinal))
            {
                continue;
            }

            if (report is not null)
            {
                throw new InvalidOperationException("Sequence contains more than one matching element");
            }

            report = trimmed;
        }

        var selected = report ?? throw new InvalidOperationException("Sequence contains no matching element");
        return selected[prefix.Length..].Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
    }
}

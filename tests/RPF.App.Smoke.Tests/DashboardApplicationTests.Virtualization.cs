// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;

namespace RPF.App.Smoke.Tests;

/// <summary>Verifies the virtualization workspace in the running dashboard.</summary>
public sealed partial class DashboardApplicationTests
{
    /// <summary>Maximum realized rows allowed in the flat list and tree.</summary>
    private const int VirtualizationRowLimit = 200;

    /// <summary>Maximum realized rows allowed in the grouped list.</summary>
    private const int VirtualizationGroupRowLimit = 120;

    /// <summary>The number of collapsed root sites.</summary>
    private const int VirtualizationRootCount = 2;

    /// <summary>Checks the dashboard's three virtualization examples in a bounded application run.</summary>
    /// <param name="cancellationToken">Cancellation of the test run.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public Task PublishedDashboardExercisesVirtualization(CancellationToken cancellationToken) =>
        RunDashboard("virtualization", cancellationToken);

    /// <summary>Checks the individual workspace transitions and their realized container counts.</summary>
    /// <param name="phase">The selected probe phase.</param>
    /// <param name="contents">The application receipt.</param>
    /// <param name="diagnostics">The application process output.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task VerifyVirtualizationScenario(string? phase, string contents, string diagnostics)
    {
        if (phase != "virtualization")
        {
            return;
        }

        var lines = contents.Split('\n', StringSplitOptions.TrimEntries);
        var evidence = contents + diagnostics;
        foreach (var step in new[] { "flat-first", "flat-middle", "flat-last" })
        {
            var count = await VerifyVirtualizationStep(lines, step, evidence);
            await Assert.That(count).IsGreaterThan(0).Because(evidence);
            await Assert.That(count).IsLessThan(VirtualizationRowLimit).Because(evidence);
        }

        foreach (var step in new[] { "grouped-last", "grouped-first" })
        {
            var count = await VerifyVirtualizationStep(lines, step, evidence);
            await Assert.That(count).IsGreaterThan(0).Because(evidence);
            await Assert.That(count).IsLessThan(VirtualizationGroupRowLimit).Because(evidence);
        }

        var expanded = await VerifyVirtualizationStep(lines, "tree-expanded", evidence);
        var collapsed = await VerifyVirtualizationStep(lines, "tree-collapsed", evidence);
        await Assert.That(collapsed).IsEqualTo(VirtualizationRootCount).Because(evidence);
        await Assert.That(expanded).IsGreaterThan(collapsed).Because(evidence);
        await Assert.That(expanded).IsLessThan(VirtualizationRowLimit).Because(evidence);
    }

    /// <summary>Checks a single transition and reads its independently observed count.</summary>
    /// <param name="lines">The application receipt lines.</param>
    /// <param name="step">The scenario step.</param>
    /// <param name="evidence">The complete receipt and process output.</param>
    /// <returns>The application's realized container count.</returns>
    private static async Task<int> VerifyVirtualizationStep(string[] lines, string step, string evidence)
    {
        await Assert.That(lines).Contains($"virtualization-{step}=True").Because(evidence);
        var prefix = $"virtualization-{step}-count=";
        string? line = null;
        foreach (var item in lines)
        {
            if (item.StartsWith(prefix, StringComparison.Ordinal))
            {
                line = item;
                break;
            }
        }

        var value = line is null ? default : line.AsSpan(prefix.Length);
        var parsed = int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var count);
        await Assert.That(parsed).IsTrue().Because(evidence);
        return count;
    }
}

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.IO;
using System.IO.Packaging;
using MS.Internal;

namespace RPF.Media.Tests;

/// <summary>Verifies process-wide compatibility switches without changing the test runner's switch state.</summary>
public sealed class XpsLoadingContextSwitchTests
{
    /// <summary>The child-process scenario environment variable.</summary>
    private const string ScenarioVariable = "RPF_XPS_SWITCH_TEST_SCENARIO";

    /// <summary>The compatibility opt-out switch.</summary>
    private const string BoundarySwitch = "Switch.System.Windows.DisableXpsPackageBoundaryRestriction";

    /// <summary>The compatibility switch cache override.</summary>
    private const string DisableCachingSwitch = "TestSwitch.LocalAppContext.DisableCaching";

    /// <summary>The maximum child-process test duration in seconds.</summary>
    private const int ChildTimeoutSeconds = 60;

    /// <summary>Checks switch defaults, opt-out, caching and lazy cache initialization in isolated test processes.</summary>
    /// <param name="cancellationToken">Cancellation of the test run.</param>
    /// <returns>The asynchronous test operation.</returns>
    [Test]
    public async Task SwitchesAreIsolatedInFreshProcesses(CancellationToken cancellationToken)
    {
        var scenario = Environment.GetEnvironmentVariable(ScenarioVariable);
        if (scenario is not null)
        {
            await VerifyScenario(scenario);
            return;
        }

        foreach (var childScenario in new[] { "default", "opt-out", "uncached", "late-disable-caching", "already-cached" })
        {
            await RunChild(childScenario, cancellationToken);
        }
    }

    /// <summary>Runs the same TUnit test executable with only this test selected.</summary>
    /// <param name="scenario">The switch initialization sequence.</param>
    /// <param name="cancellationToken">Cancellation of the test run.</param>
    /// <returns>The asynchronous child process operation.</returns>
    private static async Task RunChild(string scenario, CancellationToken cancellationToken)
    {
        using var process = new Process
        {
            StartInfo = new(Environment.GetEnvironmentVariable("DOTNET_HOST_PATH") ?? "dotnet")
            {
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true,
            },
        };
        process.StartInfo.ArgumentList.Add(typeof(XpsLoadingContextSwitchTests).Assembly.Location);
        process.StartInfo.ArgumentList.Add("--treenode-filter");
        process.StartInfo.ArgumentList.Add("/*/*/XpsLoadingContextSwitchTests/SwitchesAreIsolatedInFreshProcesses");
        process.StartInfo.Environment[ScenarioVariable] = scenario;
        _ = process.Start();
        var stdout = process.StandardOutput.ReadToEndAsync(cancellationToken);
        var stderr = process.StandardError.ReadToEndAsync(cancellationToken);
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(ChildTimeoutSeconds));
        try
        {
            await process.WaitForExitAsync(timeout.Token);
        }
        finally
        {
            if (!process.HasExited)
            {
                process.Kill(entireProcessTree: true);
                await process.WaitForExitAsync(CancellationToken.None);
            }
        }

        var diagnostics = await stdout + await stderr;
#if NET11_0_OR_GREATER
        var status = await process.WaitForExitStatusAsync(cancellationToken);
        await Assert.That(status.Signal).IsNull().Because(diagnostics);
        await Assert.That(status.ExitCode).IsEqualTo(0).Because($"Scenario {scenario}: {diagnostics}");
#else
        await Assert.That(process.ExitCode).IsEqualTo(0).Because($"Scenario {scenario}: {diagnostics}");
#endif
    }

    /// <summary>Exercises initialization order without resetting implementation fields through reflection.</summary>
    /// <param name="scenario">The switch initialization sequence.</param>
    /// <returns>The asynchronous assertion operation.</returns>
    private static async Task VerifyScenario(string scenario)
    {
        AppContext.SetSwitch(DisableCachingSwitch, false);
        if (scenario == "default")
        {
            await VerifyRestrictions(disabled: false);
            AppContext.SetSwitch(BoundarySwitch, true);
            await VerifyRestrictions(disabled: false);
        }
        else if (scenario == "opt-out")
        {
            AppContext.SetSwitch(BoundarySwitch, true);
            await VerifyRestrictions(disabled: true);
            AppContext.SetSwitch(BoundarySwitch, false);
            await VerifyRestrictions(disabled: true);
        }
        else if (scenario == "uncached")
        {
            AppContext.SetSwitch(DisableCachingSwitch, true);
            await VerifyUncachedTransitions();
        }
        else if (scenario == "late-disable-caching")
        {
            // Ambient context access must not initialize LocalAppContext's switch cache.
            _ = XpsLoadingContext.ActivePackageUri;
            XpsLoadingContext.ActivePackageUri = new("https://example.test/document.xps");
            AppContext.SetSwitch(DisableCachingSwitch, true);
            await VerifyUncachedTransitions();
        }
        else if (scenario == "already-cached")
        {
            await VerifyRestrictions(disabled: false);
            AppContext.SetSwitch(DisableCachingSwitch, true);
            AppContext.SetSwitch(BoundarySwitch, true);
            await VerifyRestrictions(disabled: false);
        }
        else
        {
            await Assert.That(scenario).IsEqualTo("a known switch scenario");
        }
    }

    /// <summary>Checks that disabling caching observes changes in both directions.</summary>
    /// <returns>The asynchronous assertion operation.</returns>
    private static async Task VerifyUncachedTransitions()
    {
        await VerifyRestrictions(disabled: false);
        AppContext.SetSwitch(BoundarySwitch, true);
        await VerifyRestrictions(disabled: true);
        AppContext.SetSwitch(BoundarySwitch, false);
        await VerifyRestrictions(disabled: false);
    }

    /// <summary>Checks that each public-facing containment entry point uses the same switch value.</summary>
    /// <param name="disabled">Whether containment restrictions are disabled.</param>
    /// <returns>The asynchronous assertion operation.</returns>
    private static async Task VerifyRestrictions(bool disabled)
    {
        var origin = new Uri("https://example.test/document.xps");
        var parent = PackUriHelper.Create(origin, new("/page.fpage", UriKind.Relative));
        var external = new Uri("https://example.test/external.png");
        XpsLoadingContext.ActivePackageUri = origin;
        await Assert.That(XpsLoadingContext.IsUriAllowedAgainstPackage(origin, external)).IsEqualTo(disabled);
        await Assert.That(XpsLoadingContext.IsAllowedPackageRelativeUri(parent, external)).IsEqualTo(disabled);
        await Assert.That(XpsLoadingContext.IsUriAllowedInCurrentContext(external)).IsEqualTo(disabled);
        await Assert.That(XpsLoadingContext.IsAllowedPackageRelativeUri(parent, null)).IsEqualTo(disabled);
        if (disabled)
        {
            XpsLoadingContext.EnforcePackageRelativeUri(parent, external);
        }
        else
        {
            await Assert.That(() => XpsLoadingContext.EnforcePackageRelativeUri(parent, external)).Throws<FileFormatException>();
        }
    }
}

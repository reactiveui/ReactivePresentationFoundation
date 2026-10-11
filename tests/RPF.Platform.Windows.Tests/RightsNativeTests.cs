// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics;
using System.Runtime.Versioning;
using TUnit.Core.Enums;

namespace RPF.Platform.Windows.Tests;

/// <summary>Runs rights management against the real <c>msdrm.dll</c> and compares it with the lines that genuine WPF 11 wrote on a machine with no activated user.</summary>
[NotInParallel]
[RunOn(OS.Windows)]
[SupportedOSPlatform("windows")]
public sealed class RightsNativeTests
{
    /// <summary>The variable that tells the child process to run the scenario itself.</summary>
    private const string ChildVariable = "RPF_RIGHTS_CHILD";

    /// <summary>The time the child process may take.</summary>
    private const int ChildTimeoutSeconds = 120;

    /// <summary>What genuine WPF wrote for <see cref="RightsScenarios.Run"/> on Windows 11 with .NET 10.0 Windows Desktop.</summary>
    private static readonly string[] Expected =
    [
        "user: someone@example.com Windows auth=False",
        "user anyone: Anyone Internal auth=False",
        "user owner: Owner Internal auth=False",
        "user equal: True False False",
        "user hash: True",
        "user null: ArgumentNullException",
        "user empty: ArgumentOutOfRangeException",
        "user bad type: ArgumentOutOfRangeException",
        "user internal: no exception",
        "user anyone type: no exception",
        "grant: someone@example.com View from=0001-01-01T00:00:00.0000000 until=9999-12-31T23:59:59.9999999",
        "grant timed: Edit from=2030-01-02T03:04:05.0000000Z until=2031-01-02T03:04:05.0000000Z",
        "grant null user: ArgumentNullException",
        "grant bad right: ArgumentOutOfRangeException",
        "grant reversed: ArgumentOutOfRangeException",
        "pair: name|description equal=True False",
        "pair null name: ArgumentNullException",
        "pair null description: ArgumentNullException",
        "license new: owner=True referral=True/True grants=0",
        "license new names: 0 content=True",
        "license set: owner@example.com referral http://example.com/referral grants=1 names=1",
        "license template: True xml=True",
        "license from template: no exception",
        "license from garbage: RightsManagementException Success",
        "license from null: ArgumentNullException",
        "license sign null: ArgumentNullException",
        "environment activated: False",
        "environment users: 0",
        "environment remove: no exception",
        "environment null user: ArgumentNullException",
        "environment create null manifest: ArgumentNullException",
        "environment create user: RightsManagementException NeedsGroupIdentityActivation",
        "environment bad mode: ArgumentOutOfRangeException",
        "publish license garbage: RightsManagementException Success",
        "publish license null: ArgumentNullException",
        "publish license empty: RightsManagementException Success",
        "use license garbage: RightsManagementException Success",
        "use license null: ArgumentNullException",
        "use license empty: RightsManagementException Success",
    ];

    /// <summary>Runs the scenario in a child process that the test runner starts through <c>dotnet</c>.</summary>
    /// <remarks><c>msdrm.dll</c> ends a process whose executable is an unsigned application host, in genuine WPF as well, so the scenario cannot run in the host of the runner.</remarks>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task RightsManagementMatchesGenuineWpf()
    {
        var assembly = typeof(RightsNativeTests).Assembly.Location;
        ProcessStartInfo start = new("dotnet")
        {
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
        };
        start.ArgumentList.Add(assembly);
        start.ArgumentList.Add("--treenode-filter");
        start.ArgumentList.Add("/*/*/RightsNativeTests/RightsManagementMatchesGenuineWpfInProcess");
        start.Environment[ChildVariable] = "1";
        using var child = Process.Start(start)!;
        var stdout = child.StandardOutput.ReadToEndAsync();
        var stderr = child.StandardError.ReadToEndAsync();
        using CancellationTokenSource timeout = new(TimeSpan.FromSeconds(ChildTimeoutSeconds));
        try
        {
            await child.WaitForExitAsync(timeout.Token);
        }
        finally
        {
            if (!child.HasExited)
            {
                child.Kill(entireProcessTree: true);
            }
        }

        var output = await stdout + await stderr;
#if NET11_0_OR_GREATER
        var status = await child.WaitForExitStatusAsync(CancellationToken.None);
        await Assert.That(status.Signal).IsNull().Because(output);
        await Assert.That(status.ExitCode).IsEqualTo(0).Because(output);
#else
        await Assert.That(child.ExitCode).IsEqualTo(0).Because(output);
#endif
    }

    /// <summary>The lines of RPF equal those of genuine WPF; run only by the child process of <see cref="RightsManagementMatchesGenuineWpf"/>.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task RightsManagementMatchesGenuineWpfInProcess()
    {
        if (Environment.GetEnvironmentVariable(ChildVariable) is null)
        {
            Skip.Test("Runs in the child process of the test that starts it.");
        }

        List<string>? lines = null;
        Thread thread = new(() => lines = RightsScenarios.Run());
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();
        await Assert.That(string.Join("\n", lines!)).IsEqualTo(string.Join("\n", Expected));
    }
}

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Sdk.Tests;

/// <summary>Checks explicit portable Linux accessibility package selection.</summary>
public sealed partial class SdkTests
{
    /// <summary>The optional managed Linux accessibility package.</summary>
    private const string LinuxAtSpiPackage = "RPF.Linux.AtSpi";

    /// <summary>Leaves the accessibility package absent unless explicitly requested.</summary>
    /// <param name="outputType">The application or library output kind.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("Library")]
    [Arguments("Exe")]
    public async Task LinuxAtSpiIsOptional(string outputType)
    {
        var result = await EvaluateAsync($"<RPFBackend>Portable</RPFBackend><OutputType>{outputType}</OutputType>");
        await Assert.That(result.ExitCode).IsEqualTo(0);
        await Assert.That(result.Output).DoesNotContain(LinuxAtSpiPackage);
    }

    /// <summary>Selects the versioned managed package with or without central version management.</summary>
    /// <param name="central">Whether central version management is enabled.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task LinuxAtSpiOptInSelectsVersionedManagedPackage(bool central)
    {
        var properties = "<RPFBackend>Portable</RPFBackend><RPFEnableLinuxAtSpi>true</RPFEnableLinuxAtSpi>"
            + $"<ManagePackageVersionsCentrally>{central}</ManagePackageVersionsCentrally><RPFVersion>1.2.3</RPFVersion>";
        var result = await EvaluateAsync(properties);
        await Assert.That(result.ExitCode).IsEqualTo(0);
        await Assert.That(result.Output).Contains(central ? $"{LinuxAtSpiPackage}||1.2.3" : $"{LinuxAtSpiPackage}|1.2.3|");
    }

    /// <summary>Refuses an opt-in that the native Windows backend would ignore.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LinuxAtSpiNativeBackendReportsExplicitError()
    {
        var result = await EvaluateAsync("<UseWPF>true</UseWPF><RPFBackend>WindowsWpf</RPFBackend><RPFEnableLinuxAtSpi>true</RPFEnableLinuxAtSpi>");
        await Assert.That(result.ExitCode).IsEqualTo(1);
        await Assert.That(result.Output).Contains("RPF0010");
        await Assert.That(result.Output).Contains("requires RPFBackend=Portable");
    }
}

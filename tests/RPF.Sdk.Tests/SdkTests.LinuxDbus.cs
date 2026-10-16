// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Sdk.Tests;

/// <summary>Checks explicit portable Linux D-Bus package selection.</summary>
public sealed partial class SdkTests
{
    /// <summary>The optional managed Linux transport package.</summary>
    private const string LinuxDbusPackage = "RPF.Linux.DBus";

    /// <summary>Leaves the transport absent unless explicitly requested.</summary>
    /// <param name="outputType">The application or library output kind.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("Library")]
    [Arguments("Exe")]
    public async Task LinuxDbusIsOptional(string outputType)
    {
        var result = await EvaluateAsync($"<RPFBackend>Portable</RPFBackend><OutputType>{outputType}</OutputType>");
        await Assert.That(result.ExitCode).IsEqualTo(0);
        await Assert.That(result.Output).DoesNotContain(LinuxDbusPackage);
    }

    /// <summary>Supports ridless builds and Linux cross-publishing independently of the host.</summary>
    /// <param name="rid">The optional deployment runtime.</param>
    /// <param name="central">Whether central version management is enabled.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("", false)]
    [Arguments("", true)]
    [Arguments("linux-x64", false)]
    [Arguments("linux-x64", true)]
    [Arguments("linux-arm64", false)]
    [Arguments("linux-arm64", true)]
    public async Task LinuxDbusOptInSelectsVersionedManagedPackage(string rid, bool central)
    {
        var properties = "<RPFBackend>Portable</RPFBackend><RPFEnableLinuxDbus>true</RPFEnableLinuxDbus>"
            + $"<RuntimeIdentifier>{rid}</RuntimeIdentifier><OS>Windows_NT</OS>"
            + $"<ManagePackageVersionsCentrally>{central}</ManagePackageVersionsCentrally><RPFVersion>1.2.3</RPFVersion>";
        var result = await EvaluateAsync(properties);
        await Assert.That(result.ExitCode).IsEqualTo(0);
        await Assert.That(result.Output).Contains(central ? $"{LinuxDbusPackage}||1.2.3" : $"{LinuxDbusPackage}|1.2.3|");
    }

    /// <summary>Refuses an opt-in that would be ignored by the native Windows backend.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LinuxDbusNativeBackendReportsExplicitError()
    {
        var result = await EvaluateAsync("<UseWPF>true</UseWPF><RPFBackend>WindowsWpf</RPFBackend><RPFEnableLinuxDbus>true</RPFEnableLinuxDbus>");
        await Assert.That(result.ExitCode).IsEqualTo(1);
        await Assert.That(result.Output).Contains("RPF0007");
        await Assert.That(result.Output).Contains("requires RPFBackend=Portable");
    }
}

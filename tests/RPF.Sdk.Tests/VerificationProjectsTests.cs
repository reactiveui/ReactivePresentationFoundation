// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Xml.Linq;
using RPF.BuildTools;

namespace RPF.Sdk.Tests;

/// <summary>Checks the package-consumer projects used by repository verification.</summary>
public sealed class VerificationProjectsTests
{
    /// <summary>Each configured path must identify a real SDK consumer.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task VerificationProjectsAreSdkConsumers()
    {
        var directory = new DirectoryInfo(Environment.GetEnvironmentVariable("RPF_TEST_REPOSITORY_ROOT") ?? AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "RPF.slnx")))
        {
            directory = directory.Parent;
        }

        await Assert.That(directory).IsNotNull();
        string[] projects = [VerificationProjects.WpfSdkSwitch, VerificationProjects.Compatibility,
            VerificationProjects.DesktopControlLab, VerificationProjects.Migration, VerificationProjects.ReactiveFrame];
        foreach (var relativePath in projects)
        {
            await Assert.That(relativePath.StartsWith("tests/", StringComparison.Ordinal)).IsTrue();
            var path = Path.Combine(directory!.FullName, relativePath);
            await Assert.That(File.Exists(path)).IsTrue();
            var sdk = XDocument.Load(path).Root?.Attribute("Sdk")?.Value;
            await Assert.That(sdk?.StartsWith("RPF.Sdk", StringComparison.Ordinal)).IsTrue();
        }
    }
}

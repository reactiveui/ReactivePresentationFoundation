// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.BuildTools;

namespace RPF.Sdk.Tests;

/// <summary>Checks release package dependency closure across framework groups.</summary>
public sealed class PackageDependencyClosureTests
{
    /// <summary>Rejects a missing or mismatched first-party dependency.</summary>
    /// <param name="id">The dependency identity.</param>
    /// <param name="version">The dependency version.</param>
    /// <param name="valid">Whether the dependency should be accepted.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments("RPF.PresentationUI", "1.2.3", true)]
    [Arguments("RPF.Missing", "1.2.3", false)]
    [Arguments("RPF.PresentationUI", "1.2.4", false)]
    [Arguments("External.Package", "9.0.0", true)]
    public async Task ValidatesEveryFirstPartyDependency(string id, string version, bool valid)
    {
        var metadata = XElement.Parse($"""
            <metadata xmlns="http://schemas.microsoft.com/packaging/2013/05/nuspec.xsd">
              <dependencies>
                <group targetFramework="net10.0"><dependency id="RPF.PresentationUI" version="1.2.3" /></group>
                <group targetFramework="net11.0"><dependency id="{id}" version="{version}" /></group>
              </dependencies>
            </metadata>
            """);
        var packages = new HashSet<string>(StringComparer.Ordinal) { "RPF.PresentationUI" };
        void Validate() => PackageDependencyClosure.Validate(metadata, "RPF.PresentationFramework", "1.2.3", packages);
        if (valid)
        {
            await Assert.That(Validate).ThrowsNothing();
        }
        else
        {
            await Assert.That(Validate).Throws<InvalidDataException>();
        }
    }
}

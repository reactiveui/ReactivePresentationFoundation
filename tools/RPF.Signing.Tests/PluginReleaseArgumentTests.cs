// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Tools;

/// <summary>Checks the fixed release workspace contract.</summary>
public sealed class PluginReleaseArgumentTests
{
    /// <summary>The release version.</summary>
    private const string ReleaseVersion = "1.0.0";

    /// <summary>The workspace.</summary>
    private const string Workspace = "artifacts/plugins";

    /// <summary>Checks release arguments.</summary>
    /// <param name="operation">The release operation.</param>
    /// <returns>The asynchronous assertions.</returns>
    [TUnit.Core.Test]
    [TUnit.Core.Arguments("build")]
    [TUnit.Core.Arguments("inspect")]
    [TUnit.Core.Arguments("sign")]
    [TUnit.Core.Arguments("verify")]
    [TUnit.Core.Arguments("self-test")]
    public async Task RejectsCustomWorkspace(string operation)
    {
        await Assert.That(() => PluginRelease.Check([operation, "artifacts/other", ReleaseVersion])).Throws<ArgumentException>();
        await Assert.That(() => PluginRelease.Check([operation, "../outside", ReleaseVersion])).Throws<ArgumentException>();
    }

    /// <summary>Checks release arguments.</summary>
    [TUnit.Core.Test]
    public void AcceptsDocumentedWorkspaces()
    {
        PluginRelease.Check(["build", Workspace, ReleaseVersion]);
        PluginRelease.Check(["inspect", @"artifacts\plugins", ReleaseVersion]);
        PluginRelease.Check(["sign", Workspace, ReleaseVersion]);
        PluginRelease.Check(["verify", Workspace, ReleaseVersion]);
        PluginRelease.Check(["self-test", "artifacts/plugin-signing-fixture", ReleaseVersion]);
    }
}

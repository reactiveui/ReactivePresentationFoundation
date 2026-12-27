// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Tools;

namespace RPF.Signing.Tests;

/// <summary>Checks the path boundary for plugin signing and packaging.</summary>
public sealed class PluginReleaseWorkspaceTests
{
    /// <summary>The shared output directory.</summary>
    private const string Artifacts = "artifacts";

    /// <summary>Both documented release locations resolve below the repository artifacts directory.</summary>
    /// <param name="name">The workspace name.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("plugins")]
    [Arguments("plugin-signing-fixture")]
    public async Task AcceptsDocumentedDirectory(string name)
    {
        var root = Path.GetFullPath(Path.GetTempPath()).TrimEnd(Path.DirectorySeparatorChar);
        var expected = Path.Combine(root, Artifacts, name);

        await Assert.That(PluginReleaseWorkspace.Resolve(root, Path.Combine(Artifacts, name))).IsEqualTo(expected);
        await Assert.That(PluginReleaseWorkspace.Resolve(root, expected)).IsEqualTo(expected);
    }

    /// <summary>Paths cannot escape the workspace or select the shared root.</summary>
    /// <param name="path">The proposed release path.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(Artifacts)]
    [Arguments("artifacts/../outside")]
    [Arguments("artifacts-other/plugins")]
    [Arguments("../plugins")]
    public async Task RejectsOutsideDirectory(string path)
    {
        await Assert.That(() => PluginReleaseWorkspace.Resolve(Environment.CurrentDirectory, path)).Throws<ArgumentException>();
    }

    /// <summary>Package selection requires an exact local name without path or glob expansion.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SelectsExactPackage()
    {
        var root = Directory.CreateTempSubdirectory();
        try
        {
            const string name = "rpf-rider-1.2.3.zip";
            var package = Path.Combine(root.FullName, name);
            await File.WriteAllTextAsync(package, string.Empty);
            await Assert.That(PluginReleaseWorkspace.FindPackage(root.FullName, name)).IsEqualTo(package);
            foreach (var invalid in new[] { package, $"../{name}", "*.zip", "rpf-rider-1.2.4.zip", name.ToUpperInvariant() })
            {
                await Assert.That(() => PluginReleaseWorkspace.FindPackage(root.FullName, invalid)).Throws<FileNotFoundException>();
            }
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    /// <summary>Links to both existing and absent release directories are refused.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RejectsLinkedPackageDirectory()
    {
        var root = Directory.CreateTempSubdirectory();
        try
        {
            var workspace = root.CreateSubdirectory(Path.Combine(Artifacts, "plugins"));
            var target = Path.Combine(root.FullName, "outside");
            try
            {
                _ = Directory.CreateSymbolicLink(Path.Combine(workspace.FullName, "unsigned"), target);
            }
            catch (IOException error) when (OperatingSystem.IsWindows() && error.HResult == unchecked((int)0x80070522))
            {
                Skip.Test("Creating symbolic links requires Developer Mode or elevation.");
            }

            await Assert.That(() => PluginReleaseWorkspace.Resolve(root.FullName, workspace.FullName)).Throws<IOException>();
            const string archive = "linked.zip";
            _ = File.CreateSymbolicLink(Path.Combine(workspace.FullName, archive), Path.Combine(root.FullName, "missing.zip"));
            await Assert.That(() => PluginReleaseWorkspace.FindPackage(workspace.FullName, archive)).Throws<IOException>();
            _ = Directory.CreateDirectory(target);
            await Assert.That(() => PluginReleaseWorkspace.Resolve(root.FullName, workspace.FullName)).Throws<IOException>();
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }
}

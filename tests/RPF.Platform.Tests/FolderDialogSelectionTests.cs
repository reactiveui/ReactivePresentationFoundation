// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;

namespace RPF.Platform.Tests;

/// <summary>Checks filesystem link handling for native folder-dialog results.</summary>
public sealed class FolderDialogSelectionTests
{
    /// <summary>The prefix for isolated selection directories.</summary>
    private const string DirectoryPrefix = "rpf-folder-selection-";

    /// <summary>The target directory name.</summary>
    private const string TargetName = "target";

    /// <summary>Ordinary and missing directory names remain unchanged in both modes.</summary>
    /// <param name="dereference">Whether selected links are resolved.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task OrdinaryAndMissingPathsRemainUnchanged(bool dereference)
    {
        var root = Directory.CreateTempSubdirectory(DirectoryPrefix);
        try
        {
            var missing = Path.Combine(root.FullName, "missing");
            var paths = new[] { root.FullName, missing };
            FolderDialogSelection.ResolveLinks(paths, dereference);
            await Assert.That(paths[0]).IsEqualTo(root.FullName);
            await Assert.That(paths[1]).IsEqualTo(missing);
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    /// <summary>Selected symlink chains resolve only when requested, before results are published.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SelectedDirectoryLinkChainsRespectDereferenceOption()
    {
        if (OperatingSystem.IsWindows())
        {
            Skip.Test("This test creates Unix symbolic links without requiring Windows developer mode.");
            return;
        }

        var root = Directory.CreateTempSubdirectory(DirectoryPrefix);
        try
        {
            var target = Directory.CreateDirectory(Path.Combine(root.FullName, TargetName)).FullName;
            var intermediate = Path.Combine(root.FullName, "intermediate");
            var link = Path.Combine(root.FullName, "link");
            _ = Directory.CreateSymbolicLink(intermediate, target);
            _ = Directory.CreateSymbolicLink(link, intermediate);
            var paths = new[] { link, target };
            FolderDialogSelection.ResolveLinks(paths, false);
            await Assert.That(paths[0]).IsEqualTo(link);
            await Assert.That(paths[1]).IsEqualTo(target);
            FolderDialogSelection.ResolveLinks(paths, true);
            await Assert.That(paths[0]).IsEqualTo(target);
            await Assert.That(paths[1]).IsEqualTo(target);
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    /// <summary>A trailing separator does not hide a selected directory link from dereferencing.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DirectoryLinkWithTrailingSeparatorsRespectsDereferenceOption()
    {
        if (OperatingSystem.IsWindows())
        {
            Skip.Test("This test creates Unix symbolic links without requiring Windows developer mode.");
            return;
        }

        var root = Directory.CreateTempSubdirectory(DirectoryPrefix);
        try
        {
            var target = Directory.CreateDirectory(Path.Combine(root.FullName, TargetName)).FullName;
            var intermediate = Path.Combine(root.FullName, "intermediate");
            var link = Path.Combine(root.FullName, "link");
            var dangling = Path.Combine(root.FullName, "dangling");
            _ = Directory.CreateSymbolicLink(intermediate, TargetName);
            _ = Directory.CreateSymbolicLink(link, intermediate);
            _ = Directory.CreateSymbolicLink(dangling, "missing");
            var supplied = link + Path.DirectorySeparatorChar + Path.DirectorySeparatorChar;
            var ordinary = target + Path.DirectorySeparatorChar;
            var missing = dangling + Path.DirectorySeparatorChar;
            var paths = new[] { supplied, ordinary, Path.GetPathRoot(target)!, missing };
            FolderDialogSelection.ResolveLinks(paths, false);
            await Assert.That(paths[0]).IsEqualTo(supplied);
            FolderDialogSelection.ResolveLinks(paths, true);
            await Assert.That(paths[0]).IsEqualTo(target);
            await Assert.That(paths[1]).IsEqualTo(ordinary);
            await Assert.That(paths[2]).IsEqualTo(Path.GetPathRoot(target));
            await Assert.That(paths[3]).IsEqualTo(missing);
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }
}

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;

namespace RPF.Platform.Tests;

/// <summary>Checks filesystem link handling for native folder-dialog results.</summary>
public sealed partial class FolderDialogSelectionTests
{
    /// <summary>The prefix for isolated selection directories.</summary>
    private const string DirectoryPrefix = "rpf-folder-selection-";

    /// <summary>The target directory name.</summary>
    private const string TargetName = "target";

    /// <summary>The reason Unix symbolic-link tests skip on Windows.</summary>
    private const string UnixLinkSkipReason = "This test creates Unix symbolic links without requiring Windows developer mode.";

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
            Skip.Test(UnixLinkSkipReason);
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
            Skip.Test(UnixLinkSkipReason);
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
            await Assert.That(paths[1]).IsEqualTo(ordinary);
            FolderDialogSelection.ResolveLinks(paths, true);
            await Assert.That(paths[0]).IsEqualTo(target);
            await Assert.That(paths[1]).IsEqualTo(target);
            await Assert.That(paths[2]).IsEqualTo(Path.GetPathRoot(target));
            await Assert.That(paths[3]).IsEqualTo(missing);
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    /// <summary>A relative link target is resolved from its physical parent when an ancestor is also a link.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RelativeLinkUnderLinkedAncestorResolvesFromPhysicalParent()
    {
        if (OperatingSystem.IsWindows())
        {
            Skip.Test(UnixLinkSkipReason);
            return;
        }

        var root = Directory.CreateTempSubdirectory(DirectoryPrefix);
        try
        {
            var actual = Directory.CreateDirectory(Path.Combine(root.FullName, "actual")).FullName;
            var parent = Directory.CreateDirectory(Path.Combine(actual, "parent")).FullName;
            var target = Directory.CreateDirectory(Path.Combine(actual, TargetName)).FullName;
            await File.WriteAllTextAsync(Path.Combine(target, "marker"), string.Empty);
            _ = Directory.CreateDirectory(Path.Combine(parent, "ordinary"));
            _ = Directory.CreateDirectory(Path.Combine(root.FullName, TargetName));
            var alias = Path.Combine(root.FullName, "alias");
            _ = Directory.CreateSymbolicLink(alias, parent);
            _ = Directory.CreateSymbolicLink(Path.Combine(parent, "leaf"), Path.Combine("..", TargetName));
            var selected = Path.Combine(alias, "leaf");
            var ordinary = Path.Combine(alias, "ordinary");
            var paths = new[] { selected, selected + Path.DirectorySeparatorChar, alias + Path.DirectorySeparatorChar, ordinary };
            FolderDialogSelection.ResolveLinks(paths, false);
            await Assert.That(paths[0]).IsEqualTo(selected);
            FolderDialogSelection.ResolveLinks(paths, true);
            await Assert.That(File.Exists(Path.Combine(paths[0], "marker"))).IsTrue();
            await Assert.That(paths[1]).IsEqualTo(paths[0]);
            await Assert.That(paths[2]).IsEqualTo(parent);
            await Assert.That(paths[3]).IsEqualTo(ordinary);

            Directory.Delete(Path.Combine(root.FullName, TargetName));
            _ = Directory.CreateSymbolicLink(Path.Combine(root.FullName, TargetName), TargetName);
            var cyclicDecoy = new[] { selected };
            FolderDialogSelection.ResolveLinks(cyclicDecoy, true);
            await Assert.That(cyclicDecoy[0]).IsEqualTo(paths[0]);
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }
}

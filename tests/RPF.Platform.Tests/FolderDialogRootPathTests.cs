// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;

namespace RPF.Platform.Tests;

/// <summary>Checks lexical navigation-tree selection without restricting the chooser.</summary>
public sealed class FolderDialogRootPathTests
{
    /// <summary>Root and descendants produce an ordered chain of paths.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task GetsRootAndDescendantPaths()
    {
        var root = Path.Combine(Path.GetTempPath(), "rpf-root", "日本語");
        var child = Path.Combine(root, "child");
        var deep = Path.Combine(child, "deep");
        await Assert.That(FolderDialogRootPath.GetChain(root, root)).IsEquivalentTo(new[] { root });
        await Assert.That(FolderDialogRootPath.GetChain(root, deep).SequenceEqual(new[] { root, child, deep })).IsTrue();
        await Assert.That(FolderDialogRootPath.GetChain(root, Path.Combine(child, "..", "child")).SequenceEqual(new[] { root, child })).IsTrue();
    }

    /// <summary>Outside, similarly prefixed, absent and relative paths have no selected row.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task OutsideAndRelativePathsDoNotSelectTreeRows()
    {
        var root = Path.Combine(Path.GetTempPath(), "rpf-root");
        await Assert.That(FolderDialogRootPath.GetChain(root, null).Length).IsEqualTo(0);
        await Assert.That(FolderDialogRootPath.GetChain(root, "relative").Length).IsEqualTo(0);
        await Assert.That(FolderDialogRootPath.GetChain(root, $"{root}-sibling").Length).IsEqualTo(0);
        await Assert.That(FolderDialogRootPath.GetChain(root, Path.GetDirectoryName(root)).Length).IsEqualTo(0);
    }

    /// <summary>Snapshots include only immediate folders and obey the hidden-name setting.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task FolderSnapshotsFilterAndSortChildren()
    {
        var root = Directory.CreateTempSubdirectory("rpf-root-snapshot-");
        try
        {
            var visible = Directory.CreateDirectory(Path.Combine(root.FullName, "visible")).FullName;
            var hidden = Directory.CreateDirectory(Path.Combine(root.FullName, ".hidden")).FullName;
            _ = Directory.CreateDirectory(Path.Combine(visible, "nested"));
            var file = Path.Combine(root.FullName, "file");
            await File.WriteAllTextAsync(file, string.Empty);
            await Assert.That(FolderDialogRootEntries.Read(root.FullName, false, out var children, out _)).IsTrue();
            await Assert.That(children).IsEquivalentTo(new[] { visible });
            await Assert.That(FolderDialogRootEntries.Read(root.FullName, true, out children, out _)).IsTrue();
            await Assert.That(children.SequenceEqual(new[] { hidden, visible })).IsTrue();
            await Assert.That(FolderDialogRootEntries.Read(Path.Combine(root.FullName, "missing"), true, out children, out _)).IsTrue();
            await Assert.That(children.Length).IsEqualTo(0);
            await Assert.That(FolderDialogRootEntries.Read(file, true, out children, out _)).IsFalse();
            await Assert.That(children.Length).IsEqualTo(0);
        }
        finally
        {
            root.Delete(true);
        }
    }

    /// <summary>Directory links follow the existence of their current targets between snapshots.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task FolderSnapshotsFollowDirectoryLinkTargets()
    {
        if (OperatingSystem.IsWindows())
        {
            Skip.Test("Creating symbolic links requires additional Windows privileges.");
            return;
        }

        var root = Directory.CreateTempSubdirectory("rpf-root-links-");
        var target = Directory.CreateTempSubdirectory("rpf-root-link-target-");
        try
        {
            var link = Path.Combine(root.FullName, "link");
            var destination = Path.Combine(target.FullName, "destination");
            var fileTarget = Path.Combine(target.FullName, "file");
            await File.WriteAllTextAsync(fileTarget, string.Empty);
            _ = File.CreateSymbolicLink(Path.Combine(root.FullName, "file-link"), fileTarget);
            _ = Directory.CreateSymbolicLink(link, destination);
            await Assert.That(FolderDialogRootEntries.Read(root.FullName, true, out var children, out _)).IsTrue();
            await Assert.That(children.Length).IsEqualTo(0);
            _ = Directory.CreateDirectory(destination);
            var cycle = Path.Combine(root.FullName, "cycle");
            _ = Directory.CreateSymbolicLink(cycle, cycle);
            await Assert.That(FolderDialogRootEntries.Read(root.FullName, true, out children, out var hasLinks)).IsTrue();
            await Assert.That(hasLinks).IsTrue();
            await Assert.That(children).IsEquivalentTo(new[] { link });
            Directory.Delete(destination);
            await Assert.That(FolderDialogRootEntries.Read(root.FullName, true, out children, out _)).IsTrue();
            await Assert.That(children.Length).IsEqualTo(0);
        }
        finally
        {
            root.Delete(true);
            target.Delete(true);
        }
    }
}

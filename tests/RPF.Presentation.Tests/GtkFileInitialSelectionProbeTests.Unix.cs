// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using Microsoft.Win32;

namespace RPF.Presentation.Tests;

/// <summary>Checks actual file-path resolution while retaining Unix link-parent traversal.</summary>
public sealed partial class GtkFileInitialSelectionProbeTests
{
    /// <summary>Names resolve against the selected directory, including new save names.</summary>
    /// <param name="absolute">Whether the name is already absolute.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task RealNameResolverSupportsAbsoluteAndRelativeNewFiles(bool absolute)
    {
        var root = Path.GetTempPath();
        var path = Path.Combine(root, "new-save-file.txt");
        using var probe = new GtkFileInitialSelectionProbe(root, string.Empty, null, string.Empty, absolute ? path : "new-save-file.txt");

        var result = await TakeAsync(probe);
        await Assert.That(result.Directory).IsEqualTo(root);
        await Assert.That(result.Path).IsEqualTo(path);
    }

    /// <summary>A NUL-containing hint falls through without selecting its existing prefix.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NulDirectoryDoesNotSelectItsExistingPrefix()
    {
        var root = Path.GetTempPath();
        using var probe = new GtkFileInitialSelectionProbe($"{root}\0suffix", root, null, root, string.Empty);

        await Assert.That((await TakeAsync(probe)).Directory).IsEqualTo(root);
    }

    /// <summary>A NUL-containing file name is rejected instead of selecting its prefix.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NulFileNameRetainsItsOriginalPathFailure()
    {
        var root = Path.GetTempPath();
        using var probe = new GtkFileInitialSelectionProbe(root, string.Empty, null, root, "name\0suffix");

        await Assert.That(await TakeFailureAsync(probe)).IsTypeOf<ArgumentException>();
    }

    /// <summary>Unix parent components follow physical symbolic-link traversal for both hints and names.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task UnixLinksPreservePhysicalParentTraversal()
    {
        const string NewName = "new.txt";
        if (OperatingSystem.IsWindows())
        {
            return;
        }

        var root = GtkFolderTestPaths.CreateTempSubdirectory("rpf-file-initial-link-");
        try
        {
            var target = Directory.CreateDirectory(Path.Combine(root.FullName, "target"));
            var inner = Directory.CreateDirectory(Path.Combine(target.FullName, "inner"));
            var child = Directory.CreateDirectory(Path.Combine(target.FullName, "child"));
            _ = Directory.CreateSymbolicLink(Path.Combine(root.FullName, "link"), inner.FullName);
            using var directory = new GtkFileInitialSelectionProbe("link/../child", string.Empty, null, root.FullName, NewName);
            using var name = new GtkFileInitialSelectionProbe(root.FullName, string.Empty, null, root.FullName, "link/../new.txt");
            using var missing = new GtkFileInitialSelectionProbe(root.FullName, string.Empty, null, root.FullName, "missing/../new.txt");

            var directoryResult = await TakeAsync(directory);
            await Assert.That(directoryResult.Directory).IsEqualTo(child.FullName);
            await Assert.That(directoryResult.Path).IsEqualTo(Path.Combine(child.FullName, NewName));
            await Assert.That((await TakeAsync(name)).Path).IsEqualTo(Path.Combine(target.FullName, NewName));
            await Assert.That((await TakeAsync(missing)).Path).IsNull();
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }
}

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using Microsoft.Win32;

namespace RPF.Presentation.Tests;

/// <summary>Checks GTK root listings containing cyclic symbolic links.</summary>
public sealed class GtkFolderRootCycleTests
{
    /// <summary>Enumerates immediate child directories and reports whether the listing succeeded.</summary>
    /// <param name="folder">The parent folder.</param>
    /// <param name="showHidden">Whether hidden names are included.</param>
    /// <param name="children">The resulting paths.</param>
    /// <returns>Whether enumeration succeeded.</returns>
    private delegate bool TryGetChildrenDelegate(string folder, bool showHidden, out string[] children);

    /// <summary>Cycles and dangling links do not prevent valid siblings from appearing in successive snapshots.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CyclicLinksAreSkippedInSuccessiveSnapshots()
    {
        if (!OperatingSystem.IsLinux())
        {
            Skip.Test("Requires Linux symbolic-link classification.");
            return;
        }

        var root = Directory.CreateTempSubdirectory("rpf-root-cycles-");
        var target = Directory.CreateTempSubdirectory("rpf-root-cycle-target-");
        try
        {
            var sibling = Directory.CreateDirectory(Path.Combine(root.FullName, "sibling")).FullName;
            var validLink = Path.Combine(root.FullName, "valid-link");
            _ = Directory.CreateSymbolicLink(validLink, target.FullName);
            _ = Directory.CreateSymbolicLink(Path.Combine(root.FullName, "dangling"), Path.Combine(target.FullName, "missing"));
            var self = Path.Combine(root.FullName, "self");
            _ = Directory.CreateSymbolicLink(self, self);
            var first = Path.Combine(root.FullName, "first");
            var second = Path.Combine(root.FullName, "second");
            _ = Directory.CreateSymbolicLink(first, second);
            _ = Directory.CreateSymbolicLink(second, first);
            var file = Path.Combine(root.FullName, "file");
            await File.WriteAllTextAsync(file, string.Empty);
            _ = File.CreateSymbolicLink(Path.Combine(root.FullName, "file-link"), file);

            var enumerate = GetTryGetChildren();
            var initialSuccess = enumerate(root.FullName, true, out var initial);
            await Assert.That(initialSuccess).IsTrue();
            await Assert.That(initial).IsEquivalentTo(new[] { sibling, validLink });

            var created = Directory.CreateDirectory(Path.Combine(root.FullName, "created")).FullName;
            var refreshedSuccess = enumerate(root.FullName, true, out var refreshed);
            await Assert.That(refreshedSuccess).IsTrue();
            await Assert.That(refreshed).IsEquivalentTo(new[] { sibling, validLink, created });
        }
        finally
        {
            root.Delete(true);
            target.Delete(true);
        }
    }

    /// <summary>Gets the status-returning internal helper without adding public API.</summary>
    /// <returns>The child enumeration delegate.</returns>
    private static TryGetChildrenDelegate GetTryGetChildren()
    {
        var type = typeof(OpenFolderDialog).Assembly.GetType("Microsoft.Win32.GtkFolderRootEntries", throwOnError: true)!;
        return type.GetMethod("TryGetChildren", BindingFlags.NonPublic | BindingFlags.Static)!.CreateDelegate<TryGetChildrenDelegate>();
    }
}

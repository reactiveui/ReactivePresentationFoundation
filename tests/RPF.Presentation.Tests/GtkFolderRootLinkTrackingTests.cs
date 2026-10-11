// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using Microsoft.Win32;

namespace RPF.Presentation.Tests;

/// <summary>Checks link tracking in GTK folder snapshots.</summary>
public sealed class GtkFolderRootLinkTrackingTests
{
    /// <summary>The name of an absent target.</summary>
    private const string MissingName = "missing";

    /// <summary>Gets a snapshot and its visible-link marker.</summary>
    /// <param name="folder">The directory.</param>
    /// <param name="showHidden">Whether hidden names are included.</param>
    /// <param name="children">The child paths.</param>
    /// <param name="hasLinks">Whether visible links were found.</param>
    /// <returns>Whether the snapshot succeeded.</returns>
    private delegate bool Snapshot(string folder, bool showHidden, out string[] children, out bool hasLinks);

    /// <summary>Tracks dangling and cyclic links even though they have no visible folder row.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task TracksVisibleLinksAndRespectsHiddenNames()
    {
        if (!OperatingSystem.IsLinux())
        {
            Skip.Test("Requires Linux symbolic-link enumeration.");
            return;
        }

        var root = Directory.CreateTempSubdirectory("rpf-link-tracking-");
        try
        {
            var child = Directory.CreateDirectory(Path.Combine(root.FullName, "child")).FullName;
            var snapshot = GetSnapshot();
            await Assert.That(snapshot(root.FullName, false, out _, out var hasLinks)).IsTrue();
            await Assert.That(hasLinks).IsFalse();
            var hidden = Path.Combine(root.FullName, ".hidden-link");
            _ = Directory.CreateSymbolicLink(hidden, Path.Combine(root.FullName, MissingName));
            await Assert.That(snapshot(root.FullName, false, out _, out hasLinks)).IsTrue();
            await Assert.That(hasLinks).IsFalse();
            await Assert.That(snapshot(root.FullName, true, out _, out hasLinks)).IsTrue();
            await Assert.That(hasLinks).IsTrue();
            var cycle = Path.Combine(root.FullName, "cycle");
            _ = Directory.CreateSymbolicLink(cycle, cycle);
            await Assert.That(snapshot(root.FullName, false, out var children, out hasLinks)).IsTrue();
            await Assert.That(hasLinks).IsTrue();
            await Assert.That(children).IsEquivalentTo(new[] { child });
            File.Delete(cycle);
            var link = Path.Combine(root.FullName, "link");
            _ = Directory.CreateSymbolicLink(link, Path.Combine(root.FullName, MissingName));
            await Assert.That(snapshot(root.FullName, false, out children, out hasLinks)).IsTrue();
            await Assert.That(hasLinks).IsTrue();
            await Assert.That(children).IsEquivalentTo(new[] { child });
            File.Delete(link);
            await Assert.That(snapshot(root.FullName, false, out _, out hasLinks)).IsTrue();
            await Assert.That(hasLinks).IsFalse();
            await Assert.That(snapshot(Path.Combine(root.FullName, MissingName), false, out _, out hasLinks)).IsFalse();
            await Assert.That(hasLinks).IsFalse();
        }
        finally
        {
            root.Delete(true);
        }
    }

    /// <summary>Gets the internal snapshot method.</summary>
    /// <returns>The strongly typed method delegate.</returns>
    private static Snapshot GetSnapshot()
    {
        var type = typeof(OpenFolderDialog).Assembly.GetType("Microsoft.Win32.GtkFolderRootEntries", throwOnError: true)!;
        return type.GetMethod("TryGetChildrenWithLinks", BindingFlags.NonPublic | BindingFlags.Static)!.CreateDelegate<Snapshot>();
    }
}

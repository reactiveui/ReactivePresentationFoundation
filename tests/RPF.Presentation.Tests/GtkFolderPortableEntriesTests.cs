// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Reflection;
using Microsoft.Win32;

namespace RPF.Presentation.Tests;

/// <summary>Checks the portable directory reader independently of the Linux native reader.</summary>
public sealed class GtkFolderPortableEntriesTests
{
    /// <summary>The name used for an absent directory.</summary>
    private const string Missing = "missing";

    /// <summary>The portable snapshot method.</summary>
    /// <param name="path">The directory to enumerate.</param>
    /// <param name="showHidden">Whether hidden entries are included.</param>
    /// <param name="ignoreInaccessible">Whether inaccessible entries are ignored.</param>
    /// <param name="children">The child directories.</param>
    /// <param name="hasLinks">Whether visible links were found.</param>
    /// <returns>Whether enumeration succeeded.</returns>
    private delegate bool Reader(string path, bool showHidden, bool ignoreInaccessible, out string[] children, out bool hasLinks);

    /// <summary>Ordinary snapshots filter and sort immediate directories and report missing parents.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task EnumeratesDirectoriesAndReportsFailures()
    {
        var read = GetReader();
        var root = Directory.CreateTempSubdirectory("rpf-portable-root-");
        try
        {
            var visible = Directory.CreateDirectory(Path.Combine(root.FullName, "visible")).FullName;
            var hidden = Directory.CreateDirectory(Path.Combine(root.FullName, ".hidden")).FullName;
            await File.WriteAllTextAsync(Path.Combine(root.FullName, "file"), string.Empty);
            await Assert.That(read(root.FullName, false, false, out var children, out var links)).IsTrue();
            await Assert.That(children).IsEquivalentTo(new[] { visible });
            await Assert.That(links).IsFalse();
            await Assert.That(read(root.FullName, true, false, out children, out links)).IsTrue();
            await Assert.That(children.SequenceEqual(new[] { hidden, visible })).IsTrue();
            await Assert.That(links).IsFalse();
            await Assert.That(read(Path.Combine(root.FullName, Missing), true, false, out _, out _)).IsFalse();
        }
        finally
        {
            root.Delete(true);
        }
    }

    /// <summary>Visible directory and dangling links trigger refreshes without making dangling links selectable.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DetectsVisibleAndDanglingLinks()
    {
        if (OperatingSystem.IsWindows())
        {
            Skip.Test("Creating symbolic links requires additional Windows privileges.");
            return;
        }

        var read = GetReader();
        var root = Directory.CreateTempSubdirectory("rpf-portable-links-");
        var target = Directory.CreateTempSubdirectory("rpf-portable-target-");
        try
        {
            var link = Path.Combine(root.FullName, "link");
            var dangling = Path.Combine(root.FullName, "dangling");
            _ = Directory.CreateSymbolicLink(link, target.FullName);
            _ = Directory.CreateSymbolicLink(dangling, Path.Combine(target.FullName, Missing));
            await Assert.That(read(root.FullName, true, false, out var children, out var links)).IsTrue();
            await Assert.That(links).IsTrue();
            await Assert.That(children).IsEquivalentTo(new[] { link });
            Directory.Delete(link);
            await Assert.That(read(root.FullName, true, false, out children, out links)).IsTrue();
            await Assert.That(links).IsTrue();
            await Assert.That(children.Length).IsEqualTo(0);
            _ = Directory.CreateDirectory(Path.Combine(target.FullName, Missing));
            await Assert.That(read(root.FullName, true, false, out children, out links)).IsTrue();
            await Assert.That(links).IsTrue();
            await Assert.That(children).IsEquivalentTo(new[] { dangling });
            var cycle = Path.Combine(root.FullName, "cycle");
            _ = Directory.CreateSymbolicLink(cycle, cycle);
            await Assert.That(read(root.FullName, true, false, out children, out links)).IsTrue();
            await Assert.That(links).IsTrue();
            await Assert.That(children).IsEquivalentTo(new[] { dangling });
        }
        finally
        {
            root.Delete(true);
            target.Delete(true);
        }
    }

    /// <summary>Obtains the internal reader without changing the public API.</summary>
    /// <returns>The portable reader.</returns>
    private static Reader GetReader()
    {
        var type = typeof(OpenFolderDialog).Assembly.GetType("Microsoft.Win32.GtkFolderRootEntries", throwOnError: true)!;
        return type.GetMethod("GetPortableChildren", BindingFlags.NonPublic | BindingFlags.Static)!.CreateDelegate<Reader>();
    }
}

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Win32;

namespace RPF.Presentation.Tests;

/// <summary>Checks one-level GTK root folder listing and filesystem path identity.</summary>
public sealed partial class GtkFolderRootEntriesTests
{
    /// <summary>Only immediate directories are listed and dot-prefixed names follow the setting.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ListsImmediateDirectoriesAndFiltersHiddenNames()
    {
        const int expectedCount = 2;
        var root = Directory.CreateTempSubdirectory("rpf-root-entries-");
        try
        {
            var visible = Directory.CreateDirectory(Path.Combine(root.FullName, "visible 日本語")).FullName;
            var hidden = Directory.CreateDirectory(Path.Combine(root.FullName, ".hidden")).FullName;
            var nested = Directory.CreateDirectory(Path.Combine(visible, "nested")).FullName;
            var file = Path.Combine(root.FullName, "file");
            await File.WriteAllTextAsync(file, string.Empty);

            var withoutHidden = GetChildren()(root.FullName, false);
            var withHidden = GetChildren()(root.FullName, true);
            await Assert.That(withoutHidden.Length).IsEqualTo(1);
            await Assert.That(withoutHidden.Contains(visible)).IsTrue();
            await Assert.That(withHidden.Length).IsEqualTo(expectedCount);
            await Assert.That(withHidden.Contains(hidden)).IsTrue();
            await Assert.That(withHidden[0]).IsEqualTo(hidden);
            await Assert.That(withHidden[1]).IsEqualTo(visible);
            await Assert.That(withHidden.Contains(nested)).IsFalse();
            await Assert.That(withHidden.Contains(file)).IsFalse();
        }
        finally
        {
            root.Delete(true);
        }
    }

    /// <summary>A removed folder yields an empty listing and malformed managed paths are rejected.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task MissingFolderAndMalformedPathAreHandled()
    {
        var children = GetChildren();
        var missing = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        await Assert.That(children(missing, true).Length).IsEqualTo(0);
        await Assert.That(() => children("bad-\uD800", true)).Throws<IOException>();
        await Assert.That(() => children($"{missing}\0other", true)).Throws<ArgumentException>();
    }

    /// <summary>Directory links keep their original path, and real U+FFFD names do not alias invalid bytes.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task LinuxNamesPreserveLinksAndRejectInvalidUtf8()
    {
        const uint userOnlyDirectoryMode = 0x1c0;
        const int expectedCount = 2;
        if (!OperatingSystem.IsLinux())
        {
            Skip.Test("Requires Linux raw filename bytes and symbolic links.");
            return;
        }

        var root = Directory.CreateTempSubdirectory("rpf-root-bytes-");
        var target = Directory.CreateTempSubdirectory("rpf-root-target-");
        byte[] invalid = [.. Encoding.UTF8.GetBytes(Path.Combine(root.FullName, "name-")), 0xff, 0];
        try
        {
            var valid = Directory.CreateDirectory(Path.Combine(root.FullName, "name-\uFFFD")).FullName;
            var link = Path.Combine(root.FullName, "link");
            _ = Directory.CreateSymbolicLink(link, target.FullName);
            await Assert.That(NativeMethods.Mkdir(invalid, userOnlyDirectoryMode)).IsEqualTo(0);

            var children = GetChildren()(root.FullName, true);
            await Assert.That(children.Length).IsEqualTo(expectedCount);
            await Assert.That(children.Contains(valid)).IsTrue();
            await Assert.That(children.Contains(link)).IsTrue();
        }
        finally
        {
            _ = NativeMethods.Rmdir(invalid);
            root.Delete(true);
            target.Delete(true);
        }
    }

    /// <summary>Gets the internal helper without adding public API.</summary>
    /// <returns>The child enumeration delegate.</returns>
    private static Func<string, bool, string[]> GetChildren()
    {
        var type = typeof(OpenFolderDialog).Assembly.GetType("Microsoft.Win32.GtkFolderRootEntries", throwOnError: true)!;
        return type.GetMethod(nameof(GetChildren), BindingFlags.NonPublic | BindingFlags.Static)!.CreateDelegate<Func<string, bool, string[]>>();
    }

    /// <summary>Raw Unix directory operations for the malformed name fixture.</summary>
    private static partial class NativeMethods
    {
        /// <summary>Creates a directory using raw bytes.</summary>
        /// <param name="path">The null-terminated path.</param>
        /// <param name="mode">The Unix permissions.</param>
        /// <returns>Zero on success.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libc", EntryPoint = "mkdir")]
        internal static partial int Mkdir([In] byte[] path, uint mode);

        /// <summary>Removes a directory using raw bytes.</summary>
        /// <param name="path">The null-terminated path.</param>
        /// <returns>Zero on success.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libc", EntryPoint = "rmdir")]
        internal static partial int Rmdir([In] byte[] path);
    }
}

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Runtime.CompilerServices;
using Microsoft.Win32;
using RPF.Platform;

namespace RPF.FolderLinkAot;

/// <summary>Checks the GTK snapshot adapter with Native AOT.</summary>
public sealed partial class GtkRootSnapshotAotTests
{
    /// <summary>A replaced directory is rejected and a retry reads the replacement.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RejectsReplacedDirectory()
    {
        await Assert.That(RuntimeFeature.IsDynamicCodeSupported).IsFalse();
        var root = Directory.CreateTempSubdirectory("rpf-gtk-snapshot-aot-");
        try
        {
            var current = Directory.CreateDirectory(Path.Combine(root.FullName, "current")).FullName;
            var replacement = Directory.CreateDirectory(Path.Combine(root.FullName, "replacement")).FullName;
            var retired = Path.Combine(root.FullName, "retired");
            _ = Directory.CreateDirectory(Path.Combine(current, "old"));
            _ = Directory.CreateDirectory(Path.Combine(replacement, "new"));
            var stream = NativeMethods.Open(current);
            await Assert.That(stream).IsNotEqualTo(0);
            try
            {
                var identity = UnixFolderSnapshotIdentity.Compare(stream, current);
                if (identity == UnixFolderSnapshotIdentity.Match.Unsupported)
                {
                    Skip.Test("The host does not provide directory identity comparisons.");
                    return;
                }

                await Assert.That(identity).IsEqualTo(UnixFolderSnapshotIdentity.Match.Current);
            }
            finally
            {
                _ = NativeMethods.Close(stream);
            }

            void Swap()
            {
                Directory.Move(current, retired);
                Directory.Move(replacement, current);
            }

            var success = GtkFolderRootEntries.TryGetChildrenWithLinksForTesting(current, true, out var children, out var links, Swap, null, null);
            await Assert.That(success).IsFalse();
            await Assert.That(children.Length).IsEqualTo(0);
            await Assert.That(links).IsFalse();
            await Assert.That(GtkFolderRootEntries.TryGetChildrenWithLinks(current, true, out children, out _)).IsTrue();
            await Assert.That(children.Length).IsEqualTo(1);
            await Assert.That(children[0]).IsEqualTo(Path.Combine(current, "new"));
            await Assert.That(GtkFolderRootEntries.TryGetChildrenWithLinks($"{retired}-missing", true, out _, out _)).IsFalse();
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    /// <summary>Native operations used to detect identity support.</summary>
    private static partial class NativeMethods
    {
        /// <summary>Opens a directory stream.</summary>
        /// <param name="path">The path to open.</param>
        /// <returns>The stream, or zero.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libc", EntryPoint = "opendir", StringMarshalling = StringMarshalling.Utf8)]
        internal static partial nint Open(string path);

        /// <summary>Closes a directory stream.</summary>
        /// <param name="stream">The stream to close.</param>
        /// <returns>Zero on success.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libc", EntryPoint = "closedir")]
        internal static partial int Close(nint stream);
    }
}

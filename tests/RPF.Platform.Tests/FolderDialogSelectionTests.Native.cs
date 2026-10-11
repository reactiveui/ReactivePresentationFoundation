// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Text;

namespace RPF.Platform.Tests;

/// <summary>Checks filesystem link handling for native folder-dialog results.</summary>
public sealed partial class FolderDialogSelectionTests
{
    /// <summary>An unrepresentable resolved target is rejected instead of silently changing its name.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task LinkToInvalidUtf8TargetIsRejected()
    {
        const uint DirectoryMode = 0x1c0;
        if (!OperatingSystem.IsLinux())
        {
            Skip.Test("Requires Linux raw-byte filenames.");
            return;
        }

        var root = Directory.CreateTempSubdirectory(DirectoryPrefix);
        var link = Path.Combine(root.FullName, "link");
        byte[] targetBytes = [.. Encoding.UTF8.GetBytes(Path.Combine(root.FullName, "target-")), 0xff, 0];
        byte[] linkBytes = [.. Encoding.UTF8.GetBytes(link), 0];
        try
        {
            await Assert.That(NativeMethods.MakeDirectory(targetBytes, DirectoryMode)).IsEqualTo(0);
            await Assert.That(NativeMethods.CreateLink(targetBytes, linkBytes)).IsEqualTo(0);
            await Assert.That(Directory.Exists(link)).IsTrue();
            await Assert.That(() => FolderDialogSelection.ResolveLinks([link], true)).Throws<IOException>();
        }
        finally
        {
            _ = NativeMethods.Unlink(linkBytes);
            _ = NativeMethods.RemoveDirectory(targetBytes);
            root.Delete(recursive: true);
        }
    }

    /// <summary>Raw Unix calls used to create and remove the byte-name fixture.</summary>
    private static partial class NativeMethods
    {
        /// <summary>Creates a directory with a raw path.</summary>
        /// <param name="path">The null-terminated path.</param>
        /// <param name="mode">The directory mode.</param>
        /// <returns>Zero on success.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libc", EntryPoint = "mkdir")]
        internal static partial int MakeDirectory([In] byte[] path, uint mode);

        /// <summary>Creates a symbolic link using raw paths.</summary>
        /// <param name="target">The null-terminated target.</param>
        /// <param name="link">The null-terminated link path.</param>
        /// <returns>Zero on success.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libc", EntryPoint = "symlink")]
        internal static partial int CreateLink([In] byte[] target, [In] byte[] link);

        /// <summary>Removes a raw symbolic-link path.</summary>
        /// <param name="path">The null-terminated path.</param>
        /// <returns>Zero on success.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libc", EntryPoint = "unlink")]
        internal static partial int Unlink([In] byte[] path);

        /// <summary>Removes a raw directory path.</summary>
        /// <param name="path">The null-terminated path.</param>
        /// <returns>Zero on success.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libc", EntryPoint = "rmdir")]
        internal static partial int RemoveDirectory([In] byte[] path);
    }
}

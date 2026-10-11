// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Text;

namespace RPF.Platform.Tests;

/// <summary>Checks that raw Unix names cannot alias another tree row.</summary>
public sealed partial class FolderDialogRootUtf8Tests
{
    /// <summary>The Darwin 64-bit-inode name offset follows Apple's dirent layout.</summary>
    private const int DarwinNameOffset = 21;

    /// <summary>Checks strict decoding at the Darwin directory-entry filename offset.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DecodesDarwinLayoutWithoutReplacingInvalidBytes()
    {
        const int NameBufferSize = 4;
        byte[] entry = new byte[DarwinNameOffset + NameBufferSize];
        entry[DarwinNameOffset] = 0xc3;
        entry[DarwinNameOffset + 1] = 0xa9;
        var pointer = Marshal.AllocHGlobal(entry.Length);
        try
        {
            Marshal.Copy(entry, 0, pointer, entry.Length);
            await Assert.That(UnixFolderDialogRootEntries.DecodeName(pointer, darwin: true)).IsEqualTo("é");
            entry[DarwinNameOffset] = 0xff;
            Marshal.Copy(entry, 0, pointer, entry.Length);
            await Assert.That(UnixFolderDialogRootEntries.DecodeName(pointer, darwin: true)).IsNull();
        }
        finally
        {
            Marshal.FreeHGlobal(pointer);
        }
    }

    /// <summary>Malformed raw names do not alias a valid replacement-character name.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task InvalidBytesDoNotAliasValidUnicodeFolder()
    {
        const uint OwnerDirectoryMode = 0x1c0;
        if (!OperatingSystem.IsLinux())
        {
            Skip.Test("Requires a Linux raw-byte filename fixture.");
            return;
        }

        var root = Directory.CreateTempSubdirectory("rpf-root-raw-");
        byte[] invalid = [.. Encoding.UTF8.GetBytes(Path.Combine(root.FullName, "name-")), 0xff, 0];
        byte[] invalidSecond = [.. Encoding.UTF8.GetBytes(Path.Combine(root.FullName, "name-")), 0xfe, 0];
        byte[] invalidHidden = [.. Encoding.UTF8.GetBytes(Path.Combine(root.FullName, ".name-")), 0xff, 0];
        try
        {
            var valid = Directory.CreateDirectory(Path.Combine(root.FullName, "name-\uFFFD")).FullName;
            var hidden = Directory.CreateDirectory(Path.Combine(root.FullName, ".name-\uFFFD")).FullName;
            var unicode = Directory.CreateDirectory(Path.Combine(root.FullName, "日本語")).FullName;
            await Assert.That(NativeMethods.Mkdir(invalid, OwnerDirectoryMode)).IsEqualTo(0);
            await Assert.That(NativeMethods.Mkdir(invalidSecond, OwnerDirectoryMode)).IsEqualTo(0);
            await Assert.That(NativeMethods.Mkdir(invalidHidden, OwnerDirectoryMode)).IsEqualTo(0);
            var success = FolderDialogRootEntries.Read(root.FullName, true, out var children, out _);
            await Assert.That(success).IsTrue();
            await Assert.That(children.SequenceEqual(new[] { hidden, valid, unicode })).IsTrue();
            success = FolderDialogRootEntries.Read(root.FullName, false, out children, out _);
            await Assert.That(success).IsTrue();
            await Assert.That(children.SequenceEqual(new[] { valid, unicode })).IsTrue();
        }
        finally
        {
            _ = NativeMethods.Rmdir(invalid);
            _ = NativeMethods.Rmdir(invalidSecond);
            _ = NativeMethods.Rmdir(invalidHidden);
            root.Delete(true);
        }
    }

    /// <summary>A directory that cannot be searched does not produce a false empty snapshot.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task InaccessibleChildrenFailTheSnapshot()
    {
        if (!OperatingSystem.IsLinux() || NativeMethods.GetEffectiveUserId() == 0)
        {
            Skip.Test("Requires an unprivileged Linux user.");
            return;
        }

        var root = Directory.CreateTempSubdirectory("rpf-root-permission-");
        var original = File.GetUnixFileMode(root.FullName);
        try
        {
            _ = Directory.CreateDirectory(Path.Combine(root.FullName, "child"));
            File.SetUnixFileMode(root.FullName, UnixFileMode.UserRead);
            var success = FolderDialogRootEntries.Read(root.FullName, true, out var children, out _);
            await Assert.That(success).IsFalse();
            await Assert.That(children.Length).IsEqualTo(0);
        }
        finally
        {
            File.SetUnixFileMode(root.FullName, original);
            root.Delete(true);
        }
    }

    /// <summary>A link with an inaccessible target does not silently disappear from a snapshot.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task InaccessibleLinkTargetFailsTheSnapshot()
    {
        if (!OperatingSystem.IsLinux() || NativeMethods.GetEffectiveUserId() == 0)
        {
            Skip.Test("Requires an unprivileged Linux user.");
            return;
        }

        var root = Directory.CreateTempSubdirectory("rpf-root-link-access-");
        var parent = Directory.CreateTempSubdirectory("rpf-root-link-parent-");
        var original = File.GetUnixFileMode(parent.FullName);
        try
        {
            var target = Directory.CreateDirectory(Path.Combine(parent.FullName, "target"));
            _ = Directory.CreateSymbolicLink(Path.Combine(root.FullName, "link"), target.FullName);
            File.SetUnixFileMode(parent.FullName, UnixFileMode.None);
            var success = FolderDialogRootEntries.Read(root.FullName, true, out var children, out _);
            await Assert.That(success).IsFalse();
            await Assert.That(children.Length).IsEqualTo(0);
        }
        finally
        {
            File.SetUnixFileMode(parent.FullName, original);
            root.Delete(true);
            parent.Delete(true);
        }
    }

    /// <summary>Raw filesystem calls used for the test fixture.</summary>
    private static partial class NativeMethods
    {
        /// <summary>Gets the effective Unix user ID.</summary>
        /// <returns>The effective user ID.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libc", EntryPoint = "geteuid")]
        internal static partial uint GetEffectiveUserId();

        /// <summary>Creates a directory using a null-terminated byte path.</summary>
        /// <param name="path">The path bytes.</param>
        /// <param name="mode">The Unix mode.</param>
        /// <returns>Zero on success.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libc", EntryPoint = "mkdir")]
        internal static partial int Mkdir([In] byte[] path, uint mode);

        /// <summary>Removes a directory using a null-terminated byte path.</summary>
        /// <param name="path">The path bytes.</param>
        /// <returns>Zero on success.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libc", EntryPoint = "rmdir")]
        internal static partial int Rmdir([In] byte[] path);
    }
}

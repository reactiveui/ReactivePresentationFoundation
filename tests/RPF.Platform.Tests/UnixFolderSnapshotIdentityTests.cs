// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;

namespace RPF.Platform.Tests;

/// <summary>Checks directory stream identity during snapshot enumeration.</summary>
public sealed partial class UnixFolderSnapshotIdentityTests
{
    /// <summary>A child name common to the old and replacement directories.</summary>
    private const string SharedName = "shared";

    /// <summary>Replacing a folder with another at the same path rejects the old stream's snapshot.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ReplacedDirectoryDoesNotPublishOldStream()
    {
        if (!OperatingSystem.IsLinux())
        {
            Skip.Test("Requires a Linux directory stream.");
            return;
        }

        var root = Directory.CreateTempSubdirectory("rpf-identity-replace-");
        try
        {
            var current = Directory.CreateDirectory(Path.Combine(root.FullName, "current")).FullName;
            var replacement = Directory.CreateDirectory(Path.Combine(root.FullName, "replacement")).FullName;
            var retired = Path.Combine(root.FullName, "retired");
            _ = Directory.CreateDirectory(Path.Combine(current, SharedName));
            _ = Directory.CreateDirectory(Path.Combine(replacement, SharedName));
            _ = Directory.CreateDirectory(Path.Combine(replacement, "new"));
            await EnsureIdentityAvailable(current);

            var success = UnixFolderDialogRootEntries.Read(current, true, out var children, out _, () =>
            {
                Directory.Move(current, retired);
                Directory.Move(replacement, current);
            });
            await Assert.That(success).IsFalse();
            await Assert.That(children.Length).IsEqualTo(0);
            await Assert.That(FolderDialogRootEntries.Read(current, true, out children, out _)).IsTrue();
            await Assert.That(children).IsEquivalentTo(new[] { Path.Combine(current, "new"), Path.Combine(current, SharedName) });
        }
        finally
        {
            root.Delete(true);
        }
    }

    /// <summary>Retargeting a directory link rejects a snapshot from its old target.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RetargetedLinkDoesNotPublishOldStream()
    {
        if (!OperatingSystem.IsLinux())
        {
            Skip.Test("Requires Linux directory links.");
            return;
        }

        var root = Directory.CreateTempSubdirectory("rpf-identity-link-");
        try
        {
            var first = Directory.CreateDirectory(Path.Combine(root.FullName, "first")).FullName;
            var second = Directory.CreateDirectory(Path.Combine(root.FullName, "second")).FullName;
            _ = Directory.CreateDirectory(Path.Combine(first, "old"));
            _ = Directory.CreateDirectory(Path.Combine(second, "new"));
            var link = Path.Combine(root.FullName, "link");
            _ = Directory.CreateSymbolicLink(link, first);
            await EnsureIdentityAvailable(link);
            var success = UnixFolderDialogRootEntries.Read(link, true, out var children, out _, () =>
            {
                Directory.Delete(link);
                _ = Directory.CreateSymbolicLink(link, second);
            });
            await Assert.That(success).IsFalse();
            await Assert.That(children.Length).IsEqualTo(0);
            await Assert.That(FolderDialogRootEntries.Read(link, true, out children, out _)).IsTrue();
            await Assert.That(children).IsEquivalentTo(new[] { Path.Combine(link, "new") });
        }
        finally
        {
            root.Delete(true);
        }
    }

    /// <summary>A removed path differs from a path that was absent before opening.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RemovedOpenDirectoryDoesNotPublishItsSnapshot()
    {
        if (!OperatingSystem.IsLinux())
        {
            Skip.Test("Requires a Linux directory stream.");
            return;
        }

        var root = Directory.CreateTempSubdirectory("rpf-identity-remove-");
        try
        {
            var current = Directory.CreateDirectory(Path.Combine(root.FullName, "current")).FullName;
            var retired = Path.Combine(root.FullName, "retired");
            await EnsureIdentityAvailable(current);
            var success = UnixFolderDialogRootEntries.Read(current, true, out var children, out _, () => Directory.Move(current, retired));
            await Assert.That(success).IsFalse();
            await Assert.That(children.Length).IsEqualTo(0);
            await Assert.That(FolderDialogRootEntries.Read(current, true, out children, out _)).IsTrue();
            await Assert.That(children.Length).IsEqualTo(0);
        }
        finally
        {
            root.Delete(true);
        }
    }

    /// <summary>Checks that the host provides comparable directory identities.</summary>
    /// <param name="path">The existing directory path.</param>
    /// <returns>The assertion task.</returns>
    private static async Task EnsureIdentityAvailable(string path)
    {
        var stream = NativeMethods.Open(path);
        await Assert.That(stream).IsNotEqualTo(0);
        try
        {
            var match = UnixFolderSnapshotIdentity.Compare(stream, path);
            if (match == UnixFolderSnapshotIdentity.Match.Unsupported)
            {
                Skip.Test("The host does not provide directory identity comparisons.");
            }

            await Assert.That(match).IsEqualTo(UnixFolderSnapshotIdentity.Match.Current);
        }
        finally
        {
            _ = NativeMethods.Close(stream);
        }
    }

    /// <summary>Native directory operations used to check test prerequisites.</summary>
    private static partial class NativeMethods
    {
        /// <summary>Opens a directory stream.</summary>
        /// <param name="path">The UTF-8 path.</param>
        /// <returns>The stream or zero.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libc", EntryPoint = "opendir", StringMarshalling = StringMarshalling.Utf8)]
        internal static partial nint Open(string path);

        /// <summary>Closes a directory stream.</summary>
        /// <param name="stream">The stream.</param>
        /// <returns>Zero on success.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libc", EntryPoint = "closedir")]
        internal static partial int Close(nint stream);
    }
}

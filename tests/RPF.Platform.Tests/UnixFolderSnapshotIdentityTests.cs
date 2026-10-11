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

    /// <summary>The name used for a folder in the original tree.</summary>
    private const string OldName = "old";

    /// <summary>The name used for a folder in the replacement tree.</summary>
    private const string NewName = "new";

    /// <summary>The name used for a link target.</summary>
    private const string TargetName = "target";

    /// <summary>The name used for a symbolic link.</summary>
    private const string LinkName = "link";

    /// <summary>The current folder name.</summary>
    private const string CurrentName = "current";

    /// <summary>The replacement folder name.</summary>
    private const string ReplacementName = "replacement";

    /// <summary>The retired folder name.</summary>
    private const string RetiredName = "retired";

    /// <summary>Replacing a link during resolution rejects both successful and dangling results.</summary>
    /// <param name="dangling">Whether the original target is absent.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ReplacedEntryLinkRejectsSnapshot(bool dangling)
    {
        if (!OperatingSystem.IsLinux())
        {
            Skip.Test("Requires Linux descriptor-relative symbolic links.");
            return;
        }

        var root = Directory.CreateTempSubdirectory("rpf-entry-link-");
        try
        {
            var current = Directory.CreateDirectory(Path.Combine(root.FullName, CurrentName)).FullName;
            var target = Path.Combine(root.FullName, TargetName);
            if (!dangling)
            {
                _ = Directory.CreateDirectory(target);
            }

            var link = Path.Combine(current, LinkName);
            var replacement = Path.Combine(root.FullName, ReplacementName);
            var retired = Path.Combine(root.FullName, RetiredName);
            _ = Directory.CreateSymbolicLink(link, target);
            _ = File.CreateSymbolicLink(replacement, Path.Combine(root.FullName, "absent"));
            await EnsureIdentityAvailable(current);
            var success = UnixFolderDialogRootEntries.Read(current, true, out var children, out var hasLinks, afterLinkFollow: name =>
            {
                if (name != LinkName)
                {
                    return;
                }

                if (dangling)
                {
                    File.Move(link, retired);
                }
                else
                {
                    Directory.Move(link, retired);
                }

                File.Move(replacement, link);
            });
            await Assert.That(success).IsFalse();
            await Assert.That(children.Length).IsEqualTo(0);
            await Assert.That(hasLinks).IsFalse();
        }
        finally
        {
            root.Delete(true);
        }
    }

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
            var current = Directory.CreateDirectory(Path.Combine(root.FullName, CurrentName)).FullName;
            var replacement = Directory.CreateDirectory(Path.Combine(root.FullName, ReplacementName)).FullName;
            var retired = Path.Combine(root.FullName, RetiredName);
            _ = Directory.CreateDirectory(Path.Combine(current, SharedName));
            _ = Directory.CreateDirectory(Path.Combine(replacement, SharedName));
            _ = Directory.CreateDirectory(Path.Combine(replacement, NewName));
            await EnsureIdentityAvailable(current);

            var success = UnixFolderDialogRootEntries.Read(current, true, out var children, out _, () =>
            {
                Directory.Move(current, retired);
                Directory.Move(replacement, current);
            });
            await Assert.That(success).IsFalse();
            await Assert.That(children.Length).IsEqualTo(0);
            await Assert.That(FolderDialogRootEntries.Read(current, true, out children, out _)).IsTrue();
            await Assert.That(children).IsEquivalentTo(new[] { Path.Combine(current, NewName), Path.Combine(current, SharedName) });
        }
        finally
        {
            root.Delete(true);
        }
    }

    /// <summary>A temporarily replaced path cannot change how entries of the open stream are classified.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task TemporarilyReplacedPathKeepsOpenDirectoryClassification()
    {
        if (!OperatingSystem.IsLinux())
        {
            Skip.Test("Requires Linux descriptor-relative metadata operations.");
            return;
        }

        var root = Directory.CreateTempSubdirectory("rpf-identity-aba-");
        try
        {
            var current = Directory.CreateDirectory(Path.Combine(root.FullName, CurrentName)).FullName;
            var replacement = Directory.CreateDirectory(Path.Combine(root.FullName, ReplacementName)).FullName;
            var retired = Path.Combine(root.FullName, RetiredName);
            _ = Directory.CreateDirectory(Path.Combine(current, OldName));
            _ = Directory.CreateDirectory(Path.Combine(current, TargetName));
            await File.WriteAllTextAsync(Path.Combine(replacement, TargetName), string.Empty);
            _ = Directory.CreateDirectory(Path.Combine(replacement, NewName));
            await EnsureIdentityAvailable(current);
            var success = UnixFolderDialogRootEntries.Read(
                current,
                true,
                out var children,
                out _,
                () =>
                {
                    Directory.Move(current, retired);
                    Directory.Move(replacement, current);
                },
                () =>
                {
                    Directory.Move(current, replacement);
                    Directory.Move(retired, current);
                });
            await Assert.That(success).IsTrue();
            await Assert.That(children).IsEquivalentTo(new[] { Path.Combine(current, OldName), Path.Combine(current, TargetName) });
        }
        finally
        {
            root.Delete(true);
        }
    }

    /// <summary>A moved directory's upward-relative link is not classified against its temporary parent.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task MovedDirectoryWithUpwardLinkRejectsSnapshot()
    {
        if (!OperatingSystem.IsLinux())
        {
            Skip.Test("Requires Linux descriptor-relative symbolic links.");
            return;
        }

        var root = Directory.CreateTempSubdirectory("rpf-identity-link-aba-");
        try
        {
            var firstParent = Directory.CreateDirectory(Path.Combine(root.FullName, "first")).FullName;
            var secondParent = Directory.CreateDirectory(Path.Combine(root.FullName, "second")).FullName;
            var current = Directory.CreateDirectory(Path.Combine(firstParent, CurrentName)).FullName;
            var replacement = Directory.CreateDirectory(Path.Combine(secondParent, ReplacementName)).FullName;
            var retired = Path.Combine(secondParent, RetiredName);
            _ = Directory.CreateDirectory(Path.Combine(firstParent, TargetName));
            await File.WriteAllTextAsync(Path.Combine(secondParent, TargetName), string.Empty);
            _ = Directory.CreateSymbolicLink(Path.Combine(current, LinkName), Path.Combine("..", TargetName));
            await EnsureIdentityAvailable(current);
            var success = UnixFolderDialogRootEntries.Read(
                current,
                true,
                out var children,
                out _,
                () =>
                {
                    Directory.Move(current, retired);
                    Directory.Move(replacement, current);
                },
                () =>
                {
                    Directory.Move(current, replacement);
                    Directory.Move(retired, current);
                });
            await Assert.That(success).IsFalse();
            await Assert.That(children.Length).IsEqualTo(0);
        }
        finally
        {
            root.Delete(true);
        }
    }

    /// <summary>An available initial identity must also be available and current at publication.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task FinalIdentityCannotWeakenAnAvailableCheck()
    {
        const UnixFolderSnapshotIdentity.Match current = UnixFolderSnapshotIdentity.Match.Current;
        const UnixFolderSnapshotIdentity.Match unsupported = UnixFolderSnapshotIdentity.Match.Unsupported;
        const UnixFolderSnapshotIdentity.Match changed = UnixFolderSnapshotIdentity.Match.Changed;
        await Assert.That(UnixFolderDialogRootEntries.AcceptFinalIdentity(current, current)).IsTrue();
        await Assert.That(UnixFolderDialogRootEntries.AcceptFinalIdentity(current, unsupported)).IsFalse();
        await Assert.That(UnixFolderDialogRootEntries.AcceptFinalIdentity(current, changed)).IsFalse();
        await Assert.That(UnixFolderDialogRootEntries.AcceptFinalIdentity(unsupported, unsupported)).IsTrue();
        await Assert.That(UnixFolderDialogRootEntries.AcceptFinalIdentity(unsupported, current)).IsTrue();
        await Assert.That(UnixFolderDialogRootEntries.AcceptFinalIdentity(changed, current)).IsFalse();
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
            _ = Directory.CreateDirectory(Path.Combine(first, OldName));
            _ = Directory.CreateDirectory(Path.Combine(second, NewName));
            var link = Path.Combine(root.FullName, LinkName);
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
            await Assert.That(children).IsEquivalentTo(new[] { Path.Combine(link, NewName) });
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
            var current = Directory.CreateDirectory(Path.Combine(root.FullName, CurrentName)).FullName;
            var retired = Path.Combine(root.FullName, RetiredName);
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

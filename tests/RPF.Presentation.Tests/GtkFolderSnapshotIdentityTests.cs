// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Win32;

namespace RPF.Presentation.Tests;

/// <summary>Checks GTK snapshots when directory identities change during enumeration.</summary>
public sealed partial class GtkFolderSnapshotIdentityTests
{
    /// <summary>The current directory name.</summary>
    private const string CurrentName = "current";

    /// <summary>The replacement directory name.</summary>
    private const string ReplacementName = "replacement";

    /// <summary>The retired directory name.</summary>
    private const string RetiredName = "retired";

    /// <summary>A name shared by two directories.</summary>
    private const string SharedName = "shared";

    /// <summary>The target entry name.</summary>
    private const string TargetName = "target";

    /// <summary>The missing entry name.</summary>
    private const string MissingName = "missing";

    /// <summary>Reads a snapshot with callbacks at native enumeration boundaries.</summary>
    /// <param name="folder">The directory to enumerate.</param>
    /// <param name="showHidden">Whether hidden names are included.</param>
    /// <param name="children">The resulting child paths.</param>
    /// <param name="hasLinks">Whether a visible symbolic link was found.</param>
    /// <param name="afterOpen">Called after opening the directory stream.</param>
    /// <param name="afterRead">Called after reading the stream.</param>
    /// <param name="afterLinkFollow">Called after resolving a symbolic link.</param>
    /// <returns>Whether a consistent snapshot was obtained.</returns>
    private delegate bool SnapshotReader(string folder, bool showHidden, out string[] children, out bool hasLinks, Action? afterOpen, Action? afterRead, Action<string>? afterLinkFollow);

    /// <summary>Reads a snapshot using the path-based fallback.</summary>
    /// <param name="folder">The directory to enumerate.</param>
    /// <param name="showHidden">Whether hidden names are included.</param>
    /// <param name="children">The resulting child paths.</param>
    /// <param name="hasLinks">Whether a visible symbolic link was found.</param>
    /// <returns>Whether enumeration succeeded.</returns>
    private delegate bool FallbackReader(string folder, bool showHidden, out string[] children, out bool hasLinks);

    /// <summary>The unsupported-identity fallback preserves visible links and missing-directory behavior.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task UnsupportedIdentityUsesPathBasedClassification()
    {
        const uint UserOnlyDirectoryMode = 0x1c0;
        if (!OperatingSystem.IsLinux())
        {
            Skip.Test("Requires Linux symbolic links.");
            return;
        }

        var root = Directory.CreateTempSubdirectory("rpf-gtk-identity-fallback-");
        byte[] invalid = [.. Encoding.UTF8.GetBytes(Path.Combine(root.FullName, "invalid-")), 0xff, 0];
        try
        {
            var child = Directory.CreateDirectory(Path.Combine(root.FullName, "child")).FullName;
            var hidden = Directory.CreateDirectory(Path.Combine(root.FullName, ".hidden")).FullName;
            var link = Path.Combine(root.FullName, "link");
            _ = Directory.CreateSymbolicLink(link, child);
            _ = File.CreateSymbolicLink(Path.Combine(root.FullName, "dangling"), Path.Combine(root.FullName, MissingName));
            _ = File.CreateSymbolicLink(Path.Combine(root.FullName, "cycle"), "cycle");
            await Assert.That(NativeMethods.Mkdir(invalid, UserOnlyDirectoryMode)).IsEqualTo(0);
            var type = typeof(OpenFolderDialog).Assembly.GetType("Microsoft.Win32.GtkFolderRootEntries", throwOnError: true)!;
            var read = type.GetMethod("TryGetChildrenWithLinksFallbackForTesting", BindingFlags.NonPublic | BindingFlags.Static)!.CreateDelegate<FallbackReader>();
            await Assert.That(read(root.FullName, false, out var children, out var links)).IsTrue();
            await Assert.That(children).IsEquivalentTo(new[] { child, link });
            await Assert.That(links).IsTrue();
            await Assert.That(read(root.FullName, true, out children, out links)).IsTrue();
            await Assert.That(children).IsEquivalentTo(new[] { child, hidden, link });
            await Assert.That(links).IsTrue();
            await Assert.That(read(Path.Combine(root.FullName, MissingName), true, out children, out links)).IsFalse();
            await Assert.That(children.Length).IsEqualTo(0);
            await Assert.That(links).IsFalse();
        }
        finally
        {
            _ = NativeMethods.Rmdir(invalid);
            root.Delete(recursive: true);
        }
    }

    /// <summary>A replaced directory is rejected, and a subsequent read sees the replacement.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ReplacedDirectoryIsRejectedAndRetryReadsReplacement()
    {
        if (!OperatingSystem.IsLinux())
        {
            Skip.Test("Requires Linux directory stream identity checks.");
            return;
        }

        var root = Directory.CreateTempSubdirectory("rpf-gtk-identity-swap-");
        try
        {
            var current = Directory.CreateDirectory(Path.Combine(root.FullName, CurrentName)).FullName;
            var replacement = Directory.CreateDirectory(Path.Combine(root.FullName, ReplacementName)).FullName;
            var retired = Path.Combine(root.FullName, RetiredName);
            _ = Directory.CreateDirectory(Path.Combine(current, "old"));
            _ = Directory.CreateDirectory(Path.Combine(replacement, "new"));
            await EnsureIdentityAvailable(current);
            var read = GetSnapshotReader();
            var swapped = false;
            void Swap()
            {
                swapped = true;
                Directory.Move(current, retired);
                Directory.Move(replacement, current);
            }

            var success = read(current, true, out var children, out var hasLinks, Swap, null, null);
            await Assert.That(swapped).IsTrue();
            await Assert.That(success).IsFalse();
            await Assert.That(children.Length).IsEqualTo(0);
            await Assert.That(hasLinks).IsFalse();

            var retry = read(current, true, out children, out hasLinks, null, null, null);
            await Assert.That(retry).IsTrue();
            await Assert.That(children).IsEquivalentTo(new[] { Path.Combine(current, "new") });
            await Assert.That(hasLinks).IsFalse();
        }
        finally
        {
            root.Delete(true);
        }
    }

    /// <summary>A temporary path replacement cannot change classification of the open directory's entries.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task TemporarilyReplacedDirectoryUsesOpenStreamForClassification()
    {
        if (!OperatingSystem.IsLinux())
        {
            Skip.Test("Requires Linux descriptor-relative metadata operations.");
            return;
        }

        var root = Directory.CreateTempSubdirectory("rpf-gtk-identity-aba-");
        try
        {
            var current = Directory.CreateDirectory(Path.Combine(root.FullName, CurrentName)).FullName;
            var replacement = Directory.CreateDirectory(Path.Combine(root.FullName, ReplacementName)).FullName;
            var retired = Path.Combine(root.FullName, RetiredName);
            _ = Directory.CreateDirectory(Path.Combine(current, "old"));
            _ = Directory.CreateDirectory(Path.Combine(current, SharedName));
            await File.WriteAllTextAsync(Path.Combine(replacement, SharedName), string.Empty);
            _ = Directory.CreateDirectory(Path.Combine(replacement, "new"));
            await EnsureIdentityAvailable(current);
            var restored = false;
            void Swap()
            {
                Directory.Move(current, retired);
                Directory.Move(replacement, current);
            }

            void Restore()
            {
                Directory.Move(current, replacement);
                Directory.Move(retired, current);
                restored = true;
            }

            var success = GetSnapshotReader()(current, true, out var children, out var hasLinks, Swap, Restore, null);
            await Assert.That(restored).IsTrue();
            await Assert.That(success).IsTrue();
            await Assert.That(children).IsEquivalentTo(new[] { Path.Combine(current, "old"), Path.Combine(current, SharedName) });
            await Assert.That(hasLinks).IsFalse();
        }
        finally
        {
            root.Delete(true);
        }
    }

    /// <summary>Moving a directory while an upward-relative link is followed rejects the snapshot.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task MovedDirectoryWithUpwardLinkIsRejected()
    {
        if (!OperatingSystem.IsLinux())
        {
            Skip.Test("Requires Linux descriptor-relative symbolic links.");
            return;
        }

        var root = Directory.CreateTempSubdirectory("rpf-gtk-identity-link-aba-");
        try
        {
            var first = Directory.CreateDirectory(Path.Combine(root.FullName, "first")).FullName;
            var second = Directory.CreateDirectory(Path.Combine(root.FullName, "second")).FullName;
            var current = Directory.CreateDirectory(Path.Combine(first, CurrentName)).FullName;
            var replacement = Directory.CreateDirectory(Path.Combine(second, ReplacementName)).FullName;
            var retired = Path.Combine(second, RetiredName);
            _ = Directory.CreateDirectory(Path.Combine(first, TargetName));
            await File.WriteAllTextAsync(Path.Combine(second, TargetName), string.Empty);
            _ = Directory.CreateSymbolicLink(Path.Combine(current, "link"), Path.Combine("..", TargetName));
            await EnsureIdentityAvailable(current);
            void Swap()
            {
                Directory.Move(current, retired);
                Directory.Move(replacement, current);
            }

            void Restore()
            {
                Directory.Move(current, replacement);
                Directory.Move(retired, current);
            }

            var success = GetSnapshotReader()(current, true, out var children, out var hasLinks, Swap, Restore, null);
            await Assert.That(success).IsFalse();
            await Assert.That(children.Length).IsEqualTo(0);
            await Assert.That(hasLinks).IsFalse();
        }
        finally
        {
            root.Delete(true);
        }
    }

    /// <summary>Replacing a link after it is followed invalidates successful and dangling resolutions.</summary>
    /// <param name="dangling">Whether the original target is missing.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ReplacedEntryLinkIsRejected(bool dangling)
    {
        if (!OperatingSystem.IsLinux())
        {
            Skip.Test("Requires Linux descriptor-relative symbolic links.");
            return;
        }

        var root = Directory.CreateTempSubdirectory("rpf-gtk-identity-entry-");
        try
        {
            var current = Directory.CreateDirectory(Path.Combine(root.FullName, CurrentName)).FullName;
            var target = Path.Combine(root.FullName, TargetName);
            if (!dangling)
            {
                _ = Directory.CreateDirectory(target);
            }

            var link = Path.Combine(current, "link");
            var replacement = Path.Combine(root.FullName, ReplacementName);
            var retired = Path.Combine(root.FullName, RetiredName);
            _ = Directory.CreateSymbolicLink(link, target);
            _ = File.CreateSymbolicLink(replacement, Path.Combine(root.FullName, MissingName));
            await EnsureIdentityAvailable(current);
            var followed = false;
            var success = GetSnapshotReader()(current, true, out var children, out var hasLinks, null, null, name =>
            {
                if (name != "link")
                {
                    return;
                }

                followed = true;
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
            await Assert.That(followed).IsTrue();
            await Assert.That(success).IsFalse();
            await Assert.That(children.Length).IsEqualTo(0);
            await Assert.That(hasLinks).IsFalse();
        }
        finally
        {
            root.Delete(true);
        }
    }

    /// <summary>Gets the test seam without adding public API.</summary>
    /// <returns>The snapshot delegate.</returns>
    private static SnapshotReader GetSnapshotReader()
    {
        var type = typeof(OpenFolderDialog).Assembly.GetType("Microsoft.Win32.GtkFolderRootEntries", throwOnError: true)!;
        return type.GetMethod("TryGetChildrenWithLinksForTesting", BindingFlags.NonPublic | BindingFlags.Static)!.CreateDelegate<SnapshotReader>();
    }

    /// <summary>Checks that this host provides comparable directory identities.</summary>
    /// <param name="path">The existing directory path.</param>
    /// <returns>The assertion task.</returns>
    private static async Task EnsureIdentityAvailable(string path)
    {
        var stream = NativeMethods.Open(path);
        await Assert.That(stream).IsNotEqualTo(0);
        try
        {
            var type = typeof(OpenFolderDialog).Assembly.GetType("RPF.Platform.UnixFolderSnapshotIdentity", throwOnError: true)!;
            var compare = type.GetMethod("Compare", BindingFlags.NonPublic | BindingFlags.Static)!;
            var match = compare.Invoke(null, [stream, path])!.ToString();
            if (match == "Unsupported")
            {
                Skip.Test("The host does not provide directory identity comparisons.");
            }

            await Assert.That(match).IsEqualTo("Current");
        }
        finally
        {
            _ = NativeMethods.Close(stream);
        }
    }

    /// <summary>Native directory operations for checking the test prerequisites.</summary>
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

        /// <summary>Creates a directory using raw filename bytes.</summary>
        /// <param name="path">The null-terminated path.</param>
        /// <param name="mode">The Unix permissions.</param>
        /// <returns>Zero on success.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libc", EntryPoint = "mkdir")]
        internal static partial int Mkdir([In] byte[] path, uint mode);

        /// <summary>Removes a directory using raw filename bytes.</summary>
        /// <param name="path">The null-terminated path.</param>
        /// <returns>Zero on success.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libc", EntryPoint = "rmdir")]
        internal static partial int Rmdir([In] byte[] path);
    }
}

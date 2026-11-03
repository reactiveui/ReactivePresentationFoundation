// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Runtime.InteropServices;

namespace RPF.Presentation.Tests;

/// <summary>Exercises real GTK chooser windows on an isolated Linux display.</summary>
public sealed partial class FileDialogNativeTests
{
    /// <summary>Native tests require a fresh temporary directory for GTK's default recent manager.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RecentHistoryIsolationRequiresFreshTemporaryDirectory()
    {
        var directory = Directory.CreateTempSubdirectory("rpf-dialog-test-");
        try
        {
            await Assert.That(IsIsolatedRecentDirectory(null, Path.GetTempPath())).IsFalse();
            await Assert.That(IsIsolatedRecentDirectory(Path.GetTempPath(), Path.GetTempPath())).IsFalse();
            await Assert.That(IsIsolatedRecentDirectory(directory.FullName, Path.GetTempPath())).IsTrue();
            await Assert.That(IsIsolatedRecentDirectory(Path.Combine(directory.FullName, "..", directory.Name), Path.GetTempPath())).IsFalse();
            if (OperatingSystem.IsLinux())
            {
                await VerifySymlinkParentIsRejected(directory);
            }

            await File.WriteAllTextAsync(Path.Combine(directory.FullName, "existing"), "preserve");
            await Assert.That(IsIsolatedRecentDirectory(directory.FullName, Path.GetTempPath())).IsFalse();
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }

    /// <summary>Checks that GTK will use a new, empty, non-link directory under the temporary root.</summary>
    /// <param name="dataDirectory">The proposed XDG data directory.</param>
    /// <param name="temporaryDirectory">The process temporary directory.</param>
    /// <returns>Whether the data directory is suitable for native dialog tests.</returns>
    private static bool IsIsolatedRecentDirectory(string? dataDirectory, string temporaryDirectory)
    {
        if (string.IsNullOrWhiteSpace(dataDirectory))
        {
            return false;
        }

        try
        {
            if (!IsCanonicalRecentPath(dataDirectory, temporaryDirectory))
            {
                return false;
            }

            var directory = new DirectoryInfo(dataDirectory);
            if (!directory.Exists || directory.LinkTarget is not null)
            {
                return false;
            }

            using var entries = directory.EnumerateFileSystemInfos().GetEnumerator();
            return !entries.MoveNext();
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            return false;
        }
    }

    /// <summary>Checks the exact spelling and parent of the proposed data path.</summary>
    /// <param name="dataDirectory">The proposed XDG data directory.</param>
    /// <param name="temporaryDirectory">The process temporary directory.</param>
    /// <returns>Whether the path is a canonical direct child of the temporary root.</returns>
    private static bool IsCanonicalRecentPath(string dataDirectory, string temporaryDirectory)
    {
        var path = Path.TrimEndingDirectorySeparator(Path.GetFullPath(dataDirectory));
        var temporaryRoot = Path.TrimEndingDirectorySeparator(Path.GetFullPath(temporaryDirectory));
        return Path.IsPathFullyQualified(dataDirectory)
            && string.Equals(Path.TrimEndingDirectorySeparator(dataDirectory), path, StringComparison.Ordinal)
            && string.Equals(Path.GetDirectoryName(path), temporaryRoot, StringComparison.Ordinal)
            && Path.GetFileName(path).StartsWith("rpf-dialog-test-", StringComparison.Ordinal);
    }

    /// <summary>Rejects a path whose symbolic-link parent changes the meaning of a following parent segment.</summary>
    /// <param name="directory">The empty candidate data directory.</param>
    /// <returns>The assertion task.</returns>
    private static async Task VerifySymlinkParentIsRejected(DirectoryInfo directory)
    {
        var target = Directory.CreateTempSubdirectory("rpf-dialog-target-");
        var nested = Directory.CreateDirectory(Path.Combine(target.FullName, "nested"));
        var alias = Path.Combine(Path.GetTempPath(), $"rpf-dialog-alias-{Guid.NewGuid():N}");
        var created = false;
        try
        {
            _ = Directory.CreateSymbolicLink(alias, nested.FullName);
            created = true;
            var candidate = Path.Combine(alias, "..", directory.Name);
            await Assert.That(IsIsolatedRecentDirectory(candidate, Path.GetTempPath())).IsFalse();
        }
        finally
        {
            if (created)
            {
                Directory.Delete(alias);
            }

            target.Delete(recursive: true);
        }
    }

    /// <summary>Confirms GLib has not cached a different user-data directory.</summary>
    /// <param name="dataDirectory">The validated XDG data directory.</param>
    /// <returns>Whether GLib uses that same directory.</returns>
    private static bool GlibUsesRecentDirectory(string dataDirectory)
    {
        var native = NativeMethods.GlibUserDataDirectory();
        var actual = Marshal.PtrToStringUTF8(native);
        return actual is not null && string.Equals(Path.TrimEndingDirectorySeparator(actual), Path.TrimEndingDirectorySeparator(dataDirectory), StringComparison.Ordinal);
    }

    /// <summary>Declares GLib APIs used by native dialog test isolation.</summary>
    private static partial class NativeMethods
    {
        /// <summary>Gets GLib's cached user-data directory.</summary>
        /// <returns>The borrowed filename.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libglib-2.0.so.0", EntryPoint = "g_get_user_data_dir")]
        internal static partial nint GlibUserDataDirectory();
    }
}

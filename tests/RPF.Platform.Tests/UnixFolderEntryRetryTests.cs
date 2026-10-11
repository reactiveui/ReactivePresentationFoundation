// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;

namespace RPF.Platform.Tests;

/// <summary>Checks real descriptor-relative folder entry classification.</summary>
public sealed partial class UnixFolderEntryRetryTests
{
    /// <summary>An ordinary child directory is classified relative to its open parent.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public Task ClassifiesDirectory() => ClassifyChild(link: false);

    /// <summary>A directory link is followed and identified as a link.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public Task ClassifiesDirectoryLink() => ClassifyChild(link: true);

    /// <summary>Finder metadata retries interrupted calls and preserves the successful flags.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task InterruptedFinderReadRetries()
    {
        const int interrupted = 4;
        const int expectedCalls = 2;
        const ushort expectedFlags = 0x4000;
        var calls = 0;
        var result = UnixFolderSnapshotIdentity.RetryFinderRead(Read, null, out var flags, out var error);
        await Assert.That(result).IsTrue();
        await Assert.That(flags).IsEqualTo(expectedFlags);
        await Assert.That(error).IsEqualTo(0);
        await Assert.That(calls).IsEqualTo(expectedCalls);

        bool Read(out ushort value, out int nativeError)
        {
            calls++;
            value = calls == 1 ? (ushort)0 : expectedFlags;
            nativeError = calls == 1 ? interrupted : 0;
            return calls != 1;
        }
    }

    /// <summary>Cancellation stops a Finder metadata retry before another native call.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CancelledFinderRetryStops()
    {
        const int interrupted = 4;
        var calls = 0;
        await Assert.That(() => UnixFolderSnapshotIdentity.RetryFinderRead(Read, static () => true, out _, out _)).Throws<OperationCanceledException>();
        await Assert.That(calls).IsEqualTo(1);

        bool Read(out ushort value, out int nativeError)
        {
            calls++;
            value = 0;
            nativeError = interrupted;
            return false;
        }
    }

    /// <summary>Creates and classifies one directory or link.</summary>
    /// <param name="link">Whether to classify a link to the directory.</param>
    /// <returns>The assertion task.</returns>
    private static async Task ClassifyChild(bool link)
    {
        if (!OperatingSystem.IsLinux())
        {
            Skip.Test("Requires Linux descriptor-relative metadata operations.");
            return;
        }

        var root = Directory.CreateTempSubdirectory("rpf-entry-retry-");
        try
        {
            var target = Directory.CreateDirectory(Path.Combine(root.FullName, "target"));
            var name = link ? "child-link" : "target";
            if (link)
            {
                _ = Directory.CreateSymbolicLink(Path.Combine(root.FullName, name), target.FullName);
            }

            var directory = NativeMethods.Open(root.FullName);
            await Assert.That(directory).IsNotEqualTo(0);
            try
            {
                var descriptor = UnixFolderSnapshotIdentity.GetDescriptor(directory);
                var success = UnixFolderSnapshotIdentity.TryClassifyCancellable(
                    descriptor,
                    directory,
                    root.FullName,
                    name,
                    out var isDirectory,
                    out var isLink,
                    (true, null, null));
                await Assert.That(success).IsTrue();
                await Assert.That(isDirectory).IsTrue();
                await Assert.That(isLink).IsEqualTo(link);
            }
            finally
            {
                _ = NativeMethods.Close(directory);
            }
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    /// <summary>Opens and closes the borrowed parent directory stream.</summary>
    private static partial class NativeMethods
    {
        /// <summary>Opens a directory stream.</summary>
        /// <param name="path">The parent path.</param>
        /// <returns>The stream, or zero.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libc", EntryPoint = "opendir", StringMarshalling = StringMarshalling.Utf8)]
        internal static partial nint Open(string path);

        /// <summary>Closes a directory stream.</summary>
        /// <param name="directory">The owned stream.</param>
        /// <returns>Zero on success.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libc", EntryPoint = "closedir")]
        internal static partial int Close(nint directory);
    }
}

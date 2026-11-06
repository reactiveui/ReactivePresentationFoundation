// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;

namespace RPF.Platform.Tests;

/// <summary>Checks cancellation during directory snapshot setup.</summary>
public sealed partial class UnixFolderSetupCancellationTests
{
    /// <summary>The cancellation check between metadata calls.</summary>
    private const int MetadataCancellationCheck = 2;

    /// <summary>Cancellation during initial identity comparison or after open stops later work and closes the stream.</summary>
    /// <param name="cancelInCompare">Whether cancellation occurs during comparison rather than after opening.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task CancelledSetupClosesStreamAndSkipsLaterHooks(bool cancelInCompare)
    {
        if (!OperatingSystem.IsLinux() || !Directory.Exists("/proc/self/fd"))
        {
            Skip.Test("Requires Linux directory descriptors and procfs.");
            return;
        }

        var root = Directory.CreateTempSubdirectory("rpf-setup-cancel-");
        try
        {
            var cancelled = false;
            var descriptor = -1;
            var comparisons = 0;
            var opened = 0;
            var later = 0;
            await Assert.That(() => UnixFolderDialogRootEntries.ReadCore(
                root.FullName,
                false,
                out _,
                out _,
                (false,
                    () =>
                    {
                        opened++;
                        cancelled = true;
                    },
                    () => later++,
                    _ => later++,
                    (stream, _) =>
                    {
                        comparisons++;
                        descriptor = UnixFolderSnapshotIdentity.GetDescriptor(stream);
                        cancelled = cancelInCompare;
                        return UnixFolderSnapshotIdentity.Match.Current;
                    },
                    () => cancelled,
                    () => later++))).Throws<OperationCanceledException>();
            await Assert.That(comparisons).IsEqualTo(1);
            await Assert.That(opened).IsEqualTo(cancelInCompare ? 0 : 1);
            await Assert.That(later).IsEqualTo(0);
            await Assert.That(descriptor).IsGreaterThanOrEqualTo(0);
            var target = new FileInfo($"/proc/self/fd/{descriptor}").LinkTarget;
            await Assert.That(target).IsNotEqualTo(root.FullName);
        }
        finally
        {
            root.Delete(true);
        }
    }

    /// <summary>Cancellation between descriptor metadata and path metadata interrupts comparison.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task IdentityComparisonChecksCancellationBetweenMetadataReads()
    {
        if (!OperatingSystem.IsLinux())
        {
            Skip.Test("Requires Linux directory identity metadata.");
            return;
        }

        var root = Directory.CreateTempSubdirectory("rpf-identity-cancel-");
        var stream = NativeMethods.Open(root.FullName);
        try
        {
            await Assert.That(stream).IsNotEqualTo(0);
            var identity = UnixFolderSnapshotIdentity.Compare(stream, root.FullName);
            if (identity == UnixFolderSnapshotIdentity.Match.Unsupported)
            {
                Skip.Test("The host does not provide directory identity comparisons.");
                return;
            }

            await Assert.That(identity).IsEqualTo(UnixFolderSnapshotIdentity.Match.Current);
            var checks = 0;
            await Assert.That(() => UnixFolderSnapshotIdentity.CompareCancellable(stream, root.FullName, () =>
            {
                checks++;
                return checks == MetadataCancellationCheck;
            })).Throws<OperationCanceledException>();
            await Assert.That(checks).IsEqualTo(MetadataCancellationCheck);
        }
        finally
        {
            if (stream != 0)
            {
                _ = NativeMethods.Close(stream);
            }

            root.Delete(true);
        }
    }

    /// <summary>Native stream operations for the cancellation fixture.</summary>
    private static partial class NativeMethods
    {
        /// <summary>Opens a directory stream.</summary>
        /// <param name="path">The directory path.</param>
        /// <returns>The stream, or zero.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libc", EntryPoint = "opendir", StringMarshalling = StringMarshalling.Utf8)]
        internal static partial nint Open(string path);

        /// <summary>Closes a directory stream.</summary>
        /// <param name="stream">The open stream.</param>
        /// <returns>Zero on success.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libc", EntryPoint = "closedir")]
        internal static partial int Close(nint stream);
    }
}

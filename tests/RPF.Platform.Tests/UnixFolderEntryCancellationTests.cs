// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;

namespace RPF.Platform.Tests;

/// <summary>Checks cancellation while classifying directory entries.</summary>
public sealed class UnixFolderEntryCancellationTests
{
    /// <summary>The second metadata-read boundary.</summary>
    private const int SecondRead = 2;

    /// <summary>The third metadata-read boundary and fixture inode.</summary>
    private const int ThirdRead = 3;

    /// <summary>Cancellation after following either a valid or dangling link closes the parent stream.</summary>
    /// <param name="dangling">Whether the link target is missing.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task CancelledLinkFollowClosesStreamAndSkipsAfterRead(bool dangling)
    {
        if (!OperatingSystem.IsLinux() || !Directory.Exists("/proc/self/fd"))
        {
            Skip.Test("Requires Linux directory descriptors and procfs.");
            return;
        }

        var root = Directory.CreateTempSubdirectory("rpf-link-cancel-");
        try
        {
            const string linkName = "link";
            var target = dangling ? Path.Combine(root.FullName, "missing") : root.FullName;
            _ = Directory.CreateSymbolicLink(Path.Combine(root.FullName, linkName), target);
            var cancelled = false;
            var descriptor = -1;
            var followed = 0;
            var afterRead = 0;
            string? followedName = null;
            await Assert.That(() => UnixFolderDialogRootEntries.ReadCore(
                root.FullName,
                true,
                out _,
                out _,
                (false,
                    null,
                    () => afterRead++,
                    name =>
                    {
                        followed++;
                        followedName = name;
                        cancelled = true;
                    },
                    (stream, _) =>
                    {
                        descriptor = UnixFolderSnapshotIdentity.GetDescriptor(stream);
                        return UnixFolderSnapshotIdentity.Match.Current;
                    },
                    () => cancelled,
                    null))).Throws<OperationCanceledException>();
            await Assert.That(followed).IsEqualTo(1);
            await Assert.That(followedName).IsEqualTo(linkName);
            await Assert.That(afterRead).IsEqualTo(0);
            await Assert.That(descriptor).IsGreaterThanOrEqualTo(0);
            var remainingTarget = new FileInfo($"/proc/self/fd/{descriptor}").LinkTarget;
            await Assert.That(remainingTarget).IsNotEqualTo(root.FullName);
        }
        finally
        {
            root.Delete(true);
        }
    }

    /// <summary>Cancellation stops each successive Finder and identity read; a complete read retains the flags.</summary>
    /// <param name="cancelAfter">The number of reads after which to cancel, or zero to complete.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(1)]
    [Arguments(2)]
    [Arguments(3)]
    [Arguments(4)]
    [Arguments(0)]
    public async Task FinderMetadataCancellationStopsLaterReaders(int cancelAfter)
    {
        var original = new UnixFolderSnapshotIdentity.EntryMetadata(0xa000, 1, 0, ThirdRead, 0);
        var metadata = original;
        var reads = new List<string>();
        const ushort finderFlags = 0x4000;
        var success = false;
        var error = -1;
        if (cancelAfter == 0)
        {
            success = UnixFolderSnapshotIdentity.TryReadFinderMetadataCancellable(
                ref metadata,
                ReadMetadata,
                ReadFinder,
                IsCancelled,
                out error);
        }
        else
        {
            await Assert.That(() => UnixFolderSnapshotIdentity.TryReadFinderMetadataCancellable(
                ref metadata,
                ReadMetadata,
                ReadFinder,
                IsCancelled,
                out error)).Throws<OperationCanceledException>();
        }

        await Assert.That(string.Join(',', reads)).IsEqualTo(ExpectedReads(cancelAfter));
        await Assert.That(metadata).IsEqualTo(cancelAfter == 0 ? original with { FinderFlags = finderFlags } : original);
        if (cancelAfter != 0)
        {
            return;
        }

        await Assert.That(success).IsTrue();
        await Assert.That(error).IsEqualTo(0);

        bool IsCancelled() => cancelAfter != 0 && reads.Count >= cancelAfter;

        bool ReadMetadata(out UnixFolderSnapshotIdentity.EntryMetadata value, out int nativeError)
        {
            reads.Add("metadata");
            value = original;
            nativeError = 0;
            return true;
        }

        bool ReadFinder(out ushort flags, out int nativeError)
        {
            reads.Add("finder");
            flags = finderFlags;
            nativeError = 0;
            return true;
        }
    }

    /// <summary>Gets the expected sequence for the selected cancellation boundary.</summary>
    /// <param name="cancelAfter">The number of reads before cancellation.</param>
    /// <returns>The expected reader sequence.</returns>
    private static string ExpectedReads(int cancelAfter) => cancelAfter switch
    {
        1 => "finder",
        SecondRead => "finder,metadata",
        ThirdRead => "finder,metadata,finder",
        _ => "finder,metadata,finder,metadata",
    };
}

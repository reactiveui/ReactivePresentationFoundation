// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;

namespace RPF.Platform.Tests;

/// <summary>Checks cancellation and descriptor ownership while opening GTK policies.</summary>
public sealed partial class GtkHiddenFileSetupCancellationTests
{
    /// <summary>The Linux current-working-directory descriptor.</summary>
    private const int CurrentWorkingDirectory = -100;

    /// <summary>The hook before opening a readable descriptor.</summary>
    private const int ReadableOpenStage = 2;

    /// <summary>Cancellation at each setup hook prevents later opens and closes the pinned policy descriptor.</summary>
    /// <param name="stage">The hook that requests cancellation.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(0)]
    [Arguments(1)]
    [Arguments(2)]
    public async Task CancelledSetupStopsBeforeLaterHooksAndClosesOwnedDescriptors(int stage)
    {
        if (!OperatingSystem.IsLinux() || !Directory.Exists("/proc/self/fd"))
        {
            Skip.Test("Requires Linux and procfs descriptor links.");
            return;
        }

        await CheckCancelledSetupAsync(stage);
    }

    /// <summary>Checks cancellation at the specified setup hook.</summary>
    /// <param name="stage">The hook that requests cancellation.</param>
    /// <returns>The assertion task.</returns>
    private static async Task CheckCancelledSetupAsync(int stage)
    {
        var root = Directory.CreateTempSubdirectory("rpf-hidden-setup-cancel-");
        var parent = -1;
        try
        {
            var policy = Path.Combine(root.FullName, ".hidden");
            await File.WriteAllTextAsync(policy, "hidden\n");
            parent = NativeMethods.OpenAt(CurrentWorkingDirectory, root.FullName, GtkHiddenFile.DirectoryFlag | 0x80000);
            await Assert.That(parent).IsGreaterThanOrEqualTo(0);
            var cancelled = false;
            var beforeOpen = 0;
            var beforeReopen = 0;
            var beforeReadableOpen = 0;
            var reopen = 0;
            var pinnedAtHook = 0;
            var hooks = new GtkHiddenFile.TestHooks
            {
                BeforeReopen = () =>
                {
                    beforeReopen++;
                    pinnedAtHook = CountDescriptors(policy);
                    cancelled = stage == 1;
                },
                BeforeReadableOpen = () =>
                {
                    beforeReadableOpen++;
                    pinnedAtHook = CountDescriptors(policy);
                    cancelled = stage == ReadableOpenStage;
                },
                ReopenPinned = () =>
                {
                    reopen++;
                    return -1;
                },
            };

            await Assert.That(() => GtkHiddenFile.ReadForTesting(
                parent,
                out _,
                static () => true,
                () =>
                {
                    beforeOpen++;
                    cancelled = stage == 0;
                },
                hooks,
                () => cancelled)).Throws<OperationCanceledException>();
            await Assert.That(beforeOpen).IsEqualTo(1);
            await Assert.That(beforeReopen).IsEqualTo(stage >= 1 ? 1 : 0);
            await Assert.That(beforeReadableOpen).IsEqualTo(stage >= ReadableOpenStage ? 1 : 0);
            await Assert.That(reopen).IsEqualTo(0);
            await AssertDescriptorOwnershipAsync(stage, pinnedAtHook, policy, parent);
        }
        finally
        {
            CloseParentAndDeleteRoot(parent, root);
        }
    }

    /// <summary>Checks policy descriptor cleanup and borrowed parent ownership.</summary>
    /// <param name="stage">The cancellation stage.</param>
    /// <param name="pinnedAtHook">The number of policy descriptors at the hook.</param>
    /// <param name="policy">The policy path.</param>
    /// <param name="parent">The borrowed parent descriptor.</param>
    /// <returns>The assertion task.</returns>
    private static async Task AssertDescriptorOwnershipAsync(int stage, int pinnedAtHook, string policy, int parent)
    {
        await Assert.That(pinnedAtHook).IsEqualTo(stage == 0 ? 0 : 1);
        await Assert.That(CountDescriptors(policy)).IsEqualTo(0);
        await Assert.That(NativeMethods.GetDescriptorFlags(parent)).IsGreaterThanOrEqualTo(0);
    }

    /// <summary>Closes the parent descriptor and deletes the test directory.</summary>
    /// <param name="parent">The parent descriptor, or minus one if opening failed.</param>
    /// <param name="root">The test directory.</param>
    private static void CloseParentAndDeleteRoot(int parent, DirectoryInfo root)
    {
        if (parent >= 0)
        {
            _ = NativeMethods.Close(parent);
        }

        root.Delete(true);
    }

    /// <summary>Counts open descriptors that refer to this test's unique policy file.</summary>
    /// <param name="path">The policy path.</param>
    /// <returns>The number of matching descriptors.</returns>
    private static int CountDescriptors(string path)
    {
        var count = 0;
        foreach (var entry in Directory.EnumerateFileSystemEntries("/proc/self/fd"))
        {
            try
            {
                if (string.Equals(new FileInfo(entry).LinkTarget, path, StringComparison.Ordinal))
                {
                    count++;
                }
            }
            catch (IOException)
            {
                // Another thread may have closed its descriptor during enumeration.
            }
        }

        return count;
    }

    /// <summary>Native descriptor operations for the cancellation fixture.</summary>
    private static partial class NativeMethods
    {
        /// <summary>Opens the borrowed parent directory.</summary>
        /// <param name="parent">The parent descriptor.</param>
        /// <param name="path">The directory path.</param>
        /// <param name="flags">The open flags.</param>
        /// <returns>The descriptor or minus one.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libc", EntryPoint = "openat", StringMarshalling = StringMarshalling.Utf8)]
        internal static partial int OpenAt(int parent, string path, int flags);

        /// <summary>Closes a descriptor.</summary>
        /// <param name="descriptor">The descriptor.</param>
        /// <returns>Zero on success.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libc", EntryPoint = "close")]
        internal static partial int Close(int descriptor);

        /// <summary>Checks whether a descriptor remains open.</summary>
        /// <param name="descriptor">The descriptor.</param>
        /// <param name="command">The F_GETFD command.</param>
        /// <returns>The flags or minus one.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libc", EntryPoint = "fcntl")]
        internal static partial int GetDescriptorFlags(int descriptor, int command = 1);
    }
}

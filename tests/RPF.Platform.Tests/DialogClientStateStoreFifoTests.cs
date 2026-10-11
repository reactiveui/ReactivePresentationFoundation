// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace RPF.Platform.Tests;

/// <summary>Checks real Linux FIFO history paths without touching the user's state.</summary>
public sealed partial class DialogClientStateStoreFifoTests
{
    /// <summary>Owner-only FIFO mode.</summary>
    private const uint PrivateMode = 0x180;

    /// <summary>Linux read-write, nonblocking and close-on-exec flags.</summary>
    private const int WriterFlags = 0x2 | 0x800 | 0x80000;

    /// <summary>Seconds allowed for a read or cleanup to finish.</summary>
    private const int TimeoutSeconds = 10;

    /// <summary>Runs only in a dedicated test process with permission to change stdin.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ClosedStandardInputDoesNotLoseHistoryDescriptor()
    {
        if (!OperatingSystem.IsLinux() || Environment.GetEnvironmentVariable("RPF_HISTORY_CLOSED_STDIN_TESTS") != "1")
        {
            Skip.Test("Requires an isolated Linux test process.");
            return;
        }

        var root = Directory.CreateTempSubdirectory("rpf-state-fd-zero-").FullName;
        try
        {
            var client = Guid.NewGuid();
            var store = new DialogClientStateStore(root, "fd-zero-test");
            store.Write(client, root);
            var saved = NativeMethods.Dup(0);
            string? result;
            int zeroStatus;
            try
            {
                _ = NativeMethods.Close(0);
                result = store.Read(client);
                zeroStatus = NativeMethods.GetDescriptorFlags(0, 1);
            }
            finally
            {
                if (saved >= 0)
                {
                    _ = NativeMethods.Dup2(saved, 0);
                    _ = NativeMethods.Close(saved);
                }
            }

            await Assert.That(result).IsEqualTo(root);
            await Assert.That(zeroStatus).IsEqualTo(-1);
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    /// <summary>A FIFO with no writer, or a writer without data, does not hold the history worker.</summary>
    /// <param name="keepWriter">Whether a writer remains open without writing data.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task FifoWithoutDataDoesNotBlock(bool keepWriter)
    {
        if (!OperatingSystem.IsLinux())
        {
            Skip.Test("Linux FIFO verification requires Linux.");
            return;
        }

        var root = Directory.CreateTempSubdirectory("rpf-state-fifo-").FullName;
        var client = Guid.NewGuid();
        var store = new DialogClientStateStore(root, "fifo-test");
        var writer = -1;
        Task<string?>? read = null;
        try
        {
            store.Write(client, root);
            var files = Directory.GetFiles(root, "*.txt", SearchOption.AllDirectories);
            await Assert.That(files.Length).IsEqualTo(1);
            var path = files[0];
            File.Delete(path);
            await Assert.That(NativeMethods.MakeFifo(path, PrivateMode)).IsEqualTo(0);
            if (keepWriter)
            {
                writer = NativeMethods.Open(path, WriterFlags);
                await Assert.That(writer).IsGreaterThanOrEqualTo(0);
            }

            read = Task.Run(() => store.Read(client));
            await Assert.That(await read.WaitAsync(TimeSpan.FromSeconds(TimeoutSeconds))).IsNull();
        }
        finally
        {
            if (writer >= 0)
            {
                _ = NativeMethods.Close(writer);
            }

            if (read is { IsCompleted: false })
            {
                // Also release a legacy blocking open if this regression is run against old code.
                var paths = Directory.GetFiles(root, "*.txt", SearchOption.AllDirectories);
                if (paths.Length != 0)
                {
                    var unblock = NativeMethods.Open(paths[0], WriterFlags);
                    if (unblock >= 0)
                    {
                        _ = NativeMethods.Close(unblock);
                    }
                }

                _ = await read.WaitAsync(TimeSpan.FromSeconds(TimeoutSeconds));
            }

            Directory.Delete(root, recursive: true);
        }
    }

    /// <summary>Native Linux FIFO operations.</summary>
    private static partial class NativeMethods
    {
        /// <summary>Creates a FIFO.</summary>
        /// <param name="path">The FIFO path.</param>
        /// <param name="mode">The file permissions.</param>
        /// <returns>Zero on success.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libc", EntryPoint = "mkfifo", StringMarshalling = StringMarshalling.Utf8, SetLastError = true)]
        internal static partial int MakeFifo(string path, uint mode);

        /// <summary>Opens a FIFO.</summary>
        /// <param name="path">The FIFO path.</param>
        /// <param name="flags">The open flags.</param>
        /// <returns>The descriptor, or -1 on failure.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libc", EntryPoint = "open", StringMarshalling = StringMarshalling.Utf8, SetLastError = true)]
        internal static partial int Open(string path, int flags);

        /// <summary>Closes a descriptor.</summary>
        /// <param name="descriptor">The open descriptor.</param>
        /// <returns>Zero on success.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libc", EntryPoint = "close", SetLastError = true)]
        internal static partial int Close(int descriptor);

        /// <summary>Duplicates a descriptor.</summary>
        /// <param name="descriptor">The descriptor.</param>
        /// <returns>A duplicate, or -1.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libc", EntryPoint = "dup", SetLastError = true)]
        internal static partial int Dup(int descriptor);

        /// <summary>Restores a descriptor.</summary>
        /// <param name="source">The saved descriptor.</param>
        /// <param name="target">The target descriptor.</param>
        /// <returns>The target descriptor, or -1.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libc", EntryPoint = "dup2", SetLastError = true)]
        internal static partial int Dup2(int source, int target);

        /// <summary>Gets descriptor flags using fcntl.</summary>
        /// <param name="descriptor">The descriptor.</param>
        /// <param name="command">The get-descriptor-flags command.</param>
        /// <returns>The flags, or -1.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libc", EntryPoint = "fcntl", SetLastError = true)]
        internal static partial int GetDescriptorFlags(int descriptor, int command);
    }
}

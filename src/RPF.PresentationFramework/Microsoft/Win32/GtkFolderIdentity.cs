// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.InteropServices;

namespace Microsoft.Win32;

/// <summary>Identifies a Linux folder by its device and inode, following symbolic links.</summary>
/// <param name="DeviceMajor">The containing device's major number.</param>
/// <param name="DeviceMinor">The containing device's minor number.</param>
/// <param name="Inode">The folder's inode number.</param>
internal readonly partial record struct GtkFolderIdentity(uint DeviceMajor, uint DeviceMinor, ulong Inode)
{
    /// <summary>Linux AT_FDCWD, ignored by statx for absolute paths.</summary>
    private const int CurrentDirectory = -100;

    /// <summary>Requests the type of the directory entry.</summary>
    private const uint StatxType = 0x0001;

    /// <summary>Describes whether a folder identity was obtained.</summary>
    internal enum Status
    {
        /// <summary>The device and inode were obtained.</summary>
        Available,

        /// <summary>The folder could not be identified at this time.</summary>
        Unavailable,

        /// <summary>The platform or filesystem cannot provide an identity.</summary>
        Unsupported,
    }

    /// <summary>Checks for a missing literal name without following a dangling final link.</summary>
    /// <param name="path">The validated absolute GTK path.</param>
    /// <returns>True only when the filesystem explicitly reports a missing entry.</returns>
    internal static bool IsMissingEntry(string path)
    {
        const int noFollow = 0x100;
        const int noEntry = 2;
        try
        {
            return Statx(CurrentDirectory, path, noFollow, StatxType, out _) != 0 && Marshal.GetLastPInvokeError() == noEntry;
        }
        catch (EntryPointNotFoundException)
        {
            return false;
        }
        catch (DllNotFoundException)
        {
            return false;
        }
    }

    /// <summary>Gets the current identity for a folder.</summary>
    /// <param name="path">The folder path.</param>
    /// <param name="identity">The identity when available; otherwise the default value.</param>
    /// <returns>The outcome of the lookup.</returns>
    internal static Status Get(string path, out GtkFolderIdentity identity)
    {
        ArgumentException.ThrowIfNullOrEmpty(path);
        if (path.Contains('\0'))
        {
            throw new ArgumentException("The folder path contains a null character.", nameof(path));
        }

        GtkFileSystemPath.Validate(path);
        identity = default;
        if (!OperatingSystem.IsLinux())
        {
            return Status.Unsupported;
        }

        const uint statxInode = 0x0100;
        const int operationNotPermitted = 1;
        const int functionNotImplemented = 38;
        const int operationNotSupported = 95;
        try
        {
            // No AT_SYMLINK_NOFOLLOW: the tree tracks the directory reached by a link.
            if (Statx(CurrentDirectory, path, 0, StatxType | statxInode, out var stat) != 0)
            {
                var error = Marshal.GetLastPInvokeError();
                return error is operationNotPermitted or functionNotImplemented or operationNotSupported ? Status.Unsupported : Status.Unavailable;
            }

            if ((stat.Mask & (StatxType | statxInode)) != (StatxType | statxInode))
            {
                return Status.Unsupported;
            }

            const ushort fileTypeMask = 0xf000;
            const ushort directoryType = 0x4000;
            if ((stat.Mode & fileTypeMask) != directoryType)
            {
                return Status.Unavailable;
            }

            identity = new(stat.DeviceMajor, stat.DeviceMinor, stat.Inode);
            return Status.Available;
        }
        catch (EntryPointNotFoundException)
        {
            return Status.Unsupported;
        }
        catch (DllNotFoundException)
        {
            return Status.Unsupported;
        }
    }

    /// <summary>Reads the Linux statx ABI, whose output buffer is 256 bytes on all supported architectures.</summary>
    /// <param name="directory">The relative-path directory descriptor.</param>
    /// <param name="path">The UTF-8 path.</param>
    /// <param name="flags">The lookup flags.</param>
    /// <param name="mask">The requested fields.</param>
    /// <param name="stat">The returned metadata.</param>
    /// <returns>Zero on success; otherwise minus one.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport("libc", EntryPoint = "statx", StringMarshalling = StringMarshalling.Utf8, SetLastError = true)]
    private static partial int Statx(int directory, string path, int flags, uint mask, out StatxBuffer stat);

    /// <summary>The fixed-width fields used from Linux's 256-byte struct statx.</summary>
    [StructLayout(LayoutKind.Explicit, Size = 256)]
    private readonly struct StatxBuffer
    {
        /// <summary>Mask of fields supplied by the kernel.</summary>
        [FieldOffset(0)]
        private readonly uint _mask;

        /// <summary>File type and permissions.</summary>
        [FieldOffset(28)]
        private readonly ushort _mode;

        /// <summary>Inode number.</summary>
        [FieldOffset(32)]
        private readonly ulong _inode;

        /// <summary>Containing device major number.</summary>
        [FieldOffset(136)]
        private readonly uint _deviceMajor;

        /// <summary>Containing device minor number.</summary>
        [FieldOffset(140)]
        private readonly uint _deviceMinor;

        /// <summary>Gets the returned field mask.</summary>
        internal uint Mask => _mask;

        /// <summary>Gets the file type and permissions.</summary>
        internal ushort Mode => _mode;

        /// <summary>Gets the inode number.</summary>
        internal ulong Inode => _inode;

        /// <summary>Gets the containing device major number.</summary>
        internal uint DeviceMajor => _deviceMajor;

        /// <summary>Gets the containing device minor number.</summary>
        internal uint DeviceMinor => _deviceMinor;
    }
}

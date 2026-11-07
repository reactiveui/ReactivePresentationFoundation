// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Platform;

/// <summary>Compares an open Unix directory stream with the directory at its path.</summary>
internal static partial class UnixFolderSnapshotIdentity
{
    /// <summary>Possible results of a stream identity comparison.</summary>
    internal enum Match
    {
        /// <summary>The stream and path identify the same directory.</summary>
        Current,

        /// <summary>The path now identifies a different directory.</summary>
        Changed,

        /// <summary>An identity could not be read at this time.</summary>
        Unavailable,

        /// <summary>The platform cannot provide the required identity.</summary>
        Unsupported,
    }

    /// <summary>Compares the open stream with the path, following symbolic links.</summary>
    /// <param name="directory">The borrowed open directory stream.</param>
    /// <param name="path">The absolute directory path.</param>
    /// <returns>The comparison outcome.</returns>
    internal static Match Compare(nint directory, string path) => CompareCancellable(directory, path, null);

    /// <summary>Compares directory identity with cooperative cancellation.</summary>
    /// <param name="directory">The borrowed open directory stream.</param>
    /// <param name="path">The absolute directory path.</param>
    /// <param name="isCancelled">Whether the owning snapshot has been abandoned.</param>
    /// <returns>The comparison outcome.</returns>
    internal static Match CompareCancellable(nint directory, string path, Func<bool>? isCancelled)
    {
        try
        {
            var descriptor = NativeMethods.DirectoryDescriptor(directory);
            if (descriptor < 0)
            {
                return Match.Unavailable;
            }

            ThrowIfCancelled(isCancelled);
            return OperatingSystem.IsLinux() ? CompareLinux(descriptor, path, isCancelled) : CompareDarwin(descriptor, path, isCancelled);
        }
        catch (EntryPointNotFoundException)
        {
            return Match.Unsupported;
        }
        catch (DllNotFoundException)
        {
            return Match.Unsupported;
        }
    }

    /// <summary>Gets the descriptor borrowed from an open directory stream.</summary>
    /// <param name="directory">The stream.</param>
    /// <returns>The borrowed descriptor, or minus one.</returns>
    internal static int GetDescriptor(nint directory) => NativeMethods.DirectoryDescriptor(directory);

    /// <summary>Retries interrupted identity reads without losing cancellation or the final native error.</summary>
    /// <param name="query">The native identity query.</param>
    /// <param name="isCancelled">Whether the owning snapshot has been abandoned.</param>
    /// <param name="error">The captured native error, or zero on success.</param>
    /// <returns>The final native result.</returns>
    internal static int RetryInterrupted(Func<int> query, Func<bool>? isCancelled, out int error)
    {
        const int Interrupted = 4;
        int result;
        do
        {
            result = query();
            error = result == 0 ? 0 : Marshal.GetLastPInvokeError();
            if (result != 0 && error == Interrupted)
            {
                ThrowIfCancelled(isCancelled);
            }
        }
        while (result != 0 && error == Interrupted);

        return result;
    }

    /// <summary>Compares Linux device and inode values using the fixed statx ABI.</summary>
    /// <param name="descriptor">The directory file descriptor.</param>
    /// <param name="path">The directory path.</param>
    /// <param name="isCancelled">Whether the owning snapshot has been abandoned.</param>
    /// <returns>The comparison outcome.</returns>
    private static Match CompareLinux(int descriptor, string path, Func<bool>? isCancelled)
    {
        const int CurrentDirectory = -100;
        const int EmptyPath = 0x1000;
        const uint Fields = 0x0101;
        LinuxStatx stream = default;
        if (RetryInterrupted(() => NativeMethods.Statx(descriptor, string.Empty, EmptyPath, Fields, out stream), isCancelled, out var error) != 0)
        {
            return LinuxFailure(error);
        }

        ThrowIfCancelled(isCancelled);
        if ((stream.Mask & Fields) != Fields)
        {
            return Match.Unsupported;
        }

        LinuxStatx current = default;
        if (RetryInterrupted(() => NativeMethods.Statx(CurrentDirectory, path, 0, Fields, out current), isCancelled, out _) != 0 || (current.Mask & Fields) != Fields)
        {
            return Match.Unavailable;
        }

        return SameLinuxIdentity(stream, current)
            ? Match.Current
            : Match.Changed;
    }

    /// <summary>Compares two Linux device and inode identities.</summary>
    /// <param name="first">The stream metadata.</param>
    /// <param name="second">The current path metadata.</param>
    /// <returns>Whether both identify the same filesystem object.</returns>
    private static bool SameLinuxIdentity(LinuxStatx first, LinuxStatx second) =>
        first.Inode == second.Inode && first.DeviceMajor == second.DeviceMajor && first.DeviceMinor == second.DeviceMinor;

    /// <summary>Classifies a failed Linux identity query.</summary>
    /// <param name="error">The error captured immediately after the native call.</param>
    /// <returns>Whether identity is unsupported or temporarily unavailable.</returns>
    private static Match LinuxFailure(int error)
    {
        const int OperationNotPermitted = 1;
        const int FunctionNotImplemented = 38;
        const int OperationNotSupported = 95;
        return error is OperationNotPermitted or FunctionNotImplemented or OperationNotSupported ? Match.Unsupported : Match.Unavailable;
    }

    /// <summary>Compares Darwin device and inode values with the 64-bit-inode ABI.</summary>
    /// <param name="descriptor">The directory file descriptor.</param>
    /// <param name="path">The directory path.</param>
    /// <param name="isCancelled">Whether the owning snapshot has been abandoned.</param>
    /// <returns>The comparison outcome.</returns>
    private static Match CompareDarwin(int descriptor, string path, Func<bool>? isCancelled)
    {
        var intel = RuntimeInformation.ProcessArchitecture == Architecture.X64;
        DarwinStat stream = default;
        var streamResult = RetryInterrupted(
            () => intel ? NativeMethods.FStatDarwin64(descriptor, out stream) : NativeMethods.FStatDarwin(descriptor, out stream),
            isCancelled,
            out _);
        if (streamResult != 0)
        {
            return Match.Unavailable;
        }

        ThrowIfCancelled(isCancelled);
        DarwinStat current = default;
        var pathResult = RetryInterrupted(
            () => intel ? NativeMethods.StatDarwin64(path, out current) : NativeMethods.StatDarwin(path, out current),
            isCancelled,
            out _);
        if (pathResult != 0)
        {
            return Match.Unavailable;
        }

        return stream.Device == current.Device && stream.Inode == current.Inode ? Match.Current : Match.Changed;
    }

    /// <summary>Stops between native metadata calls when the owner abandons a snapshot.</summary>
    /// <param name="isCancelled">Whether cancellation was requested.</param>
    private static void ThrowIfCancelled(Func<bool>? isCancelled)
    {
        if (isCancelled?.Invoke() != true)
        {
            return;
        }

        throw new OperationCanceledException();
    }

    /// <summary>The prefix of Darwin's 64-bit-inode stat structure.</summary>
    [StructLayout(LayoutKind.Explicit, Size = 256)]
    internal readonly record struct DarwinStat
    {
        /// <summary>The containing device.</summary>
        [FieldOffset(0)]
        private readonly int _device;

        /// <summary>The file type and mode.</summary>
        [FieldOffset(4)]
        private readonly ushort _mode;

        /// <summary>The inode.</summary>
        [FieldOffset(8)]
        private readonly ulong _inode;

        /// <summary>The BSD user flags, at the LP64 stat64 offset on Intel and ARM.</summary>
        [FieldOffset(116)]
        private readonly uint _flags;

        /// <summary>Gets the BSD user flags.</summary>
        internal uint Flags => _flags;

        /// <summary>Gets the containing device.</summary>
        internal int Device => _device;

        /// <summary>Gets the file type and mode.</summary>
        internal ushort Mode => _mode;

        /// <summary>Gets the inode.</summary>
        internal ulong Inode => _inode;
    }

    /// <summary>The fields needed from Linux's 256-byte statx structure.</summary>
    [StructLayout(LayoutKind.Explicit, Size = 256)]
    private readonly struct LinuxStatx
    {
        /// <summary>The returned field mask.</summary>
        [FieldOffset(0)]
        private readonly uint _mask;

        /// <summary>The file type and mode.</summary>
        [FieldOffset(28)]
        private readonly ushort _mode;

        /// <summary>The inode.</summary>
        [FieldOffset(32)]
        private readonly ulong _inode;

        /// <summary>The device major number.</summary>
        [FieldOffset(136)]
        private readonly uint _deviceMajor;

        /// <summary>The device minor number.</summary>
        [FieldOffset(140)]
        private readonly uint _deviceMinor;

        /// <summary>Gets the returned field mask.</summary>
        internal uint Mask => _mask;

        /// <summary>Gets the file type and mode.</summary>
        internal ushort Mode => _mode;

        /// <summary>Gets the inode.</summary>
        internal ulong Inode => _inode;

        /// <summary>Gets the device major number.</summary>
        internal uint DeviceMajor => _deviceMajor;

        /// <summary>Gets the device minor number.</summary>
        internal uint DeviceMinor => _deviceMinor;
    }

    /// <summary>Native directory identity operations.</summary>
    private static partial class NativeMethods
    {
        /// <summary>Gets the descriptor associated with an open directory stream.</summary>
        /// <param name="directory">The borrowed stream.</param>
        /// <returns>The descriptor, or minus one.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libc", EntryPoint = "dirfd", SetLastError = true)]
        internal static partial int DirectoryDescriptor(nint directory);

        /// <summary>Queries Linux statx fields.</summary>
        /// <param name="directory">The directory descriptor.</param>
        /// <param name="path">The relative or absolute path.</param>
        /// <param name="flags">The lookup flags.</param>
        /// <param name="mask">The requested fields.</param>
        /// <param name="result">The native result.</param>
        /// <returns>Zero on success.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libc", EntryPoint = "statx", StringMarshalling = StringMarshalling.Utf8, SetLastError = true)]
        internal static partial int Statx(int directory, string path, int flags, uint mask, out LinuxStatx result);

        /// <summary>Queries a Darwin descriptor on ARM.</summary>
        /// <param name="descriptor">The directory descriptor.</param>
        /// <param name="result">The native result.</param>
        /// <returns>Zero on success.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libc", EntryPoint = "fstat", SetLastError = true)]
        internal static partial int FStatDarwin(int descriptor, out DarwinStat result);

        /// <summary>Queries a Darwin descriptor using Intel's 64-bit-inode symbol.</summary>
        /// <param name="descriptor">The directory descriptor.</param>
        /// <param name="result">The native result.</param>
        /// <returns>Zero on success.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libc", EntryPoint = "fstat$INODE64", SetLastError = true)]
        internal static partial int FStatDarwin64(int descriptor, out DarwinStat result);

        /// <summary>Queries a Darwin path on ARM.</summary>
        /// <param name="path">The UTF-8 directory path.</param>
        /// <param name="result">The native result.</param>
        /// <returns>Zero on success.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libc", EntryPoint = "stat", StringMarshalling = StringMarshalling.Utf8, SetLastError = true)]
        internal static partial int StatDarwin(string path, out DarwinStat result);

        /// <summary>Queries a Darwin path using Intel's 64-bit-inode symbol.</summary>
        /// <param name="path">The UTF-8 directory path.</param>
        /// <param name="result">The native result.</param>
        /// <returns>Zero on success.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libc", EntryPoint = "stat$INODE64", StringMarshalling = StringMarshalling.Utf8, SetLastError = true)]
        internal static partial int StatDarwin64(string path, out DarwinStat result);
    }
}

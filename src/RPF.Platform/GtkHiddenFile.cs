// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Text;
using Microsoft.Win32.SafeHandles;

namespace RPF.Platform;

/// <summary>Reads GTK's per-directory hidden-name list without decoding arbitrary filename bytes lossily.</summary>
internal static partial class GtkHiddenFile
{
    /// <summary>Gets the Linux O_DIRECTORY flag; Arm and PowerPC use 040000 instead of the generic 0200000.</summary>
    internal static readonly int DirectoryFlag = RuntimeInformation.ProcessArchitecture is Architecture.Arm or Architecture.Arm64 or Architecture.Ppc64le ? 0x4000 : 0x10000;

    /// <summary>The directory-local GTK policy filename.</summary>
    private const string PolicyName = ".hidden";

    /// <summary>Strict UTF-8 prevents malformed native names from aliasing representable names.</summary>
    private static readonly UTF8Encoding Utf8 = new(false, true);

    /// <summary>Reads a regular .hidden file relative to the enumerated parent.</summary>
    /// <param name="parent">The borrowed directory descriptor.</param>
    /// <param name="hasLink">Whether policy presence or uncertain metadata requires periodic rechecking.</param>
    /// <param name="isCancelled">Whether the owning snapshot has been abandoned.</param>
    /// <param name="afterRead">Optional action after each policy read.</param>
    /// <returns>The literal LF-separated names, or null when the policy file cannot be read.</returns>
    internal static HashSet<string>? Read(int parent, out bool hasLink, Func<bool>? isCancelled = null, Action? afterRead = null) =>
        ReadCore(parent, out hasLink, null, null, TestHooks.Empty, isCancelled, afterRead);

    /// <summary>Reads with isolated metadata failure and replacement hooks.</summary>
    /// <param name="parent">The borrowed directory descriptor.</param>
    /// <param name="hasLink">Whether periodic policy rechecking is required.</param>
    /// <param name="statxAvailable">A callback that returns false or throws for unavailable statx.</param>
    /// <param name="beforeOpen">An action after entry metadata lookup and before opening.</param>
    /// <param name="hooks">Optional per-call reopening hooks.</param>
    /// <param name="isCancelled">Whether the owning snapshot has been abandoned.</param>
    /// <returns>The literal names or null when unreadable.</returns>
    internal static HashSet<string>? ReadForTesting(int parent, out bool hasLink, Func<bool> statxAvailable, Action? beforeOpen = null, TestHooks? hooks = null, Func<bool>? isCancelled = null) =>
        ReadCore(parent, out hasLink, statxAvailable, beforeOpen, hooks ?? TestHooks.Empty, isCancelled, null);

    /// <summary>Reads names from a policy stream with cooperative cancellation.</summary>
    /// <param name="stream">The policy stream.</param>
    /// <param name="isCancelled">Whether the owning snapshot has been abandoned.</param>
    /// <param name="afterRead">Optional action after each policy read.</param>
    /// <returns>The complete set of literal names.</returns>
    internal static HashSet<string> ReadNames(Stream stream, Func<bool>? isCancelled, Action? afterRead = null) =>
        ReadNamesCore(stream, isCancelled, afterRead);

    /// <summary>Opens and validates a regular Linux policy file.</summary>
    /// <param name="parent">The borrowed parent descriptor.</param>
    /// <param name="hasLink">Whether policy presence or uncertain metadata requires periodic rechecking.</param>
    /// <param name="statxAvailable">An optional test callback for metadata failure.</param>
    /// <param name="beforeOpen">An optional replacement test action.</param>
    /// <param name="hooks">Optional per-call reopening hooks.</param>
    /// <param name="isCancelled">Whether the owning snapshot has been abandoned.</param>
    /// <param name="afterRead">Optional action after each policy read.</param>
    /// <returns>The literal names or null when unreadable or unsupported.</returns>
    private static HashSet<string>? ReadCore(int parent, out bool hasLink, Func<bool>? statxAvailable, Action? beforeOpen, TestHooks hooks, Func<bool>? isCancelled, Action? afterRead)
    {
        // Any observed policy needs rechecking: a regular entry can become a symlink
        // between this lookup and openat. Unknown metadata is conservative as well.
        ThrowIfCancelled(isCancelled);
        hasLink = PolicyMayExist(parent, statxAvailable, isCancelled);
        beforeOpen?.Invoke();
        ThrowIfCancelled(isCancelled);

        // O_PATH follows policy symlinks without opening the target for I/O.
        const int PathFlags = 0x200000 | 0x80000;
        var pinned = NativeMethods.OpenAt(parent, PolicyName, PathFlags);
        try
        {
            ThrowIfCancelled(isCancelled);
            if (pinned < 0)
            {
                // A dangling symlink can appear after the first lookup but before openat.
                // Its target may later appear outside the watched directory.
                hasLink = NeedsPolicyRecheck(hasLink, parent, statxAvailable, isCancelled);
                return null;
            }

            hasLink = true;
            return IsRegular(pinned, statxAvailable, isCancelled) ? ReadOpened(OpenPinned(parent, pinned, hooks, statxAvailable, isCancelled), statxAvailable, isCancelled, afterRead) : null;
        }
        finally
        {
            if (pinned >= 0)
            {
                _ = NativeMethods.Close(pinned);
            }
        }
    }

    /// <summary>Reopens a pinned policy through procfs, or directly if procfs is unavailable.</summary>
    /// <param name="parent">The borrowed parent descriptor.</param>
    /// <param name="pinned">The classified O_PATH descriptor.</param>
    /// <param name="hooks">Optional per-call test hooks.</param>
    /// <param name="statxAvailable">An optional test callback for metadata failure.</param>
    /// <param name="isCancelled">Whether the owning snapshot has been abandoned.</param>
    /// <returns>An owned readable descriptor or minus one.</returns>
    private static int OpenPinned(int parent, int pinned, TestHooks hooks, Func<bool>? statxAvailable, Func<bool>? isCancelled)
    {
        hooks.BeforeReopen?.Invoke();
        ThrowIfCancelled(isCancelled);
        var procDirectory = OpenProcDirectory(hooks.ProcAvailable, isCancelled);
        try
        {
            hooks.BeforeReadableOpen?.Invoke();
            ThrowIfCancelled(isCancelled);

            // Without procfs, opening a replaced special file remains possible.
            // O_NONBLOCK avoids FIFO hangs and identity is checked before reading.
            var reopened = OpenReadable(parent, pinned, procDirectory, hooks);
            try
            {
                ThrowIfCancelled(isCancelled);
                if (reopened >= 0 && procDirectory < 0 && !SameFile(pinned, reopened, statxAvailable, isCancelled))
                {
                    return -1;
                }

                var result = reopened;
                reopened = -1;
                return result;
            }
            finally
            {
                if (reopened >= 0)
                {
                    _ = NativeMethods.Close(reopened);
                }
            }
        }
        finally
        {
            if (procDirectory >= 0)
            {
                _ = NativeMethods.Close(procDirectory);
            }
        }
    }

    /// <summary>Opens the pinned policy or falls back to its name when procfs is unavailable.</summary>
    /// <param name="parent">The borrowed parent descriptor.</param>
    /// <param name="pinned">The classified policy descriptor.</param>
    /// <param name="procDirectory">The borrowed procfs directory descriptor, or minus one.</param>
    /// <param name="hooks">Optional test hooks.</param>
    /// <returns>The owned readable descriptor, or minus one.</returns>
    private static int OpenReadable(int parent, int pinned, int procDirectory, TestHooks hooks) =>
        procDirectory < 0
            ? NativeMethods.OpenAt(parent, PolicyName, 0x800 | 0x80000)
            : hooks.ReopenPinned?.Invoke() ?? NativeMethods.OpenAt(procDirectory, pinned.ToString(System.Globalization.CultureInfo.InvariantCulture), 0x800 | 0x80000);

    /// <summary>Compares the classified and reopened files before reading fallback data.</summary>
    /// <param name="pinned">The classified descriptor.</param>
    /// <param name="reopened">The readable descriptor.</param>
    /// <param name="statxAvailable">An optional test callback for metadata failure.</param>
    /// <param name="isCancelled">Whether the owning snapshot has been abandoned.</param>
    /// <returns>Whether both descriptors identify the same file.</returns>
    private static bool SameFile(int pinned, int reopened, Func<bool>? statxAvailable, Func<bool>? isCancelled) =>
        SameFileWithStatx(pinned, reopened, statxAvailable, isCancelled) ?? SameFileWithFStat(pinned, reopened, isCancelled);

    /// <summary>Compares descriptors using the Linux statx ABI when available.</summary>
    /// <param name="pinned">The classified descriptor.</param>
    /// <param name="reopened">The readable descriptor.</param>
    /// <param name="statxAvailable">An optional test callback for metadata failure.</param>
    /// <param name="isCancelled">Whether the owning snapshot has been abandoned.</param>
    /// <returns>Whether both descriptors identify the same file, or null when unavailable.</returns>
    private static bool? SameFileWithStatx(int pinned, int reopened, Func<bool>? statxAvailable, Func<bool>? isCancelled)
    {
        const int EmptyPath = 0x1000;
        const uint Inode = 0x0100;
        return TryStatx(pinned, string.Empty, EmptyPath, statxAvailable, isCancelled, out var first) &&
            TryStatx(reopened, string.Empty, EmptyPath, statxAvailable, isCancelled, out var second) &&
            (first.Mask & Inode) != 0 && (second.Mask & Inode) != 0
            ? first.Inode == second.Inode && first.DeviceMajor == second.DeviceMajor && first.DeviceMinor == second.DeviceMinor
            : null;
    }

    /// <summary>Compares Linux descriptor identity using supported libc stat layouts.</summary>
    /// <param name="pinned">The classified descriptor.</param>
    /// <param name="reopened">The readable descriptor.</param>
    /// <param name="isCancelled">Whether the owning snapshot has been abandoned.</param>
    /// <returns>Whether both descriptors identify the same file.</returns>
    private static bool SameFileWithFStat(int pinned, int reopened, Func<bool>? isCancelled)
    {
        ThrowIfCancelled(isCancelled);
        if (RuntimeInformation.ProcessArchitecture is not (Architecture.X64 or Architecture.Arm64))
        {
            return false;
        }

        var firstResult = NativeMethods.FStat(pinned, out var firstStat);
        ThrowIfCancelled(isCancelled);
        if (firstResult != 0)
        {
            return false;
        }

        var secondResult = NativeMethods.FStat(reopened, out var secondStat);
        ThrowIfCancelled(isCancelled);
        return secondResult == 0 && firstStat.Device == secondStat.Device && firstStat.Inode == secondStat.Inode;
    }

    /// <summary>Opens the process descriptor directory only if it is on procfs.</summary>
    /// <param name="available">An optional procfs availability callback.</param>
    /// <param name="isCancelled">Whether the owning snapshot has been abandoned.</param>
    /// <returns>An owned procfs directory descriptor or minus one.</returns>
    private static int OpenProcDirectory(Func<bool>? available, Func<bool>? isCancelled)
    {
        const int CurrentWorkingDirectory = -100;
        var directoryPathFlags = 0x200000 | 0x80000 | DirectoryFlag;
        const long ProcSuperMagic = 0x9fa0;
        var procAvailable = available?.Invoke() != false;
        ThrowIfCancelled(isCancelled);
        var procDirectory = !procAvailable
            ? -1
            : NativeMethods.OpenAt(CurrentWorkingDirectory, "/proc/self/fd", directoryPathFlags);
        try
        {
            ThrowIfCancelled(isCancelled);
            if (procDirectory >= 0)
            {
                var statResult = NativeMethods.FStatFs(procDirectory, out var fs);
                ThrowIfCancelled(isCancelled);
                if (statResult != 0 || fs.Type != ProcSuperMagic)
                {
                    return -1;
                }
            }

            var result = procDirectory;
            procDirectory = -1;
            return result;
        }
        finally
        {
            if (procDirectory >= 0)
            {
                _ = NativeMethods.Close(procDirectory);
            }
        }
    }

    /// <summary>Validates and reads an owned descriptor.</summary>
    /// <param name="descriptor">The owned descriptor, or minus one.</param>
    /// <param name="statxAvailable">An optional test callback for metadata failure.</param>
    /// <param name="isCancelled">Whether the owning snapshot has been abandoned.</param>
    /// <param name="afterRead">Optional action after each policy read.</param>
    /// <returns>The policy names or null.</returns>
    private static HashSet<string>? ReadOpened(int descriptor, Func<bool>? statxAvailable, Func<bool>? isCancelled, Action? afterRead)
    {
        try
        {
            ThrowIfCancelled(isCancelled);
            if (descriptor < 0)
            {
                return null;
            }

            if (descriptor == 0)
            {
                // SafeFileHandle treats zero as invalid even though it is a valid Unix descriptor.
                const int DuplicateCloseOnExec = 1030;
                var duplicate = NativeMethods.Fcntl(descriptor, DuplicateCloseOnExec, 1);
                _ = NativeMethods.Close(descriptor);
                descriptor = duplicate;
                ThrowIfCancelled(isCancelled);
                if (descriptor < 0)
                {
                    return null;
                }
            }

            var readable = descriptor;
            using var handle = new SafeFileHandle(readable, ownsHandle: true);
            descriptor = -1;
            if (!IsRegular(readable, statxAvailable, isCancelled))
            {
                return null;
            }

            try
            {
                using var stream = new FileStream(handle, FileAccess.Read);
                return ReadNames(stream, isCancelled, afterRead);
            }
            catch (IOException)
            {
                return null;
            }
            catch (UnauthorizedAccessException)
            {
                return null;
            }
        }
        finally
        {
            if (descriptor >= 0)
            {
                _ = NativeMethods.Close(descriptor);
            }
        }
    }

    /// <summary>Classifies the object referred to by a descriptor without opening it.</summary>
    /// <param name="descriptor">The descriptor to inspect.</param>
    /// <param name="statxAvailable">An optional test callback for metadata failure.</param>
    /// <param name="isCancelled">Whether the owning snapshot has been abandoned.</param>
    /// <returns>Whether the object is a regular file.</returns>
    private static bool IsRegular(int descriptor, Func<bool>? statxAvailable, Func<bool>? isCancelled)
    {
        const int EmptyPath = 0x1000;
        return TryStatx(descriptor, string.Empty, EmptyPath, statxAvailable, isCancelled, out var file) && (file.Mask & 1) != 0
            ? (file.Mode & 0xf000) == 0x8000
            : IsRegularWithFStat(descriptor, isCancelled);
    }

    /// <summary>Checks for an entry without following a potentially dangling policy link.</summary>
    /// <param name="parent">The borrowed parent descriptor.</param>
    /// <param name="statxAvailable">An optional test callback for metadata failure.</param>
    /// <param name="isCancelled">Whether the owning snapshot has been abandoned.</param>
    /// <returns>Whether the entry exists or its status is uncertain.</returns>
    private static bool PolicyMayExist(int parent, Func<bool>? statxAvailable, Func<bool>? isCancelled)
    {
        const int NoFollow = 0x100;
        const int NoSuchFile = 2;
        return TryStatx(parent, PolicyName, NoFollow, statxAvailable, isCancelled, out _) ||
            Marshal.GetLastPInvokeError() != NoSuchFile;
    }

    /// <summary>A known policy needs no second metadata lookup.</summary>
    /// <param name="hasLink">Whether the first lookup already requested rechecking.</param>
    /// <param name="parent">The borrowed parent descriptor.</param>
    /// <param name="statxAvailable">An optional test callback for metadata failure.</param>
    /// <param name="isCancelled">Whether the owning snapshot has been abandoned.</param>
    /// <returns>Whether periodic rechecking is needed.</returns>
    private static bool NeedsPolicyRecheck(bool hasLink, int parent, Func<bool>? statxAvailable, Func<bool>? isCancelled) =>
        hasLink || PolicyMayExist(parent, statxAvailable, isCancelled);

    /// <summary>Uses statx where available, allowing old libc, old kernels and syscall filters.</summary>
    /// <param name="descriptor">The parent or file descriptor.</param>
    /// <param name="name">The relative name or empty descriptor path.</param>
    /// <param name="flags">The lookup flags.</param>
    /// <param name="available">An optional failure injection callback.</param>
    /// <param name="isCancelled">Whether the owning snapshot has been abandoned.</param>
    /// <param name="result">The returned metadata.</param>
    /// <returns>Whether metadata was returned.</returns>
    private static bool TryStatx(int descriptor, string name, int flags, Func<bool>? available, Func<bool>? isCancelled, out Statx result)
    {
        const int FunctionNotImplemented = 38;
        result = default;
        ThrowIfCancelled(isCancelled);
        bool isAvailable;
        try
        {
            isAvailable = available?.Invoke() != false;
        }
        catch (EntryPointNotFoundException)
        {
            ThrowIfCancelled(isCancelled);
            Marshal.SetLastPInvokeError(FunctionNotImplemented);
            return false;
        }

        ThrowIfCancelled(isCancelled);
        if (!isAvailable)
        {
            Marshal.SetLastPInvokeError(FunctionNotImplemented);
            return false;
        }

        bool success;
        try
        {
            success = NativeMethods.Statx(descriptor, name, flags, 0x0101, out result) == 0;
        }
        catch (EntryPointNotFoundException)
        {
            ThrowIfCancelled(isCancelled);
            Marshal.SetLastPInvokeError(FunctionNotImplemented);
            return false;
        }

        ThrowIfCancelled(isCancelled);
        return success;
    }

    /// <summary>Checks the opened descriptor using the Linux x64 or Arm64 libc stat ABI.</summary>
    /// <param name="descriptor">The opened policy descriptor.</param>
    /// <param name="isCancelled">Whether the owning snapshot has been abandoned.</param>
    /// <returns>Whether the descriptor is a regular file.</returns>
    private static bool IsRegularWithFStat(int descriptor, Func<bool>? isCancelled)
    {
        // Both glibc and musl use these layouts. Other architectures retain statx.
        // never guess their stat layout or read a potentially blocking special file.
        var architecture = RuntimeInformation.ProcessArchitecture;
        ThrowIfCancelled(isCancelled);
        if (architecture is not (Architecture.X64 or Architecture.Arm64))
        {
            return false;
        }

        var statResult = NativeMethods.FStat(descriptor, out var metadata);
        ThrowIfCancelled(isCancelled);
        if (statResult != 0)
        {
            return false;
        }

        var mode = architecture == Architecture.X64 ? metadata.X64Mode : metadata.Arm64Mode;
        return (mode & 0xf000) == 0x8000;
    }

    /// <summary>Reads the initial length, or through EOF for zero-size regular pseudo-files, like GLib.</summary>
    /// <param name="stream">The opened regular file.</param>
    /// <param name="isCancelled">Whether the owning snapshot has been abandoned.</param>
    /// <param name="afterRead">Optional action after each policy read.</param>
    /// <returns>The literal representable names.</returns>
    private static HashSet<string> ReadNamesCore(Stream stream, Func<bool>? isCancelled, Action? afterRead)
    {
        ThrowIfCancelled(isCancelled);
        var names = new HashSet<string>(StringComparer.Ordinal);
        var line = new List<byte>();
        var buffer = new byte[4096];
        var overlong = false;
        var remaining = stream.Length is > 0 and var length ? length : long.MaxValue;
        int count;
        while (remaining > 0)
        {
            ThrowIfCancelled(isCancelled);
            count = stream.Read(buffer, 0, (int)Math.Min(remaining, buffer.Length));
            afterRead?.Invoke();
            ThrowIfCancelled(isCancelled);
            if (count == 0)
            {
                break;
            }

            remaining -= count;
            if (!ReadBuffer(buffer.AsSpan(0, count), names, line, ref overlong))
            {
                return names;
            }
        }

        AddName(names, line, overlong);
        return names;
    }

    /// <summary>Stops abandoned work without publishing a partial policy.</summary>
    /// <param name="isCancelled">Whether the owning snapshot has been abandoned.</param>
    private static void ThrowIfCancelled(Func<bool>? isCancelled)
    {
        var lastError = Marshal.GetLastPInvokeError();
        try
        {
            if (isCancelled?.Invoke() == true)
            {
                throw new OperationCanceledException();
            }
        }
        finally
        {
            Marshal.SetLastPInvokeError(lastError);
        }
    }

    /// <summary>Splits on LF and stops at the first NUL, like GLib's C-string split.</summary>
    /// <param name="buffer">The next file bytes.</param>
    /// <param name="names">Collected literal names.</param>
    /// <param name="line">The current token.</param>
    /// <param name="overlong">Whether this token cannot fit a Linux filename.</param>
    /// <returns>Whether more file bytes should be read.</returns>
    private static bool ReadBuffer(ReadOnlySpan<byte> buffer, HashSet<string> names, List<byte> line, ref bool overlong)
    {
        const byte Newline = 10;
        const int MaximumNameBytes = 255;
        foreach (var value in buffer)
        {
            if (value is 0 or Newline)
            {
                AddName(names, line, overlong);
                line.Clear();
                overlong = false;
                if (value == 0)
                {
                    return false;
                }
            }
            else if (line.Count < MaximumNameBytes)
            {
                line.Add(value);
            }
            else
            {
                overlong = true;
            }
        }

        return true;
    }

    /// <summary>Adds a literal filename token if it can match a representable directory entry.</summary>
    /// <param name="names">The collected names.</param>
    /// <param name="line">The current bytes.</param>
    /// <param name="overlong">Whether the token exceeds Linux's filename limit.</param>
    private static void AddName(HashSet<string> names, List<byte> line, bool overlong)
    {
        if (overlong || line.Count == 0)
        {
            return;
        }

        try
        {
            _ = names.Add(Utf8.GetString(CollectionsMarshal.AsSpan(line)));
        }
        catch (DecoderFallbackException)
        {
            // Invalid byte names cannot match any entry admitted by the strict directory decoder.
        }
    }

    /// <summary>The stable Linux statx header used to reject nonregular policy files.</summary>
    [StructLayout(LayoutKind.Explicit, Size = 256)]
    private readonly struct Statx
    {
        /// <summary>The returned field mask.</summary>
        [FieldOffset(0)]
        private readonly uint _mask;

        /// <summary>The entry's file mode.</summary>
        [FieldOffset(28)]
        private readonly ushort _mode;

        /// <summary>The file inode.</summary>
        [FieldOffset(32)]
        private readonly ulong _inode;

        /// <summary>The filesystem device major number.</summary>
        [FieldOffset(136)]
        private readonly uint _deviceMajor;

        /// <summary>The filesystem device minor number.</summary>
        [FieldOffset(140)]
        private readonly uint _deviceMinor;

        /// <summary>Gets the returned field mask.</summary>
        internal uint Mask => _mask;

        /// <summary>Gets the native file mode.</summary>
        internal ushort Mode => _mode;

        /// <summary>Gets the inode.</summary>
        internal ulong Inode => _inode;

        /// <summary>Gets the device major number.</summary>
        internal uint DeviceMajor => _deviceMajor;

        /// <summary>Gets the device minor number.</summary>
        internal uint DeviceMinor => _deviceMinor;
    }

    /// <summary>Oversized native stat storage for supported 64-bit Linux libc layouts.</summary>
    [StructLayout(LayoutKind.Explicit, Size = 256)]
    private readonly struct Stat
    {
        /// <summary>The filesystem device.</summary>
        [FieldOffset(0)]
        private readonly ulong _device;

        /// <summary>The file inode.</summary>
        [FieldOffset(8)]
        private readonly ulong _inode;

        /// <summary>The x64 mode field.</summary>
        [FieldOffset(24)]
        private readonly uint _x64Mode;

        /// <summary>The Arm64 mode field.</summary>
        [FieldOffset(16)]
        private readonly uint _arm64Mode;

        /// <summary>Gets the Linux x64 mode.</summary>
        internal uint X64Mode => _x64Mode;

        /// <summary>Gets the Linux Arm64 mode.</summary>
        internal uint Arm64Mode => _arm64Mode;

        /// <summary>Gets the filesystem device.</summary>
        internal ulong Device => _device;

        /// <summary>Gets the inode.</summary>
        internal ulong Inode => _inode;
    }

    /// <summary>Oversized Linux statfs storage; the filesystem type is its first native word.</summary>
    [StructLayout(LayoutKind.Explicit, Size = 256)]
    private readonly struct StatFs
    {
        /// <summary>The filesystem magic value.</summary>
        [FieldOffset(0)]
        private readonly nint _type;

        /// <summary>Gets the filesystem magic value.</summary>
        internal nint Type => _type;
    }

    /// <summary>Per-call hooks for exercising descriptor races and failures.</summary>
    internal sealed class TestHooks
    {
        /// <summary>Gets an empty immutable hook set for production reads.</summary>
        internal static TestHooks Empty { get; } = new();

        /// <summary>Gets the action after classification.</summary>
        internal Action? BeforeReopen { get; init; }

        /// <summary>Gets a callback simulating procfs availability.</summary>
        internal Func<bool>? ProcAvailable { get; init; }

        /// <summary>Gets a callback simulating a procfs reopen result.</summary>
        internal Func<int>? ReopenPinned { get; init; }

        /// <summary>Gets the action immediately before opening for reading.</summary>
        internal Action? BeforeReadableOpen { get; init; }
    }

    /// <summary>Native Linux calls with source-generated interop.</summary>
    private static partial class NativeMethods
    {
        /// <summary>Opens the policy file relative to its already-open parent.</summary>
        /// <param name="parent">The parent descriptor.</param>
        /// <param name="name">The literal child name.</param>
        /// <param name="flags">The open flags.</param>
        /// <returns>The owned descriptor or minus one.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libc", EntryPoint = "openat", StringMarshalling = StringMarshalling.Utf8)]
        internal static partial int OpenAt(int parent, string name, int flags);

        /// <summary>Reads the stable Linux metadata ABI.</summary>
        /// <param name="parent">The directory or file descriptor.</param>
        /// <param name="name">The relative name, or empty for the descriptor itself.</param>
        /// <param name="flags">Lookup flags.</param>
        /// <param name="mask">Requested fields.</param>
        /// <param name="result">The native metadata.</param>
        /// <returns>Zero on success.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libc", EntryPoint = "statx", StringMarshalling = StringMarshalling.Utf8, SetLastError = true)]
        internal static partial int Statx(int parent, string name, int flags, uint mask, out Statx result);

        /// <summary>Reads metadata for the opened descriptor on supported Linux ABIs.</summary>
        /// <param name="descriptor">The file descriptor.</param>
        /// <param name="result">The native stat buffer.</param>
        /// <returns>Zero on success.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libc", EntryPoint = "fstat")]
        internal static partial int FStat(int descriptor, out Stat result);

        /// <summary>Reads the filesystem type associated with a descriptor.</summary>
        /// <param name="descriptor">The filesystem descriptor.</param>
        /// <param name="result">The native statfs buffer.</param>
        /// <returns>Zero on success.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libc", EntryPoint = "fstatfs")]
        internal static partial int FStatFs(int descriptor, out StatFs result);

        /// <summary>Duplicates a descriptor with close-on-exec set.</summary>
        /// <param name="descriptor">The descriptor to duplicate.</param>
        /// <param name="command">The fcntl operation.</param>
        /// <param name="minimum">The minimum descriptor number.</param>
        /// <returns>The duplicate or minus one.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libc", EntryPoint = "fcntl")]
        internal static partial int Fcntl(int descriptor, int command, int minimum);

        /// <summary>Closes an owned descriptor.</summary>
        /// <param name="descriptor">The descriptor.</param>
        /// <returns>Zero on success.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libc", EntryPoint = "close")]
        internal static partial int Close(int descriptor);
    }
}

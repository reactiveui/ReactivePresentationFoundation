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
    /// <summary>The directory-local GTK policy filename.</summary>
    private const string PolicyName = ".hidden";

    /// <summary>Strict UTF-8 prevents malformed native names from aliasing representable names.</summary>
    private static readonly UTF8Encoding Utf8 = new(false, true);

    /// <summary>Reads a regular .hidden file relative to the enumerated parent.</summary>
    /// <param name="parent">The borrowed directory descriptor.</param>
    /// <param name="hasLink">Whether policy presence or uncertain metadata requires periodic rechecking.</param>
    /// <returns>The literal LF-separated names, or null when the policy file cannot be read.</returns>
    internal static HashSet<string>? Read(int parent, out bool hasLink) => ReadCore(parent, out hasLink, null, null);

    /// <summary>Reads with isolated metadata failure and replacement hooks.</summary>
    /// <param name="parent">The borrowed directory descriptor.</param>
    /// <param name="hasLink">Whether periodic policy rechecking is required.</param>
    /// <param name="statxAvailable">A callback that returns false or throws for unavailable statx.</param>
    /// <param name="beforeOpen">An action after entry metadata lookup and before opening.</param>
    /// <returns>The literal names or null when unreadable.</returns>
    internal static HashSet<string>? ReadForTesting(int parent, out bool hasLink, Func<bool> statxAvailable, Action? beforeOpen = null) =>
        ReadCore(parent, out hasLink, statxAvailable, beforeOpen);

    /// <summary>Opens and validates a regular Linux policy file.</summary>
    /// <param name="parent">The borrowed parent descriptor.</param>
    /// <param name="hasLink">Whether policy presence or uncertain metadata requires periodic rechecking.</param>
    /// <param name="statxAvailable">An optional test callback for metadata failure.</param>
    /// <param name="beforeOpen">An optional replacement test action.</param>
    /// <returns>The literal names or null when unreadable or unsupported.</returns>
    private static HashSet<string>? ReadCore(int parent, out bool hasLink, Func<bool>? statxAvailable, Action? beforeOpen)
    {
        const int EmptyPath = 0x1000;

        // Any observed policy needs rechecking: a regular entry can become a symlink
        // between this lookup and openat. Unknown metadata is conservative as well.
        hasLink = PolicyMayExist(parent, statxAvailable);
        beforeOpen?.Invoke();

        // Nonblocking open prevents a FIFO from occupying a snapshot worker indefinitely.
        const int OpenFlags = 0x800 | 0x80000;
        var descriptor = NativeMethods.OpenAt(parent, PolicyName, OpenFlags);
        if (descriptor < 0)
        {
            // A dangling symlink can appear after the first lookup but before openat.
            // Its target may later appear outside the watched directory.
            hasLink = NeedsPolicyRecheck(hasLink, parent, statxAvailable);
            return null;
        }

        hasLink = true;
        if (descriptor == 0)
        {
            // SafeFileHandle treats zero as invalid even though it is a valid Unix descriptor.
            const int DuplicateCloseOnExec = 1030;
            var duplicate = NativeMethods.Fcntl(descriptor, DuplicateCloseOnExec, 1);
            _ = NativeMethods.Close(descriptor);
            if (duplicate < 0)
            {
                return null;
            }

            descriptor = duplicate;
        }

        using var handle = new SafeFileHandle(descriptor, ownsHandle: true);
        var regular = TryStatx(descriptor, string.Empty, EmptyPath, statxAvailable, out var file) && (file.Mask & 1) != 0
            ? (file.Mode & 0xf000) == 0x8000
            : IsRegularWithFStat(descriptor);
        if (!regular)
        {
            return null;
        }

        try
        {
            using var stream = new FileStream(handle, FileAccess.Read);
            return ReadNames(stream);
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

    /// <summary>Checks for an entry without following a potentially dangling policy link.</summary>
    /// <param name="parent">The borrowed parent descriptor.</param>
    /// <param name="statxAvailable">An optional test callback for metadata failure.</param>
    /// <returns>Whether the entry exists or its status is uncertain.</returns>
    private static bool PolicyMayExist(int parent, Func<bool>? statxAvailable)
    {
        const int NoFollow = 0x100;
        const int NoSuchFile = 2;
        return TryStatx(parent, PolicyName, NoFollow, statxAvailable, out _) ||
            Marshal.GetLastPInvokeError() != NoSuchFile;
    }

    /// <summary>A known policy needs no second metadata lookup.</summary>
    /// <param name="hasLink">Whether the first lookup already requested rechecking.</param>
    /// <param name="parent">The borrowed parent descriptor.</param>
    /// <param name="statxAvailable">An optional test callback for metadata failure.</param>
    /// <returns>Whether periodic rechecking is needed.</returns>
    private static bool NeedsPolicyRecheck(bool hasLink, int parent, Func<bool>? statxAvailable) =>
        hasLink || PolicyMayExist(parent, statxAvailable);

    /// <summary>Uses statx where available, allowing old libc, old kernels and syscall filters.</summary>
    /// <param name="descriptor">The parent or file descriptor.</param>
    /// <param name="name">The relative name or empty descriptor path.</param>
    /// <param name="flags">The lookup flags.</param>
    /// <param name="available">An optional failure injection callback.</param>
    /// <param name="result">The returned metadata.</param>
    /// <returns>Whether metadata was returned.</returns>
    private static bool TryStatx(int descriptor, string name, int flags, Func<bool>? available, out Statx result)
    {
        const int FunctionNotImplemented = 38;
        result = default;
        try
        {
            if (available?.Invoke() == false)
            {
                Marshal.SetLastPInvokeError(FunctionNotImplemented);
                return false;
            }

            return NativeMethods.Statx(descriptor, name, flags, 1, out result) == 0;
        }
        catch (EntryPointNotFoundException)
        {
            Marshal.SetLastPInvokeError(FunctionNotImplemented);
            return false;
        }
    }

    /// <summary>Checks the opened descriptor using the Linux x64 or Arm64 libc stat ABI.</summary>
    /// <param name="descriptor">The opened policy descriptor.</param>
    /// <returns>Whether the descriptor is a regular file.</returns>
    private static bool IsRegularWithFStat(int descriptor)
    {
        // Both glibc and musl use these layouts. Other architectures retain statx.
        // never guess their stat layout or read a potentially blocking special file.
        var architecture = RuntimeInformation.ProcessArchitecture;
        if (architecture is not (Architecture.X64 or Architecture.Arm64) ||
            NativeMethods.FStat(descriptor, out var metadata) != 0)
        {
            return false;
        }

        var mode = architecture == Architecture.X64 ? metadata.X64Mode : metadata.Arm64Mode;
        return (mode & 0xf000) == 0x8000;
    }

    /// <summary>Reads the initial length, or through EOF for zero-size regular pseudo-files, like GLib.</summary>
    /// <param name="stream">The opened regular file.</param>
    /// <returns>The literal representable names.</returns>
    private static HashSet<string> ReadNames(Stream stream)
    {
        var names = new HashSet<string>(StringComparer.Ordinal);
        var line = new List<byte>();
        var buffer = new byte[4096];
        var overlong = false;
        var remaining = stream.Length is > 0 and var length ? length : long.MaxValue;
        int count;
        while (remaining > 0 && (count = stream.Read(buffer, 0, (int)Math.Min(remaining, buffer.Length))) != 0)
        {
            remaining -= count;
            if (!ReadBuffer(buffer.AsSpan(0, count), names, line, ref overlong))
            {
                return names;
            }
        }

        AddName(names, line, overlong);
        return names;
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

        /// <summary>Gets the returned field mask.</summary>
        internal uint Mask => _mask;

        /// <summary>Gets the native file mode.</summary>
        internal ushort Mode => _mode;
    }

    /// <summary>Oversized native stat storage for supported 64-bit Linux libc layouts.</summary>
    [StructLayout(LayoutKind.Explicit, Size = 256)]
    private readonly struct Stat
    {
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

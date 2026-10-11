// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Text;

namespace RPF.Platform;

/// <summary>Reads raw Unix names before converting them to managed filesystem paths.</summary>
internal static partial class UnixFolderDialogRootEntries
{
    /// <summary>The POSIX missing-file error.</summary>
    private const int NoEntry = 2;

    /// <summary>The POSIX interrupted-system-call error.</summary>
    private const int Interrupted = 4;

    /// <summary>Linux's too-many-symbolic-links error.</summary>
    private const int LinuxTooManyLinks = 40;

    /// <summary>Darwin's too-many-symbolic-links error.</summary>
    private const int DarwinTooManyLinks = 62;

    /// <summary>The filename offset in Linux's 64-bit directory entry.</summary>
    private const int LinuxNameOffset = 19;

    /// <summary>The filename offset in Darwin's 64-bit-inode directory entry.</summary>
    private const int DarwinNameOffset = 21;

    /// <summary>A decoder that rejects malformed filesystem names.</summary>
    private static readonly UTF8Encoding StrictUtf8 = new(false, true);

    /// <summary>Reads a sorted snapshot, ignoring names that cannot round-trip through .NET paths.</summary>
    /// <param name="folder">The directory to enumerate.</param>
    /// <param name="showHidden">Whether dot-prefixed and Darwin UF_HIDDEN entries are included.</param>
    /// <param name="children">The sorted child directories.</param>
    /// <param name="hasLinks">Whether visible links were encountered.</param>
    /// <param name="afterOpen">An optional action after opening the stream, used to test replacement races.</param>
    /// <param name="afterRead">An optional action after enumeration, used to test replacement races.</param>
    /// <param name="afterLinkFollow">An optional action after link resolution, used to test replacement races.</param>
    /// <returns>Whether enumeration succeeded or the folder was absent.</returns>
    internal static bool Read(string folder, bool showHidden, out string[] children, out bool hasLinks, Action? afterOpen = null, Action? afterRead = null, Action<string>? afterLinkFollow = null)
        => ReadCore(folder, showHidden, out children, out hasLinks, (true, afterOpen, afterRead, afterLinkFollow, null, null, null));

    /// <summary>Reads a snapshot that reports a missing parent as a failed enumeration.</summary>
    /// <param name="folder">The directory to enumerate.</param>
    /// <param name="showHidden">Whether dot-prefixed and Darwin UF_HIDDEN entries are included.</param>
    /// <param name="children">The sorted child directories.</param>
    /// <param name="hasLinks">Whether visible links were encountered.</param>
    /// <param name="afterOpen">An optional action after opening the stream.</param>
    /// <param name="afterRead">An optional action after enumeration.</param>
    /// <param name="afterLinkFollow">An optional action after resolving a link.</param>
    /// <returns>Whether the directory was enumerated successfully.</returns>
    internal static bool ReadExisting(
        string folder,
        bool showHidden,
        out string[] children,
        out bool hasLinks,
        Action? afterOpen = null,
        Action? afterRead = null,
        Action<string>? afterLinkFollow = null)
        => ReadCore(folder, showHidden, out children, out hasLinks, (false, afterOpen, afterRead, afterLinkFollow, null, null, null));

    /// <summary>Reads an existing directory with cooperative cancellation.</summary>
    /// <param name="folder">The directory to enumerate.</param>
    /// <param name="showHidden">Whether hidden entries are included.</param>
    /// <param name="isCancelled">Whether the owning snapshot has been abandoned.</param>
    /// <param name="afterPolicyRead">Optional test action after a policy read.</param>
    /// <param name="children">The sorted child directories.</param>
    /// <param name="hasLinks">Whether visible links were encountered.</param>
    /// <returns>Whether the directory was enumerated successfully.</returns>
    internal static bool ReadExistingCancellable(string folder, bool showHidden, Func<bool> isCancelled, Action? afterPolicyRead, out string[] children, out bool hasLinks)
        => ReadCore(folder, showHidden, out children, out hasLinks, (false, null, null, null, null, isCancelled, afterPolicyRead));

    /// <summary>Reads a GTK snapshot using the path-based fallback for test coverage.</summary>
    /// <param name="folder">The directory to enumerate.</param>
    /// <param name="showHidden">Whether dot-prefixed entries are included.</param>
    /// <param name="children">The sorted child directories.</param>
    /// <param name="hasLinks">Whether visible links were encountered.</param>
    /// <returns>Whether the directory was enumerated successfully.</returns>
    internal static bool ReadExistingFallbackForTesting(string folder, bool showHidden, out string[] children, out bool hasLinks)
        => ReadCore(folder, showHidden, out children, out hasLinks, (false, null, null, null, static (_, _) => UnixFolderSnapshotIdentity.Match.Unsupported, null, null));

    /// <summary>Reads an identity-checked snapshot using the caller's missing-directory policy.</summary>
    /// <param name="folder">The directory to enumerate.</param>
    /// <param name="showHidden">Whether dot-prefixed entries are included.</param>
    /// <param name="children">The sorted child directories.</param>
    /// <param name="hasLinks">Whether visible links were encountered.</param>
    /// <param name="options">The missing-directory policy and optional test actions.</param>
    /// <returns>Whether the snapshot meets the caller's completion policy.</returns>
    internal static bool ReadCore(
        string folder,
        bool showHidden,
        out string[] children,
        out bool hasLinks,
        (bool MissingIsSuccess, Action? AfterOpen, Action? AfterRead, Action<string>? AfterLinkFollow,
            Func<nint, string, UnixFolderSnapshotIdentity.Match>? Compare, Func<bool>? IsCancelled, Action? AfterPolicyRead) options)
    {
        Microsoft.Win32.UnixFileSystemPath.Validate(folder);
        ThrowIfCancelled(options.IsCancelled);
        hasLinks = false;
        var directory = Open(folder, options.IsCancelled, out var error);
        if (directory == 0)
        {
            ThrowIfCancelled(options.IsCancelled);
            children = [];
            return options.MissingIsSuccess && error == NoEntry;
        }

        var paths = new List<string>();
        var success = false;
        try
        {
            ThrowIfCancelled(options.IsCancelled);
            success = ReadOpenDirectory(directory, folder, showHidden, paths, out hasLinks, options);
        }
        finally
        {
            _ = NativeMethods.Close(directory);
        }

        paths.Sort(StringComparer.Ordinal);
        children = success ? [.. paths] : [];
        if (!success)
        {
            hasLinks = false;
        }

        return success;
    }

    /// <summary>Checks whether a final identity outcome is sufficient for the chosen classification mode.</summary>
    /// <param name="initial">The initial identity outcome.</param>
    /// <param name="final">The final identity outcome.</param>
    /// <returns>Whether the snapshot can be published.</returns>
    internal static bool AcceptFinalIdentity(UnixFolderSnapshotIdentity.Match initial, UnixFolderSnapshotIdentity.Match final) =>
        (initial == UnixFolderSnapshotIdentity.Match.Current && final == UnixFolderSnapshotIdentity.Match.Current) ||
        (initial == UnixFolderSnapshotIdentity.Match.Unsupported && final is UnixFolderSnapshotIdentity.Match.Current or UnixFolderSnapshotIdentity.Match.Unsupported);

    /// <summary>Decodes a borrowed, null-terminated raw filename strictly as UTF-8.</summary>
    /// <param name="entry">The native directory entry.</param>
    /// <param name="darwin">Whether the entry uses the Darwin layout.</param>
    /// <returns>The decoded name, or null for invalid bytes.</returns>
    internal static unsafe string? DecodeName(nint entry, bool darwin)
    {
        var offset = darwin ? DarwinNameOffset : LinuxNameOffset;
        try
        {
            return StrictUtf8.GetString(MemoryMarshal.CreateReadOnlySpanFromNullTerminated((byte*)entry + offset));
        }
        catch (DecoderFallbackException)
        {
            return null;
        }
    }

    /// <summary>Tests literal policy membership without case or whitespace normalization.</summary>
    /// <param name="name">The decoded entry name.</param>
    /// <param name="hidden">The optional directory policy.</param>
    /// <returns>Whether the policy lists this exact name.</returns>
    internal static bool IsListedHidden(string name, HashSet<string>? hidden) => hidden?.Contains(name) == true;

    /// <summary>Reads and validates a snapshot from an already-open directory.</summary>
    /// <param name="directory">The open stream.</param>
    /// <param name="folder">The directory path.</param>
    /// <param name="showHidden">Whether hidden entries are included.</param>
    /// <param name="paths">The collected directory paths.</param>
    /// <param name="hasLinks">Whether visible links were encountered.</param>
    /// <param name="options">The missing-directory policy and optional test actions.</param>
    /// <returns>Whether the identity and enumeration remained valid.</returns>
    private static bool ReadOpenDirectory(
        nint directory,
        string folder,
        bool showHidden,
        List<string> paths,
        out bool hasLinks,
        (bool MissingIsSuccess, Action? AfterOpen, Action? AfterRead, Action<string>? AfterLinkFollow,
            Func<nint, string, UnixFolderSnapshotIdentity.Match>? Compare, Func<bool>? IsCancelled, Action? AfterPolicyRead) options)
    {
        hasLinks = false;
        ThrowIfCancelled(options.IsCancelled);
        var initial = options.Compare?.Invoke(directory, folder) ?? UnixFolderSnapshotIdentity.CompareCancellable(directory, folder, options.IsCancelled);
        ThrowIfCancelled(options.IsCancelled);
        if (initial is not (UnixFolderSnapshotIdentity.Match.Current or UnixFolderSnapshotIdentity.Match.Unsupported))
        {
            return false;
        }

        options.AfterOpen?.Invoke();
        ThrowIfCancelled(options.IsCancelled);
        var success = ReadEntries(
            directory,
            folder,
            showHidden,
            initial == UnixFolderSnapshotIdentity.Match.Current,
            paths,
            out hasLinks,
            (options.AfterLinkFollow, options.IsCancelled, options.AfterPolicyRead));
        options.AfterRead?.Invoke();
        ThrowIfCancelled(options.IsCancelled);
        if (!success)
        {
            return false;
        }

        var identity = options.Compare?.Invoke(directory, folder) ?? UnixFolderSnapshotIdentity.CompareCancellable(directory, folder, options.IsCancelled);
        ThrowIfCancelled(options.IsCancelled);
        return AcceptFinalIdentity(initial, identity);
    }

    /// <summary>Opens a directory, retrying an interrupted native operation.</summary>
    /// <param name="folder">The managed path.</param>
    /// <param name="isCancelled">Whether the owning snapshot has ended.</param>
    /// <param name="error">The last error when opening fails.</param>
    /// <returns>The native directory stream or zero.</returns>
    private static nint Open(string folder, Func<bool>? isCancelled, out int error)
    {
        nint directory;
        do
        {
            ThrowIfCancelled(isCancelled);
            directory = OperatingSystem.IsMacOS() && RuntimeInformation.ProcessArchitecture == Architecture.X64
                ? NativeMethods.OpenDarwin64(folder)
                : NativeMethods.Open(folder);
            error = Marshal.GetLastPInvokeError();
        }
        while (directory == 0 && error == Interrupted);

        return directory;
    }

    /// <summary>Enumerates native entries and classifies representable names.</summary>
    /// <param name="directory">The open stream.</param>
    /// <param name="folder">The parent path.</param>
    /// <param name="showHidden">Whether dot-prefixed names are included.</param>
    /// <param name="relative">Whether entries can be classified relative to the stream.</param>
    /// <param name="paths">Receives child directories.</param>
    /// <param name="hasLinks">Whether a visible link was observed.</param>
    /// <param name="options">The cancellation callback and optional test actions.</param>
    /// <returns>Whether the stream and classifications succeeded.</returns>
    private static bool ReadEntries(
        nint directory,
        string folder,
        bool showHidden,
        bool relative,
        List<string> paths,
        out bool hasLinks,
        (Action<string>? AfterLinkFollow, Func<bool>? IsCancelled, Action? AfterPolicyRead) options)
    {
        hasLinks = false;
        var descriptor = GetReadDescriptor(directory, relative);
        if (relative && descriptor < 0)
        {
            return false;
        }

        var darwin = OperatingSystem.IsMacOS();
        HashSet<string>? hidden = null;
        if (!showHidden && OperatingSystem.IsLinux())
        {
            hidden = GtkHiddenFile.Read(descriptor, out hasLinks, options.IsCancelled, options.AfterPolicyRead);
        }
        while (true)
        {
            ThrowIfCancelled(options.IsCancelled);
            var entry = ReadEntryWithError(directory, options.IsCancelled, out var error);
            ThrowIfCancelled(options.IsCancelled);
            if (entry == 0)
            {
                return error == 0;
            }

            var name = DecodeName(entry, darwin);
            if (!IsVisible(name, showHidden, hidden))
            {
                continue;
            }

            var path = Path.Combine(folder, name);
            var classified = relative
                ? TryAddRelative(descriptor, directory, folder, name, paths, ref hasLinks, (showHidden, options.AfterLinkFollow, options.IsCancelled))
                : TryAdd(path, showHidden, paths, ref hasLinks, options.IsCancelled);
            if (!classified)
            {
                return false;
            }
        }
    }

    /// <summary>Abandons a snapshot without returning partial directory entries.</summary>
    /// <param name="isCancelled">Whether the owning snapshot has ended.</param>
    private static void ThrowIfCancelled(Func<bool>? isCancelled)
    {
        if (isCancelled?.Invoke() != true)
        {
            return;
        }

        throw new OperationCanceledException();
    }

    /// <summary>Obtains a descriptor only for relative classification or Linux policy reading.</summary>
    /// <param name="directory">The open native stream.</param>
    /// <param name="relative">Whether classification uses the descriptor.</param>
    /// <returns>The borrowed descriptor, or minus one for Darwin's path fallback.</returns>
    private static int GetReadDescriptor(nint directory, bool relative) =>
        relative || OperatingSystem.IsLinux() ? UnixFolderSnapshotIdentity.GetDescriptor(directory) : -1;

    /// <summary>Checks whether a decoded name should be considered for the tree.</summary>
    /// <param name="name">The decoded child name.</param>
    /// <param name="showHidden">Whether dot-prefixed names are shown.</param>
    /// <param name="hidden">The optional literal hidden-name list.</param>
    /// <returns>Whether the name is visible.</returns>
    private static bool IsVisible([NotNullWhen(true)] string? name, bool showHidden, HashSet<string>? hidden) =>
        name is not (null or "." or "..") && (showHidden || (!name.StartsWith('.') && !IsListedHidden(name, hidden)));

    /// <summary>Adds a child classified relative to its already-open parent.</summary>
    /// <param name="descriptor">The borrowed parent descriptor.</param>
    /// <param name="directory">The borrowed directory stream.</param>
    /// <param name="parent">The lexical parent path.</param>
    /// <param name="name">The decoded child name.</param>
    /// <param name="paths">The collected directory paths.</param>
    /// <param name="hasLinks">Whether a visible link was observed.</param>
    /// <param name="options">The hidden-entry policy and optional test action after resolving a link.</param>
    /// <returns>Whether classification succeeded.</returns>
    private static bool TryAddRelative(
        int descriptor,
        nint directory,
        string parent,
        string name,
        List<string> paths,
        ref bool hasLinks,
        (bool ShowHidden, Action<string>? AfterLinkFollow, Func<bool>? IsCancelled) options)
    {
        if (!UnixFolderSnapshotIdentity.TryClassifyCancellable(descriptor, directory, parent, name, out var isDirectory, out var isLink, options))
        {
            return false;
        }

        hasLinks |= isLink;
        if (!isDirectory)
        {
            return true;
        }

        paths.Add(Path.Combine(parent, name));
        return true;
    }

    /// <summary>Reads one native directory entry.</summary>
    /// <param name="directory">The stream.</param>
    /// <returns>A borrowed entry or zero.</returns>
    private static nint ReadEntry(nint directory)
    {
        if (OperatingSystem.IsLinux())
        {
            return NativeMethods.ReadLinux64(directory);
        }

        return RuntimeInformation.ProcessArchitecture == Architecture.X64
            ? NativeMethods.ReadDarwin64(directory)
            : NativeMethods.ReadDarwin(directory);
    }

    /// <summary>Reads an entry while preserving its error before invoking managed callbacks.</summary>
    /// <param name="directory">The open directory stream.</param>
    /// <param name="isCancelled">Whether the owning snapshot has been abandoned.</param>
    /// <param name="error">The native error when no entry is returned.</param>
    /// <returns>The borrowed directory entry, or zero.</returns>
    private static nint ReadEntryWithError(nint directory, Func<bool>? isCancelled, out int error)
    {
        nint entry;
        do
        {
            entry = ReadEntry(directory);
            error = entry == 0 ? Marshal.GetLastPInvokeError() : 0;
            if (entry == 0 && error == Interrupted)
            {
                ThrowIfCancelled(isCancelled);
            }
        }
        while (entry == 0 && error == Interrupted);

        return entry;
    }

    /// <summary>Adds a directory while preserving uncertainty from failed attribute reads.</summary>
    /// <remarks>This unsupported-identity fallback is path-based and cannot detect parent replacement races.</remarks>
    /// <param name="path">The decoded entry path.</param>
    /// <param name="showHidden">Whether hidden entries are included.</param>
    /// <param name="paths">The child directory list.</param>
    /// <param name="hasLinks">Whether a visible link was observed.</param>
    /// <param name="isCancelled">Whether the owning snapshot has been abandoned.</param>
    /// <returns>Whether the entry was classified or disappeared.</returns>
    private static bool TryAdd(string path, bool showHidden, List<string> paths, ref bool hasLinks, Func<bool>? isCancelled)
    {
        try
        {
            ThrowIfCancelled(isCancelled);
            if (!TryGetFallbackAttributes(path, showHidden, isCancelled, out var attributes))
            {
                return false;
            }

            var link = (attributes & FileAttributes.ReparsePoint) != 0;
            hasLinks |= link;
            if (link && (attributes & FileAttributes.Directory) == 0)
            {
                ThrowIfCancelled(isCancelled);
                var target = File.ResolveLinkTarget(path, returnFinalTarget: true);
                ThrowIfCancelled(isCancelled);
                if (target is null)
                {
                    return false;
                }

                attributes = File.GetAttributes(target.FullName);
            }

            if ((attributes & FileAttributes.Directory) != 0)
            {
                paths.Add(path);
            }

            return true;
        }
        catch (FileNotFoundException)
        {
            return true;
        }
        catch (DirectoryNotFoundException)
        {
            return true;
        }
        catch (IOException)
        {
            return HasLinkCycle(path, isCancelled);
        }
        catch (UnauthorizedAccessException)
        {
            return false;
        }
    }

    /// <summary>Reads fallback attributes, clearing the directory bit for hidden entries.</summary>
    /// <param name="path">The lexical entry path.</param>
    /// <param name="showHidden">Whether visibility filtering is disabled.</param>
    /// <param name="isCancelled">Whether the owning snapshot has been abandoned.</param>
    /// <param name="attributes">The entry attributes or zero for a hidden entry.</param>
    /// <returns>Whether visibility and attributes could be determined.</returns>
    private static bool TryGetFallbackAttributes(string path, bool showHidden, Func<bool>? isCancelled, out FileAttributes attributes)
    {
        attributes = File.GetAttributes(path);
        ThrowIfCancelled(isCancelled);
        if (!OperatingSystem.IsMacOS() || showHidden)
        {
            return true;
        }

        if (!UnixFolderSnapshotIdentity.TryGetPathVisibility(path, isCancelled, out var visible))
        {
            return false;
        }

        attributes = visible && (attributes & FileAttributes.Hidden) == 0 ? attributes : 0;
        return true;
    }

    /// <summary>Distinguishes a non-navigable link cycle from an uncertain filesystem error.</summary>
    /// <param name="path">The entry path.</param>
    /// <param name="isCancelled">Whether the owning snapshot has been abandoned.</param>
    /// <returns>Whether native resolution reports too many symbolic links.</returns>
    private static bool HasLinkCycle(string path, Func<bool>? isCancelled)
    {
        ThrowIfCancelled(isCancelled);
        var resolved = NativeMethods.ResolvePath(path, 0);
        if (resolved == 0)
        {
            var error = Marshal.GetLastPInvokeError();
            ThrowIfCancelled(isCancelled);
            return error == (OperatingSystem.IsLinux() ? LinuxTooManyLinks : DarwinTooManyLinks);
        }

        try
        {
            ThrowIfCancelled(isCancelled);
            return false;
        }
        finally
        {
            NativeMethods.Free(resolved);
        }
    }

    /// <summary>Native POSIX directory stream operations.</summary>
    private static partial class NativeMethods
    {
        /// <summary>Opens a directory stream.</summary>
        /// <param name="path">The UTF-8 filesystem path.</param>
        /// <returns>The stream or zero.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libc", EntryPoint = "opendir", StringMarshalling = StringMarshalling.Utf8, SetLastError = true)]
        internal static partial nint Open(string path);

        /// <summary>Opens a 64-bit-inode Darwin directory stream on Intel.</summary>
        /// <param name="path">The UTF-8 filesystem path.</param>
        /// <returns>The stream or zero.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libc", EntryPoint = "opendir$INODE64", StringMarshalling = StringMarshalling.Utf8, SetLastError = true)]
        internal static partial nint OpenDarwin64(string path);

        /// <summary>Reads a Linux 64-bit directory entry.</summary>
        /// <param name="directory">The stream.</param>
        /// <returns>The borrowed entry or zero.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libc", EntryPoint = "readdir64", SetLastError = true)]
        internal static partial nint ReadLinux64(nint directory);

        /// <summary>Reads a Darwin directory entry on ARM.</summary>
        /// <param name="directory">The stream.</param>
        /// <returns>The borrowed entry or zero.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libc", EntryPoint = "readdir", SetLastError = true)]
        internal static partial nint ReadDarwin(nint directory);

        /// <summary>Reads a Darwin 64-bit-inode entry on Intel.</summary>
        /// <param name="directory">The stream.</param>
        /// <returns>The borrowed entry or zero.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libc", EntryPoint = "readdir$INODE64", SetLastError = true)]
        internal static partial nint ReadDarwin64(nint directory);

        /// <summary>Closes a directory stream.</summary>
        /// <param name="directory">The stream.</param>
        /// <returns>Zero on success.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libc", EntryPoint = "closedir")]
        internal static partial int Close(nint directory);

        /// <summary>Resolves a path using a native allocated buffer.</summary>
        /// <param name="path">The UTF-8 path.</param>
        /// <param name="buffer">Zero to request an allocated buffer.</param>
        /// <returns>The resolved path or zero.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libc", EntryPoint = "realpath", StringMarshalling = StringMarshalling.Utf8, SetLastError = true)]
        internal static partial nint ResolvePath(string path, nint buffer);

        /// <summary>Frees the buffer allocated by native path resolution.</summary>
        /// <param name="buffer">The native buffer.</param>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libc", EntryPoint = "free")]
        internal static partial void Free(nint buffer);
    }
}

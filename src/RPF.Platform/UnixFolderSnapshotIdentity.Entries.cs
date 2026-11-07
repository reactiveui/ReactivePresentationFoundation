// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Platform;

/// <summary>Compares and classifies entries relative to an open directory stream.</summary>
internal static partial class UnixFolderSnapshotIdentity
{
    /// <summary>The Darwin flag requesting that an entry be hidden in a GUI.</summary>
    internal const uint DarwinHidden = 0x00008000;

    /// <summary>The file type bit mask.</summary>
    private const ushort TypeMask = 0xf000;

    /// <summary>The directory file type.</summary>
    private const ushort DirectoryType = 0x4000;

    /// <summary>The symbolic-link file type.</summary>
    private const ushort LinkType = 0xa000;

    /// <summary>The Unix interrupted-system-call error.</summary>
    private const int Interrupted = 4;

    /// <summary>Reads no-follow native identity.</summary>
    /// <param name="metadata">The entry metadata.</param>
    /// <param name="error">The native errno.</param>
    /// <returns>Whether the read succeeded.</returns>
    internal delegate bool MetadataReader(out EntryMetadata metadata, out int error);

    /// <summary>Reads no-follow Finder flags.</summary>
    /// <param name="flags">The Finder flags.</param>
    /// <param name="error">The native errno.</param>
    /// <returns>Whether the read succeeded.</returns>
    internal delegate bool FinderReader(out ushort flags, out int error);

    /// <summary>Retries interrupted Finder information reads without hiding other native errors.</summary>
    /// <param name="read">The Finder information query.</param>
    /// <param name="isCancelled">Whether the owning snapshot has been abandoned.</param>
    /// <param name="flags">The returned Finder flags.</param>
    /// <param name="error">The captured native error.</param>
    /// <returns>Whether the flags were obtained or unsupported.</returns>
    internal static bool RetryFinderRead(FinderReader read, Func<bool>? isCancelled, out ushort flags, out int error)
    {
        bool success;
        do
        {
            success = read(out flags, out error);
            if (!success && error == Interrupted)
            {
                ThrowIfCancelled(isCancelled);
            }
        }
        while (!success && error == Interrupted);

        return success;
    }

    /// <summary>Classifies one name relative to the open directory descriptor.</summary>
    /// <param name="descriptor">The borrowed parent descriptor.</param>
    /// <param name="directory">The borrowed directory stream.</param>
    /// <param name="parent">The lexical parent path.</param>
    /// <param name="name">The strictly decoded child name.</param>
    /// <param name="isDirectory">Whether it resolves to a directory.</param>
    /// <param name="isLink">Whether the entry itself is a link.</param>
    /// <param name="options">The hidden-entry policy and optional test action after resolving a link.</param>
    /// <returns>Whether the entry was classified or disappeared.</returns>
    internal static bool TryClassify(int descriptor, nint directory, string parent, string name, out bool isDirectory, out bool isLink, (bool ShowHidden, Action<string>? AfterLinkFollow) options) =>
        TryClassifyCancellable(descriptor, directory, parent, name, out isDirectory, out isLink, (options.ShowHidden, options.AfterLinkFollow, null));

    /// <summary>Classifies one name with cooperative cancellation between native operations.</summary>
    /// <param name="descriptor">The borrowed parent descriptor.</param>
    /// <param name="directory">The borrowed directory stream.</param>
    /// <param name="parent">The lexical parent path.</param>
    /// <param name="name">The strictly decoded child name.</param>
    /// <param name="isDirectory">Whether it resolves to a directory.</param>
    /// <param name="isLink">Whether the entry itself is a link.</param>
    /// <param name="options">The visibility policy, optional link action, and cancellation predicate.</param>
    /// <returns>Whether the entry was classified or disappeared.</returns>
    internal static bool TryClassifyCancellable(
        int descriptor,
        nint directory,
        string parent,
        string name,
        out bool isDirectory,
        out bool isLink,
        (bool ShowHidden, Action<string>? AfterLinkFollow, Func<bool>? IsCancelled) options)
    {
        isDirectory = false;
        isLink = false;
        try
        {
            ThrowIfCancelled(options.IsCancelled);
            if (!TryGetMetadata(descriptor, name, follow: false, out var entry, out var error, !options.ShowHidden, options.IsCancelled))
            {
                return IsGone(error, followingLink: false);
            }

            if (!IsVisible(entry, options.ShowHidden))
            {
                return true;
            }

            isLink = (entry.Mode & TypeMask) == LinkType;
            var mode = entry.Mode;
            if (isLink && !TryFollowLink(directory, parent, name, entry, (options.AfterLinkFollow, !options.ShowHidden, options.IsCancelled), out mode, out error))
            {
                return IsGone(error, followingLink: true);
            }

            isDirectory = (mode & TypeMask) == DirectoryType;
            return true;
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

    /// <summary>Tests visibility using the entry's own flags, before any link target is read.</summary>
    /// <param name="entry">The no-follow metadata.</param>
    /// <param name="showHidden">Whether hidden entries are included.</param>
    /// <returns>Whether the entry is visible.</returns>
    internal static bool IsVisible(in EntryMetadata entry, bool showHidden) => showHidden || ((entry.Flags & DarwinHidden) == 0 && (entry.FinderFlags & 0x4000) == 0);

    /// <summary>Reads entry visibility for the path-based Darwin fallback without following the final link.</summary>
    /// <param name="path">The absolute path.</param>
    /// <param name="isCancelled">Whether the owning snapshot has been abandoned.</param>
    /// <param name="visible">Whether the entry is visible.</param>
    /// <returns>Whether visibility could be determined.</returns>
    internal static bool TryGetPathVisibility(string path, Func<bool>? isCancelled, out bool visible)
    {
        // Darwin AT_FDCWD; absolute paths ignore the descriptor.
        const int CurrentDirectory = -2;
        visible = false;
        try
        {
            var success = TryGetFinderMetadata(CurrentDirectory, path, isCancelled, out var finderFlags, out var error);
            visible = success && (finderFlags & 0x4000) == 0;
            return success || IsGone(error, followingLink: false);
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

    /// <summary>Checks both entry identity and Finder flags around two no-follow attribute reads.</summary>
    /// <param name="metadata">The entry identity, enriched with stable Finder flags.</param>
    /// <param name="readMetadata">The no-follow identity reader.</param>
    /// <param name="readFinder">The no-follow Finder reader.</param>
    /// <param name="error">The native error, or zero for a detected change.</param>
    /// <returns>Whether the entry remained consistent across the reads.</returns>
    internal static bool TryReadFinderMetadata(ref EntryMetadata metadata, MetadataReader readMetadata, FinderReader readFinder, out int error) =>
        TryReadFinderMetadataCancellable(ref metadata, readMetadata, readFinder, null, out error);

    /// <summary>Reads Finder metadata while checking for cancellation between reads.</summary>
    /// <param name="metadata">The entry identity, enriched with stable Finder flags.</param>
    /// <param name="readMetadata">The no-follow identity reader.</param>
    /// <param name="readFinder">The no-follow Finder reader.</param>
    /// <param name="isCancelled">Whether the owning snapshot has been abandoned.</param>
    /// <param name="error">The native error, or zero for a detected change.</param>
    /// <returns>Whether the entry remained consistent across the reads.</returns>
    internal static bool TryReadFinderMetadataCancellable(ref EntryMetadata metadata, MetadataReader readMetadata, FinderReader readFinder, Func<bool>? isCancelled, out int error)
    {
        ThrowIfCancelled(isCancelled);
        var success = readFinder(out var finderFlags, out error);
        ThrowIfCancelled(isCancelled);
        if (!success)
        {
            return false;
        }

        success = readMetadata(out var current, out error);
        ThrowIfCancelled(isCancelled);
        if (!success)
        {
            return false;
        }

        success = readFinder(out var currentFinderFlags, out error);
        ThrowIfCancelled(isCancelled);
        if (!success)
        {
            return false;
        }

        success = readMetadata(out var final, out error);
        ThrowIfCancelled(isCancelled);
        if (!success)
        {
            return false;
        }

        if (current != metadata || final != metadata || currentFinderFlags != finderFlags)
        {
            error = 0;
            return false;
        }

        metadata = metadata with { FinderFlags = finderFlags };
        return true;
    }

    /// <summary>Follows a link only while the stream still identifies its lexical parent.</summary>
    /// <param name="directory">The borrowed directory stream.</param>
    /// <param name="parent">The lexical parent path.</param>
    /// <param name="name">The link name.</param>
    /// <param name="entry">The original link identity.</param>
    /// <param name="options">Optional test action and whether Finder visibility is needed.</param>
    /// <param name="mode">The target's native mode.</param>
    /// <param name="error">The native error, or zero when the parent changed.</param>
    /// <returns>Whether the target type was read while the parent identity remained current.</returns>
    private static bool TryFollowLink(
        nint directory,
        string parent,
        string name,
        in EntryMetadata entry,
        (Action<string>? AfterLinkFollow, bool ReadFinder, Func<bool>? IsCancelled) options,
        out ushort mode,
        out int error)
    {
        mode = 0;
        error = 0;
        ThrowIfCancelled(options.IsCancelled);
        if (CompareCancellable(directory, parent, options.IsCancelled) != Match.Current)
        {
            return false;
        }

        ThrowIfCancelled(options.IsCancelled);
        var descriptor = GetDescriptor(directory);
        ThrowIfCancelled(options.IsCancelled);
        var success = TryGetMetadata(descriptor, name, follow: true, out var target, out var followError, readFinder: true, isCancelled: options.IsCancelled);
        ThrowIfCancelled(options.IsCancelled);
        options.AfterLinkFollow?.Invoke(name);
        ThrowIfCancelled(options.IsCancelled);
        if (TryGetMetadata(descriptor, name, follow: false, out var current, out _, options.ReadFinder, options.IsCancelled) &&
            current == entry && CompareCancellable(directory, parent, options.IsCancelled) == Match.Current)
        {
            mode = target.Mode;
            error = followError;
            return success;
        }

        error = 0;
        return false;
    }

    /// <summary>Queries the type of a child relative to its open parent.</summary>
    /// <param name="descriptor">The borrowed parent descriptor.</param>
    /// <param name="name">The child name.</param>
    /// <param name="follow">Whether to follow the final symbolic link.</param>
    /// <param name="metadata">The returned native type and identity.</param>
    /// <param name="error">The native failure code, or zero if data is incomplete.</param>
    /// <param name="readFinder">Whether Finder visibility is required.</param>
    /// <param name="isCancelled">Whether the owning snapshot has been abandoned.</param>
    /// <returns>Whether a file type was returned.</returns>
    private static bool TryGetMetadata(int descriptor, string name, bool follow, out EntryMetadata metadata, out int error, bool readFinder, Func<bool>? isCancelled)
    {
        ThrowIfCancelled(isCancelled);
        var success = TryGetBasicMetadata(descriptor, name, follow, isCancelled, out metadata, out error);
        ThrowIfCancelled(isCancelled);
        return !success || follow || !readFinder || !OperatingSystem.IsMacOS() ? success : TryReadFinderMetadataCancellable(
            ref metadata,
            (out EntryMetadata current, out int nativeError) => TryGetBasicMetadata(descriptor, name, follow: false, isCancelled, out current, out nativeError),
            (out ushort flags, out int nativeError) => TryGetFinderMetadata(descriptor, name, isCancelled, out flags, out nativeError),
            isCancelled,
            out error);
    }

    /// <summary>Reads native type and identity without Finder metadata.</summary>
    /// <param name="descriptor">The parent descriptor.</param>
    /// <param name="name">The child name or absolute path.</param>
    /// <param name="follow">Whether the final link is followed.</param>
    /// <param name="isCancelled">Whether the owning snapshot has been abandoned.</param>
    /// <param name="metadata">The native metadata.</param>
    /// <param name="error">The native error or zero for incomplete data.</param>
    /// <returns>Whether metadata was read.</returns>
    private static bool TryGetBasicMetadata(int descriptor, string name, bool follow, Func<bool>? isCancelled, out EntryMetadata metadata, out int error)
    {
        const int DarwinNoFollow = 0x0020;
        if (OperatingSystem.IsLinux())
        {
            return TryGetLinuxMetadata(descriptor, name, follow, isCancelled, out metadata, out error);
        }

        var flags = follow ? 0 : DarwinNoFollow;
        DarwinStat result = default;
        var status = RetryInterrupted(
            () => RuntimeInformation.ProcessArchitecture == Architecture.X64
                ? NativeMethods.FStatAtDarwin64(descriptor, name, out result, flags)
                : NativeMethods.FStatAtDarwin(descriptor, name, out result, flags),
            isCancelled,
            out error);
        if (status == 0)
        {
            metadata = new(result.Mode, unchecked((uint)result.Device), 0, result.Inode, result.Flags);
            error = 0;
            return true;
        }

        metadata = default;
        return false;
    }

    /// <summary>Reads Finder information with interruption handling.</summary>
    /// <param name="descriptor">The borrowed parent descriptor.</param>
    /// <param name="name">The child name or absolute path.</param>
    /// <param name="isCancelled">Whether the owning snapshot has been abandoned.</param>
    /// <param name="flags">The returned Finder flags.</param>
    /// <param name="error">The captured native error.</param>
    /// <returns>Whether the flags were obtained or unsupported.</returns>
    private static bool TryGetFinderMetadata(int descriptor, string name, Func<bool>? isCancelled, out ushort flags, out int error) =>
        RetryFinderRead((out ushort value, out int nativeError) => DarwinFinderVisibility.TryRead(descriptor, name, out value, out nativeError), isCancelled, out flags, out error);

    /// <summary>Queries a Linux entry type and, for links, identity.</summary>
    /// <param name="descriptor">The parent descriptor.</param>
    /// <param name="name">The child name.</param>
    /// <param name="follow">Whether to follow links.</param>
    /// <param name="isCancelled">Whether the owning snapshot has been abandoned.</param>
    /// <param name="metadata">The returned metadata.</param>
    /// <param name="error">The native error or zero for incomplete data.</param>
    /// <returns>Whether the required metadata was returned.</returns>
    private static bool TryGetLinuxMetadata(int descriptor, string name, bool follow, Func<bool>? isCancelled, out EntryMetadata metadata, out int error)
    {
        const int NoFollow = 0x0100;
        const int NoAutomount = 0x0800;
        const uint Type = 0x0001;
        const uint Inode = 0x0100;
        var flags = NoAutomount | (follow ? 0 : NoFollow);
        var fields = follow ? Type : Type | Inode;
        LinuxStatx result = default;
        if (RetryInterrupted(() => NativeMethods.Statx(descriptor, name, flags, fields, out result), isCancelled, out error) != 0)
        {
            metadata = default;
            return false;
        }

        metadata = new(result.Mode, result.DeviceMajor, result.DeviceMinor, result.Inode, 0);
        error = 0;
        var required = !follow && (result.Mode & TypeMask) == LinkType ? fields : Type;
        return (result.Mask & required) == required;
    }

    /// <summary>Recognizes a removed entry, dangling link or non-navigable link cycle.</summary>
    /// <param name="error">The native failure code.</param>
    /// <param name="followingLink">Whether the failed query followed a link.</param>
    /// <returns>Whether the entry can be skipped.</returns>
    private static bool IsGone(int error, bool followingLink)
    {
        const int NoEntry = 2;
        const int NotDirectory = 20;
        const int LinuxTooManyLinks = 40;
        const int DarwinTooManyLinks = 62;
        return error is NoEntry or NotDirectory ||
            (followingLink && error == (OperatingSystem.IsLinux() ? LinuxTooManyLinks : DarwinTooManyLinks));
    }

    /// <summary>Identifies an entry and its native mode.</summary>
    /// <param name="Mode">The native mode.</param>
    /// <param name="DeviceMajor">The device or major number.</param>
    /// <param name="DeviceMinor">The minor number on Linux.</param>
    /// <param name="Inode">The inode number.</param>
    /// <param name="Flags">The Darwin BSD flags, or zero on Linux.</param>
    /// <param name="FinderFlags">The entry's Finder flags, or zero when unsupported.</param>
    internal readonly record struct EntryMetadata(ushort Mode, uint DeviceMajor, uint DeviceMinor, ulong Inode, uint Flags, ushort FinderFlags = 0);

    /// <summary>Native Darwin descriptor-relative metadata operations.</summary>
    private static partial class NativeMethods
    {
        /// <summary>Queries an entry relative to a Darwin directory descriptor on ARM.</summary>
        /// <param name="descriptor">The parent descriptor.</param>
        /// <param name="path">The UTF-8 entry name.</param>
        /// <param name="result">The native metadata.</param>
        /// <param name="flags">The lookup flags.</param>
        /// <returns>Zero on success.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libc", EntryPoint = "fstatat", StringMarshalling = StringMarshalling.Utf8, SetLastError = true)]
        internal static partial int FStatAtDarwin(int descriptor, string path, out DarwinStat result, int flags);

        /// <summary>Queries an entry relative to a Darwin directory descriptor on Intel.</summary>
        /// <param name="descriptor">The parent descriptor.</param>
        /// <param name="path">The UTF-8 entry name.</param>
        /// <param name="result">The native metadata.</param>
        /// <param name="flags">The lookup flags.</param>
        /// <returns>Zero on success.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libc", EntryPoint = "fstatat$INODE64", StringMarshalling = StringMarshalling.Utf8, SetLastError = true)]
        internal static partial int FStatAtDarwin64(int descriptor, string path, out DarwinStat result, int flags);
    }
}

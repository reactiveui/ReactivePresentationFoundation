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

    /// <summary>Classifies one name relative to the open directory descriptor.</summary>
    /// <param name="descriptor">The borrowed parent descriptor.</param>
    /// <param name="directory">The borrowed directory stream.</param>
    /// <param name="parent">The lexical parent path.</param>
    /// <param name="name">The strictly decoded child name.</param>
    /// <param name="isDirectory">Whether it resolves to a directory.</param>
    /// <param name="isLink">Whether the entry itself is a link.</param>
    /// <param name="options">The hidden-entry policy and optional test action after resolving a link.</param>
    /// <returns>Whether the entry was classified or disappeared.</returns>
    internal static bool TryClassify(int descriptor, nint directory, string parent, string name, out bool isDirectory, out bool isLink, (bool ShowHidden, Action<string>? AfterLinkFollow) options)
    {
        isDirectory = false;
        isLink = false;
        try
        {
            if (!TryGetMetadata(descriptor, name, follow: false, out var entry, out var error))
            {
                return IsGone(error, followingLink: false);
            }

            if (!IsVisible(entry, options.ShowHidden))
            {
                return true;
            }

            isLink = (entry.Mode & TypeMask) == LinkType;
            var mode = entry.Mode;
            if (isLink && !TryFollowLink(directory, parent, name, entry, options.AfterLinkFollow, out mode, out error))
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
    internal static bool IsVisible(in EntryMetadata entry, bool showHidden) => showHidden || (entry.Flags & DarwinHidden) == 0;

    /// <summary>Follows a link only while the stream still identifies its lexical parent.</summary>
    /// <param name="directory">The borrowed directory stream.</param>
    /// <param name="parent">The lexical parent path.</param>
    /// <param name="name">The link name.</param>
    /// <param name="entry">The original link identity.</param>
    /// <param name="afterLinkFollow">Optional test action after resolving the target.</param>
    /// <param name="mode">The target's native mode.</param>
    /// <param name="error">The native error, or zero when the parent changed.</param>
    /// <returns>Whether the target type was read while the parent identity remained current.</returns>
    private static bool TryFollowLink(nint directory, string parent, string name, in EntryMetadata entry, Action<string>? afterLinkFollow, out ushort mode, out int error)
    {
        mode = 0;
        error = 0;
        if (Compare(directory, parent) != Match.Current)
        {
            return false;
        }

        var descriptor = GetDescriptor(directory);
        var success = TryGetMetadata(descriptor, name, follow: true, out var target, out var followError);
        afterLinkFollow?.Invoke(name);
        if (TryGetMetadata(descriptor, name, follow: false, out var current, out _) &&
            current == entry && Compare(directory, parent) == Match.Current)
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
    /// <returns>Whether a file type was returned.</returns>
    private static bool TryGetMetadata(int descriptor, string name, bool follow, out EntryMetadata metadata, out int error)
    {
        const int DarwinNoFollow = 0x0020;
        if (OperatingSystem.IsLinux())
        {
            return TryGetLinuxMetadata(descriptor, name, follow, out metadata, out error);
        }

        var flags = follow ? 0 : DarwinNoFollow;
        var status = RuntimeInformation.ProcessArchitecture == Architecture.X64
            ? NativeMethods.FStatAtDarwin64(descriptor, name, out var result, flags)
            : NativeMethods.FStatAtDarwin(descriptor, name, out result, flags);
        if (status == 0)
        {
            metadata = new(result.Mode, unchecked((uint)result.Device), 0, result.Inode, result.Flags);
            error = 0;
            return true;
        }

        error = Marshal.GetLastPInvokeError();
        metadata = default;
        return false;
    }

    /// <summary>Queries a Linux entry type and, for links, identity.</summary>
    /// <param name="descriptor">The parent descriptor.</param>
    /// <param name="name">The child name.</param>
    /// <param name="follow">Whether to follow links.</param>
    /// <param name="metadata">The returned metadata.</param>
    /// <param name="error">The native error or zero for incomplete data.</param>
    /// <returns>Whether the required metadata was returned.</returns>
    private static bool TryGetLinuxMetadata(int descriptor, string name, bool follow, out EntryMetadata metadata, out int error)
    {
        const int NoFollow = 0x0100;
        const int NoAutomount = 0x0800;
        const uint Type = 0x0001;
        const uint Inode = 0x0100;
        var flags = NoAutomount | (follow ? 0 : NoFollow);
        var fields = follow ? Type : Type | Inode;
        if (NativeMethods.Statx(descriptor, name, flags, fields, out var result) != 0)
        {
            metadata = default;
            error = Marshal.GetLastPInvokeError();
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
    internal readonly record struct EntryMetadata(ushort Mode, uint DeviceMajor, uint DeviceMinor, ulong Inode, uint Flags);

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

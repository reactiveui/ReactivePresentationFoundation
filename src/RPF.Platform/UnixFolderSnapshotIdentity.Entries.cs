// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Platform;

/// <summary>Compares and classifies entries relative to an open directory stream.</summary>
internal static partial class UnixFolderSnapshotIdentity
{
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
    /// <returns>Whether the entry was classified or disappeared.</returns>
    internal static bool TryClassify(int descriptor, nint directory, string parent, string name, out bool isDirectory, out bool isLink)
    {
        isDirectory = false;
        isLink = false;
        try
        {
            if (!TryGetMode(descriptor, name, follow: false, out var mode, out var error))
            {
                return IsGone(error, followingLink: false);
            }

            isLink = (mode & TypeMask) == LinkType;
            if (isLink && !TryFollowLink(descriptor, directory, parent, name, out mode, out error))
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

    /// <summary>Follows a link only while the stream still identifies its lexical parent.</summary>
    /// <param name="descriptor">The borrowed parent descriptor.</param>
    /// <param name="directory">The borrowed directory stream.</param>
    /// <param name="parent">The lexical parent path.</param>
    /// <param name="name">The link name.</param>
    /// <param name="mode">The target's native mode.</param>
    /// <param name="error">The native error, or zero when the parent changed.</param>
    /// <returns>Whether the target type was read while the parent identity remained current.</returns>
    private static bool TryFollowLink(int descriptor, nint directory, string parent, string name, out ushort mode, out int error)
    {
        mode = 0;
        error = 0;
        if (Compare(directory, parent) != Match.Current)
        {
            return false;
        }

        var success = TryGetMode(descriptor, name, follow: true, out mode, out error);
        if (Compare(directory, parent) == Match.Current)
        {
            return success;
        }

        error = 0;
        return false;
    }

    /// <summary>Queries the type of a child relative to its open parent.</summary>
    /// <param name="descriptor">The borrowed parent descriptor.</param>
    /// <param name="name">The child name.</param>
    /// <param name="follow">Whether to follow the final symbolic link.</param>
    /// <param name="mode">The returned native file mode.</param>
    /// <param name="error">The native failure code, or zero if data is incomplete.</param>
    /// <returns>Whether a file type was returned.</returns>
    private static bool TryGetMode(int descriptor, string name, bool follow, out ushort mode, out int error)
    {
        const int LinuxNoFollow = 0x0100;
        const int LinuxNoAutomount = 0x0800;
        const int DarwinNoFollow = 0x0020;
        const uint StatxType = 0x0001;
        if (OperatingSystem.IsLinux())
        {
            var flags = LinuxNoAutomount | (follow ? 0 : LinuxNoFollow);
            if (NativeMethods.Statx(descriptor, name, flags, StatxType, out var result) == 0)
            {
                mode = result.Mode;
                error = 0;
                return (result.Mask & StatxType) != 0;
            }
        }
        else
        {
            var flags = follow ? 0 : DarwinNoFollow;
            var status = RuntimeInformation.ProcessArchitecture == Architecture.X64
                ? NativeMethods.FStatAtDarwin64(descriptor, name, out var result, flags)
                : NativeMethods.FStatAtDarwin(descriptor, name, out result, flags);
            if (status == 0)
            {
                mode = result.Mode;
                error = 0;
                return true;
            }
        }

        error = Marshal.GetLastPInvokeError();
        mode = 0;
        return false;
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

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;

namespace RPF.Platform;

/// <summary>Reads the entry's Finder information without following its final symbolic link.</summary>
/// <remarks>
/// Uses Apple's sys/attr.h ABI and the getattrlist(2) packed buffer layout. Only ATTR_CMN_FNDRINFO is requested:
/// without ATTR_CMN_RETURNED_ATTRS the kernel zero-fills the FinderInfo of an entry that has none and fails the
/// call with the real error for any other FinderInfo read failure (xnu bsd/vfs/vfs_attrlist.c, attr_pack_common).
/// </remarks>
internal static partial class DarwinFinderVisibility
{
    /// <summary>The size of the attrlist request (xnu bsd/sys/attr.h, struct attrlist).</summary>
    internal const int RequestSize = 24;

    /// <summary>The reply size: the u_int32_t length followed by the 32-byte FinderInfo.</summary>
    internal const int ResponseSize = 36;

    /// <summary>The requested Finder information attribute (ATTR_CMN_FNDRINFO).</summary>
    private const uint FinderInfo = 0x00004000;

    /// <summary>The attrlist bitmap count (ATTR_BIT_MAP_COUNT).</summary>
    private const ushort AttributeMaskCount = 5;

    /// <summary>The common mask offset in the attrlist request.</summary>
    private const int CommonMaskOffset = 4;

    /// <summary>The Finder flags offset: the length field plus the flags offset inside FileInfo and FolderInfo.</summary>
    private const int FlagsOffset = 12;

    /// <summary>The getattrlist option that leaves a final symbolic link unfollowed (FSOPT_NOFOLLOW).</summary>
    private const nuint NoFollow = 1;

    /// <summary>Darwin ENOTSUP.</summary>
    private const int NotSupported = 45;

    /// <summary>Darwin ENOSYS.</summary>
    private const int NotImplemented = 78;

    /// <summary>Darwin's current-directory descriptor for absolute fallback paths.</summary>
    private const int CurrentDirectory = -2;

    /// <summary>Reads Finder flags relative to a borrowed parent descriptor.</summary>
    /// <param name="descriptor">The parent descriptor or AT_FDCWD for an absolute path.</param>
    /// <param name="name">The child name or absolute path.</param>
    /// <param name="flags">The big-endian Finder flags converted to host order.</param>
    /// <param name="error">The native error, or zero for a malformed result.</param>
    /// <returns>Whether flags were read, or the filesystem explicitly does not support them.</returns>
    internal static unsafe bool TryRead(int descriptor, string name, out ushort flags, out int error)
    {
        Span<byte> buffer = stackalloc byte[ResponseSize];
        Span<byte> attributes = stackalloc byte[RequestSize];
        WriteRequest(attributes);
        int status;
        fixed (byte* data = buffer)
        {
            fixed (byte* request = attributes)
            {
                status = descriptor == CurrentDirectory
                    ? NativeMethods.GetAttributes(name, request, data, (nuint)buffer.Length, NoFollow)
                    : NativeMethods.GetAttributesAt(descriptor, name, request, data, (nuint)buffer.Length, NoFollow);
            }
        }

        error = status == 0 ? 0 : Marshal.GetLastPInvokeError();
        flags = 0;

        // Darwin ENOTSUP and ENOSYS explicitly mean unsupported, unlike access or I/O errors.
        return status == 0 ? TryParse(buffer, out flags) : IsUnsupported(error);
    }

    /// <summary>Writes the attrlist that requests only the entry's FinderInfo.</summary>
    /// <param name="request">The destination of at least <see cref="RequestSize"/> bytes.</param>
    internal static void WriteRequest(Span<byte> request)
    {
        request[..RequestSize].Clear();
        BinaryPrimitives.WriteUInt16LittleEndian(request, AttributeMaskCount);
        BinaryPrimitives.WriteUInt32LittleEndian(request[CommonMaskOffset..], FinderInfo);
    }

    /// <summary>Recognizes only explicit Darwin unsupported-operation errors.</summary>
    /// <param name="error">The native errno.</param>
    /// <returns>Whether the metadata operation is unsupported.</returns>
    internal static bool IsUnsupported(int error) => error is NotSupported or NotImplemented;

    /// <summary>Validates the packed length and FinderInfo buffer.</summary>
    /// <param name="buffer">The complete native output buffer.</param>
    /// <param name="flags">The returned Finder flags.</param>
    /// <returns>Whether the buffer is valid.</returns>
    internal static bool TryParse(ReadOnlySpan<byte> buffer, out ushort flags)
    {
        flags = 0;
        if (buffer.Length < ResponseSize || BinaryPrimitives.ReadUInt32LittleEndian(buffer) != ResponseSize)
        {
            return false;
        }

        // FileInfo and FolderInfo both put their big-endian flags at byte 8.
        flags = BinaryPrimitives.ReadUInt16BigEndian(buffer[FlagsOffset..]);
        return true;
    }

    /// <summary>Native descriptor-relative attribute query.</summary>
    private static partial class NativeMethods
    {
        /// <summary>Queries an absolute fallback path using FSOPT_NOFOLLOW.</summary>
        /// <param name="path">The absolute entry path.</param>
        /// <param name="attributes">The attribute request.</param>
        /// <param name="buffer">The packed output.</param>
        /// <param name="size">The output size.</param>
        /// <param name="options">The filesystem options.</param>
        /// <returns>Zero on success.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libc", EntryPoint = "getattrlist", StringMarshalling = StringMarshalling.Utf8, SetLastError = true)]
        internal static unsafe partial int GetAttributes(string path, byte* attributes, byte* buffer, nuint size, nuint options);

        /// <summary>Queries Finder metadata using FSOPT_NOFOLLOW.</summary>
        /// <param name="descriptor">The parent descriptor.</param>
        /// <param name="path">The child name.</param>
        /// <param name="attributes">The attribute request.</param>
        /// <param name="buffer">The packed output.</param>
        /// <param name="size">The output size.</param>
        /// <param name="options">The filesystem options.</param>
        /// <returns>Zero on success.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libc", EntryPoint = "getattrlistat", StringMarshalling = StringMarshalling.Utf8, SetLastError = true)]
        internal static unsafe partial int GetAttributesAt(int descriptor, string path, byte* attributes, byte* buffer, nuint size, nuint options);
    }
}

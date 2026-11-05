// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;

namespace RPF.Platform;

/// <summary>Reads the entry's Finder information without following its final symbolic link.</summary>
/// <remarks>Uses Apple's sys/attr.h ABI and getattrlist(2) packed buffer layout.</remarks>
internal static partial class DarwinFinderVisibility
{
    /// <summary>The requested Finder information attribute.</summary>
    private const uint FinderInfo = 0x00004000;

    /// <summary>The returned-attribute bitmap attribute.</summary>
    private const uint ReturnedAttributes = 0x80000000;

    /// <summary>The attrlist size and returned-buffer header size.</summary>
    private const int HeaderSize = 24;

    /// <summary>The complete FinderInfo response size.</summary>
    private const int ResponseSize = 56;

    /// <summary>The attrlist bitmap count.</summary>
    private const ushort AttributeMaskCount = 5;

    /// <summary>The common mask offset.</summary>
    private const int CommonMaskOffset = 4;

    /// <summary>The other attribute mask offset.</summary>
    private const int OtherMaskOffset = 8;

    /// <summary>The size of the other attribute masks.</summary>
    private const int OtherMaskSize = 16;

    /// <summary>The flags offset in the complete response.</summary>
    private const int FlagsOffset = 32;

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
        // uint length + five uint returned masks + 32 bytes FinderInfo.
        Span<byte> buffer = stackalloc byte[ResponseSize];
        Span<byte> attributes = stackalloc byte[HeaderSize];
        attributes.Clear();
        BinaryPrimitives.WriteUInt16LittleEndian(attributes, AttributeMaskCount);
        BinaryPrimitives.WriteUInt32LittleEndian(attributes[CommonMaskOffset..], ReturnedAttributes | FinderInfo);
        int status;
        fixed (byte* data = buffer)
        {
            fixed (byte* request = attributes)
            {
                status = descriptor == CurrentDirectory
                    ? NativeMethods.GetAttributes(name, request, data, (nuint)buffer.Length, 1)
                    : NativeMethods.GetAttributesAt(descriptor, name, request, data, (nuint)buffer.Length, 1);
            }
        }

        error = status == 0 ? 0 : Marshal.GetLastPInvokeError();
        flags = 0;

        // Darwin ENOTSUP and ENOSYS explicitly mean unsupported, unlike access or I/O errors.
        return status == 0 ? TryParse(buffer, out flags) : IsUnsupported(error);
    }

    /// <summary>Recognizes only explicit Darwin unsupported-operation errors.</summary>
    /// <param name="error">The native errno.</param>
    /// <returns>Whether the metadata operation is unsupported.</returns>
    internal static bool IsUnsupported(int error) => error is NotSupported or NotImplemented;

    /// <summary>Validates the packed returned-mask and FinderInfo buffer.</summary>
    /// <param name="buffer">The complete native output buffer.</param>
    /// <param name="flags">The returned Finder flags, or zero for an unsupported attribute.</param>
    /// <returns>Whether the buffer is valid.</returns>
    internal static bool TryParse(ReadOnlySpan<byte> buffer, out ushort flags)
    {
        flags = 0;
        if (buffer.Length < HeaderSize)
        {
            return false;
        }

        var size = BinaryPrimitives.ReadUInt32LittleEndian(buffer);
        var returned = BinaryPrimitives.ReadUInt32LittleEndian(buffer[CommonMaskOffset..]);
        if (size < HeaderSize || size > buffer.Length ||
            (returned & ~(ReturnedAttributes | FinderInfo)) != 0 ||
            buffer.Slice(OtherMaskOffset, OtherMaskSize).IndexOfAnyExcept((byte)0) >= 0)
        {
            return false;
        }

        if ((returned & FinderInfo) == 0)
        {
            return size == HeaderSize;
        }

        if (size != ResponseSize)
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

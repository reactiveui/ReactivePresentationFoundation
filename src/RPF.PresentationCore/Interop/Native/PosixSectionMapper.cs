// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.Versioning;
using RPF.Presentation.Native.Posix;

namespace RPF.Presentation.Native;

/// <summary>Maps the shared memory file that stands for a memory section on Linux and macOS: the handle is a file descriptor and the view is made with <c>mmap</c>.</summary>
[SupportedOSPlatform("linux")]
[SupportedOSPlatform("macos")]
internal static class PosixSectionMapper
{
    /// <summary>The PROT_READ protection.</summary>
    private const int ProtRead = 1;

    /// <summary>The MAP_SHARED flag.</summary>
    private const int MapShared = 1;

    /// <summary>The SEEK_SET origin.</summary>
    private const int SeekSet = 0;

    /// <summary>The SEEK_CUR origin.</summary>
    private const int SeekCurrent = 1;

    /// <summary>The SEEK_END origin.</summary>
    private const int SeekEnd = 2;

    /// <summary>Maps the start of a file for reading.</summary>
    /// <param name="descriptor">The file descriptor.</param>
    /// <param name="length">The number of bytes to map.</param>
    /// <returns>The address of the view, or zero when the descriptor is invalid, the file is shorter than <paramref name="length"/> or the mapping fails.</returns>
    internal static IntPtr Map(IntPtr descriptor, long length)
    {
        if (length <= 0 || descriptor <= 0 || descriptor > int.MaxValue)
        {
            return IntPtr.Zero;
        }

        var fd = checked((int)descriptor);
        var size = FileSize(fd);
        if (size < length)
        {
            return IntPtr.Zero;
        }

        var view = OperatingSystem.IsMacOS()
            ? UnsafeNativeMethods.MapMac(IntPtr.Zero, (nuint)length, ProtRead, MapShared, fd, 0)
            : UnsafeNativeMethods.MapLinux(IntPtr.Zero, (nuint)length, ProtRead, MapShared, fd, 0);
        return view == -1 ? IntPtr.Zero : view;
    }

    /// <summary>Releases a view made by <see cref="Map"/>.</summary>
    /// <param name="view">The address of the view.</param>
    /// <param name="length">The length that was mapped.</param>
    internal static void Unmap(IntPtr view, long length)
    {
        if (view == IntPtr.Zero)
        {
            return;
        }

        _ = OperatingSystem.IsMacOS() ? UnsafeNativeMethods.UnmapMac(view, (nuint)length) : UnsafeNativeMethods.UnmapLinux(view, (nuint)length);
    }

    /// <summary>Moves the position of a file.</summary>
    /// <param name="descriptor">The file descriptor.</param>
    /// <param name="offset">The offset.</param>
    /// <param name="origin">The origin.</param>
    /// <returns>The new position, or minus one.</returns>
    private static long Seek(int descriptor, long offset, int origin) =>
        OperatingSystem.IsMacOS() ? UnsafeNativeMethods.SeekMac(descriptor, offset, origin) : UnsafeNativeMethods.SeekLinux(descriptor, offset, origin);

    /// <summary>Gets the size of the file behind a descriptor without changing its position.</summary>
    /// <param name="descriptor">The file descriptor.</param>
    /// <returns>The size in bytes, or minus one.</returns>
    private static long FileSize(int descriptor)
    {
        var position = Seek(descriptor, 0, SeekCurrent);
        if (position < 0)
        {
            return -1;
        }

        var size = Seek(descriptor, 0, SeekEnd);
        _ = Seek(descriptor, position, SeekSet);
        return size;
    }
}

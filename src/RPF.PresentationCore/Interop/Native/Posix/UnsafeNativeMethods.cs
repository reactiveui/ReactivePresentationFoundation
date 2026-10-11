// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.InteropServices;
using System.Runtime.Versioning;

namespace RPF.Presentation.Native.Posix;

/// <summary>Declares the C library calls that map files on Linux and macOS.</summary>
[SupportedOSPlatform("linux")]
[SupportedOSPlatform("macos")]
internal static partial class UnsafeNativeMethods
{
    /// <summary>Maps a file on Linux.</summary>
    /// <param name="address">The requested address, or zero.</param>
    /// <param name="length">The number of bytes.</param>
    /// <param name="protection">The memory protection.</param>
    /// <param name="flags">The mapping flags.</param>
    /// <param name="descriptor">The file descriptor.</param>
    /// <param name="offset">The file offset.</param>
    /// <returns>The address, or minus one.</returns>
    [LibraryImport("libc.so.6", EntryPoint = "mmap")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    internal static partial nint MapLinux(nint address, nuint length, int protection, int flags, int descriptor, long offset);

    /// <summary>Unmaps a view on Linux.</summary>
    /// <param name="address">The address of the view.</param>
    /// <param name="length">The number of bytes.</param>
    /// <returns>Zero on success.</returns>
    [LibraryImport("libc.so.6", EntryPoint = "munmap")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    internal static partial int UnmapLinux(nint address, nuint length);

    /// <summary>Moves the position of a file on Linux.</summary>
    /// <param name="descriptor">The file descriptor.</param>
    /// <param name="offset">The offset.</param>
    /// <param name="origin">The origin.</param>
    /// <returns>The new position, or minus one.</returns>
    [LibraryImport("libc.so.6", EntryPoint = "lseek")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    internal static partial long SeekLinux(int descriptor, long offset, int origin);

    /// <summary>Maps a file on macOS.</summary>
    /// <param name="address">The requested address, or zero.</param>
    /// <param name="length">The number of bytes.</param>
    /// <param name="protection">The memory protection.</param>
    /// <param name="flags">The mapping flags.</param>
    /// <param name="descriptor">The file descriptor.</param>
    /// <param name="offset">The file offset.</param>
    /// <returns>The address, or minus one.</returns>
    [LibraryImport("/usr/lib/libSystem.B.dylib", EntryPoint = "mmap")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    internal static partial nint MapMac(nint address, nuint length, int protection, int flags, int descriptor, long offset);

    /// <summary>Unmaps a view on macOS.</summary>
    /// <param name="address">The address of the view.</param>
    /// <param name="length">The number of bytes.</param>
    /// <returns>Zero on success.</returns>
    [LibraryImport("/usr/lib/libSystem.B.dylib", EntryPoint = "munmap")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    internal static partial int UnmapMac(nint address, nuint length);

    /// <summary>Moves the position of a file on macOS.</summary>
    /// <param name="descriptor">The file descriptor.</param>
    /// <param name="offset">The offset.</param>
    /// <param name="origin">The origin.</param>
    /// <returns>The new position, or minus one.</returns>
    [LibraryImport("/usr/lib/libSystem.B.dylib", EntryPoint = "lseek")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    internal static partial long SeekMac(int descriptor, long offset, int origin);
}

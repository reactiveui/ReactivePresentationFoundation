// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.InteropServices;

namespace Microsoft.Win32;

/// <summary>Declares the GLib directory stream ABI.</summary>
internal static partial class NativeMethods
{
    /// <summary>Opens a GLib directory stream.</summary>
    /// <param name="path">The UTF-8 filesystem path.</param>
    /// <param name="flags">Reserved GLib flags.</param>
    /// <param name="error">Optional error output.</param>
    /// <returns>The directory stream, or zero.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(GLib, EntryPoint = "g_dir_open", StringMarshalling = StringMarshalling.Utf8)]
    internal static partial nint OpenDirectory(string path, uint flags, nint error);

    /// <summary>Reads a borrowed null-terminated raw filename from a GLib directory stream.</summary>
    /// <param name="directory">The directory stream.</param>
    /// <returns>The filename or zero at end of stream.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(GLib, EntryPoint = "g_dir_read_name", SetLastError = true)]
    internal static partial nint ReadDirectoryName(nint directory);

    /// <summary>Closes a GLib directory stream.</summary>
    /// <param name="directory">The directory stream.</param>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(GLib, EntryPoint = "g_dir_close")]
    internal static partial void CloseDirectory(nint directory);

    /// <summary>Resolves a path while retaining the native failure code.</summary>
    /// <param name="path">The UTF-8 path.</param>
    /// <param name="buffer">Zero to request an allocated result.</param>
    /// <returns>The allocated path, or zero on failure.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport("libc", EntryPoint = "realpath", StringMarshalling = StringMarshalling.Utf8, SetLastError = true)]
    internal static partial nint ResolveRealPath(string path, nint buffer);

    /// <summary>Releases a path allocated by realpath.</summary>
    /// <param name="path">The allocated path.</param>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport("libc", EntryPoint = "free")]
    internal static partial void FreeResolvedPath(nint path);
}

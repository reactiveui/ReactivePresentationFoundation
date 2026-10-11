// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.InteropServices;

namespace Microsoft.Win32;

/// <summary>Declares Windows Shell folder picker entry points.</summary>
internal static partial class NativeMethods
{
    /// <summary>Initializes the calling COM apartment.</summary>
    /// <param name="reserved">The reserved argument.</param>
    /// <param name="flags">The flags argument.</param>
    /// <returns>The native result.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [LibraryImport("ole32.dll", EntryPoint = "CoInitializeEx")]
    internal static partial int InitializeCom(nint reserved, uint flags);

    /// <summary>Balances successful COM initialization.</summary>
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [LibraryImport("ole32.dll", EntryPoint = "CoUninitialize")]
    internal static partial void UninitializeCom();

    /// <summary>Creates an in-process COM instance.</summary>
    /// <param name="classId">The classId argument.</param>
    /// <param name="outer">The outer argument.</param>
    /// <param name="context">The context argument.</param>
    /// <param name="interfaceId">The interfaceId argument.</param>
    /// <param name="instance">The instance argument.</param>
    /// <returns>The native result.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [LibraryImport("ole32.dll", EntryPoint = "CoCreateInstance")]
    internal static partial int CreateInstance(in Guid classId, nint outer, uint context, in Guid interfaceId, out nint instance);

    /// <summary>Resolves a Shell parsing name.</summary>
    /// <param name="path">The path argument.</param>
    /// <param name="context">The context argument.</param>
    /// <param name="interfaceId">The interfaceId argument.</param>
    /// <param name="item">The item argument.</param>
    /// <returns>The native result.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [LibraryImport("shell32.dll", EntryPoint = "SHCreateItemFromParsingName", StringMarshalling = StringMarshalling.Utf16)]
    internal static partial int CreateItem(string path, nint context, in Guid interfaceId, out nint item);

    /// <summary>Resolves a known-folder identifier to a filesystem path.</summary>
    /// <param name="folderId">The folderId argument.</param>
    /// <param name="flags">The flags argument.</param>
    /// <param name="token">The token argument.</param>
    /// <param name="path">The UTF-16 destination buffer.</param>
    /// <param name="length">The buffer length in characters.</param>
    /// <returns>The native result.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [LibraryImport("shell32.dll", EntryPoint = "SHGetFolderPathEx")]
    internal static unsafe partial int GetFolderPath(in Guid folderId, uint flags, nint token, char* path, uint length);
}

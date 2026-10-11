// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.InteropServices;

namespace RPF.Platform.Guard.Unguarded.ImageExtensions;

/// <summary>Declares one Windows import for each portable executable extension, with no platform declaration, so the scanner must report each one.</summary>
internal static partial class NativeMethods
{
    /// <summary>Declares an import of a .dll module.</summary>
    /// <returns>The Win32 result.</returns>
    [LibraryImport("image.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial int LoadDll();

    /// <summary>Declares an import of a .dll module whose extension is upper case.</summary>
    /// <returns>The Win32 result.</returns>
    [LibraryImport("IMAGE.DLL")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial int LoadUpperCaseDll();

    /// <summary>Declares an import of a .drv module.</summary>
    /// <returns>The Win32 result.</returns>
    [LibraryImport("image.drv")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial int LoadDrv();

    /// <summary>Declares an import of a .exe module.</summary>
    /// <returns>The Win32 result.</returns>
    [LibraryImport("image.exe")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial int LoadExe();

    /// <summary>Declares an import of a .ocx module.</summary>
    /// <returns>The Win32 result.</returns>
    [LibraryImport("image.ocx")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial int LoadOcx();

    /// <summary>Declares an import of a .cpl module.</summary>
    /// <returns>The Win32 result.</returns>
    [LibraryImport("image.cpl")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial int LoadCpl();

    /// <summary>Declares an import of a .sys module.</summary>
    /// <returns>The Win32 result.</returns>
    [LibraryImport("image.sys")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial int LoadSys();

    /// <summary>Declares an import of a .ax module.</summary>
    /// <returns>The Win32 result.</returns>
    [LibraryImport("image.ax")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial int LoadAx();

    /// <summary>Declares an import of a .acm module.</summary>
    /// <returns>The Win32 result.</returns>
    [LibraryImport("image.acm")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial int LoadAcm();

    /// <summary>Declares an import of a .scr module.</summary>
    /// <returns>The Win32 result.</returns>
    [LibraryImport("image.scr")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial int LoadScr();

    /// <summary>Declares an import of a .tsp module.</summary>
    /// <returns>The Win32 result.</returns>
    [LibraryImport("image.tsp")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial int LoadTsp();
}

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.InteropServices;

namespace RPF.Platform.Guard.Unguarded.Modules;

/// <summary>Declares Windows imports whose names carry a non-.dll extension or none, with no platform declaration, so the scanner must report each one.</summary>
internal static partial class NativeMethods
{
    /// <summary>Declares a winspool import named with its .drv extension.</summary>
    /// <param name="flags">The enumeration flags.</param>
    /// <returns>The Win32 result.</returns>
    [LibraryImport("winspool.drv")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial int EnumPrinterFlags(uint flags);

    /// <summary>Declares an API-set import named without an extension.</summary>
    /// <param name="flags">The wait flags.</param>
    /// <returns>The Win32 result.</returns>
    [LibraryImport("api-ms-win-core-synch-l1-2-0")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial int WaitOnAddressFlags(uint flags);

    /// <summary>Declares a Windows system module that no fixed list names, imported without an extension.</summary>
    /// <param name="flags">The session flags.</param>
    /// <returns>The Win32 result.</returns>
    [LibraryImport("wtsapi32")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial int EnumerateSessions(uint flags);
}

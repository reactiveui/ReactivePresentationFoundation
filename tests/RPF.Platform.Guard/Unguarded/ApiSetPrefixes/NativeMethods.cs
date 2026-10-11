// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.InteropServices;

namespace RPF.Platform.Guard.Unguarded.ApiSetPrefixes;

/// <summary>Declares API-set imports with the ext-ms-win- prefix and no platform declaration, so the scanner must report each one.</summary>
internal static partial class NativeMethods
{
    /// <summary>Declares an extension API-set import named without an extension.</summary>
    /// <param name="flags">The wait flags.</param>
    /// <returns>The Win32 result.</returns>
    [LibraryImport("ext-ms-win-core-synch-l1-2-0")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial int WaitOnExtensionApiSet(uint flags);

    /// <summary>Declares an extension API-set import named with a .dll extension.</summary>
    /// <returns>The Win32 result.</returns>
    [LibraryImport("ext-ms-win-ntuser-window-l1-1-0.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial int FindExtensionWindow();
}

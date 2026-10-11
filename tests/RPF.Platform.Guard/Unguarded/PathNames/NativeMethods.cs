// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.InteropServices;

namespace RPF.Platform.Guard.Unguarded.PathNames;

/// <summary>
/// Declares a Windows import by a path whose directory carries a dot and whose file has no extension, with no platform declaration.
/// The scanner must strip the directories before it reads the extension, so the dot does not hide the Windows module.
/// </summary>
internal static partial class NativeMethods
{
    /// <summary>Declares a kernel32 import named by a path under a dotted directory.</summary>
    /// <param name="flags">The flags of the Win32 call.</param>
    /// <returns>The Win32 result.</returns>
    [LibraryImport("C:\\Windows.old\\System32\\kernel32")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial int KernelFromDottedDirectory(uint flags);
}

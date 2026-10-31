// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.InteropServices;

namespace RPF.Platform.Guard.Portable;

/// <summary>Declares an import of a shared object, not a Windows DLL, so the scanner must accept it.</summary>
internal static partial class NativeMethods
{
    /// <summary>Declares a C library import whose name carries a shared-object extension.</summary>
    /// <param name="value">The value to take the absolute value of.</param>
    /// <returns>The absolute value.</returns>
    [LibraryImport("libc.so.6", EntryPoint = "abs")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    internal static partial int Abs(int value);
}

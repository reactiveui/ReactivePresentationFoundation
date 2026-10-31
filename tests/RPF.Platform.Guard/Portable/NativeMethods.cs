// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.InteropServices;

namespace RPF.Platform.Guard.Portable;

/// <summary>Declares imports of shared objects, not Windows DLLs, so the scanner must accept them.</summary>
internal static partial class NativeMethods
{
    /// <summary>Declares a C library import whose name carries a shared-object extension.</summary>
    /// <param name="value">The value to take the absolute value of.</param>
    /// <returns>The absolute value.</returns>
    [LibraryImport("libc.so.6", EntryPoint = "abs")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    internal static partial int Abs(int value);

    /// <summary>Declares a C library import whose name has no extension, so the scanner must keep it unreported.</summary>
    /// <returns>The process identifier.</returns>
    [LibraryImport("libc", EntryPoint = "getpid")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    internal static partial int GetProcessIdentifier();

    /// <summary>Declares a runtime shared-library import whose name has a dotted, non-Windows suffix.</summary>
    /// <returns>The process identifier.</returns>
    [LibraryImport("libSystem.Native", EntryPoint = "SystemNative_GetPid")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    internal static partial int GetNativeProcessIdentifier();

    /// <summary>Declares a C library import whose name is an extensionless path, so the scanner must read the name after its directories.</summary>
    /// <returns>The process identifier.</returns>
    [LibraryImport("/usr/lib/libc", EntryPoint = "getpid")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    internal static partial int GetProcessIdentifierByPath();
}

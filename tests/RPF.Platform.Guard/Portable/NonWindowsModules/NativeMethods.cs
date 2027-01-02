// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.InteropServices;

namespace RPF.Platform.Guard.Portable.NonWindowsModules;

/// <summary>
/// Declares imports of libraries that are known to be non-Windows when they have no extension, in their own case and in other
/// cases. Windows resolves an extensionless name by adding .dll, so the scanner must keep each of these unreported.
/// </summary>
internal static partial class NativeMethods
{
    /// <summary>Declares an Objective-C runtime import, named without an extension.</summary>
    /// <returns>The import result.</returns>
    [LibraryImport("libobjc")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    internal static partial int LoadObjc();

    /// <summary>Declares a dynamic loader import, named without an extension.</summary>
    /// <returns>The import result.</returns>
    [LibraryImport("libdl")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    internal static partial int LoadDl();

    /// <summary>Declares a system library import, named without an extension.</summary>
    /// <returns>The import result.</returns>
    [LibraryImport("libSystem")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    internal static partial int LoadSystem();

    /// <summary>Declares a system library import whose name is upper case.</summary>
    /// <returns>The import result.</returns>
    [LibraryImport("LIBSYSTEM")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    internal static partial int LoadSystemUpperCase();

    /// <summary>Declares a math library import, named without an extension.</summary>
    /// <returns>The import result.</returns>
    [LibraryImport("libm")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    internal static partial int LoadMath();

    /// <summary>Declares a POSIX threads import, named without an extension.</summary>
    /// <returns>The import result.</returns>
    [LibraryImport("libpthread")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    internal static partial int LoadPthread();

    /// <summary>Declares a real-time library import, named without an extension.</summary>
    /// <returns>The import result.</returns>
    [LibraryImport("librt")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    internal static partial int LoadRealtime();

    /// <summary>Declares a GCC runtime import, named without an extension.</summary>
    /// <returns>The import result.</returns>
    [LibraryImport("libgcc_s")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    internal static partial int LoadGccRuntime();

    /// <summary>Declares a C++ standard library import, named without an extension.</summary>
    /// <returns>The import result.</returns>
    [LibraryImport("libstdc++")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    internal static partial int LoadStandardCxx();

    /// <summary>Declares a C++ library import, named without an extension.</summary>
    /// <returns>The import result.</returns>
    [LibraryImport("libc++")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    internal static partial int LoadLibcxx();

    /// <summary>Declares a runtime-internal import, named __Internal.</summary>
    /// <returns>The import result.</returns>
    [LibraryImport("__Internal")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    internal static partial int LoadInternal();

    /// <summary>Declares a runtime-internal import whose name is lower case.</summary>
    /// <returns>The import result.</returns>
    [LibraryImport("__internal")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    internal static partial int LoadInternalLowerCase();

    /// <summary>Declares a C library import whose name is upper case.</summary>
    /// <returns>The import result.</returns>
    [LibraryImport("LIBC")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    internal static partial int LoadLibcUpperCase();

    /// <summary>Declares a macOS framework import, whose library is named without an extension.</summary>
    /// <returns>The import result.</returns>
    [LibraryImport("/System/Library/Frameworks/CoreFoundation.framework/CoreFoundation")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    internal static partial int LoadFramework();
}

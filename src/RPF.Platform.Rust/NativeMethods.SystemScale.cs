// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Platform.Rust;

/// <summary>Provides the window-independent system display scale query.</summary>
internal static partial class NativeMethods
{
    /// <summary>Reads the system default display scale without requiring a window handle.</summary>
    /// <param name="pixelsPerDip">The returned finite positive scale when available.</param>
    /// <returns>Zero on success, minus four when unavailable, or a negative ABI error.</returns>
    [LibraryImport("rpf_window", EntryPoint = "rpf_window_system_scale")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    internal static partial int GetSystemScale(out double pixelsPerDip);
}

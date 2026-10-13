// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace RPF.Tools;

/// <summary>Reads the standard OS image representation through the native clipboard bridge.</summary>
internal static partial class NativeMethods
{
    /// <summary>Registers exact-path resolution for the first-party native library.</summary>
    static NativeMethods() => RPF.Internal.NativeLibraryResolver.Initialize(typeof(NativeMethods).Assembly);

    /// <summary>Retrieves dimensions followed by RGBA pixels.</summary>
    /// <param name="data">The native packet.</param>
    /// <param name="length">The packet byte count.</param>
    /// <returns>Zero on success or a negative status.</returns>
    [LibraryImport("rpf_window", EntryPoint = "rpf_clipboard_get_image")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    internal static partial int GetImage(out nint data, out uint length);

    /// <summary>Releases a native packet.</summary>
    /// <param name="data">The packet.</param>
    /// <param name="length">The packet byte count.</param>
    [LibraryImport("rpf_window", EntryPoint = "rpf_clipboard_free")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    internal static partial void Free(nint data, uint length);
}

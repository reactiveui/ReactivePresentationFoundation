// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Native;

/// <summary>Provides native methods behavior.</summary>
internal static partial class NativeMethods
{
    /// <summary>Initializes static members of the <see cref="NativeMethods"/> class.</summary>
    static NativeMethods() => RPF.Internal.NativeLibraryResolver.Initialize(typeof(NativeMethods).Assembly);

    /// <summary>Performs the get abi version operation.</summary>
    /// <returns>The operation result.</returns>
    [LibraryImport("rpf_native", EntryPoint = "rpf_abi_version")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    internal static partial uint GetAbiVersion();

    /// <summary>Performs the get capabilities operation.</summary>
    /// <returns>The operation result.</returns>
    [LibraryImport("rpf_native", EntryPoint = "rpf_capabilities")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    internal static partial uint GetCapabilities();

    /// <summary>Performs the rect contains operation.</summary>
    /// <param name = "x">The x value.</param>
    /// <param name = "y">The y value.</param>
    /// <param name = "width">The width value.</param>
    /// <param name = "height">The height value.</param>
    /// <param name = "pointX">The pointX value.</param>
    /// <param name = "pointY">The pointY value.</param>
    /// <returns>The operation result.</returns>
    [LibraryImport("rpf_native", EntryPoint = "rpf_rect_contains")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    internal static partial int RectContains(double x, double y, double width, double height, double pointX, double pointY);
}

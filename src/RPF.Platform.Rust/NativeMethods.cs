// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Platform.Rust;

/// <summary>Provides native methods behavior.</summary>
internal static partial class NativeMethods
{
    /// <summary>Initializes static members of the <see cref="NativeMethods"/> class.</summary>
    static NativeMethods() => RPF.Internal.NativeLibraryResolver.Initialize(typeof(NativeMethods).Assembly);

    /// <summary>Drains one versioned keyboard packet.</summary>
    /// <param name="handle">The native window handle.</param>
    /// <param name="version">The requested ABI version.</param>
    /// <param name="size">The packet size.</param>
    /// <param name="input">The returned packet.</param>
    /// <returns>One for a packet, zero when empty, or a negative error.</returns>
    [LibraryImport("rpf_window", EntryPoint = "rpf_window_next_input")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    internal static partial int NextInput(ulong handle, uint version, uint size, out NativeInputEvent input);

    /// <summary>Reports native OS activation.</summary>
    /// <param name="handle">The native window handle.</param>
    /// <returns>One when active, zero when inactive, or a negative error.</returns>
    [LibraryImport("rpf_window", EntryPoint = "rpf_window_is_active")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    internal static partial int IsActive(ulong handle);

    /// <summary>Performs the is main thread operation.</summary>
    /// <returns>The operation result.</returns>
    [LibraryImport("rpf_window", EntryPoint = "rpf_window_is_main_thread")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    internal static partial int IsMainThread();

    /// <summary>Performs the create operation.</summary>
    /// <param name="title">The title value.</param>
    /// <param name="length">The length value.</param>
    /// <param name="width">The width value.</param>
    /// <param name="height">The height value.</param>
    /// <returns>The operation result.</returns>
    [LibraryImport("rpf_window", EntryPoint = "rpf_window_create")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    internal static partial ulong Create([In] byte[] title, uint length, uint width, uint height);

    /// <summary>Performs the poll operation.</summary>
    /// <param name="handle">The handle value.</param>
    /// <param name="state">The state value.</param>
    /// <returns>The operation result.</returns>
    [LibraryImport("rpf_window", EntryPoint = "rpf_window_poll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    internal static partial int Poll(ulong handle, out NativeWindowState state);

    /// <summary>Performs the present operation.</summary>
    /// <param name="handle">The handle value.</param>
    /// <param name="pixels">The pixels value.</param>
    /// <param name="count">The count value.</param>
    /// <param name="width">The width value.</param>
    /// <param name="height">The height value.</param>
    /// <returns>The operation result.</returns>
    [LibraryImport("rpf_window", EntryPoint = "rpf_window_present")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    internal static partial int Present(ulong handle, nint pixels, ulong count, uint width, uint height);

    /// <summary>Performs the close operation.</summary>
    /// <param name="handle">The handle value.</param>
    /// <returns>The operation result.</returns>
    [LibraryImport("rpf_window", EntryPoint = "rpf_window_close")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    internal static partial int Close(ulong handle);

    /// <summary>Performs the set topmost operation.</summary>
    /// <param name="handle">The handle value.</param>
    /// <param name="topmost">The topmost value.</param>
    /// <returns>The operation result.</returns>
    [LibraryImport("rpf_window", EntryPoint = "rpf_window_topmost")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    internal static partial int SetTopmost(ulong handle, uint topmost);

    /// <summary>Performs the next pointer operation.</summary>
    /// <param name="handle">The handle value.</param>
    /// <param name="pointer">The pointer value.</param>
    /// <returns>The operation result.</returns>
    [LibraryImport("rpf_window", EntryPoint = "rpf_window_next_pointer")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    internal static partial int NextPointer(ulong handle, out NativePointerEvent pointer);
}

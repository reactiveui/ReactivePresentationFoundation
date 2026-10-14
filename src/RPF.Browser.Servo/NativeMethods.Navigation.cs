// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Browser.Servo;

/// <summary>Declares the optional navigation and resize calls in the experimental adapter ABI.</summary>
internal static partial class NativeMethods
{
    /// <summary>Submits native document POST bytes and headers.</summary>
    /// <param name="handle">The native session handle.</param>
    /// <param name="uri">The destination bytes.</param>
    /// <param name="uriLength">The destination byte count.</param>
    /// <param name="headers">The header bytes.</param>
    /// <param name="headersLength">The header byte count.</param>
    /// <param name="body">The owned request body bytes.</param>
    /// <param name="bodyLength">The request body byte count.</param>
    /// <returns>The native status.</returns>
    [LibraryImport("rpf_servo", EntryPoint = "rpf_servo_load_request")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    internal static unsafe partial int LoadRequest(ulong handle, byte* uri, nuint uriLength, byte* headers, nuint headersLength, byte* body, nuint bodyLength);

    /// <summary>Reloads native load data with cache bypass.</summary>
    /// <param name="handle">The native session handle.</param>
    /// <returns>The native status.</returns>
    [LibraryImport("rpf_servo", EntryPoint = "rpf_servo_reload_no_cache")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    internal static partial int ReloadNoCache(ulong handle);

    /// <summary>Enables held navigation policy requests for a frontend backend.</summary>
    /// <param name="handle">The native session handle.</param>
    /// <returns>The native status.</returns>
    [LibraryImport("rpf_servo", EntryPoint = "rpf_servo_navigation_enable")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    internal static partial int NavigationEnable(ulong handle);

    /// <summary>Submits request headers to the engine.</summary>
    /// <param name="handle">The native session handle.</param>
    /// <param name="uri">The destination UTF-8 bytes.</param>
    /// <param name="uriLength">The destination byte count.</param>
    /// <param name="headers">The header UTF-8 bytes.</param>
    /// <param name="headersLength">The header byte count.</param>
    /// <returns>The native status.</returns>
    [LibraryImport("rpf_servo", EntryPoint = "rpf_servo_load_headers")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    internal static unsafe partial int LoadHeaders(ulong handle, byte* uri, nuint uriLength, byte* headers, nuint headersLength);

    /// <summary>Copies an ordered native navigation notice.</summary>
    /// <param name="handle">The native session handle.</param>
    /// <param name="kind">Receives the notice kind.</param>
    /// <param name="id">Receives the held request identifier.</param>
    /// <param name="buffer">The optional output buffer.</param>
    /// <param name="capacity">The output buffer capacity.</param>
    /// <param name="required">Receives the text byte count.</param>
    /// <returns>The native status.</returns>
    [LibraryImport("rpf_servo", EntryPoint = "rpf_servo_navigation_next")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    internal static unsafe partial int NavigationNext(ulong handle, out uint kind, out ulong id, byte* buffer, nuint capacity, out nuint required);

    /// <summary>Settles a held engine policy request.</summary>
    /// <param name="handle">The native session handle.</param>
    /// <param name="id">The held request identifier.</param>
    /// <param name="allow">One permits the navigation; zero denies it.</param>
    /// <returns>The native status.</returns>
    [LibraryImport("rpf_servo", EntryPoint = "rpf_servo_navigation_respond")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    internal static partial int NavigationRespond(ulong handle, ulong id, uint allow);

    /// <summary>Releases the current thread's runtimes after all views close.</summary>
    /// <returns>Zero on success, or a negative ABI status.</returns>
    [LibraryImport("rpf_servo", EntryPoint = "rpf_servo_shutdown_thread")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    internal static partial int ShutdownThread();

    /// <summary>Calls rpf_servo_resize.</summary>
    /// <param name="handle">The native session handle.</param>
    /// <param name="width">The physical pixel width.</param>
    /// <param name="height">The physical pixel height.</param>
    /// <param name="deviceScale">The device scale factor.</param>
    /// <returns>Zero on success, or a negative ABI status.</returns>
    [LibraryImport("rpf_servo", EntryPoint = "rpf_servo_resize")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    internal static partial int Resize(ulong handle, uint width, uint height, float deviceScale);

    /// <summary>Calls rpf_servo_history_flags.</summary>
    /// <param name="handle">The native session handle.</param>
    /// <param name="flags">Receives bit zero for back and bit one for forward.</param>
    /// <returns>Zero on success, or a negative ABI status.</returns>
    [LibraryImport("rpf_servo", EntryPoint = "rpf_servo_history_flags")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    internal static partial int HistoryFlags(ulong handle, out uint flags);

    /// <summary>Calls rpf_servo_traverse.</summary>
    /// <param name="handle">The native session handle.</param>
    /// <param name="direction">-1 to go back, or +1 to go forward.</param>
    /// <returns>Zero on success, or a negative ABI status.</returns>
    [LibraryImport("rpf_servo", EntryPoint = "rpf_servo_traverse")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    internal static partial int Traverse(ulong handle, int direction);

    /// <summary>Calls rpf_servo_reload.</summary>
    /// <param name="handle">The native session handle.</param>
    /// <returns>Zero on success, or a negative ABI status.</returns>
    [LibraryImport("rpf_servo", EntryPoint = "rpf_servo_reload")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    internal static partial int Reload(ulong handle);

    /// <summary>Calls rpf_servo_current_url.</summary>
    /// <param name="handle">The native session handle.</param>
    /// <param name="destination">The optional destination buffer.</param>
    /// <param name="capacity">The destination capacity in bytes.</param>
    /// <param name="required">Receives the required UTF-8 byte count without a terminator.</param>
    /// <returns>Zero on success, or a negative ABI status.</returns>
    [LibraryImport("rpf_servo", EntryPoint = "rpf_servo_current_url")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    internal static unsafe partial int CurrentUrl(ulong handle, byte* destination, nuint capacity, out nuint required);
}

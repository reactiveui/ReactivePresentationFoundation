// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Browser.Servo;

/// <summary>Declares the optional navigation and resize calls in the experimental adapter ABI.</summary>
internal static partial class NativeMethods
{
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

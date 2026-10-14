// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Browser.Servo;

/// <content>Provides explicit popup policy and owner-thread adoption.</content>
internal static partial class NativeMethods
{
    /// <summary>Changes whether the originating view accepts native popup requests.</summary>
    /// <param name="handle">The owning session handle.</param>
    /// <param name="enabled">One accepts bounded new views; zero denies them.</param>
    /// <returns>The native status.</returns>
    [LibraryImport("rpf_servo", EntryPoint = "rpf_servo_popup_enable")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    internal static partial int PopupEnable(ulong handle, uint enabled);

    /// <summary>Transfers one already-created child view into a new session.</summary>
    /// <param name="handle">The originating session handle.</param>
    /// <param name="width">The adopted viewport width.</param>
    /// <param name="height">The adopted viewport height.</param>
    /// <param name="child">Receives the independent child session handle.</param>
    /// <returns>One for adoption, zero when empty, or a negative failure.</returns>
    [LibraryImport("rpf_servo", EntryPoint = "rpf_servo_popup_take")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    internal static partial int PopupTake(ulong handle, uint width, uint height, out ulong child);

    /// <summary>Reads whether the engine has closed the retained view.</summary>
    /// <param name="handle">The session handle.</param>
    /// <returns>One for closed, zero for open, or a negative failure.</returns>
    [LibraryImport("rpf_servo", EntryPoint = "rpf_servo_is_closed")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    internal static partial int IsClosed(ulong handle);
}

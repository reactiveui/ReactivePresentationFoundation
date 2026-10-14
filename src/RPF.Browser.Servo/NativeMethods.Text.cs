// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Browser.Servo;

/// <content>Calls the native committed text exports.</content>
internal static partial class NativeMethods
{
    /// <summary>Forwards a keyboard packet whose character insertion arrives separately.</summary>
    /// <param name="handle">The session handle.</param>
    /// <param name="packet">The borrowed keyboard packet.</param>
    /// <param name="stroke">The nonzero correlation identifier.</param>
    /// <returns>The native status.</returns>
    [LibraryImport("rpf_servo", EntryPoint = "rpf_servo_external_keyboard")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    internal static unsafe partial int ExternalKeyboard(ulong handle, NativeKeyboardInput* packet, ulong stroke);

    /// <summary>Forwards committed text independently of composition.</summary>
    /// <param name="handle">The session handle.</param>
    /// <param name="stroke">The correlation identifier, or zero for standalone text.</param>
    /// <param name="text">The borrowed UTF-8 bytes.</param>
    /// <param name="length">The byte count.</param>
    /// <returns>The native status.</returns>
    [LibraryImport("rpf_servo", EntryPoint = "rpf_servo_commit_text")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    internal static unsafe partial int CommitText(ulong handle, ulong stroke, byte* text, nuint length);

    /// <summary>Clears outstanding text correlation.</summary>
    /// <param name="handle">The session handle.</param>
    /// <returns>The native status.</returns>
    [LibraryImport("rpf_servo", EntryPoint = "rpf_servo_clear_text")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    internal static partial int ClearText(ulong handle);
}

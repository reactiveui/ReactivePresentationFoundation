// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Browser.Servo;

/// <content>Calls the native scripting mailbox.</content>
internal static partial class NativeMethods
{
    /// <summary>Calls rpf_servo_evaluate.</summary>
    /// <param name="handle">The session.</param>
    /// <param name="request">The request identifier.</param>
    /// <param name="script">The script bytes.</param>
    /// <param name="length">The byte length.</param>
    /// <returns>The native status.</returns>
    [LibraryImport("rpf_servo", EntryPoint = "rpf_servo_evaluate")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    internal static unsafe partial int Evaluate(ulong handle, ulong request, byte* script, nuint length);

    /// <summary>Calls rpf_servo_next_script.</summary>
    /// <param name="handle">The session.</param>
    /// <param name="version">The ABI version.</param>
    /// <param name="size">The packet size.</param>
    /// <param name="packet">The queued packet.</param>
    /// <returns>The native status.</returns>
    [LibraryImport("rpf_servo", EntryPoint = "rpf_servo_next_script")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    internal static partial int NextScript(ulong handle, uint version, uint size, out NativeScriptResult packet);

    /// <summary>Calls rpf_servo_copy_script.</summary>
    /// <param name="handle">The session.</param>
    /// <param name="request">The request identifier.</param>
    /// <param name="destination">The output buffer.</param>
    /// <param name="capacity">The output capacity.</param>
    /// <param name="written">The copied byte count.</param>
    /// <returns>The native status.</returns>
    [LibraryImport("rpf_servo", EntryPoint = "rpf_servo_copy_script")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    internal static unsafe partial int CopyScript(ulong handle, ulong request, byte* destination, nuint capacity, out nuint written);

    /// <summary>Calls rpf_servo_abandon_script.</summary>
    /// <param name="handle">The session.</param>
    /// <param name="request">The request identifier.</param>
    /// <returns>The native status.</returns>
    [LibraryImport("rpf_servo", EntryPoint = "rpf_servo_abandon_script")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    internal static partial int AbandonScript(ulong handle, ulong request);
}

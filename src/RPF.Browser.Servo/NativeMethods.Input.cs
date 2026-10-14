// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Browser.Servo;

/// <content>Calls the native input exports.</content>
internal static partial class NativeMethods
{
    /// <summary>Calls rpf_servo_set_focus.</summary>
    /// <param name="handle">The session handle.</param>
    /// <param name="focused">The Boolean focus word.</param>
    /// <returns>The native status.</returns>
    [LibraryImport("rpf_servo", EntryPoint = "rpf_servo_set_focus")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    internal static partial int SetFocus(ulong handle, uint focused);

    /// <summary>Calls rpf_servo_pointer.</summary>
    /// <param name="handle">The session handle.</param>
    /// <param name="action">The pointer action.</param>
    /// <param name="button">The DOM button identifier.</param>
    /// <param name="x">The viewport horizontal position.</param>
    /// <param name="y">The viewport vertical position.</param>
    /// <returns>The native status.</returns>
    [LibraryImport("rpf_servo", EntryPoint = "rpf_servo_pointer")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    internal static partial int Pointer(ulong handle, uint action, int button, double x, double y);

    /// <summary>Calls rpf_servo_wheel.</summary>
    /// <param name="handle">The session handle.</param>
    /// <param name="x">The viewport horizontal position.</param>
    /// <param name="y">The viewport vertical position.</param>
    /// <param name="deltaX">The horizontal movement.</param>
    /// <param name="deltaY">The vertical movement.</param>
    /// <param name="mode">The movement unit.</param>
    /// <returns>The native status.</returns>
    [LibraryImport("rpf_servo", EntryPoint = "rpf_servo_wheel")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    internal static partial int Wheel(ulong handle, double x, double y, double deltaX, double deltaY, uint mode);

    /// <summary>Calls rpf_servo_keyboard.</summary>
    /// <param name="handle">The session handle.</param>
    /// <param name="packet">The borrowed keyboard packet.</param>
    /// <returns>The native status.</returns>
    [LibraryImport("rpf_servo", EntryPoint = "rpf_servo_keyboard")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    internal static unsafe partial int Keyboard(ulong handle, NativeKeyboardInput* packet);

    /// <summary>Calls rpf_servo_composition.</summary>
    /// <param name="handle">The session handle.</param>
    /// <param name="state">The composition transition.</param>
    /// <param name="text">The borrowed UTF-8 text buffer.</param>
    /// <param name="length">The text byte count.</param>
    /// <returns>The native status.</returns>
    [LibraryImport("rpf_servo", EntryPoint = "rpf_servo_composition")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    internal static unsafe partial int Composition(ulong handle, uint state, byte* text, nuint length);
}

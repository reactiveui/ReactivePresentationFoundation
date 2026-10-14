// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Browser.Servo;

/// <content>Calls the native modifier snapshot exports.</content>
internal static partial class NativeMethods
{
    /// <summary>Calls rpf_servo_pointer_with_modifiers.</summary>
    /// <param name="handle">The handle packet value.</param>
    /// <param name="action">The action packet value.</param>
    /// <param name="button">The button packet value.</param>
    /// <param name="x">The x packet value.</param>
    /// <param name="y">The y packet value.</param>
    /// <param name="modifiers">The modifiers packet value.</param>
    /// <returns>The native status.</returns>
    [LibraryImport("rpf_servo", EntryPoint = "rpf_servo_pointer_with_modifiers")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    internal static partial int PointerWithModifiers(ulong handle, uint action, int button, double x, double y, uint modifiers);

    /// <summary>Calls rpf_servo_wheel_with_modifiers.</summary>
    /// <param name="handle">The handle packet value.</param>
    /// <param name="x">The x packet value.</param>
    /// <param name="y">The y packet value.</param>
    /// <param name="deltaX">The deltaX packet value.</param>
    /// <param name="deltaY">The deltaY packet value.</param>
    /// <param name="mode">The mode packet value.</param>
    /// <param name="modifiers">The modifiers packet value.</param>
    /// <returns>The native status.</returns>
    [LibraryImport("rpf_servo", EntryPoint = "rpf_servo_wheel_with_modifiers")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    internal static partial int WheelWithModifiers(ulong handle, double x, double y, double deltaX, double deltaY, uint mode, uint modifiers);
}

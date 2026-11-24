// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.InteropServices;

namespace Microsoft.Win32;

/// <summary>Declares native seat identity queries for the Wayland startup guard.</summary>
internal static partial class NativeMethods
{
    /// <summary>Gets an event's borrowed seat.</summary>
    /// <param name="inputEvent">The borrowed event.</param>
    /// <returns>The borrowed seat.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport("libgdk-3.so.0", EntryPoint = "gdk_event_get_seat")]
    internal static partial nint GetStartupEventSeat(nint inputEvent);

    /// <summary>Gets an event's borrowed master device.</summary>
    /// <param name="inputEvent">The borrowed event.</param>
    /// <returns>The borrowed device.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport("libgdk-3.so.0", EntryPoint = "gdk_event_get_device")]
    internal static partial nint GetStartupEventDevice(nint inputEvent);

    /// <summary>Gets an event's borrowed source device.</summary>
    /// <param name="inputEvent">The borrowed event.</param>
    /// <returns>The borrowed device.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport("libgdk-3.so.0", EntryPoint = "gdk_event_get_source_device")]
    internal static partial nint GetStartupEventSourceDevice(nint inputEvent);

    /// <summary>Gets a seat's borrowed master keyboard.</summary>
    /// <param name="seat">The borrowed seat.</param>
    /// <returns>The borrowed keyboard.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport("libgdk-3.so.0", EntryPoint = "gdk_seat_get_keyboard")]
    internal static partial nint GetStartupSeatKeyboard(nint seat);

    /// <summary>Gets the device kind: master, slave or floating.</summary>
    /// <param name="device">The borrowed device.</param>
    /// <returns>The GdkDeviceType value.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport("libgdk-3.so.0", EntryPoint = "gdk_device_get_device_type")]
    internal static partial int GetStartupDeviceType(nint device);

    /// <summary>Gets the seat owning a source device.</summary>
    /// <param name="device">The borrowed source device.</param>
    /// <returns>The borrowed seat.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport("libgdk-3.so.0", EntryPoint = "gdk_device_get_seat")]
    internal static partial nint GetStartupDeviceSeat(nint device);

    /// <summary>Retains a seat identity until its held gestures retire.</summary>
    /// <param name="seat">The borrowed seat.</param>
    /// <returns>The owned seat reference.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport("libgobject-2.0.so.0", EntryPoint = "g_object_ref")]
    internal static partial nint RefStartupSeat(nint seat);
}

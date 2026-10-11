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

    /// <summary>Gets the input source category of a device.</summary>
    /// <param name="device">The borrowed device.</param>
    /// <returns>The GdkInputSource value.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport("libgdk-3.so.0", EntryPoint = "gdk_device_get_source")]
    internal static partial int GetStartupDeviceSource(nint device);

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

/// <summary>Declares keyboard lifecycle queries for the startup guard.</summary>
internal static partial class NativeMethods
{
    /// <summary>Gets the widget display.</summary>
    /// <param name="widget">The widget.</param>
    /// <returns>The borrowed display.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(Gtk, EntryPoint = "gtk_widget_get_display")]
    internal static partial nint GetStartupWidgetDisplay(nint widget);

    /// <summary>Gets the Wayland display type.</summary>
    /// <returns>The type identifier.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport("libgdk-3.so.0", EntryPoint = "gdk_wayland_display_get_type")]
    internal static partial nuint GetStartupWaylandDisplayType();

    /// <summary>Gets the display device manager.</summary>
    /// <param name="display">The display.</param>
    /// <returns>The borrowed manager.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport("libgdk-3.so.0", EntryPoint = "gdk_display_get_device_manager")]
    internal static partial nint GetStartupDeviceManager(nint display);

    /// <summary>Gets currently attached slave devices.</summary>
    /// <param name="seat">The seat.</param>
    /// <param name="capabilities">The capability mask.</param>
    /// <returns>An owned list of borrowed devices.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport("libgdk-3.so.0", EntryPoint = "gdk_seat_get_slaves")]
    internal static partial nint GetStartupSeatSlaves(nint seat, int capabilities);

    /// <summary>Gets a slave device's current master association.</summary>
    /// <param name="device">The slave.</param>
    /// <returns>The borrowed associated master, or zero after removal.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport("libgdk-3.so.0", EntryPoint = "gdk_device_get_associated_device")]
    internal static partial nint GetStartupAssociatedDevice(nint device);
}

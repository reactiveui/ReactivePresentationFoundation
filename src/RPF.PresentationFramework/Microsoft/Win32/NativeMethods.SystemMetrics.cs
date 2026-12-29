// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.InteropServices;

namespace Microsoft.Win32;

/// <summary>Declares the APIs that read the metrics of each desktop.</summary>
internal static partial class NativeMethods
{
    /// <summary>The library with the metrics API of Windows.</summary>
    private const string User32 = "user32.dll";

    /// <summary>The framework of macOS that knows the displays.</summary>
    private const string CoreGraphics = "/System/Library/Frameworks/CoreGraphics.framework/CoreGraphics";

    /// <summary>Reads a system metric of Windows.</summary>
    /// <param name="index">The metric, one of the SM_ constants.</param>
    /// <returns>The value; zero when the metric is not known.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [LibraryImport(User32, EntryPoint = "GetSystemMetrics")]
    internal static partial int GetWindowsMetric(int index);

    /// <summary>Reads the longest interval between the clicks of a double click.</summary>
    /// <returns>The interval in milliseconds.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [LibraryImport(User32, EntryPoint = "GetDoubleClickTime")]
    internal static partial uint GetDoubleClickTime();

    /// <summary>Reads the time of one blink of the caret.</summary>
    /// <returns>The time in milliseconds; all ones when the caret does not blink.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [LibraryImport(User32, EntryPoint = "GetCaretBlinkTime")]
    internal static partial uint GetCaretBlinkTime();

    /// <summary>Reads the resolution of the system, which Windows 10 and later report.</summary>
    /// <returns>The dots per inch; zero when the call is not available.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [LibraryImport(User32, EntryPoint = "GetDpiForSystem")]
    internal static partial uint GetDpiForSystem();

    /// <summary>Reads a value of a GSettings key, including the default of the schema.</summary>
    /// <param name="settings">The settings object.</param>
    /// <param name="key">The key; the schema must have it.</param>
    /// <returns>The value, which the caller releases.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(Gio, EntryPoint = "g_settings_get_value", StringMarshalling = StringMarshalling.Utf8)]
    internal static partial nint GetSettingValue(nint settings, string key);

    /// <summary>Reads the value a user or the system set for a GSettings key.</summary>
    /// <param name="settings">The settings object.</param>
    /// <param name="key">The key; the schema must have it.</param>
    /// <returns>The value, which the caller releases; zero when only the default of the schema applies.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(Gio, EntryPoint = "g_settings_get_user_value", StringMarshalling = StringMarshalling.Utf8)]
    internal static partial nint GetUserSettingValue(nint settings, string key);

    /// <summary>Gets the type of a variant.</summary>
    /// <param name="variant">The variant.</param>
    /// <returns>The borrowed type string, such as b, i, u, d or s.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(GLib, EntryPoint = "g_variant_get_type_string")]
    internal static partial nint GetVariantType(nint variant);

    /// <summary>Reads a boolean variant.</summary>
    /// <param name="variant">The variant.</param>
    /// <returns>Nonzero when it is true.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(GLib, EntryPoint = "g_variant_get_boolean")]
    internal static partial int GetVariantBoolean(nint variant);

    /// <summary>Reads a signed 32-bit variant.</summary>
    /// <param name="variant">The variant.</param>
    /// <returns>The number.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(GLib, EntryPoint = "g_variant_get_int32")]
    internal static partial int GetVariantInt32(nint variant);

    /// <summary>Reads an unsigned 32-bit variant.</summary>
    /// <param name="variant">The variant.</param>
    /// <returns>The number.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(GLib, EntryPoint = "g_variant_get_uint32")]
    internal static partial uint GetVariantUInt32(nint variant);

    /// <summary>Reads a double variant.</summary>
    /// <param name="variant">The variant.</param>
    /// <returns>The number.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(GLib, EntryPoint = "g_variant_get_double")]
    internal static partial double GetVariantDouble(nint variant);

    /// <summary>Reads a string variant.</summary>
    /// <param name="variant">The variant.</param>
    /// <param name="length">The length of the string in bytes.</param>
    /// <returns>The borrowed, zero-terminated UTF-8 string.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(GLib, EntryPoint = "g_variant_get_string")]
    internal static partial nint GetVariantString(nint variant, out nuint length);

    /// <summary>Releases a variant.</summary>
    /// <param name="variant">The variant.</param>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(GLib, EntryPoint = "g_variant_unref")]
    internal static partial void ReleaseVariant(nint variant);

    /// <summary>Gets the identifier of the main display of macOS.</summary>
    /// <returns>The display.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(CoreGraphics, EntryPoint = "CGMainDisplayID")]
    internal static partial uint GetMainDisplay();

    /// <summary>Gets the bounds of a display of macOS in points.</summary>
    /// <param name="display">The display.</param>
    /// <returns>The bounds in the global display coordinates, whose origin is the top left of the main display.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(CoreGraphics, EntryPoint = "CGDisplayBounds")]
    internal static partial CoreGraphicsRect GetDisplayBounds(uint display);

    /// <summary>Lists the active displays of macOS.</summary>
    /// <param name="capacity">The number of displays the buffer holds.</param>
    /// <param name="displays">The buffer that receives the displays.</param>
    /// <param name="count">The number of displays written.</param>
    /// <returns>Zero when the call succeeded.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(CoreGraphics, EntryPoint = "CGGetActiveDisplayList")]
    internal static partial int GetActiveDisplays(uint capacity, ref uint displays, out uint count);

    /// <summary>Sends a message that returns a floating-point number.</summary>
    /// <param name="receiver">The receiver.</param>
    /// <param name="selector">The selector.</param>
    /// <returns>The number the receiver answered with.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(ObjectiveC, EntryPoint = "objc_msgSend")]
    internal static partial double SendObjectiveCDoubleMessage(nint receiver, nint selector);

    /// <summary>Sends a message with an index that returns an object.</summary>
    /// <param name="receiver">The receiver.</param>
    /// <param name="selector">The selector.</param>
    /// <param name="index">The index.</param>
    /// <returns>The object the receiver answered with.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(ObjectiveC, EntryPoint = "objc_msgSend")]
    internal static partial nint SendObjectiveCIndexMessage(nint receiver, nint selector, nuint index);

    /// <summary>Sends a message that returns a rectangle, which the processors that return it in registers deliver directly.</summary>
    /// <param name="receiver">The receiver.</param>
    /// <param name="selector">The selector.</param>
    /// <returns>The rectangle.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(ObjectiveC, EntryPoint = "objc_msgSend")]
    internal static partial CoreGraphicsRect SendObjectiveCRectMessage(nint receiver, nint selector);

    /// <summary>Sends a message that returns a rectangle, which Intel processors return through memory.</summary>
    /// <param name="result">Receives the rectangle.</param>
    /// <param name="receiver">The receiver.</param>
    /// <param name="selector">The selector.</param>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(ObjectiveC, EntryPoint = "objc_msgSend_stret")]
    internal static partial void SendObjectiveCRectStretMessage(out CoreGraphicsRect result, nint receiver, nint selector);

    /// <summary>Reads the width of a scroller for a control size and style.</summary>
    /// <param name="receiver">The NSScroller class.</param>
    /// <param name="selector">The scroller width selector.</param>
    /// <param name="size">The NSControlSize.</param>
    /// <param name="style">The NSScrollerStyle.</param>
    /// <returns>The width in points.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(ObjectiveC, EntryPoint = "objc_msgSend")]
    internal static partial double GetScrollerWidth(nint receiver, nint selector, nuint size, nint style);

    /// <summary>Calculates a window frame for an ARM64 Mac.</summary>
    /// <param name="receiver">The NSWindow class.</param>
    /// <param name="selector">The frame calculation selector.</param>
    /// <param name="content">The content rectangle.</param>
    /// <param name="style">The style mask.</param>
    /// <returns>The frame rectangle in points.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(ObjectiveC, EntryPoint = "objc_msgSend")]
    internal static partial CoreGraphicsRect GetMacWindowFrame(nint receiver, nint selector, CoreGraphicsRect content, nuint style);

    /// <summary>Calculates a window frame using the Intel structure return convention.</summary>
    /// <param name="result">Receives the frame rectangle in points.</param>
    /// <param name="receiver">The NSWindow class.</param>
    /// <param name="selector">The frame calculation selector.</param>
    /// <param name="content">The content rectangle.</param>
    /// <param name="style">The style mask.</param>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(ObjectiveC, EntryPoint = "objc_msgSend_stret")]
    internal static partial void GetMacWindowFrameStret(out CoreGraphicsRect result, nint receiver, nint selector, CoreGraphicsRect content, nuint style);

    /// <summary>The bounds of a display: the CGRect of macOS.</summary>
    /// <param name="X">The left edge.</param>
    /// <param name="Y">The top edge.</param>
    /// <param name="Width">The width.</param>
    /// <param name="Height">The height.</param>
    [StructLayout(LayoutKind.Sequential)]
    internal readonly record struct CoreGraphicsRect(double X, double Y, double Width, double Height);
}

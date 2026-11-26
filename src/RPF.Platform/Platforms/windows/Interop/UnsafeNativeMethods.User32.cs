// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Platform.Windows.Interop;

/// <summary>Declares the Win32 calls the window backend makes; signatures follow Microsoft Learn.</summary>
internal static unsafe partial class UnsafeNativeMethods
{
    /// <summary>Registers a window class.</summary>
    /// <param name="windowClass">The class description.</param>
    /// <returns>The class atom, or zero on failure.</returns>
    [LibraryImport("user32.dll", EntryPoint = "RegisterClassExW", SetLastError = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial ushort RegisterClassEx(WndClassEx* windowClass);

    /// <summary>Creates a window.</summary>
    /// <param name="extendedStyle">The extended style flags.</param>
    /// <param name="className">The registered class name.</param>
    /// <param name="windowName">The window title.</param>
    /// <param name="style">The style flags.</param>
    /// <param name="x">The left edge.</param>
    /// <param name="y">The top edge.</param>
    /// <param name="width">The width.</param>
    /// <param name="height">The height.</param>
    /// <param name="parent">The parent or owner window.</param>
    /// <param name="menu">The menu or child id.</param>
    /// <param name="instance">The module instance.</param>
    /// <param name="parameter">The creation parameter.</param>
    /// <returns>The window, or zero on failure.</returns>
    [LibraryImport("user32.dll", EntryPoint = "CreateWindowExW", SetLastError = true, StringMarshalling = StringMarshalling.Utf16)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial nint CreateWindowEx(
        uint extendedStyle,
        string className,
        string windowName,
        uint style,
        int x,
        int y,
        int width,
        int height,
        nint parent,
        nint menu,
        nint instance,
        nint parameter);

    /// <summary>Destroys a window.</summary>
    /// <param name="window">The window.</param>
    /// <returns>Nonzero on success.</returns>
    [LibraryImport("user32.dll", EntryPoint = "DestroyWindow", SetLastError = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial int DestroyWindow(nint window);

    /// <summary>Sets a pointer-sized window attribute on 64-bit Windows.</summary>
    /// <param name="window">The window.</param>
    /// <param name="index">The attribute index.</param>
    /// <param name="value">The new value.</param>
    /// <returns>The previous value, or zero on failure.</returns>
    [LibraryImport("user32.dll", EntryPoint = "SetWindowLongPtrW", SetLastError = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial nint SetWindowLongPtr64(nint window, int index, nint value);

    /// <summary>Sets a pointer-sized window attribute on 32-bit Windows.</summary>
    /// <param name="window">The window.</param>
    /// <param name="index">The attribute index.</param>
    /// <param name="value">The new value.</param>
    /// <returns>The previous value, or zero on failure.</returns>
    [LibraryImport("user32.dll", EntryPoint = "SetWindowLongW", SetLastError = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial nint SetWindowLong32(nint window, int index, nint value);

    /// <summary>Runs the default handling for a message.</summary>
    /// <param name="window">The window.</param>
    /// <param name="message">The message.</param>
    /// <param name="wordParameter">The first parameter.</param>
    /// <param name="longParameter">The second parameter.</param>
    /// <returns>The message result.</returns>
    [LibraryImport("user32.dll", EntryPoint = "DefWindowProcW")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial nint DefWindowProc(nint window, uint message, nuint wordParameter, nint longParameter);

    /// <summary>Shows or hides a window.</summary>
    /// <param name="window">The window.</param>
    /// <param name="command">The show command.</param>
    /// <returns>Nonzero when the window was previously visible.</returns>
    [LibraryImport("user32.dll", EntryPoint = "ShowWindow")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial int ShowWindow(nint window, int command);

    /// <summary>Gets whether a window is minimized.</summary>
    /// <param name="window">The window.</param>
    /// <returns>Nonzero when minimized.</returns>
    [LibraryImport("user32.dll", EntryPoint = "IsIconic")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial int IsIconic(nint window);

    /// <summary>Gets whether a window is maximized.</summary>
    /// <param name="window">The window.</param>
    /// <returns>Nonzero when maximized.</returns>
    [LibraryImport("user32.dll", EntryPoint = "IsZoomed")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial int IsZoomed(nint window);

    /// <summary>Determines whether the window has the visible style.</summary>
    /// <param name="window">The native window.</param>
    /// <returns>Nonzero when the window is visible.</returns>
    [LibraryImport("user32.dll", EntryPoint = "IsWindowVisible")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial int IsWindowVisible(nint window);

    /// <summary>Reads the native window's placement.</summary>
    /// <param name="window">The native window.</param>
    /// <param name="placement">The placement with its length initialized.</param>
    /// <returns>Nonzero on success.</returns>
    [LibraryImport("user32.dll", EntryPoint = "GetWindowPlacement", SetLastError = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial int GetWindowPlacement(nint window, NativeWindowPlacement* placement);

    /// <summary>Updates the native window's placement.</summary>
    /// <param name="window">The native window.</param>
    /// <param name="placement">The placement with its length initialized.</param>
    /// <returns>Nonzero on success.</returns>
    [LibraryImport("user32.dll", EntryPoint = "SetWindowPlacement", SetLastError = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial int SetWindowPlacement(nint window, NativeWindowPlacement* placement);

    /// <summary>Gets the active window on the calling thread.</summary>
    /// <returns>The active window, or zero.</returns>
    [LibraryImport("user32.dll", EntryPoint = "GetActiveWindow")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial nint GetActiveWindow();

    /// <summary>Gets a window related to the specified window.</summary>
    /// <param name="window">The window.</param>
    /// <param name="command">The relationship to query.</param>
    /// <returns>The related window, or zero.</returns>
    [LibraryImport("user32.dll", EntryPoint = "GetWindow")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial nint GetWindow(nint window, uint command);

    /// <summary>Moves, sizes or reorders a window.</summary>
    /// <param name="window">The window.</param>
    /// <param name="insertAfter">The window to place it after, or a special value.</param>
    /// <param name="x">The left edge.</param>
    /// <param name="y">The top edge.</param>
    /// <param name="width">The width.</param>
    /// <param name="height">The height.</param>
    /// <param name="flags">The positioning flags.</param>
    /// <returns>Nonzero on success.</returns>
    [LibraryImport("user32.dll", EntryPoint = "SetWindowPos", SetLastError = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial int SetWindowPos(nint window, nint insertAfter, int x, int y, int width, int height, uint flags);

    /// <summary>Gets the client rectangle.</summary>
    /// <param name="window">The window.</param>
    /// <param name="rect">Receives the rectangle.</param>
    /// <returns>Nonzero on success.</returns>
    [LibraryImport("user32.dll", EntryPoint = "GetClientRect", SetLastError = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial int GetClientRect(nint window, NativeRect* rect);

    /// <summary>Converts a client point to screen coordinates.</summary>
    /// <param name="window">The window.</param>
    /// <param name="point">The point, converted in place.</param>
    /// <returns>Nonzero on success.</returns>
    [LibraryImport("user32.dll", EntryPoint = "ClientToScreen")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial int ClientToScreen(nint window, NativePoint* point);

    /// <summary>Converts a screen point to client coordinates.</summary>
    /// <param name="window">The window.</param>
    /// <param name="point">The point, converted in place.</param>
    /// <returns>Nonzero on success.</returns>
    [LibraryImport("user32.dll", EntryPoint = "ScreenToClient")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial int ScreenToClient(nint window, NativePoint* point);

    /// <summary>Gets the window rectangle including its frame.</summary>
    /// <param name="window">The window.</param>
    /// <param name="rect">Receives the rectangle.</param>
    /// <returns>Nonzero on success.</returns>
    [LibraryImport("user32.dll", EntryPoint = "GetWindowRect", SetLastError = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial int GetWindowRect(nint window, NativeRect* rect);

    /// <summary>Sets the window title.</summary>
    /// <param name="window">The window.</param>
    /// <param name="text">The title.</param>
    /// <returns>Nonzero on success.</returns>
    [LibraryImport("user32.dll", EntryPoint = "SetWindowTextW", SetLastError = true, StringMarshalling = StringMarshalling.Utf16)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial int SetWindowText(nint window, string text);

    /// <summary>Takes the next message for any window on this thread without blocking.</summary>
    /// <param name="message">Receives the message.</param>
    /// <param name="window">The window filter, or zero for all.</param>
    /// <param name="filterMin">The lowest message to take.</param>
    /// <param name="filterMax">The highest message to take.</param>
    /// <param name="remove">Whether to remove the message.</param>
    /// <returns>Nonzero when a message was available.</returns>
    [LibraryImport("user32.dll", EntryPoint = "PeekMessageW")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial int PeekMessage(Msg* message, nint window, uint filterMin, uint filterMax, uint remove);

    /// <summary>Translates key messages into character messages.</summary>
    /// <param name="message">The message.</param>
    /// <returns>Nonzero when a character message was posted.</returns>
    [LibraryImport("user32.dll", EntryPoint = "TranslateMessage")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial int TranslateMessage(Msg* message);

    /// <summary>Sends a message to its window procedure.</summary>
    /// <param name="message">The message.</param>
    /// <returns>The window procedure result.</returns>
    [LibraryImport("user32.dll", EntryPoint = "DispatchMessageW")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial nint DispatchMessage(Msg* message);

    /// <summary>Marks a region as valid so no further paint message is sent for it.</summary>
    /// <param name="window">The window.</param>
    /// <param name="rect">The region, or null for the whole client area.</param>
    /// <returns>Nonzero on success.</returns>
    [LibraryImport("user32.dll", EntryPoint = "ValidateRect")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial int ValidateRect(nint window, NativeRect* rect);

    /// <summary>Gets a display context for the client area.</summary>
    /// <param name="window">The window.</param>
    /// <returns>The device context, or zero.</returns>
    [LibraryImport("user32.dll", EntryPoint = "GetDC")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial nint GetDC(nint window);

    /// <summary>Releases a display context.</summary>
    /// <param name="window">The window.</param>
    /// <param name="deviceContext">The device context.</param>
    /// <returns>One when released.</returns>
    [LibraryImport("user32.dll", EntryPoint = "ReleaseDC")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial int ReleaseDC(nint window, nint deviceContext);

    /// <summary>Directs mouse input to a window.</summary>
    /// <param name="window">The window.</param>
    /// <returns>The previous capture window.</returns>
    [LibraryImport("user32.dll", EntryPoint = "SetCapture")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial nint SetCapture(nint window);

    /// <summary>Gets the capture window belonging to the current thread.</summary>
    /// <returns>The capture window, or zero.</returns>
    [LibraryImport("user32.dll", EntryPoint = "GetCapture")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial nint GetCapture();

    /// <summary>Releases mouse capture.</summary>
    /// <returns>Nonzero on success.</returns>
    [LibraryImport("user32.dll", EntryPoint = "ReleaseCapture", SetLastError = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial int ReleaseCapture();

    /// <summary>Requests a leave notification when the pointer exits the window.</summary>
    /// <param name="track">The request.</param>
    /// <returns>Nonzero on success.</returns>
    [LibraryImport("user32.dll", EntryPoint = "TrackMouseEvent", SetLastError = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial int TrackMouseEvent(TrackMouseEventInfo* track);

    /// <summary>Loads a predefined cursor.</summary>
    /// <param name="instance">The module, or zero for system cursors.</param>
    /// <param name="cursorName">The resource id as a pointer-sized value.</param>
    /// <returns>The cursor, or zero.</returns>
    [LibraryImport("user32.dll", EntryPoint = "LoadCursorW", SetLastError = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial nint LoadCursor(nint instance, nint cursorName);

    /// <summary>Sets the current cursor.</summary>
    /// <param name="cursor">The cursor.</param>
    /// <returns>The previous cursor.</returns>
    [LibraryImport("user32.dll", EntryPoint = "SetCursor")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial nint SetCursor(nint cursor);

    /// <summary>Gets the state of a key.</summary>
    /// <param name="virtualKey">The virtual key code.</param>
    /// <returns>The high bit is set when the key is down.</returns>
    [LibraryImport("user32.dll", EntryPoint = "GetKeyState")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial short GetKeyState(int virtualKey);

    /// <summary>Maps between virtual keys and scan codes.</summary>
    /// <param name="code">The code to translate.</param>
    /// <param name="mapType">The translation to perform.</param>
    /// <returns>The translated code, or zero.</returns>
    [LibraryImport("user32.dll", EntryPoint = "MapVirtualKeyW")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial uint MapVirtualKey(uint code, uint mapType);

    /// <summary>Sets the process DPI awareness.</summary>
    /// <param name="value">The awareness context handle.</param>
    /// <returns>Nonzero on success.</returns>
    [LibraryImport("user32.dll", EntryPoint = "SetProcessDpiAwarenessContext", SetLastError = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial int SetProcessDpiAwarenessContext(nint value);

    /// <summary>Gets a window's DPI.</summary>
    /// <param name="window">The window.</param>
    /// <returns>The DPI, or zero for an invalid window.</returns>
    [LibraryImport("user32.dll", EntryPoint = "GetDpiForWindow")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial uint GetDpiForWindow(nint window);

    /// <summary>Gets the system DPI.</summary>
    /// <returns>The DPI.</returns>
    [LibraryImport("user32.dll", EntryPoint = "GetDpiForSystem")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial uint GetDpiForSystem();

    /// <summary>Converts a client rectangle to the window rectangle that holds it, for a DPI.</summary>
    /// <param name="rect">The rectangle, converted in place.</param>
    /// <param name="style">The window style.</param>
    /// <param name="hasMenu">Whether the window has a menu.</param>
    /// <param name="extendedStyle">The extended style.</param>
    /// <param name="dpi">The DPI.</param>
    /// <returns>Nonzero on success.</returns>
    [LibraryImport("user32.dll", EntryPoint = "AdjustWindowRectExForDpi", SetLastError = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial int AdjustWindowRectExForDpi(NativeRect* rect, uint style, int hasMenu, uint extendedStyle, uint dpi);

    /// <summary>Gets the monitor nearest a window.</summary>
    /// <param name="window">The window.</param>
    /// <param name="flags">The fallback behaviour.</param>
    /// <returns>The monitor.</returns>
    [LibraryImport("user32.dll", EntryPoint = "MonitorFromWindow")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial nint MonitorFromWindow(nint window, uint flags);

    /// <summary>Gets monitor details.</summary>
    /// <param name="monitor">The monitor.</param>
    /// <param name="info">Receives the details; its size must be set first.</param>
    /// <returns>Nonzero on success.</returns>
    [LibraryImport("user32.dll", EntryPoint = "GetMonitorInfoW")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial int GetMonitorInfo(nint monitor, MonitorInfo* info);

    /// <summary>Sends a message to a window.</summary>
    /// <param name="window">The window.</param>
    /// <param name="message">The message.</param>
    /// <param name="wordParameter">The first parameter.</param>
    /// <param name="longParameter">The second parameter.</param>
    /// <returns>The message result.</returns>
    [LibraryImport("user32.dll", EntryPoint = "SendMessageW")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial nint SendMessage(nint window, uint message, nuint wordParameter, nint longParameter);

    /// <summary>Extracts icons from a file.</summary>
    /// <param name="path">The executable path.</param>
    /// <param name="index">The icon index.</param>
    /// <param name="large">Receives the large icon.</param>
    /// <param name="small">Receives the small icon.</param>
    /// <param name="count">The number of icons to extract.</param>
    /// <returns>The number of icons extracted.</returns>
    [LibraryImport("shell32.dll", EntryPoint = "ExtractIconExW", StringMarshalling = StringMarshalling.Utf16)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial uint ExtractIconEx(string path, int index, nint* large, nint* small, uint count);

    /// <summary>Destroys an icon.</summary>
    /// <param name="icon">The icon.</param>
    /// <returns>Nonzero on success.</returns>
    [LibraryImport("user32.dll", EntryPoint = "DestroyIcon", SetLastError = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial int DestroyIcon(nint icon);
}

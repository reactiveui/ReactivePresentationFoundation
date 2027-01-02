// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.InteropServices;

namespace DesktopParity;

/// <summary>Native calls used by the Windows parity fixtures.</summary>
public sealed partial class DesktopParityTests
{
    /// <summary>Win32 and OLE entry points.</summary>
    private static partial class NativeMethods
    {
        /// <summary>Read the DPI associated with a window.</summary>
        /// <param name="handle">The window handle.</param>
        /// <returns>The window DPI.</returns>
        [LibraryImport("user32.dll")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static partial uint GetDpiForWindow(nint handle);

        /// <summary>Get the system menu for a window.</summary>
        /// <param name="handle">The window handle.</param>
        /// <param name="revert">Whether to revert the menu to its default state.</param>
        /// <returns>The system menu handle.</returns>
        [LibraryImport("user32.dll")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static partial nint GetSystemMenu(nint handle, int revert);

        /// <summary>Read the flags for a system menu item.</summary>
        /// <param name="menu">The menu handle.</param>
        /// <param name="id">The command identifier.</param>
        /// <param name="flags">The menu item lookup flags.</param>
        /// <returns>The menu state flags.</returns>
        [LibraryImport("user32.dll")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static partial uint GetMenuState(nint menu, uint id, uint flags);

        /// <summary>Read a desktop window manager attribute.</summary>
        /// <param name="handle">The window handle.</param>
        /// <param name="attribute">The attribute identifier.</param>
        /// <param name="value">The storage for the attribute value.</param>
        /// <param name="size">The size of the value in bytes.</param>
        /// <returns>The HRESULT.</returns>
        [LibraryImport("dwmapi.dll")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static partial int DwmGetWindowAttribute(nint handle, int attribute, out int value, int size);

        /// <summary>Register a named clipboard format.</summary>
        /// <param name="name">The clipboard format name.</param>
        /// <returns>The registered format identifier.</returns>
        [LibraryImport("user32.dll", StringMarshalling = StringMarshalling.Utf16)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static partial int RegisterClipboardFormatW(string name);

        /// <summary>Read the current clipboard sequence number.</summary>
        /// <returns>The sequence number.</returns>
        [LibraryImport("user32.dll")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static partial uint GetClipboardSequenceNumber();

        /// <summary>Get the native data object on the OLE clipboard.</summary>
        /// <param name="data">Receives the data object pointer.</param>
        /// <returns>The HRESULT.</returns>
        [LibraryImport("ole32.dll")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static partial int OleGetClipboard(out nint data);

        /// <summary>Create an OLE stream backed by global memory.</summary>
        /// <param name="memory">The memory handle, or zero to allocate it.</param>
        /// <param name="delete">Whether to free the memory when the stream is released.</param>
        /// <param name="stream">Receives the stream pointer.</param>
        /// <returns>The HRESULT.</returns>
        [LibraryImport("ole32.dll")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static partial int CreateStreamOnHGlobal(nint memory, int delete, out nint stream);

        /// <summary>Release the storage returned by an OLE data object.</summary>
        /// <param name="medium">The storage medium to release.</param>
        [LibraryImport("ole32.dll")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static partial void ReleaseStgMedium(Span<nint> medium);

        /// <summary>Read or change the system contrast settings.</summary>
        /// <param name="action">The system parameter operation.</param>
        /// <param name="size">The contrast structure size.</param>
        /// <param name="value">The contrast settings.</param>
        /// <param name="flags">The update flags.</param>
        /// <returns>A nonzero value on success.</returns>
        [LibraryImport("user32.dll", SetLastError = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static partial int SystemParametersInfoW(int action, int size, ref Contrast value, int flags);

        /// <summary>Set the process app ID for the jump list.</summary>
        /// <param name="id">The application ID.</param>
        /// <returns>The HRESULT.</returns>
        [LibraryImport("shell32.dll", StringMarshalling = StringMarshalling.Utf16)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static partial int SetCurrentProcessExplicitAppUserModelID(string id);

        /// <summary>Create the layered child window.</summary>
        /// <param name="ex">The extended window styles.</param>
        /// <param name="name">The window class name.</param>
        /// <param name="title">The window title.</param>
        /// <param name="style">The window styles.</param>
        /// <param name="x">The horizontal position.</param>
        /// <param name="y">The vertical position.</param>
        /// <param name="width">The window width.</param>
        /// <param name="height">The window height.</param>
        /// <param name="parent">The parent window handle.</param>
        /// <param name="menu">The menu handle or child ID.</param>
        /// <param name="instance">The module handle.</param>
        /// <param name="param">The creation parameter.</param>
        /// <returns>The child window handle.</returns>
        [LibraryImport("user32.dll", StringMarshalling = StringMarshalling.Utf16)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static partial nint CreateWindowExW(uint ex, string name, string title, uint style, int x, int y, int width, int height, nint parent, nint menu, nint instance, nint param);

        /// <summary>Destroy a native window.</summary>
        /// <param name="hwnd">The window handle.</param>
        /// <returns>A nonzero value on success.</returns>
        [LibraryImport("user32.dll")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static partial int DestroyWindow(nint hwnd);

        /// <summary>Create a compatible memory device context.</summary>
        /// <param name="dc">The reference device context.</param>
        /// <returns>The new device context handle.</returns>
        [LibraryImport("gdi32.dll")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static partial nint CreateCompatibleDC(nint dc);

        /// <summary>Create a bitmap with directly writable pixels.</summary>
        /// <param name="dc">The device context.</param>
        /// <param name="info">The bitmap definition.</param>
        /// <param name="usage">The bitmap color table format.</param>
        /// <param name="data">Receives the pixel buffer pointer.</param>
        /// <param name="section">The optional mapping handle.</param>
        /// <param name="offset">The optional mapping offset.</param>
        /// <returns>The bitmap handle.</returns>
        [LibraryImport("gdi32.dll")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static unsafe partial nint CreateDIBSection(nint dc, int* info, uint usage, out nint data, nint section, uint offset);

        /// <summary>Select a GDI object into a device context.</summary>
        /// <param name="dc">The device context.</param>
        /// <param name="bitmap">The object to select.</param>
        /// <returns>The previously selected object.</returns>
        [LibraryImport("gdi32.dll")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static partial nint SelectObject(nint dc, nint bitmap);

        /// <summary>Free a GDI object.</summary>
        /// <param name="bitmap">The object to free.</param>
        /// <returns>A nonzero value on success.</returns>
        [LibraryImport("gdi32.dll")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static partial int DeleteObject(nint bitmap);

        /// <summary>Free a memory device context.</summary>
        /// <param name="dc">The device context handle.</param>
        /// <returns>A nonzero value on success.</returns>
        [LibraryImport("gdi32.dll")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static partial int DeleteDC(nint dc);

        /// <summary>Submit the premultiplied surface to a layered window.</summary>
        /// <param name="hwnd">The layered window handle.</param>
        /// <param name="destination">The destination device context.</param>
        /// <param name="location">The optional window position.</param>
        /// <param name="size">The surface dimensions.</param>
        /// <param name="source">The source device context.</param>
        /// <param name="origin">The origin of the surface in the source context.</param>
        /// <param name="key">The color key.</param>
        /// <param name="blend">The blending parameters.</param>
        /// <param name="flags">The update mode.</param>
        /// <returns>A nonzero value on success.</returns>
        [LibraryImport("user32.dll")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static unsafe partial int UpdateLayeredWindow(nint hwnd, nint destination, nint location, long* size, nint source, long* origin, uint key, uint* blend, uint flags);
    }
}

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.InteropServices;

namespace RPF.Presentation.Tests;

/// <summary>Exercises real GTK chooser windows on an isolated Linux display.</summary>
public sealed partial class FileDialogNativeTests
{
    /// <summary>Calibration state for the current chooser on its GTK owner thread.</summary>
    [ThreadStatic]
    private static NestedPointerState? _nestedPointer;

    /// <summary>Moves the private Weston pointer to a native row and clicks after GTK observes it.</summary>
    /// <param name="window">The GTK Wayland chooser window.</param>
    /// <param name="tree">The GTK file-list tree.</param>
    /// <param name="rowIndex">The row to click.</param>
    /// <param name="doubleClick">Whether to activate the row.</param>
    /// <returns>True after the click is submitted; false while waiting for pointer calibration.</returns>
    private static bool SendFolderListWaylandClick(nint window, nint tree, int rowIndex, bool doubleClick)
    {
        CheckNestedInputEnvironment(window);
        var target = GetFolderListRowPoint(window, tree, rowIndex);
        var state = GetNestedPointerState(window, target);
        var display = NativeMethods.NestedOpenDisplay(0);
        if (display == 0)
        {
            throw new InvalidOperationException("The private Xvfb display is unavailable.");
        }

        try
        {
            var host = FindNestedWestonHost(display);
            _ = NativeMethods.EscapeSetFocus(display, host, 1, 0);
            _ = NativeMethods.EscapeSync(display, 0);
            if (NativeMethods.NestedWindowIsActive(window) == 0)
            {
                return false;
            }

            return AdvanceNestedPointer(display, window, host, state, doubleClick);
        }
        finally
        {
            _ = NativeMethods.NestedCloseDisplay(display);
        }
    }

    /// <summary>Reuses calibration only for an unchanged chooser and target.</summary>
    /// <param name="window">The GTK chooser.</param>
    /// <param name="target">The chooser-relative row position.</param>
    /// <returns>The current pointer calibration state.</returns>
    private static NestedPointerState GetNestedPointerState(nint window, (int X, int Y) target)
    {
        var state = _nestedPointer;
        if (state is null || state.Window != window || state.TargetX != target.X || state.TargetY != target.Y)
        {
            state = new(window, target.X, target.Y);
            _nestedPointer = state;
        }

        return state;
    }

    /// <summary>Advances pointer calibration or sends a verified click.</summary>
    /// <param name="display">The private X connection.</param>
    /// <param name="window">The GTK chooser.</param>
    /// <param name="host">The Weston host window.</param>
    /// <param name="state">The pointer calibration state.</param>
    /// <param name="doubleClick">Whether to activate the row.</param>
    /// <returns>Whether the target click was sent.</returns>
    private static bool AdvanceNestedPointer(nint display, nint window, nuint host, NestedPointerState state, bool doubleClick)
    {
        var x = 0;
        var y = 0;
        var observed = state.HasMove && TryGetChooserPointer(window, out x, out y);
        if (observed && Math.Abs(x - state.TargetX) <= 1 && Math.Abs(y - state.TargetY) <= 1)
        {
            _nestedPointer = null;
            return SendRowButtons(display, doubleClick);
        }

        var bounds = GetNestedHostBounds(display, host);
        if (observed)
        {
            CorrectNestedPointer(state, bounds, x, y);
        }
        else
        {
            ScanNestedPointer(state, bounds);
        }

        if (NativeMethods.FileListMotion(display, -1, bounds.X + state.X, bounds.Y + state.Y, 0) == 0)
        {
            throw new InvalidOperationException("Cannot move the private Weston host pointer.");
        }

        state.HasMove = true;
        _ = NativeMethods.EscapeSync(display, 0);
        return false;
    }

    /// <summary>Corrects a witnessed chooser-relative pointer position.</summary>
    /// <param name="state">The pointer calibration state.</param>
    /// <param name="bounds">The private host bounds.</param>
    /// <param name="x">The observed chooser-relative X coordinate.</param>
    /// <param name="y">The observed chooser-relative Y coordinate.</param>
    private static void CorrectNestedPointer(NestedPointerState state, (int X, int Y, int Width, int Height) bounds, int x, int y)
    {
        const int correctionLimit = 8;
        state.Corrections++;
        if (state.Corrections > correctionLimit)
        {
            throw new InvalidOperationException("The private Weston pointer could not be calibrated to the GTK row.");
        }

        state.X += state.TargetX - x;
        state.Y += state.TargetY - y;
        if (state.X >= 0 && state.Y >= 0 && state.X < bounds.Width && state.Y < bounds.Height)
        {
            return;
        }

        throw new InvalidOperationException("The Wayland row lies outside the private Weston host.");
    }

    /// <summary>Searches the private host for a point inside the chooser.</summary>
    /// <param name="state">The pointer calibration state.</param>
    /// <param name="bounds">The private host bounds.</param>
    private static void ScanNestedPointer(NestedPointerState state, (int X, int Y, int Width, int Height) bounds)
    {
        const int gridStep = 100;
        const int midpoint = 2;
        var columns = (bounds.Width + gridStep - 1) / gridStep;
        var rows = (bounds.Height + gridStep - 1) / gridStep;
        if (state.GridIndex >= columns * rows)
        {
            throw new InvalidOperationException("The private Weston pointer never entered the GTK chooser.");
        }

        state.X = Math.Min(((state.GridIndex % columns) * gridStep) + (gridStep / midpoint), bounds.Width - 1);
        state.Y = Math.Min(((state.GridIndex / columns) * gridStep) + (gridStep / midpoint), bounds.Height - 1);
        state.GridIndex++;
    }

    /// <summary>Gets the isolated Weston host's bounds in the private X server.</summary>
    /// <param name="display">The private X connection.</param>
    /// <param name="host">The verified Weston host window.</param>
    /// <returns>Root-relative origin and size.</returns>
    private static (int X, int Y, int Width, int Height) GetNestedHostBounds(nint display, nuint host)
    {
        if (NativeMethods.NestedPointerGeometry(display, host, out var root, out _, out _, out var width, out var height, out _, out _) == 0 || width == 0 || height == 0 ||
            NativeMethods.NestedPointerTranslate(display, host, root, 0, 0, out var x, out var y, out _) == 0)
        {
            throw new InvalidOperationException("Cannot determine the private Weston host bounds.");
        }

        return (x, y, checked((int)width), checked((int)height));
    }

    /// <summary>Observes the native Wayland pointer only while it belongs to the chooser.</summary>
    /// <param name="window">The GTK chooser.</param>
    /// <param name="x">Pointer X relative to its GDK window.</param>
    /// <param name="y">Pointer Y relative to its GDK window.</param>
    /// <returns>Whether the pointer is inside the chooser's GDK window hierarchy.</returns>
    private static bool TryGetChooserPointer(nint window, out int x, out int y)
    {
        x = 0;
        y = 0;
        var top = NativeMethods.EscapeGdkWindow(window);
        var display = top == 0 ? 0 : NativeMethods.EscapeGdkDisplay(top);
        var seat = display == 0 ? 0 : NativeMethods.NestedPointerSeat(display);
        var pointer = seat == 0 ? 0 : NativeMethods.NestedPointerDevice(seat);
        if (pointer == 0)
        {
            return false;
        }

        var under = NativeMethods.NestedPointerAt(pointer, out var pointerX, out var pointerY);
        return TranslateNestedPointer(under, top, pointerX, pointerY, out x, out y);
    }

    /// <summary>Translates the pointer position through the chooser's effective GDK parents.</summary>
    /// <param name="window">The pointer's GDK window.</param>
    /// <param name="top">The chooser's GDK window.</param>
    /// <param name="pointerX">The pointer's X coordinate in its window.</param>
    /// <param name="pointerY">The pointer's Y coordinate in its window.</param>
    /// <param name="x">The chooser-relative X coordinate.</param>
    /// <param name="y">The chooser-relative Y coordinate.</param>
    /// <returns>Whether the pointer is inside the chooser hierarchy.</returns>
    private static bool TranslateNestedPointer(nint window, nint top, double pointerX, double pointerY, out int x, out int y)
    {
        x = 0;
        y = 0;
        while (window != 0 && window != top)
        {
            NativeMethods.NestedPointerToParent(window, pointerX, pointerY, out var parentX, out var parentY);
            pointerX = parentX;
            pointerY = parentY;
            window = NativeMethods.NestedPointerParent(window);
        }

        if (window == 0 || top == 0)
        {
            return false;
        }

        x = checked((int)Math.Round(pointerX));
        y = checked((int)Math.Round(pointerY));
        return true;
    }

    /// <summary>Declares the isolated Wayland pointer test operations.</summary>
    private static partial class NativeMethods
    {
        /// <summary>Reads the geometry of a private X11 drawable.</summary>
        /// <param name="display">The private X11 connection.</param>
        /// <param name="drawable">The Weston host drawable.</param>
        /// <param name="root">The returned root window.</param>
        /// <param name="x">The returned X position relative to the parent.</param>
        /// <param name="y">The returned Y position relative to the parent.</param>
        /// <param name="width">The returned drawable width.</param>
        /// <param name="height">The returned drawable height.</param>
        /// <param name="border">The returned border width.</param>
        /// <param name="depth">The returned pixel depth.</param>
        /// <returns>Nonzero when the geometry was read.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libX11.so.6", EntryPoint = "XGetGeometry")]
        internal static partial int NestedPointerGeometry(nint display, nuint drawable, out nuint root, out int x, out int y, out uint width, out uint height, out uint border, out uint depth);

        /// <summary>Translates a point between private X11 windows.</summary>
        /// <param name="display">The private X11 connection.</param>
        /// <param name="source">The source window.</param>
        /// <param name="destination">The destination window.</param>
        /// <param name="x">The source-relative X coordinate.</param>
        /// <param name="y">The source-relative Y coordinate.</param>
        /// <param name="resultX">The returned destination-relative X coordinate.</param>
        /// <param name="resultY">The returned destination-relative Y coordinate.</param>
        /// <param name="child">The destination child containing the point, if any.</param>
        /// <returns>Nonzero when the coordinates were translated.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libX11.so.6", EntryPoint = "XTranslateCoordinates")]
        internal static partial int NestedPointerTranslate(nint display, nuint source, nuint destination, int x, int y, out int resultX, out int resultY, out nuint child);

        /// <summary>Gets the default seat of a GDK display.</summary>
        /// <param name="display">The borrowed GDK display.</param>
        /// <returns>The borrowed default seat, or zero when unavailable.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgdk-3.so.0", EntryPoint = "gdk_display_get_default_seat")]
        internal static partial nint NestedPointerSeat(nint display);

        /// <summary>Gets the master pointer device for a GDK seat.</summary>
        /// <param name="seat">The borrowed GDK seat.</param>
        /// <returns>The borrowed pointer device, or zero when unavailable.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgdk-3.so.0", EntryPoint = "gdk_seat_get_pointer")]
        internal static partial nint NestedPointerDevice(nint seat);

        /// <summary>Gets the GDK window beneath a pointer device.</summary>
        /// <param name="device">The master pointer device.</param>
        /// <param name="x">The returned X coordinate relative to the window.</param>
        /// <param name="y">The returned Y coordinate relative to the window.</param>
        /// <returns>The borrowed window under the pointer, or zero when unknown.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgdk-3.so.0", EntryPoint = "gdk_device_get_window_at_position")]
        internal static partial nint NestedPointerAt(nint device, out int x, out int y);

        /// <summary>Translates GDK window coordinates to its effective parent.</summary>
        /// <param name="window">The borrowed child GDK window.</param>
        /// <param name="x">The child-relative X coordinate.</param>
        /// <param name="y">The child-relative Y coordinate.</param>
        /// <param name="parentX">The returned parent-relative X coordinate.</param>
        /// <param name="parentY">The returned parent-relative Y coordinate.</param>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgdk-3.so.0", EntryPoint = "gdk_window_coords_to_parent")]
        internal static partial void NestedPointerToParent(nint window, double x, double y, out double parentX, out double parentY);

        /// <summary>Gets the effective parent of a GDK window.</summary>
        /// <param name="window">The borrowed GDK window.</param>
        /// <returns>The borrowed effective parent, or zero for a root.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgdk-3.so.0", EntryPoint = "gdk_window_get_effective_parent")]
        internal static partial nint NestedPointerParent(nint window);
    }
}

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;

namespace RPF.Presentation.Tests;

/// <summary>Exercises real GTK chooser windows on an isolated Linux display.</summary>
public sealed partial class FileDialogNativeTests
{
    /// <summary>Sends one pointer click to an identified native folder row.</summary>
    /// <param name="window">The native dialog.</param>
    /// <param name="tree">The native file list.</param>
    /// <param name="rowIndex">The zero-based row index.</param>
    /// <param name="doubleClick">Whether to activate the row with a double-click.</param>
    /// <returns>Whether the click was sent; false permits a pending Wayland pointer move to complete.</returns>
    private static bool SendFolderListRowClick(nint window, nint tree, int rowIndex, bool doubleClick = false)
    {
        if (tree == 0)
        {
            return false;
        }

        if (Environment.GetEnvironmentVariable("RPF_NESTED_WESTON_PID") is not null)
        {
            return SendFolderListWaylandClick(window, tree, rowIndex, doubleClick);
        }

        var point = GetFolderListRowPoint(window, tree, rowIndex);
        var gdk = NativeMethods.EscapeGdkWindow(window);
        if (gdk == 0)
        {
            throw new InvalidOperationException("The native folder dialog has no mapped GDK window.");
        }

        var display = NativeMethods.EscapeXDisplay(NativeMethods.EscapeGdkDisplay(gdk));
        if (display == 0 || NativeMethods.FileListOrigin(gdk, out var x, out var y) == 0)
        {
            throw new InvalidOperationException("The native folder dialog has no X11 pointer target.");
        }

        _ = NativeMethods.EscapeSetFocus(display, NativeMethods.EscapeXid(gdk), 1, 0);
        var motion = NativeMethods.FileListMotion(display, -1, x + point.X, y + point.Y, 0);
        return motion != 0 && SendRowButtons(display, doubleClick);
    }

    /// <summary>Sends contiguous button transitions after positioning the private display pointer.</summary>
    /// <param name="display">The X11 display owning the chooser or the nested compositor.</param>
    /// <param name="doubleClick">Whether to send a second click.</param>
    /// <returns>Whether all requested transitions were sent.</returns>
    private static bool SendRowButtons(nint display, bool doubleClick)
    {
        const nuint DoubleClickDelay = 20;
        var down = NativeMethods.FileListButton(display, 1, 1, 0);
        var up = NativeMethods.FileListButton(display, 1, 0, 0);
        var sent = down != 0 && up != 0;
        if (sent && doubleClick)
        {
            down = NativeMethods.FileListButton(display, 1, 1, DoubleClickDelay);
            up = NativeMethods.FileListButton(display, 1, 0, 0);
            sent = down != 0 && up != 0;
        }

        _ = NativeMethods.EscapeSync(display, 0);
        return sent;
    }

    /// <summary>Gets the center of a native row's name column relative to the dialog.</summary>
    /// <param name="window">The native dialog.</param>
    /// <param name="tree">The native file list.</param>
    /// <param name="rowIndex">The zero-based row index.</param>
    /// <returns>The dialog-relative pointer target.</returns>
    private static unsafe (int X, int Y) GetFolderListRowPoint(nint window, nint tree, int rowIndex)
    {
        const int rectangleLength = 4;
        const int widthIndex = 2;
        const int heightIndex = 3;
        const int midpointDivisor = 2;
        const int nameOffset = 80;
        if (tree == 0)
        {
            throw new InvalidOperationException("The native folder list is unavailable.");
        }

        var path = NativeMethods.TreePath(rowIndex.ToString(CultureInfo.InvariantCulture));
        try
        {
            int* area = stackalloc int[rectangleLength];
            new Span<int>(area, rectangleLength).Clear();
            var type = (nuint)Call("GetFileChooserWidgetType")!;
            var column = NativeMethods.GetChooserTemplateChild(FileChooser(window), type, "list_name_column");
            NativeMethods.FileListArea(tree, path, column, (nint)area);
            if (area[widthIndex] <= 0 || area[heightIndex] <= 0)
            {
                throw new InvalidOperationException("The native folder row has no pointer target.");
            }

            NativeMethods.FileListToWidget(tree, area[0] + Math.Min(area[widthIndex] / midpointDivisor, nameOffset), area[1] + (area[heightIndex] / midpointDivisor), out var x, out var y);
            if (NativeMethods.FileListTranslate(tree, window, x, y, out var targetX, out var targetY) == 0)
            {
                throw new InvalidOperationException("The native folder row cannot be translated to its dialog.");
            }

            return (targetX, targetY);
        }
        finally
        {
            NativeMethods.FreeTreePath(path);
        }
    }
}

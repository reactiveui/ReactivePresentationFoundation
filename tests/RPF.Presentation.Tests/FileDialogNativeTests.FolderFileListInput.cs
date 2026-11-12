// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace RPF.Presentation.Tests;

/// <summary>Exercises real GTK chooser windows on an isolated Linux display.</summary>
public sealed partial class FileDialogNativeTests
{
    /// <summary>The X11 Home keysym used to select the first row.</summary>
    private const nuint FileListHomeKey = 0xff50;

    /// <summary>The stage waiting for the native directory navigation.</summary>
    private const int FileListNavigatingStage = 2;

    /// <summary>The stage after explicit selection.</summary>
    private const int FileListSubmittedStage = 3;

    /// <summary>Checks native file-list navigation before explicit acceptance.</summary>
    /// <param name="dataDirectory">The isolated recent database directory.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task VerifyFolderFileListInput(string dataDirectory)
    {
        var root = Directory.CreateTempSubdirectory("rpf-file-list-input-");
        try
        {
            var observations = new List<(string Target, bool Record, bool Veto, bool? Result, string Selected, int Events, bool Focused, bool Sent, bool Navigated)>();
            foreach (var mouse in new[] { false, true })
            {
                foreach (var option in new[] { (Record: true, Veto: false), (Record: false, Veto: false), (Record: true, Veto: true) })
                {
                    var parent = root.CreateSubdirectory($"{mouse}-{option.Record}-{option.Veto}");
                    var child = parent.CreateSubdirectory("child 日本語 100%").FullName;
                    var observation = ExerciseFolderFileListInput(parent.FullName, child, mouse, option.Record, option.Veto);
                    observations.Add((child, option.Record, option.Veto, observation.Result, observation.Selected, observation.Events,
                        observation.Focused, observation.Sent, observation.Navigated));
                }
            }

            var file = Path.Combine(dataDirectory, "recently-used.xbel");
            _ = WaitForRecentItem(NativeMethods.DefaultRecentManager(), new Uri(Path.Combine(root.FullName, "absent")).AbsoluteUri, expectItem: false);
            _ = ObservePersistedBookmarks(file);
            foreach (var observation in observations)
            {
                await Assert.That(observation.Focused).IsTrue();
                await Assert.That(observation.Sent).IsTrue();
                await Assert.That(observation.Navigated).IsTrue();
                await Assert.That(observation.Result).IsEqualTo(!observation.Veto);
                await Assert.That(observation.Events).IsEqualTo(1);
                await Assert.That(observation.Selected).IsEqualTo(observation.Veto ? "previous" : observation.Target);
                await Assert.That(RecentApplicationCount(file, new Uri(observation.Target).AbsoluteUri))
                    .IsEqualTo(observation.Record && !observation.Veto ? "1" : null);
                await Assert.That(RecentApplicationCount(file, new Uri(Path.GetDirectoryName(observation.Target)!).AbsoluteUri)).IsNull();
            }
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    /// <summary>Uses XTest input on a focused native file-list row and then selects the navigated directory.</summary>
    /// <param name="parent">The initial folder containing one child.</param>
    /// <param name="child">The folder to enter.</param>
    /// <param name="mouse">Whether to use a double-click instead of Return.</param>
    /// <param name="record">Whether accepted selections are recorded.</param>
    /// <param name="veto">Whether FolderOk rejects selection.</param>
    /// <returns>The observed native navigation and dialog result.</returns>
    private static (bool? Result, string Selected, int Events, bool Focused, bool Sent, bool Navigated) ExerciseFolderFileListInput(
        string parent,
        string child,
        bool mouse,
        bool record,
        bool veto)
    {
        var dialog = new OpenFolderDialog { InitialDirectory = parent, FolderName = "previous", AddToRecent = record };
        var events = 0;
        dialog.FolderOk += (_, args) =>
        {
            events++;
            args.Cancel = veto;
        };
        var stage = 0;
        var focused = false;
        var sent = false;
        var navigated = false;
        var result = Drive(() => dialog.ShowDialog(), (window, message, tick) =>
        {
            if (message || tick < SelectionTick)
            {
                return;
            }

            CheckPhysicalFileListTimeout(window, tick, (mouse, stage, focused, sent, events));

            if (events != 0 && veto)
            {
                NativeMethods.Respond(window, Cancel);
                return;
            }

            if (stage == 0 && CurrentFolder(window) == parent)
            {
                var tree = FindPhysicalFileList(window);
                (focused, sent) = BeginFileListSelection(window, tree);
                if (!focused)
                {
                    return;
                }

                stage = 1;
            }
            else if (stage == 1 && SelectedNames(window).SequenceEqual([child], StringComparer.Ordinal))
            {
                var tree = FindPhysicalFileList(window);
                if (tree == 0)
                {
                    return;
                }

                sent &= mouse ? SendFileListDoubleClick(window, tree) : SendReturn(window);
                stage = FileListNavigatingStage;
            }
            else if (stage == FileListNavigatingStage && CurrentFolder(window) == child)
            {
                navigated = events == 0;
                ClickFolderSelect(window);
                stage = FileListSubmittedStage;
            }
        });
        return (result, dialog.FolderName, events, focused, sent, navigated);
    }

    /// <summary>Reports the native selection state before the general automation timeout.</summary>
    /// <param name="window">The top-level chooser.</param>
    /// <param name="tick">The automation tick.</param>
    /// <param name="state">The file-list input state.</param>
    private static void CheckPhysicalFileListTimeout(nint window, int tick, (bool Mouse, int Stage, bool Focused, bool Sent, int Events) state)
    {
        if (tick != MaximumTicks - 1)
        {
            return;
        }

        throw new InvalidOperationException($"File-list input {state}, folder={CurrentFolder(window)}, selected={string.Join(';', SelectedNames(window))}");
    }

    /// <summary>Focuses the native list and selects its first row through XTest.</summary>
    /// <param name="window">The top-level chooser.</param>
    /// <param name="tree">The native file list.</param>
    /// <returns>The observed focus and input submission.</returns>
    private static (bool Focused, bool Sent) BeginFileListSelection(nint window, nint tree)
    {
        if (tree == 0)
        {
            return (false, false);
        }

        NativeMethods.EscapeGrabFocus(tree);
        var focused = (nint)Call("GetStartupFocus", window)! == tree;
        return (focused, focused && SendChooserKey(window, FileListHomeKey));
    }

    /// <summary>Locates GTK's loaded native one-row file list.</summary>
    /// <param name="window">The top-level chooser.</param>
    /// <returns>The borrowed list widget, or zero before it is ready.</returns>
    private static nint FindPhysicalFileList(nint window)
    {
        var chooser = FileChooser(window);
        var type = (nuint)Call("GetFileChooserWidgetType")!;
        var tree = NativeMethods.GetChooserTemplateChild(chooser, type, "browse_files_tree_view");
        var model = tree == 0 ? 0 : NativeMethods.RefreshTreeModel(tree);
        return model != 0 && NativeMethods.CountTreeChildren(model, 0) == 1 ? tree : 0;
    }

    /// <summary>Double-clicks the first visible row through contiguous XTest input.</summary>
    /// <param name="window">The top-level chooser.</param>
    /// <param name="tree">The native file list.</param>
    /// <returns>Whether motion and both button transitions reached XTest.</returns>
    private static unsafe bool SendFileListDoubleClick(nint window, nint tree)
    {
        const int coordinateCount = 4;
        const int widthIndex = 2;
        const int heightIndex = 3;
        const int midpointDivisor = 2;
        const int nameOffset = 80;
        const nuint doubleClickDelay = 20;
        var path = NativeMethods.TreePath("0");
        try
        {
            int* area = stackalloc int[coordinateCount];
            new Span<int>(area, coordinateCount).Clear();
            var chooserType = (nuint)Call("GetFileChooserWidgetType")!;
            var column = NativeMethods.GetChooserTemplateChild(FileChooser(window), chooserType, "list_name_column");
            NativeMethods.FileListArea(tree, path, column, (nint)area);
            if (area[widthIndex] <= 0 || area[heightIndex] <= 0)
            {
                throw new InvalidOperationException($"The native file-list row has invalid dimensions {area[widthIndex]} x {area[heightIndex]}.");
            }

            NativeMethods.FileListToWidget(tree, area[0] + Math.Min(area[widthIndex] / midpointDivisor, nameOffset), area[1] + (area[heightIndex] / midpointDivisor), out var x, out var y);
            if (NativeMethods.FileListTranslate(tree, window, x, y, out var topX, out var topY) == 0)
            {
                throw new InvalidOperationException("The native file-list coordinates could not be translated to its dialog.");
            }

            var gdk = NativeMethods.EscapeGdkWindow(window);
            if (gdk == 0)
            {
                throw new InvalidOperationException("The native file-list dialog has no mapped GDK window.");
            }

            _ = NativeMethods.FileListOrigin(gdk, out var rootX, out var rootY);
            var display = NativeMethods.EscapeXDisplay(NativeMethods.EscapeGdkDisplay(gdk));
            if (display == 0)
            {
                throw new InvalidOperationException("The native file-list dialog has no X11 display.");
            }

            var motion = NativeMethods.FileListMotion(display, -1, rootX + topX, rootY + topY, 0);
            var down = NativeMethods.FileListButton(display, 1, 1, 0);
            var up = NativeMethods.FileListButton(display, 1, 0, 0);
            var secondDown = NativeMethods.FileListButton(display, 1, 1, doubleClickDelay);
            var secondUp = NativeMethods.FileListButton(display, 1, 0, 0);
            _ = NativeMethods.EscapeFlush(display);
            return motion != 0 && down != 0 && up != 0 && secondDown != 0 && secondUp != 0;
        }
        finally
        {
            NativeMethods.FreeTreePath(path);
        }
    }

    /// <summary>Contains native file-list input operations.</summary>
    private static partial class NativeMethods
    {
        /// <summary>Gets a native row rectangle in tree bin-window coordinates.</summary>
        /// <param name="tree">The native tree view.</param>
        /// <param name="path">The row path.</param>
        /// <param name="column">The column, or zero for all columns.</param>
        /// <param name="rectangle">The four-integer GdkRectangle output.</param>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_tree_view_get_background_area")]
        internal static partial void FileListArea(nint tree, nint path, nint column, nint rectangle);

        /// <summary>Converts tree bin-window coordinates to widget coordinates.</summary>
        /// <param name="tree">The tree view.</param>
        /// <param name="x">The bin-window X coordinate.</param>
        /// <param name="y">The bin-window Y coordinate.</param>
        /// <param name="widgetX">The widget X coordinate.</param>
        /// <param name="widgetY">The widget Y coordinate.</param>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_tree_view_convert_bin_window_to_widget_coords")]
        internal static partial void FileListToWidget(nint tree, int x, int y, out int widgetX, out int widgetY);

        /// <summary>Translates coordinates between related GTK widgets.</summary>
        /// <param name="source">The source widget.</param>
        /// <param name="target">The target widget.</param>
        /// <param name="x">The source X coordinate.</param>
        /// <param name="y">The source Y coordinate.</param>
        /// <param name="targetX">The target X coordinate.</param>
        /// <param name="targetY">The target Y coordinate.</param>
        /// <returns>Whether translation succeeded.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_widget_translate_coordinates")]
        internal static partial int FileListTranslate(nint source, nint target, int x, int y, out int targetX, out int targetY);

        /// <summary>Gets a window's root-space position.</summary>
        /// <param name="window">The GDK window.</param>
        /// <param name="x">The root X coordinate.</param>
        /// <param name="y">The root Y coordinate.</param>
        /// <returns>The GDK result.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgdk-3.so.0", EntryPoint = "gdk_window_get_origin")]
        internal static partial int FileListOrigin(nint window, out int x, out int y);

        /// <summary>Moves the isolated X11 pointer through XTest.</summary>
        /// <param name="display">The X11 connection.</param>
        /// <param name="screen">The screen, or minus one for the current screen.</param>
        /// <param name="x">The root X coordinate.</param>
        /// <param name="y">The root Y coordinate.</param>
        /// <param name="delay">The XTest delay.</param>
        /// <returns>Whether the event request succeeded.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libXtst.so.6", EntryPoint = "XTestFakeMotionEvent")]
        internal static partial int FileListMotion(nint display, int screen, int x, int y, nuint delay);

        /// <summary>Sends a pointer-button transition through XTest.</summary>
        /// <param name="display">The X11 connection.</param>
        /// <param name="button">The pointer button.</param>
        /// <param name="pressed">Whether the button is pressed.</param>
        /// <param name="delay">The XTest delay.</param>
        /// <returns>Whether the event request succeeded.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libXtst.so.6", EntryPoint = "XTestFakeButtonEvent")]
        internal static partial int FileListButton(nint display, uint button, int pressed, nuint delay);
    }
}

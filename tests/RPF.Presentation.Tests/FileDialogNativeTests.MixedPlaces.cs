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
    /// <summary>Checks displayed mixed shortcuts and navigates through every actual sidebar row.</summary>
    /// <param name="root">The isolated fixture directory.</param>
    /// <param name="config">The configured roaming application-data directory.</param>
    /// <returns>The assertion task.</returns>
    private static async Task VerifyMixedPlaceSidebar(string root, string config)
    {
        var previousData = Environment.GetEnvironmentVariable(DataHomeVariable);
        try
        {
            var local = Directory.CreateDirectory(Path.Combine(root, "b-local-data")).FullName;
            var last = Directory.CreateDirectory(Path.Combine(root, "a-last-λ %")).FullName;
            var first = Directory.CreateDirectory(Path.Combine(root, "z-first")).FullName;
            Environment.SetEnvironmentVariable(DataHomeVariable, local);
            await Assert.That(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData, Environment.SpecialFolderOption.DoNotVerify)).IsEqualTo(local);
            var dialog = new OpenFolderDialog { InitialDirectory = root, AddToRecent = false, ClientGuid = Guid.NewGuid() };
            dialog.CustomPlaces.Add(new(first));
            dialog.CustomPlaces.Add(FileDialogCustomPlaces.RoamingApplicationData);
            dialog.CustomPlaces.Add(new(last));
            dialog.CustomPlaces.Add(FileDialogCustomPlaces.LocalApplicationData);
            string[] expected = [first, config, last, local];
            var bookmarkFirst = Environment.GetEnvironmentVariable("RPF_TEST_BOOKMARK_FIRST");
            var bookmarkSecond = Environment.GetEnvironmentVariable("RPF_TEST_BOOKMARK_SECOND");
            await Assert.That(string.IsNullOrEmpty(bookmarkFirst)).IsEqualTo(string.IsNullOrEmpty(bookmarkSecond));
            string[] bookmarks = string.IsNullOrEmpty(bookmarkFirst) ? [] : [bookmarkFirst, bookmarkSecond!];
            var navigation = new string[bookmarks.Length + expected.Length];
            Array.Copy(bookmarks, navigation, bookmarks.Length);
            Array.Copy(expected, 0, navigation, bookmarks.Length, expected.Length);
            var observation = new MixedPlaceObservation(expected, bookmarks, navigation);
            var callbacks = new List<string>();
            dialog.FolderOk += (_, _) => callbacks.Add(dialog.FolderName);
            var result = Drive(() => dialog.ShowDialog(), observation.Step);
            await Assert.That(observation.Installed).IsEquivalentTo(expected, TUnit.Assertions.Enums.CollectionOrdering.Matching);
            await Assert.That(observation.Navigated).IsEquivalentTo(navigation, TUnit.Assertions.Enums.CollectionOrdering.Matching);
            await Assert.That(observation.MessageShown).IsFalse();
            await Assert.That(observation.HomeBeforeRebuild).IsTrue();
            await Assert.That(observation.HomeAfterRebuild).IsTrue();
            await Assert.That(observation.BookmarksBeforeRebuild).IsEquivalentTo(bookmarks, TUnit.Assertions.Enums.CollectionOrdering.Matching);
            await Assert.That(observation.BookmarksAfterRebuild).IsEquivalentTo(bookmarks, TUnit.Assertions.Enums.CollectionOrdering.Matching);
            await Assert.That(result).IsTrue();
            await Assert.That(callbacks).IsEquivalentTo([local]);
            await Assert.That(dialog.FolderName).IsEqualTo(local);
            await Assert.That(observation.Displayed).IsEquivalentTo(expected, TUnit.Assertions.Enums.CollectionOrdering.Matching)
                .Because($"Displayed: {string.Join(" | ", observation.Displayed)}; after rebuild: {string.Join(" | ", observation.Rebuilt)}; navigated: {string.Join(" | ", observation.Navigated)}");
            await Assert.That(observation.LateArrival).IsEquivalentTo(expected, TUnit.Assertions.Enums.CollectionOrdering.Matching);
            await Assert.That(observation.SelectionPreserved).IsTrue();
            await Assert.That(observation.Rebuilt).IsEquivalentTo(expected, TUnit.Assertions.Enums.CollectionOrdering.Matching)
                .Because($"After sidebar rebuild: {string.Join(" | ", observation.Rebuilt)}");
        }
        finally
        {
            Environment.SetEnvironmentVariable(DataHomeVariable, previousData);
        }
    }

    /// <summary>Finds a GTK widget by its native type without relying on translated text.</summary>
    /// <param name="widget">The subtree root.</param>
    /// <param name="type">The desired native type.</param>
    /// <returns>The first matching borrowed widget, or zero.</returns>
    private static nint FindPlaceWidget(nint widget, nint type)
    {
        if (widget == 0 || NativeMethods.IsInstance(widget, type) != 0)
        {
            return widget;
        }

        if (NativeMethods.IsInstance(widget, NativeMethods.ContainerType()) == 0)
        {
            return 0;
        }

        var children = NativeMethods.ContainerChildren(widget);
        try
        {
            for (var node = children; node != 0; node = Marshal.ReadIntPtr(node, IntPtr.Size))
            {
                var match = FindPlaceWidget(Marshal.ReadIntPtr(node), type);
                if (match != 0)
                {
                    return match;
                }
            }

            return 0;
        }
        finally
        {
            NativeMethods.FreeWindows(children);
        }
    }

    /// <summary>Reads live sidebar row URIs in GTK's displayed list order.</summary>
    /// <param name="list">The sidebar's list box.</param>
    /// <param name="expected">The isolated fixture paths.</param>
    /// <returns>The fixture rows, including their current borrowed widget handles.</returns>
    private static List<(string Path, nint Row)> ReadMixedPlaceRows(nint list, string[] expected)
    {
        var result = new List<(string Path, nint Row)>();
        var index = 0;
        while (true)
        {
            var row = NativeMethods.MixedRowAtIndex(list, index);
            index++;
            if (row == 0)
            {
                return result;
            }

            NativeMethods.MixedStringProperty(row, "uri", out var value, 0);
            try
            {
                var text = Marshal.PtrToStringUTF8(value);
                if (Uri.TryCreate(text, UriKind.Absolute, out var uri) && uri.IsFile && expected.Contains(uri.LocalPath))
                {
                    result.Add((uri.LocalPath, row));
                }
            }
            finally
            {
                _ = Call("Free", value);
            }
        }
    }

    /// <summary>Distinguishes a complete sidebar from asynchronous duplicate or incomplete rows.</summary>
    /// <param name="rows">The current native rows.</param>
    /// <param name="expected">The complete unique shortcut set.</param>
    /// <returns>Whether every expected shortcut occurs exactly once, regardless of order.</returns>
    private static bool HasEveryMixedPlace(List<(string Path, nint Row)> rows, string[] expected)
    {
        if (rows.Count != expected.Length)
        {
            return false;
        }

        foreach (var path in expected)
        {
            var count = 0;
            foreach (var row in rows)
            {
                if (row.Path == path)
                {
                    count++;
                }
            }

            if (count != 1)
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Captures the current GTK rows matching isolated bookmarks.</summary>
    /// <param name="list">The current sidebar list.</param>
    /// <param name="paths">The bookmark fixture paths.</param>
    /// <param name="destination">The ordered result collection.</param>
    private static void CaptureBookmarks(nint list, string[] paths, List<string> destination)
    {
        foreach (var row in ReadMixedPlaceRows(list, paths))
        {
            destination.Add(row.Path);
        }
    }

    /// <summary>Declares native sidebar inspection and row activation operations.</summary>
    private static partial class NativeMethods
    {
        /// <summary>Detaches a retained sidebar row.</summary>
        /// <param name="list">The native list argument.</param>
        /// <param name="row">The native row argument.</param>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_container_remove")]
        internal static partial void DetachPlace(nint list, nint row);

        /// <summary>Simulates a late sidebar row.</summary>
        /// <param name="list">The native list argument.</param>
        /// <param name="row">The native row argument.</param>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_container_add")]
        internal static partial void AppendPlace(nint list, nint row);

        /// <summary>Gets the current selection.</summary>
        /// <param name="list">The native list argument.</param>
        /// <returns>The native result.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_list_box_get_selected_row")]
        internal static partial nint SelectedPlace(nint list);

        /// <summary>Gets the places sidebar type.</summary>
        /// <returns>The GTK type identifier.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_places_sidebar_get_type")]
        internal static partial nint MixedSidebarType();

        /// <summary>Gets the list box type.</summary>
        /// <returns>The GTK type identifier.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_list_box_get_type")]
        internal static partial nint MixedListBoxType();

        /// <summary>Reads whether the chooser sidebar shows its desktop entry.</summary>
        /// <param name="sidebar">The chooser-owned sidebar.</param>
        /// <returns>Nonzero if the desktop entry is enabled.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_places_sidebar_get_show_desktop")]
        internal static partial int MixedGetShowDesktop(nint sidebar);

        /// <summary>Changes only this chooser's desktop entry and rebuilds its sidebar.</summary>
        /// <param name="sidebar">The chooser-owned sidebar.</param>
        /// <param name="visible">Whether the desktop entry is enabled.</param>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_places_sidebar_set_show_desktop")]
        internal static partial void MixedSetShowDesktop(nint sidebar, int visible);

        /// <summary>Gets a row in displayed order.</summary>
        /// <param name="list">The GTK list box.</param>
        /// <param name="index">The zero-based row index.</param>
        /// <returns>The borrowed row, or zero.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_list_box_get_row_at_index")]
        internal static partial nint MixedRowAtIndex(nint list, int index);

        /// <summary>Selects the row read by GTK's sidebar activation handler.</summary>
        /// <param name="list">The sidebar list box.</param>
        /// <param name="row">The current native shortcut row.</param>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_list_box_select_row")]
        internal static partial void MixedSelectRow(nint list, nint row);

        /// <summary>Gets an allocated string property from a sidebar row.</summary>
        /// <param name="instance">The GTK row.</param>
        /// <param name="name">The property name.</param>
        /// <param name="value">The allocated property value.</param>
        /// <param name="terminator">The null argument terminator.</param>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgobject-2.0.so.0", EntryPoint = "g_object_get", StringMarshalling = StringMarshalling.Utf8)]
        internal static partial void MixedStringProperty(nint instance, string name, out nint value, nint terminator);

        /// <summary>Emits the native list box row activation signal.</summary>
        /// <param name="list">The sidebar list box.</param>
        /// <param name="signal">The row-activated signal name.</param>
        /// <param name="row">The actual sidebar row.</param>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgobject-2.0.so.0", EntryPoint = "g_signal_emit_by_name", StringMarshalling = StringMarshalling.Utf8)]
        internal static partial void MixedActivateRow(nint list, string signal, nint row);
    }

    /// <summary>Tracks ordered navigation through the live GTK sidebar.</summary>
    /// <param name="expected">The shortcut paths in collection order.</param>
    /// <param name="bookmarks">The isolated user bookmarks in their configured order.</param>
    /// <param name="navigation">Bookmark and shortcut paths to activate in order.</param>
    private sealed class MixedPlaceObservation(string[] expected, string[] bookmarks, string[] navigation)
    {
        /// <summary>The next shortcut to activate.</summary>
        private int _next;

        /// <summary>Whether the last row activation is awaiting native navigation.</summary>
        private bool _waiting;

        /// <summary>Whether Select has already been clicked.</summary>
        private bool _submitted;

        /// <summary>Whether a chooser-local sidebar rebuild has been requested.</summary>
        private bool _rebuildRequested;

        /// <summary>Gets the installed shortcut list.</summary>
        internal List<string> Installed { get; } = [];

        /// <summary>Gets the displayed row paths.</summary>
        internal List<string> Displayed { get; } = [];

        /// <summary>Gets the row order after the first registration completes last.</summary>
        internal List<string> LateArrival { get; } = [];

        /// <summary>Gets whether a later shortcut kept its selection.</summary>
        internal bool SelectionPreserved { get; private set; }

        /// <summary>Gets the displayed row paths after rebuilding the sidebar.</summary>
        internal List<string> Rebuilt { get; } = [];

        /// <summary>Gets the bookmark row order before rebuilding.</summary>
        internal List<string> BookmarksBeforeRebuild { get; } = [];

        /// <summary>Gets the bookmark row order after rebuilding.</summary>
        internal List<string> BookmarksAfterRebuild { get; } = [];

        /// <summary>Gets whether GTK's native home location exists before rebuilding.</summary>
        internal bool HomeBeforeRebuild { get; private set; }

        /// <summary>Gets whether GTK's native home location exists after rebuilding.</summary>
        internal bool HomeAfterRebuild { get; private set; }

        /// <summary>Gets the completed native navigations.</summary>
        internal List<string> Navigated { get; } = [];

        /// <summary>Gets whether an unexpected message appeared.</summary>
        internal bool MessageShown { get; private set; }

        /// <summary>Activates each current native row and accepts after navigation completes.</summary>
        /// <param name="window">The current native window.</param>
        /// <param name="message">Whether the window is an error message.</param>
        /// <param name="tick">The dispatcher tick.</param>
        internal void Step(nint window, bool message, int tick)
        {
            if (message)
            {
                MessageShown = true;
                NativeMethods.Respond(window, Okay);
                return;
            }

            var entry = FindFolderNameEntry(window);
            if (tick < SelectionTick || entry == 0 || NativeMethods.CustomPlaceSensitive(entry) == 0)
            {
                return;
            }

            if (_waiting)
            {
                if (CurrentFolder(window) != navigation[_next])
                {
                    return;
                }

                Navigated.Add(navigation[_next]);
                _next++;
                _waiting = false;
            }

            if (_next == navigation.Length)
            {
                if (!_submitted)
                {
                    _submitted = true;
                    ClickFolderSelect(window);
                }

                return;
            }

            ActivateNext(window);
        }

        /// <summary>Reads the current sidebar and emits activation for the required row.</summary>
        /// <param name="window">The chooser window.</param>
        private void ActivateNext(nint window)
        {
            var sidebar = FindPlaceWidget(window, NativeMethods.MixedSidebarType());
            var list = FindPlaceWidget(sidebar, NativeMethods.MixedListBoxType());
            if (list == 0)
            {
                return;
            }

            var rows = ReadMixedPlaceRows(list, expected);
            if (!HasEveryMixedPlace(rows, expected))
            {
                return;
            }

            var bookmarkRows = ReadMixedPlaceRows(list, bookmarks);
            if (bookmarks.Length > 0 && !HasEveryMixedPlace(bookmarkRows, bookmarks))
            {
                return;
            }

            if (_next == 0 && PrepareObservation(window, sidebar, list, rows))
            {
                return;
            }

            foreach (var row in _next < bookmarks.Length ? bookmarkRows : rows)
            {
                if (row.Path == navigation[_next])
                {
                    NativeMethods.MixedSelectRow(list, row.Row);
                    NativeMethods.MixedActivateRow(list, "row-activated", row.Row);
                    _waiting = true;
                    return;
                }
            }
        }

        /// <summary>Forces a late first result even when asynchronous metadata queries happened to finish in order.</summary>
        /// <param name="list">The live GTK list.</param>
        /// <param name="rows">The complete set of shortcuts.</param>
        private void CheckLateArrival(nint list, List<(string Path, nint Row)> rows)
        {
            var first = rows.Find(row => row.Path == expected[0]).Row;
            var last = rows.Find(row => row.Path == expected[^1]).Row;
            NativeMethods.MixedSelectRow(list, last);
            _ = NativeMethods.CloseTestRef(first);
            try
            {
                NativeMethods.DetachPlace(list, first);
                NativeMethods.AppendPlace(list, first);
                SelectionPreserved = NativeMethods.SelectedPlace(list) == last;
                foreach (var row in ReadMixedPlaceRows(list, expected))
                {
                    LateArrival.Add(row.Path);
                }
            }
            finally
            {
                NativeMethods.UnrefRecent(first);
            }
        }

        /// <summary>Captures the initial rows, requests a rebuild, and captures the replacement rows.</summary>
        /// <param name="window">The chooser window.</param>
        /// <param name="sidebar">The chooser-owned sidebar.</param>
        /// <param name="list">The sidebar's current list box.</param>
        /// <param name="rows">The current complete shortcut rows.</param>
        /// <returns>Whether a rebuild was just requested and navigation must wait.</returns>
        private bool PrepareObservation(nint window, nint sidebar, nint list, List<(string Path, nint Row)> rows)
        {
            string[] home = [Environment.GetFolderPath(Environment.SpecialFolder.UserProfile)];
            if (!_rebuildRequested)
            {
                HomeBeforeRebuild = HasEveryMixedPlace(ReadMixedPlaceRows(list, home), home);
                CaptureBookmarks(list, bookmarks, BookmarksBeforeRebuild);

                foreach (var path in ReadShortcutFolders(window))
                {
                    if (expected.Contains(path))
                    {
                        Installed.Add(path);
                    }
                }

                foreach (var row in rows)
                {
                    Displayed.Add(row.Path);
                }

                CheckLateArrival(list, rows);
                var desktop = NativeMethods.MixedGetShowDesktop(sidebar);
                _rebuildRequested = true;
                NativeMethods.MixedSetShowDesktop(sidebar, desktop == 0 ? 1 : 0);
                NativeMethods.MixedSetShowDesktop(sidebar, desktop);
                return true;
            }

            if (Rebuilt.Count == 0)
            {
                HomeAfterRebuild = HasEveryMixedPlace(ReadMixedPlaceRows(list, home), home);
                CaptureBookmarks(list, bookmarks, BookmarksAfterRebuild);

                foreach (var row in rows)
                {
                    Rebuilt.Add(row.Path);
                }
            }

            return false;
        }
    }
}

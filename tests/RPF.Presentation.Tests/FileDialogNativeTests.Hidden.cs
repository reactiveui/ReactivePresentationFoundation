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
    /// <summary>The GTK hidden-items preference and action name.</summary>
    private const string HiddenSetting = "show-hidden";

    /// <summary>Resets the isolated hidden preference before a focused native test.</summary>
    private static void ResetFocusedHiddenPreference()
    {
        if (Environment.GetEnvironmentVariable("GSETTINGS_BACKEND") != "memory")
        {
            throw new InvalidOperationException("Focused hidden-visibility tests require GSETTINGS_BACKEND=memory.");
        }

        var settings = NativeMethods.HiddenSettingsNew("org.gtk.Settings.FileChooser");
        if (settings == 0)
        {
            throw new InvalidOperationException("Could not open isolated GTK chooser settings.");
        }

        try
        {
            if (NativeMethods.HiddenSettingsSet(settings, HiddenSetting, 0) == 0)
            {
                throw new InvalidOperationException("Could not initialize isolated GTK chooser settings.");
            }
        }
        finally
        {
            NativeMethods.HiddenSettingsUnref(settings);
        }
    }

    /// <summary>Checks native hidden-file preference and refresh observations.</summary>
    /// <param name="observations">The isolated GTK observations.</param>
    /// <returns>The assertion task.</returns>
    private static async Task VerifyHiddenObservations((bool Initial, bool Changed, bool Restored, bool Persisted)[] observations)
    {
        foreach (var observation in observations)
        {
            await Assert.That(observation.Initial).IsTrue();
            await Assert.That(observation.Changed).IsTrue();
            await Assert.That(observation.Restored).IsTrue();
        }

        if (observations.Length == 0)
        {
            return;
        }

        await Assert.That(observations[0].Persisted).IsFalse();
        await Assert.That(observations[1].Persisted).IsTrue();
    }

    /// <summary>Observes the chooser's initial preference and live tree updates.</summary>
    /// <param name="parent">The owned temporary directory.</param>
    /// <param name="initial">The isolated GTK preference.</param>
    /// <param name="forced">Whether the dialog requests hidden items.</param>
    /// <returns>The observed visibility and persisted preference.</returns>
    private static (bool Initial, bool Changed, bool Restored, bool Persisted) ObserveHiddenVisibility(string parent, bool initial, bool forced)
    {
        const int waitingForChanged = 1;
        const int waitingForRestored = 2;
        const int finished = 3;
        var settings = NativeMethods.HiddenSettingsNew("org.gtk.Settings.FileChooser");
        if (settings == 0 || NativeMethods.HiddenSettingsSet(settings, HiddenSetting, initial ? 1 : 0) == 0)
        {
            throw new InvalidOperationException("Could not initialize isolated GTK chooser settings.");
        }

        try
        {
            var root = Directory.CreateDirectory(Path.Combine(parent, $"hidden-tree-{Guid.NewGuid():N}")).FullName;
            var hidden = Directory.CreateDirectory(Path.Combine(root, ".hidden")).FullName;
            var visible = Directory.CreateDirectory(Path.Combine(root, "visible")).FullName;
            var expected = initial || forced;
            var stage = 0;
            var initialSeen = false;
            var changed = false;
            var restored = false;
            var dialog = new OpenFolderDialog { RootDirectory = root, InitialDirectory = parent, ShowHiddenItems = forced, AddToRecent = false };
            _ = Drive(() => dialog.ShowDialog(), (window, message, tick) =>
            {
                if (message || tick < SelectionTick)
                {
                    return;
                }

                var tree = FindRootTree(NativeMethods.ExtraWidget(window));
                if (tree == 0)
                {
                    return;
                }

                ExpandHiddenRoot(tree);

                if (stage == 0 && MatchesHiddenTree(tree, hidden, visible, expected) && (NativeMethods.HiddenChooserGet(window) != 0) == expected)
                {
                    initialSeen = true;
                    ToggleHiddenAction(window);
                    stage = waitingForChanged;
                }
                else if (stage == waitingForChanged && MatchesHiddenTree(tree, hidden, visible, !expected))
                {
                    changed = true;
                    ToggleHiddenAction(window);
                    stage = waitingForRestored;
                }
                else if (stage == waitingForRestored && MatchesHiddenTree(tree, hidden, visible, expected))
                {
                    restored = true;
                    NativeMethods.Respond(window, Cancel);
                    stage = finished;
                }
            });
            return (initialSeen, changed, restored, NativeMethods.HiddenSettingsGet(settings, HiddenSetting) != 0);
        }
        finally
        {
            NativeMethods.HiddenSettingsUnref(settings);
        }
    }

    /// <summary>Emits the same GTK action used by the chooser's hidden-files shortcut.</summary>
    /// <param name="window">The chooser dialog.</param>
    private static void ToggleHiddenAction(nint window)
    {
        var chooser = FindHiddenChooser(window);
        if (chooser == 0)
        {
            throw new InvalidOperationException("The GTK file chooser widget was not found.");
        }

        NativeMethods.HiddenEmitAction(chooser, HiddenSetting);
    }

    /// <summary>Finds the GTK file chooser widget within a container hierarchy.</summary>
    /// <param name="widget">The current widget.</param>
    /// <returns>The borrowed chooser widget, or zero.</returns>
    private static nint FindHiddenChooser(nint widget)
    {
        if (NativeMethods.IsInstance(widget, NativeMethods.HiddenChooserType()) != 0)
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
                var found = FindHiddenChooser(Marshal.ReadIntPtr(node));
                if (found != 0)
                {
                    return found;
                }
            }

            return 0;
        }
        finally
        {
            NativeMethods.FreeWindows(children);
        }
    }

    /// <summary>Expands the root row so its directory snapshot is requested.</summary>
    /// <param name="tree">The native tree.</param>
    private static void ExpandHiddenRoot(nint tree)
    {
        var path = NativeMethods.TreePath("0");
        try
        {
            _ = NativeMethods.ExpandTreeRow(tree, path, 0);
        }
        finally
        {
            NativeMethods.FreeTreePath(path);
        }
    }

    /// <summary>Checks the ordered root rows for the selected visibility.</summary>
    /// <param name="tree">The native tree.</param>
    /// <param name="hidden">The hidden path.</param>
    /// <param name="visible">The visible path.</param>
    /// <param name="showHidden">Whether the hidden path is expected.</param>
    /// <returns>Whether the rows match.</returns>
    private static bool MatchesHiddenTree(nint tree, string hidden, string visible, bool showHidden) =>
        showHidden
            ? TreeRowFolder(tree, "0:0") == hidden && TreeRowFolder(tree, "0:1") == visible && TreeRowFolder(tree, "0:2") is null
            : TreeRowFolder(tree, "0:0") == visible && TreeRowFolder(tree, "0:1") is null;

    /// <summary>GTK and isolated GSettings calls for hidden-entry verification.</summary>
    private static partial class NativeMethods
    {
        /// <summary>Creates settings using the test process's memory backend.</summary>
        /// <param name="schema">The schema identifier.</param>
        /// <returns>The owned settings object.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgio-2.0.so.0", EntryPoint = "g_settings_new", StringMarshalling = StringMarshalling.Utf8)]
        internal static partial nint HiddenSettingsNew(string schema);

        /// <summary>Sets an isolated boolean preference.</summary>
        /// <param name="settings">The settings object.</param>
        /// <param name="key">The preference key.</param>
        /// <param name="value">The boolean value.</param>
        /// <returns>Nonzero on success.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgio-2.0.so.0", EntryPoint = "g_settings_set_boolean", StringMarshalling = StringMarshalling.Utf8)]
        internal static partial int HiddenSettingsSet(nint settings, string key, int value);

        /// <summary>Reads an isolated boolean preference.</summary>
        /// <param name="settings">The settings object.</param>
        /// <param name="key">The preference key.</param>
        /// <returns>The boolean value.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgio-2.0.so.0", EntryPoint = "g_settings_get_boolean", StringMarshalling = StringMarshalling.Utf8)]
        internal static partial int HiddenSettingsGet(nint settings, string key);

        /// <summary>Releases an owned settings object.</summary>
        /// <param name="settings">The settings object.</param>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgobject-2.0.so.0", EntryPoint = "g_object_unref")]
        internal static partial void HiddenSettingsUnref(nint settings);

        /// <summary>Reads the chooser visibility.</summary>
        /// <param name="chooser">The GTK chooser.</param>
        /// <returns>Nonzero when hidden entries are shown.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_file_chooser_get_show_hidden")]
        internal static partial int HiddenChooserGet(nint chooser);

        /// <summary>Sets the chooser's hidden-file visibility.</summary>
        /// <param name="chooser">The GTK chooser.</param>
        /// <param name="visible">Nonzero to show hidden files.</param>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_file_chooser_set_show_hidden")]
        internal static partial void HiddenChooserSet(nint chooser, int visible);

        /// <summary>Gets the GTK file chooser widget type.</summary>
        /// <returns>The GTK type identifier.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_file_chooser_widget_get_type")]
        internal static partial nint HiddenChooserType();

        /// <summary>Emits a no-argument GTK action signal.</summary>
        /// <param name="widget">The signal instance.</param>
        /// <param name="name">The signal name.</param>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgobject-2.0.so.0", EntryPoint = "g_signal_emit_by_name", StringMarshalling = StringMarshalling.Utf8)]
        internal static partial void HiddenEmitAction(nint widget, string name);
    }
}

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace RPF.Presentation.Tests;

/// <summary>Exercises real GTK chooser windows on an isolated Linux display.</summary>
public sealed partial class FileDialogNativeTests
{
    /// <summary>Checks that an unrelated visible GTK window cannot mask a chooser.</summary>
    /// <returns>Whether the chooser is selected from the ordered window list.</returns>
    private static bool ObserveChooserWindowFilter()
    {
        using var backend = CreateBackend(new OpenFolderDialog { AddToRecent = false });
        var chooser = (nint)Backend.GetField("_dialog", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(backend)!;
        var other = NativeMethods.CreateTestWindow(0);
        nint windows = 0;
        try
        {
            NativeMethods.ShowTestWidget(chooser);
            NativeMethods.ShowTestWidget(other);
            windows = NativeMethods.PrependWindow(windows, chooser);
            windows = NativeMethods.PrependWindow(windows, other);
            return FindWindow(windows, message: false) == chooser;
        }
        finally
        {
            NativeMethods.FreeWindows(windows);
            NativeMethods.DestroyTestWidget(other);
        }
    }

    /// <summary>Native functions used to construct an ordered window-list regression.</summary>
    private static partial class NativeMethods
    {
        /// <summary>Creates an unrelated GTK top-level window.</summary>
        /// <param name="type">The GTK window type.</param>
        /// <returns>The created widget.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_window_new")]
        internal static partial nint CreateTestWindow(int type);

        /// <summary>Shows a widget and its children.</summary>
        /// <param name="widget">The widget to show.</param>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_widget_show_all")]
        internal static partial void ShowTestWidget(nint widget);

        /// <summary>Destroys a test widget.</summary>
        /// <param name="widget">The widget to destroy.</param>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_widget_destroy")]
        internal static partial void DestroyTestWidget(nint widget);

        /// <summary>Prepends a widget to a test window list.</summary>
        /// <param name="list">The existing list.</param>
        /// <param name="widget">The widget to prepend.</param>
        /// <returns>The new list head.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libglib-2.0.so.0", EntryPoint = "g_list_prepend")]
        internal static partial nint PrependWindow(nint list, nint widget);
    }
}

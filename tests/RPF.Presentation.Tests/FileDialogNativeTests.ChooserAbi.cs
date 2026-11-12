// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.InteropServices;

namespace RPF.Presentation.Tests;

/// <summary>Exercises real GTK chooser windows on an isolated Linux display.</summary>
public sealed partial class FileDialogNativeTests
{
    /// <summary>Declares raw chooser calls used by the composition-aware helpers.</summary>
    private static partial class NativeMethods
    {
        /// <summary>Changes the GTK chooser's current folder.</summary>
        /// <param name="chooser">The GTK chooser.</param>
        /// <param name="folder">The managed UTF-8 folder path.</param>
        /// <returns>Nonzero on success.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_file_chooser_set_current_folder", StringMarshalling = StringMarshalling.Utf8)]
        private static partial int SetCurrentFolderCore(nint chooser, string folder);

        /// <summary>Calls gtk_file_chooser_select_all.</summary>
        /// <param name="dialog">The native dialog argument.</param>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_file_chooser_select_all")]
        private static partial void SelectAllCore(nint dialog);

        /// <summary>Calls gtk_file_chooser_list_filters.</summary>
        /// <param name="dialog">The native dialog argument.</param>
        /// <returns>The native result.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_file_chooser_list_filters")]
        private static partial nint FiltersCore(nint dialog);

        /// <summary>Lists custom shortcut folder names.</summary>
        /// <param name="chooser">The GTK file chooser.</param>
        /// <returns>An owned singly linked list of owned strings.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_file_chooser_list_shortcut_folders")]
        private static partial nint ShortcutFoldersCore(nint chooser);

        /// <summary>Gets the chooser's extra widget.</summary>
        /// <param name="chooser">The chooser.</param>
        /// <returns>The extra widget.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_file_chooser_get_extra_widget")]
        private static partial nint ExtraWidgetCore(nint chooser);

        /// <summary>Reads the chooser visibility.</summary>
        /// <param name="chooser">The GTK chooser.</param>
        /// <returns>Nonzero when hidden entries are shown.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_file_chooser_get_show_hidden")]
        private static partial int HiddenChooserGetCore(nint chooser);

        /// <summary>Sets the chooser's hidden-file visibility.</summary>
        /// <param name="chooser">The GTK chooser.</param>
        /// <param name="visible">Nonzero to show hidden files.</param>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_file_chooser_set_show_hidden")]
        private static partial void HiddenChooserSetCore(nint chooser, int visible);

        /// <summary>Clears the chooser's selection.</summary>
        /// <param name="chooser">The chooser.</param>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_file_chooser_unselect_all")]
        private static partial void HiddenFileUnselectAllCore(nint chooser);

        /// <summary>Gets an owned list of owned selected filenames.</summary>
        /// <param name="chooser">The chooser.</param>
        /// <returns>A GSList of allocated filename strings.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_file_chooser_get_filenames")]
        private static partial nint HiddenFileGetFilenamesCore(nint chooser);
    }
}

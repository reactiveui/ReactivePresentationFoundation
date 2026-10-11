// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.InteropServices;

namespace RPF.Platform.Linux.Tests;

/// <summary>Finds the GTK file chooser that a folder dialog embeds in its content area.</summary>
/// <remarks>The folder dialog is a plain dialog that hosts a separate chooser widget, so selection calls must target that widget.</remarks>
internal static partial class GtkChooserLookup
{
    /// <summary>Finds the file chooser in a dialog's widget tree.</summary>
    /// <param name="widget">The dialog or one of its descendants.</param>
    /// <returns>The borrowed chooser, or zero when none exists.</returns>
    internal static nint Find(nint widget)
    {
        if (widget == 0)
        {
            return 0;
        }

        if (NativeMethods.IsInstance(widget, NativeMethods.GetFileChooserType()) != 0)
        {
            return widget;
        }

        if (NativeMethods.IsInstance(widget, NativeMethods.GetContainerType()) == 0)
        {
            return 0;
        }

        var children = NativeMethods.GetChildren(widget);
        try
        {
            for (var node = children; node != 0; node = Marshal.ReadIntPtr(node, IntPtr.Size))
            {
                var found = Find(Marshal.ReadIntPtr(node));
                if (found != 0)
                {
                    return found;
                }
            }

            return 0;
        }
        finally
        {
            NativeMethods.FreeList(children);
        }
    }

    /// <summary>Declares the GTK and GLib operations used by the lookup.</summary>
    private static partial class NativeMethods
    {
        /// <summary>Calls g_type_check_instance_is_a.</summary>
        /// <param name="instance">The GObject instance.</param>
        /// <param name="type">The GType.</param>
        /// <returns>Non-zero when the instance has the type.</returns>
        [LibraryImport("libgobject-2.0.so.0", EntryPoint = "g_type_check_instance_is_a")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        internal static partial int IsInstance(nint instance, nuint type);

        /// <summary>Calls gtk_file_chooser_get_type.</summary>
        /// <returns>The GType.</returns>
        [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_file_chooser_get_type")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        internal static partial nuint GetFileChooserType();

        /// <summary>Calls gtk_container_get_type.</summary>
        /// <returns>The GType.</returns>
        [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_container_get_type")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        internal static partial nuint GetContainerType();

        /// <summary>Calls gtk_container_get_children.</summary>
        /// <param name="container">The container.</param>
        /// <returns>An owned list of borrowed children.</returns>
        [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_container_get_children")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        internal static partial nint GetChildren(nint container);

        /// <summary>Calls g_list_free.</summary>
        /// <param name="list">The list.</param>
        [LibraryImport("libglib-2.0.so.0", EntryPoint = "g_list_free")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        internal static partial void FreeList(nint list);
    }
}

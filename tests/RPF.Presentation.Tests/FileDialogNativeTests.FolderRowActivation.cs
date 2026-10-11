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
    /// <summary>Activates a folder in GTK's file list before accepting it with Select.</summary>
    /// <returns>The assertion task.</returns>
    private static async Task VerifyFolderRowActivation()
    {
        var parent = Directory.CreateTempSubdirectory("rpf-native-folder-row-");
        try
        {
            var child = parent.CreateSubdirectory("child").FullName;
            var dialog = new OpenFolderDialog { InitialDirectory = parent.FullName, AddToRecent = false, ClientGuid = Guid.NewGuid() };
            var accepted = new List<string>();
            dialog.FolderOk += (_, _) => accepted.Add(dialog.FolderName);
            nint activatedWindow = 0;
            var messageShown = false;
            int? eventCountBeforeSelect = null;
            var result = Drive(() => dialog.ShowDialog(), (window, message, tick) =>
            {
                if (message)
                {
                    messageShown = true;
                    NativeMethods.Respond(window, Okay);
                }
                else if (activatedWindow == 0 && tick >= SelectionTick && CurrentFolder(window) == parent.FullName && TryActivateFolderRow(window))
                {
                    activatedWindow = window;
                }
                else if (window == activatedWindow && eventCountBeforeSelect is null && CurrentFolder(window) == child)
                {
                    eventCountBeforeSelect = accepted.Count;
                    ClickFolderSelect(window);
                }
            });

            await Assert.That(activatedWindow != 0).IsTrue();
            await Assert.That(eventCountBeforeSelect).IsEqualTo(0);
            await Assert.That(messageShown).IsFalse();
            await Assert.That(result).IsTrue();
            await Assert.That(accepted).IsEquivalentTo([child]);
            await Assert.That(dialog.FolderName).IsEqualTo(child);
        }
        finally
        {
            parent.Delete(recursive: true);
        }
    }

    /// <summary>Selects and activates the single row in the chooser's native file list.</summary>
    /// <param name="window">The GTK file chooser dialog.</param>
    /// <returns>Whether the row was present and activated.</returns>
    private static bool TryActivateFolderRow(nint window)
    {
        var chooserType = (nuint)Call("GetFileChooserWidgetType")!;
        var chooser = FindFolderNameEntry(window);
        while (chooser != 0 && NativeMethods.IsInstance(chooser, (nint)chooserType) == 0)
        {
            chooser = (nint)Call("GetStartupParent", chooser)!;
        }

        if (chooser == 0 || (int)Call("GetWidgetSensitive", chooser)! == 0)
        {
            return false;
        }

        var tree = NativeMethods.GetChooserTemplateChild(chooser, chooserType, "browse_files_tree_view");
        var model = tree == 0 ? 0 : NativeMethods.RefreshTreeModel(tree);
        if (model == 0 || NativeMethods.CountTreeChildren(model, 0) != 1)
        {
            return false;
        }

        var column = NativeMethods.GetChooserTemplateChild(chooser, chooserType, "list_name_column");
        var path = NativeMethods.TreePath("0");
        try
        {
            NativeMethods.SelectTreePath(NativeMethods.TreeSelection(tree), path);
            NativeMethods.ActivateTreeRow(tree, path, column);
            return true;
        }
        finally
        {
            NativeMethods.FreeTreePath(path);
        }
    }

    /// <summary>Declares GTK file list automation operations.</summary>
    private static partial class NativeMethods
    {
        /// <summary>Gets a borrowed component from the chooser's GTK template.</summary>
        /// <param name="widget">The chooser widget.</param>
        /// <param name="widgetType">The chooser widget type.</param>
        /// <param name="name">The component's template identifier.</param>
        /// <returns>The GTK object, or zero if absent.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_widget_get_template_child", StringMarshalling = StringMarshalling.Utf8)]
        internal static partial nint GetChooserTemplateChild(nint widget, nuint widgetType, string name);

        /// <summary>Counts the children of a tree model row.</summary>
        /// <param name="model">The tree model.</param>
        /// <param name="parent">The parent iterator, or zero for top-level rows.</param>
        /// <returns>The number of rows.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_tree_model_iter_n_children")]
        internal static partial int CountTreeChildren(nint model, nint parent);

        /// <summary>Emits the GTK row activation signal.</summary>
        /// <param name="tree">The file list tree view.</param>
        /// <param name="path">The row path.</param>
        /// <param name="column">The activated column.</param>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_tree_view_row_activated")]
        internal static partial void ActivateTreeRow(nint tree, nint path, nint column);
    }
}

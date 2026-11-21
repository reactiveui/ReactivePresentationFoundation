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
    /// <summary>Checks the invalid-folder warning and the chooser's subsequent cancellation.</summary>
    /// <param name="culture">The selected UI culture.</param>
    /// <returns>The assertion task.</returns>
    private static async Task VerifyGtkFolderWarning(string culture)
    {
        var (expected, expectedName, expectedMnemonic) = LocalizedFolderText(culture);
        var root = Directory.CreateTempSubdirectory("rpf-warning-localization-");
        try
        {
            _ = root.CreateSubdirectory("child");
            var dialog = new OpenFolderDialog { InitialDirectory = root.FullName, Multiselect = true, AddToRecent = false };
            var submitted = false;
            var shown = false;
            var translated = false;
            var stayedOpen = false;
            var mnemonicMatches = false;
            var mnemonicFocused = false;
            var result = Drive(() => dialog.ShowDialog(), (window, message, tick) =>
            {
                if (message)
                {
                    shown = true;
                    translated = HasGtkLabel(window, expected);
                    NativeMethods.Respond(window, Okay);
                    return;
                }

                if (shown)
                {
                    stayedOpen = CurrentFolder(window) == root.FullName;
                    NativeMethods.Respond(window, Cancel);
                    return;
                }

                var entry = FindFolderNameEntry(window);
                if (submitted || tick < SelectionTick || entry == 0 || CurrentFolder(window) != root.FullName)
                {
                    return;
                }

                var label = FindGtkLabel(window, expectedName);
                mnemonicMatches = label != 0 && NativeMethods.GtkMnemonicWidget(label) == entry && NativeMethods.GtkMnemonicKey(label) == expectedMnemonic;
                mnemonicFocused = mnemonicMatches && NativeMethods.GtkActivateMnemonic(label, 0) != 0 && NativeMethods.GtkWindowFocus(window) == entry;
                _ = Call("SetEntryText", entry, "\"child\" \"missing folder\"");
                submitted = true;
                ClickFolderSelect(window);
            });
            await Assert.That(submitted).IsTrue();
            await Assert.That(shown).IsTrue();
            await Assert.That(translated).IsTrue();
            await Assert.That(mnemonicMatches).IsTrue();
            await Assert.That(mnemonicFocused).IsTrue();
            await Assert.That(stayedOpen).IsTrue();
            await Assert.That(result).IsFalse();
            await Assert.That(dialog.FolderNames.Length).IsEqualTo(0);
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    /// <summary>Gets the expected warning and label for the tested culture.</summary>
    /// <param name="culture">The selected UI culture.</param>
    /// <returns>The warning, label and mnemonic key.</returns>
    private static (string Warning, string Name, char Mnemonic) LocalizedFolderText(string culture) => culture switch
    {
        "fr-FR" or "fr-CA" => ("Le dossier ne peut pas être ouvert ou n'existe pas.", "Nom du dossier :", 'd'),
        "ja-JP" => ("フォルダーを開けないか、フォルダーが存在しません。", "フォルダー名(N):", 'n'),
        _ => ("Folder cannot be opened or does not exist.", "Folder name:", 'n'),
    };

    /// <summary>Finds an exact GTK label within a native widget hierarchy.</summary>
    /// <param name="widget">The widget to search.</param>
    /// <param name="expected">The expected label text.</param>
    /// <returns>Whether the label exists.</returns>
    private static bool HasGtkLabel(nint widget, string expected) => FindGtkLabel(widget, expected) != 0;

    /// <summary>Finds a GTK label by its displayed text.</summary>
    /// <param name="widget">The widget to search.</param>
    /// <param name="expected">The expected text.</param>
    /// <returns>The borrowed label, or zero when absent.</returns>
    private static nint FindGtkLabel(nint widget, string expected)
    {
        if (NativeMethods.IsInstance(widget, NativeMethods.GtkLabelType()) != 0 && Marshal.PtrToStringUTF8(NativeMethods.GtkLabelText(widget)) == expected)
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
                var found = FindGtkLabel(Marshal.ReadIntPtr(node), expected);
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

    /// <summary>Declares GTK label inspection.</summary>
    private static partial class NativeMethods
    {
        /// <summary>Gets the GTK label type.</summary>
        /// <returns>The GTK label type.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_label_get_type")]
        internal static partial nint GtkLabelType();

        /// <summary>Gets the borrowed UTF-8 label text.</summary>
        /// <param name="label">The GTK label.</param>
        /// <returns>The label text.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_label_get_text")]
        internal static partial nint GtkLabelText(nint label);

        /// <summary>Gets the widget associated with a GTK label mnemonic.</summary>
        /// <param name="label">The GTK label.</param>
        /// <returns>The borrowed target widget.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_label_get_mnemonic_widget")]
        internal static partial nint GtkMnemonicWidget(nint label);

        /// <summary>Gets the label's mnemonic key value.</summary>
        /// <param name="label">The GTK label.</param>
        /// <returns>The key value.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_label_get_mnemonic_keyval")]
        internal static partial uint GtkMnemonicKey(nint label);

        /// <summary>Activates the label mnemonic.</summary>
        /// <param name="widget">The GTK label.</param>
        /// <param name="groupCycling">Whether activation cycles a mnemonic group.</param>
        /// <returns>Whether activation succeeded.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_widget_mnemonic_activate")]
        internal static partial int GtkActivateMnemonic(nint widget, int groupCycling);

        /// <summary>Gets the focused child of a GTK window.</summary>
        /// <param name="window">The GTK window.</param>
        /// <returns>The borrowed focused widget.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_window_get_focus")]
        internal static partial nint GtkWindowFocus(nint window);
    }
}

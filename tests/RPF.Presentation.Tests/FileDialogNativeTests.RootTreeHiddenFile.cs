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
    /// <summary>Compares the native chooser and root tree before and after changing a .hidden file.</summary>
    /// <returns>The assertion task.</returns>
    private static async Task VerifyFocusedHiddenFile()
    {
        var parent = Directory.CreateTempSubdirectory("rpf-native-hidden-file-");
        try
        {
            ResetFocusedHiddenPreference();
            var observed = ExerciseHiddenFile(parent.FullName);
            await Assert.That(observed.Result).IsFalse();
            await Assert.That(observed.Initial).IsTrue();
            await Assert.That(observed.Shown).IsTrue();
            await Assert.That(observed.HiddenAgain).IsTrue();
            await Assert.That(observed.Refreshed).IsTrue();
        }
        finally
        {
            parent.Delete(recursive: true);
        }
    }

    /// <summary>Observes GTK and supplemental tree visibility as hidden settings and file content change.</summary>
    /// <param name="parent">The owned temporary directory.</param>
    /// <returns>The dialog result and stage observations.</returns>
    private static (bool? Result, bool Initial, bool Shown, bool HiddenAgain, bool Refreshed) ExerciseHiddenFile(string parent)
    {
        const int shownStage = 1;
        const int hiddenAgainStage = 2;
        const int refreshedStage = 3;
        const int maximumTicks = 600;
        var root = Directory.CreateDirectory(Path.Combine(parent, "root")).FullName;
        string[] names = ["listed", " spaced ", "spaced", "carriage", "backup~", "visible"];
        foreach (var name in names)
        {
            _ = Directory.CreateDirectory(Path.Combine(root, name));
        }

        var hiddenFile = Path.Combine(root, ".hidden");
        File.WriteAllText(hiddenFile, "listed\n spaced \ncarriage\r\n");
        var (all, initialVisible, updatedVisible) = GetHiddenFilePaths(root, names);

        var dialog = new OpenFolderDialog { RootDirectory = root, InitialDirectory = root, Multiselect = true, AddToRecent = false };
        var stage = 0;
        var result = Drive(
            () => dialog.ShowDialog(),
            (window, message, tick) =>
            {
                if (message || tick < SelectionTick || CurrentFolder(window) != root)
                {
                    return;
                }

                var tree = FindRootTree(NativeMethods.ExtraWidget(window));
                if (tree == 0)
                {
                    return;
                }

                ExpandHiddenRoot(tree);
                var expected = stage switch
                {
                    0 or hiddenAgainStage => initialVisible,
                    shownStage => all,
                    _ => updatedVisible,
                };
                var treeMatches = HiddenFileTreeMatches(tree, expected);

                // GTK may retain its prior model after an in-place policy edit until navigation.
                var chooserMatches = treeMatches && (HiddenFileChooserMatches(window, expected) ||
                    (stage == refreshedStage && HiddenFileChooserMatches(window, initialVisible)));
                if (tick == maximumTicks)
                {
                    throw new TimeoutException($"Hidden-file scenario stalled at stage {stage}; tree matches: {treeMatches}, chooser matches: {chooserMatches}.");
                }

                if (!treeMatches || !chooserMatches)
                {
                    return;
                }

                stage = AdvanceHiddenFileStage(stage, window, hiddenFile);
            },
            maximumTicks);
        return (result, stage >= shownStage, stage >= hiddenAgainStage, stage >= refreshedStage, stage > refreshedStage);
    }

    /// <summary>Builds the expected chooser contents for each scenario stage.</summary>
    /// <param name="root">The root directory.</param>
    /// <param name="names">The folder names.</param>
    /// <returns>All paths and the initial and updated visible paths.</returns>
    private static (List<string> All, List<string> Initial, List<string> Updated) GetHiddenFilePaths(string root, string[] names)
    {
        var all = new List<string>();
        var initial = new List<string>();
        var updated = new List<string>();
        foreach (var name in names)
        {
            var path = Path.Combine(root, name);
            all.Add(path);
            if (name is not "listed" and not " spaced ")
            {
                initial.Add(path);
            }

            if (name != "visible")
            {
                updated.Add(path);
            }
        }

        return (all, initial, updated);
    }

    /// <summary>Advances the native chooser scenario after both views agree.</summary>
    /// <param name="stage">The current scenario stage.</param>
    /// <param name="window">The native chooser window.</param>
    /// <param name="hiddenFile">The hidden file path.</param>
    /// <returns>The next stage.</returns>
    private static int AdvanceHiddenFileStage(int stage, nint window, string hiddenFile)
    {
        const int hiddenAgainStage = 2;
        const int refreshedStage = 3;
        if (stage < hiddenAgainStage)
        {
            ToggleHiddenAction(window);
            return stage + 1;
        }

        if (stage == hiddenAgainStage)
        {
            File.WriteAllText(hiddenFile, "visible\n");
            return refreshedStage;
        }

        if (stage == refreshedStage)
        {
            NativeMethods.Respond(window, Cancel);
            return stage + 1;
        }

        return stage;
    }

    /// <summary>Checks the complete set of immediate tree children.</summary>
    /// <param name="tree">The supplemental tree.</param>
    /// <param name="expected">Expected full paths.</param>
    /// <returns>Whether the rows match exactly.</returns>
    private static bool HiddenFileTreeMatches(nint tree, List<string> expected)
    {
        var actual = new HashSet<string>(StringComparer.Ordinal);
        for (var index = 0; index <= expected.Count; index++)
        {
            var path = TreeRowFolder(tree, $"0:{index}");
            if (path is null)
            {
                break;
            }

            _ = actual.Add(path);
        }

        return actual.SetEquals(expected);
    }

    /// <summary>Selects and checks all folders displayed by the native GTK chooser.</summary>
    /// <param name="window">The chooser dialog.</param>
    /// <param name="expected">Expected full paths.</param>
    /// <returns>Whether the chooser displays exactly those folders.</returns>
    private static bool HiddenFileChooserMatches(nint window, List<string> expected)
    {
        NativeMethods.HiddenFileUnselectAll(window);
        NativeMethods.SelectAll(window);
        var filenames = NativeMethods.HiddenFileGetFilenames(window);
        var actual = new HashSet<string>(StringComparer.Ordinal);
        try
        {
            for (var node = filenames; node != 0; node = Marshal.ReadIntPtr(node, IntPtr.Size))
            {
                var value = Marshal.ReadIntPtr(node);
                try
                {
                    var path = Marshal.PtrToStringUTF8(value);
                    if (path is not null)
                    {
                        _ = actual.Add(path);
                    }
                }
                finally
                {
                    NativeMethods.HiddenFileFree(value);
                }
            }
        }
        finally
        {
            NativeMethods.FreeList(filenames);
        }

        return actual.SetEquals(expected);
    }

    /// <summary>Native selection and ownership helpers for comparing chooser contents.</summary>
    private static partial class NativeMethods
    {
        /// <summary>Clears the chooser's selection.</summary>
        /// <param name="chooser">The chooser.</param>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_file_chooser_unselect_all")]
        internal static partial void HiddenFileUnselectAll(nint chooser);

        /// <summary>Gets an owned list of owned selected filenames.</summary>
        /// <param name="chooser">The chooser.</param>
        /// <returns>A GSList of allocated filename strings.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_file_chooser_get_filenames")]
        internal static partial nint HiddenFileGetFilenames(nint chooser);

        /// <summary>Releases one GLib allocation.</summary>
        /// <param name="value">The allocated pointer.</param>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libglib-2.0.so.0", EntryPoint = "g_free")]
        internal static partial void HiddenFileFree(nint value);
    }
}

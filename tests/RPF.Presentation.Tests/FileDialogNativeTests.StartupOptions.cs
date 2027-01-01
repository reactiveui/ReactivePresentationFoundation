// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Threading;
using Microsoft.Win32;

namespace RPF.Presentation.Tests;

/// <summary>Verifies that reentrant model edits affect the next GTK chooser.</summary>
public sealed partial class FileDialogNativeTests
{
    /// <summary>Changes the title, visibility and selection mode during the first modal pump.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NativeFolderStartupOptionsApplyOnNextShow()
    {
        if (!EntryReturnEnabled() || !EntryReturnHasIsolatedStorage())
        {
            Skip.Test("Requires the isolated GTK folder-entry fixture.");
            return;
        }

        const string First = "Choose folders";
        const string Second = "Choose one folder";
        var dialog = new OpenFolderDialog
        {
            InitialDirectory = Path.GetTempPath(),
            Title = First,
            Multiselect = true,
            ShowHiddenItems = true,
            AddToRecent = false,
        };
        var edited = false;
        _ = Dispatcher.CurrentDispatcher.BeginInvoke(() =>
        {
            dialog.Title = Second;
            dialog.Multiselect = false;
            dialog.ShowHiddenItems = false;
            edited = true;
        });
        var current = ObserveFolderOptions(dialog);
        var editedDuringFirstShow = edited;
        var next = ObserveFolderOptions(dialog);
        await Assert.That(editedDuringFirstShow).IsTrue();
        await Assert.That(current.Title).IsEqualTo(First);
        await Assert.That(current.Multiple).IsTrue();
        await Assert.That(current.Hidden).IsTrue();
        await Assert.That(next.Title).IsEqualTo(Second);
        await Assert.That(next.Multiple).IsFalse();
        await Assert.That(next.Hidden).IsFalse();
    }

    /// <summary>Reads the mapped GTK widgets before cancelling the chooser.</summary>
    /// <param name="dialog">The reused managed model.</param>
    /// <returns>The observed native settings.</returns>
    private static (string? Title, bool Multiple, bool Hidden) ObserveFolderOptions(OpenFolderDialog dialog)
    {
        string? title = null;
        var multiple = false;
        var hidden = false;
        _ = Drive(() => dialog.ShowDialog(), (window, message, tick) =>
        {
            if (message || tick < SelectionTick)
            {
                return;
            }

            title = Marshal.PtrToStringUTF8(NativeMethods.SequentialWindowTitle(window));
            multiple = NativeMethods.SelectsMultiple(FileChooser(window)) != 0;
            hidden = NativeMethods.HiddenChooserGet(window) != 0;
            NativeMethods.Respond(window, Cancel);
        });
        return (title, multiple, hidden);
    }

    /// <summary>Native chooser observations.</summary>
    private static partial class NativeMethods
    {
        /// <summary>Reads the selection mode of the embedded chooser.</summary>
        /// <param name="chooser">The borrowed GTK chooser.</param>
        /// <returns>Nonzero for multiple selection.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_file_chooser_get_select_multiple")]
        internal static partial int SelectsMultiple(nint chooser);
    }
}

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using Microsoft.Win32;

namespace RPF.Presentation.Tests;

/// <summary>Exercises real GTK chooser windows on an isolated Linux display.</summary>
public sealed partial class FileDialogNativeTests
{
    /// <summary>Preserves a relative folder name edited before a root tree navigation commits.</summary>
    /// <returns>The assertion task.</returns>
    private static async Task VerifyRootTreeEditWhileNavigationPending()
    {
        const string relativeName = "chosen";
        var root = Directory.CreateTempSubdirectory("rpf-native-root-edit-");
        try
        {
            var destination = root.CreateSubdirectory("new");
            var previous = root.CreateSubdirectory("old");
            _ = previous.CreateSubdirectory(relativeName);
            var expected = destination.CreateSubdirectory(relativeName).FullName;
            var dialog = new OpenFolderDialog { RootDirectory = root.FullName, InitialDirectory = previous.FullName, AddToRecent = false };
            var accepted = new List<string>();
            dialog.FolderOk += (_, _) => accepted.Add(dialog.FolderName);
            var driver = new RootTreeEditPendingDriver(previous.FullName, destination.FullName, relativeName);
            var result = Drive(() => dialog.ShowDialog(), driver.Tick);

            await Assert.That(driver.FolderAtEdit).IsEqualTo(previous.FullName);
            await Assert.That(driver.TextAfterNavigation).IsEqualTo(relativeName);
            await Assert.That(driver.MessageShown).IsFalse();
            await Assert.That(accepted).IsEquivalentTo([expected]);
            await Assert.That(result).IsTrue();
            await Assert.That(dialog.FolderName).IsEqualTo(expected);
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    /// <summary>Drives an entry edit during root tree navigation.</summary>
    /// <param name="previous">The folder displayed before navigation.</param>
    /// <param name="destination">The folder selected in the tree.</param>
    /// <param name="relativeName">The entry text to preserve.</param>
    private sealed class RootTreeEditPendingDriver(string previous, string destination, string relativeName)
    {
        /// <summary>Maximum ticks allowed after editing before cancellation.</summary>
        private const int CancelAfterEditTicks = 80;

        /// <summary>The tick at which the entry was edited.</summary>
        private int? _editTick;

        /// <summary>Whether the edited entry was submitted.</summary>
        private bool _submitted;

        /// <summary>Gets the current folder when the entry was edited.</summary>
        public string? FolderAtEdit { get; private set; }

        /// <summary>Gets the entry text after navigation.</summary>
        public string? TextAfterNavigation { get; private set; }

        /// <summary>Gets a value indicating whether a message was shown.</summary>
        public bool MessageShown { get; private set; }

        /// <summary>Advances the chooser interaction.</summary>
        /// <param name="window">The active GTK window.</param>
        /// <param name="message">Whether the window is a message.</param>
        /// <param name="tick">The current driver tick.</param>
        public void Tick(nint window, bool message, int tick)
        {
            if (message)
            {
                MessageShown = true;
                NativeMethods.Respond(window, Okay);
                return;
            }

            if (_editTick is { } edited && tick - edited >= CancelAfterEditTicks)
            {
                NativeMethods.Respond(window, Cancel);
                return;
            }

            var entry = FindFolderNameEntry(window);
            if (tick < SelectionTick || entry == 0)
            {
                return;
            }

            var folder = CurrentFolder(window);
            if (_editTick is not null)
            {
                if (!_submitted && folder == destination)
                {
                    TextAfterNavigation = EntryText(entry);
                    _submitted = true;
                    ClickFolderSelect(window);
                }

                return;
            }

            StartNavigationAndEdit(window, entry, folder, tick);
        }

        /// <summary>Selects the destination and edits before GTK processes navigation.</summary>
        /// <param name="window">The chooser window.</param>
        /// <param name="entry">The folder-name entry.</param>
        /// <param name="folder">The current folder.</param>
        /// <param name="tick">The current driver tick.</param>
        private void StartNavigationAndEdit(nint window, nint entry, string? folder, int tick)
        {
            var tree = FindRootTree(NativeMethods.ExtraWidget(window));
            if (tree == 0 || folder != previous)
            {
                return;
            }

            ExpandHiddenRoot(tree);
            if (TreeRowFolder(tree, "0:0") != destination)
            {
                return;
            }

            ExpandAndSelect(tree, "0", "0:0");
            FolderAtEdit = CurrentFolder(window);
            _editTick = tick;
            _ = Call("SetEntryText", entry, relativeName);
        }
    }
}

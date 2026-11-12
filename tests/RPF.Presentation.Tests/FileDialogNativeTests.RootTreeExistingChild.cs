// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using Microsoft.Win32;

namespace RPF.Presentation.Tests;

/// <summary>Exercises real GTK chooser windows on an isolated Linux display.</summary>
public sealed partial class FileDialogNativeTests
{
    /// <summary>Accepts the newly selected tree folder while GTK still displays the previous folder and its selection.</summary>
    /// <returns>The asynchronous assertions.</returns>
    private static Task VerifyRootTreeExistingChildAcceptance() => Task.WhenAll(
        VerifyRootTreeExistingChildAcceptance(multiselect: false),
        VerifyRootTreeExistingChildAcceptance(multiselect: true),
        VerifyRootTreeExistingChildAcceptance(multiselect: false, duplicate: true));

    /// <summary>Checks immediate tree acceptance with an existing selection in the chooser list.</summary>
    /// <param name="multiselect">Whether to select both children of the previous folder.</param>
    /// <param name="duplicate">Whether GTK repeats the unchanged selection notification.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task VerifyRootTreeExistingChildAcceptance(bool multiselect, bool duplicate = false)
    {
        const string SelectedChildName = "child";
        var root = Directory.CreateTempSubdirectory("rpf-native-root-existing-child-");
        try
        {
            var previous = root.CreateSubdirectory("previous");
            var child = previous.CreateSubdirectory(SelectedChildName).FullName;
            var other = previous.CreateSubdirectory("other folder").FullName;
            var target = root.CreateSubdirectory("target").FullName;
            var dialog = new OpenFolderDialog
            {
                RootDirectory = root.FullName,
                InitialDirectory = previous.FullName,
                Multiselect = multiselect,
                AddToRecent = false,
            };
            var accepted = new List<string[]>();
            dialog.FolderOk += (_, _) => accepted.Add(dialog.FolderNames);
            var driver = new RootTreeExistingChildDriver(previous.FullName, child, target, multiselect, duplicate);
            var result = Drive(() => dialog.ShowDialog(), driver.Tick);

            await Assert.That(driver.SelectionBeforeNavigation).IsEquivalentTo(multiselect ? new[] { child, other } : new[] { child });
            await Assert.That(driver.FolderAtSubmit).IsEqualTo(previous.FullName);
            await Assert.That(driver.MessageShown).IsFalse();
            await Assert.That(result).IsTrue();
            await Assert.That(accepted.Count).IsEqualTo(1);
            await Assert.That(accepted[0]).IsEquivalentTo([target]);
            await Assert.That(dialog.FolderName).IsEqualTo(target);
            await Assert.That(dialog.FolderNames).IsEquivalentTo([target]);
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    /// <summary>Drives native list selection followed by immediate acceptance of a tree row.</summary>
    /// <param name="previous">The folder that initially appears in the chooser.</param>
    /// <param name="child">The child to select in single selection mode.</param>
    /// <param name="target">The folder to select in the tree.</param>
    /// <param name="multiselect">Whether to select both children in the chooser.</param>
    /// <param name="duplicate">Whether to emit a duplicate native selection notification.</param>
    private sealed class RootTreeExistingChildDriver(string previous, string child, string target, bool multiselect, bool duplicate)
    {
        /// <summary>Maximum ticks to wait after submitting before cancellation.</summary>
        private const int CancelAfterSubmitTicks = 80;

        /// <summary>The tree path for the target folder.</summary>
        private const string TargetTreePath = "0:1";

        /// <summary>The tick at which the Select button was clicked.</summary>
        private int? _submitTick;

        /// <summary>Whether the native list has been asked to select both children.</summary>
        private bool _selectionRequested;

        /// <summary>Gets the native selection immediately before selecting the tree row.</summary>
        public string[] SelectionBeforeNavigation { get; private set; } = [];

        /// <summary>Gets the folder still displayed when the Select button was clicked.</summary>
        public string? FolderAtSubmit { get; private set; }

        /// <summary>Gets a value indicating whether the chooser displayed a message.</summary>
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

            if (_submitTick is { } submitted)
            {
                if (tick - submitted >= CancelAfterSubmitTicks)
                {
                    NativeMethods.Respond(window, Cancel);
                }

                return;
            }

            if (tick < SelectionTick || CurrentFolder(window) != previous)
            {
                return;
            }

            SubmitTreeRow(window, tick);
        }

        /// <summary>Selects and submits the target once the previous selection is reflected in the name entry.</summary>
        /// <param name="window">The active GTK window.</param>
        /// <param name="tick">The current driver tick.</param>
        private void SubmitTreeRow(nint window, int tick)
        {
            var tree = FindRootTree(NativeMethods.ExtraWidget(window));
            if (tree == 0)
            {
                return;
            }

            ExpandHiddenRoot(tree);
            if (TreeRowFolder(tree, TargetTreePath) != target || !HasPreviousSelection(window))
            {
                return;
            }

            SelectionBeforeNavigation = SelectedNames(window);
            ExpandAndSelect(tree, "0", TargetTreePath);
            FolderAtSubmit = CurrentFolder(window);
            if (duplicate)
            {
                NativeMethods.EmitTestSignal(FileChooser(window), SelectionChangedSignal);
            }

            _submitTick = tick;
            ClickFolderSelect(window);
        }

        /// <summary>Waits for the existing child selection and its automatic entry text.</summary>
        /// <param name="window">The active GTK window.</param>
        /// <returns>Whether the previous folder's selection is ready.</returns>
        private bool HasPreviousSelection(nint window)
        {
            var entry = FindFolderNameEntry(window);
            var selected = multiselect ? PrepareMultipleSelection(window, ref _selectionRequested) : SelectChild(window, child);
            return selected && entry != 0 && EntryText(entry) == (multiselect ? MultiNameText : Path.GetFileName(child));
        }
    }
}

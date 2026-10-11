// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using Microsoft.Win32;

namespace RPF.Presentation.Tests;

/// <summary>Exercises real GTK chooser windows on an isolated Linux display.</summary>
public sealed partial class FileDialogNativeTests
{
    /// <summary>Checks that a failed root-tree navigation can be canceled or followed by a valid submission.</summary>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task VerifyRootTreeFailureAcceptance()
    {
        var canceled = ExerciseRootTreeFailureAcceptance(recover: false);
        var recovered = ExerciseRootTreeFailureAcceptance(recover: true);

        await Assert.That(canceled.SubmittedFromOldFolder).IsTrue();
        await Assert.That(canceled.FollowUp).IsTrue();
        await Assert.That(canceled.SelectionRestored).IsTrue();
        await Assert.That(canceled.Result).IsFalse();
        await Assert.That(canceled.Events.Length).IsEqualTo(0);
        await Assert.That(canceled.FolderName).IsEqualTo(string.Empty);

        await Assert.That(recovered.SubmittedFromOldFolder).IsTrue();
        await Assert.That(recovered.FollowUp).IsTrue();
        await Assert.That(recovered.SelectionRestored).IsTrue();
        await Assert.That(recovered.Result).IsTrue();
        await Assert.That(recovered.Events).IsEquivalentTo([recovered.RecoveryFolder]);
        await Assert.That(recovered.FolderName).IsEqualTo(recovered.RecoveryFolder);
    }

    /// <summary>Submits a stale GTK tree row and drives the chooser through a subsequent interaction.</summary>
    /// <param name="recover">Whether to submit a valid typed folder instead of canceling.</param>
    /// <returns>The submission, follow-up, and public dialog observations.</returns>
    private static (bool? Result, bool SubmittedFromOldFolder, bool FollowUp, bool SelectionRestored, string FolderName, string RecoveryFolder, string[] Events)
        ExerciseRootTreeFailureAcceptance(bool recover)
    {
        var root = Directory.CreateTempSubdirectory("rpf-native-root-failed-accept-");
        try
        {
            var child = root.CreateSubdirectory("child").FullName;
            var recoveryFolder = root.CreateSubdirectory("recovery").FullName;
            var dialog = new OpenFolderDialog { RootDirectory = root.FullName, InitialDirectory = root.FullName, AddToRecent = false };
            var events = new List<string>();
            dialog.FolderOk += (_, _) => events.Add(dialog.FolderName);
            var driver = new RootTreeFailureAcceptanceDriver(root.FullName, child, recoveryFolder, recover);
            var result = Drive(() => dialog.ShowDialog(), driver.Tick);

            return (result, driver.SubmittedFromOldFolder, driver.FollowUp, driver.SelectionRestored, dialog.FolderName, recoveryFolder, [.. events]);
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    /// <summary>Drives a failed tree navigation and a subsequent chooser interaction.</summary>
    /// <param name="root">The root and initially displayed folder.</param>
    /// <param name="child">The folder whose tree row becomes stale.</param>
    /// <param name="recoveryFolder">The folder to submit when recovering.</param>
    /// <param name="recover">Whether to submit the recovery folder.</param>
    private sealed class RootTreeFailureAcceptanceDriver(string root, string child, string recoveryFolder, bool recover)
    {
        /// <summary>Ticks to wait after the failed submission before following up.</summary>
        private const int SettleAfterSubmitTicks = 20;

        /// <summary>Maximum ticks to wait after recovery before cancellation.</summary>
        private const int CancelAfterRecoveryTicks = 80;

        /// <summary>The tick at which the stale row was submitted.</summary>
        private int? _submitTick;

        /// <summary>The tick at which the follow-up interaction occurred.</summary>
        private int? _followUpTick;

        /// <summary>Gets a value indicating whether submission occurred from the old folder.</summary>
        public bool SubmittedFromOldFolder { get; private set; }

        /// <summary>Gets a value indicating whether the follow-up interaction occurred.</summary>
        public bool FollowUp => _followUpTick.HasValue;

        /// <summary>Gets a value indicating whether the actual folder is selected in the tree.</summary>
        public bool SelectionRestored { get; private set; }

        /// <summary>Advances the chooser interaction.</summary>
        /// <param name="window">The active GTK window.</param>
        /// <param name="message">Whether the window is a message.</param>
        /// <param name="tick">The current driver tick.</param>
        public void Tick(nint window, bool message, int tick)
        {
            if (message)
            {
                NativeMethods.Respond(window, Okay);
                return;
            }

            if (_followUpTick is { } followedUp)
            {
                if (tick - followedUp >= CancelAfterRecoveryTicks)
                {
                    NativeMethods.Respond(window, Cancel);
                }

                return;
            }

            if (_submitTick is { } submitted)
            {
                if (tick - submitted >= SettleAfterSubmitTicks)
                {
                    _followUpTick = tick;
                    var tree = FindRootTree(NativeMethods.ExtraWidget(window));
                    SelectionRestored = tree != 0 && IsOnlyTreePathSelected(tree, "0");
                    if (recover)
                    {
                        _ = Call(EntrySetterName, FindFolderNameEntry(window), recoveryFolder);
                        ClickFolderSelect(window);
                    }
                    else
                    {
                        NativeMethods.Respond(window, Cancel);
                    }
                }

                return;
            }

            SubmitStaleTreeRow(window, tick);
        }

        /// <summary>Replaces the child directory and submits its stale tree row.</summary>
        /// <param name="window">The active GTK window.</param>
        /// <param name="tick">The current driver tick.</param>
        private void SubmitStaleTreeRow(nint window, int tick)
        {
            if (tick < SelectionTick || CurrentFolder(window) != root)
            {
                return;
            }

            var tree = FindRootTree(NativeMethods.ExtraWidget(window));
            if (tree == 0)
            {
                return;
            }

            ExpandHiddenRoot(tree);
            if (TreeRowFolder(tree, "0:0") != child)
            {
                return;
            }

            Directory.Delete(child);
            File.WriteAllText(child, "No longer a directory");
            ExpandAndSelect(tree, "0", "0:0");
            _submitTick = tick;
            SubmittedFromOldFolder = CurrentFolder(window) == root;
            ClickFolderSelect(window);
        }
    }
}

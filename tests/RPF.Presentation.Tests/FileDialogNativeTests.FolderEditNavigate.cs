// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using Microsoft.Win32;

namespace RPF.Presentation.Tests;

/// <summary>Exercises folder-name edits followed by native navigation.</summary>
public sealed partial class FileDialogNativeTests
{
    /// <summary>Checks that entering another folder replaces a name edited before navigation.</summary>
    /// <param name="root">The isolated fixture directory.</param>
    /// <returns>The assertions.</returns>
    private static async Task VerifyFolderEditThenNavigate(string root)
    {
        const string TypedName = "edited-name";
        var initial = Directory.CreateDirectory(Path.Combine(root, "edit-navigation-initial")).FullName;
        var target = Directory.CreateDirectory(Path.Combine(initial, "Destination")).FullName;
        _ = Directory.CreateDirectory(Path.Combine(initial, TypedName));
        _ = Directory.CreateDirectory(Path.Combine(target, TypedName));
        var dialog = new OpenFolderDialog { InitialDirectory = initial, FolderName = "original-name", AddToRecent = false };
        var state = new FolderEditNavigation(initial, target);
        var accepted = Drive(() => dialog.ShowDialog(), state.Step);
        await Assert.That(state.BeforeNavigation).IsEqualTo(TypedName);
        await Assert.That(state.AfterNavigation).IsEqualTo(Path.GetFileName(target));
        await Assert.That(accepted).IsTrue();
        await Assert.That(dialog.FolderName).IsEqualTo(target);
    }

    /// <summary>Edits the entry and requests a later folder through the native chooser.</summary>
    /// <param name="initial">The starting folder.</param>
    /// <param name="target">The destination folder.</param>
    private sealed class FolderEditNavigation(string initial, string target)
    {
        /// <summary>The stage after requesting navigation.</summary>
        private const int Navigating = 1;

        /// <summary>The stage after submitting the destination.</summary>
        private const int Submitted = 2;

        /// <summary>The current automation stage.</summary>
        private int _stage;

        /// <summary>Gets the edited entry before navigation.</summary>
        internal string? BeforeNavigation { get; private set; }

        /// <summary>Gets the entry after the destination is displayed.</summary>
        internal string? AfterNavigation { get; private set; }

        /// <summary>Drives the chooser on its owner thread.</summary>
        /// <param name="window">The chooser window.</param>
        /// <param name="message">Whether a validation message is displayed.</param>
        /// <param name="tick">The automation tick.</param>
        internal void Step(nint window, bool message, int tick)
        {
            if (message)
            {
                NativeMethods.Respond(window, Okay);
                return;
            }

            var entry = FindFolderNameEntry(window);
            if (tick < SelectionTick || entry == 0)
            {
                return;
            }

            if (_stage == 0 && CurrentFolder(window) == initial)
            {
                _ = Call(EntrySetterName, entry, "edited-name");
                BeforeNavigation = EntryText(entry);
                _ = NativeMethods.SetCurrentFolder(window, target);
                _stage = Navigating;
            }
            else if (_stage == Navigating && CurrentFolder(window) == target)
            {
                AfterNavigation = EntryText(entry);
                _stage = Submitted;
                ClickFolderSelect(window);
            }
        }
    }
}

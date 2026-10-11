// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using Microsoft.Win32;

namespace RPF.Presentation.Tests;

/// <summary>Exercises real GTK chooser windows on an isolated Linux display.</summary>
public sealed partial class FileDialogNativeTests
{
    /// <summary>Checks escaped folder names selected through synthetic pointer input.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    private static async Task VerifyFocusedEscapedFolderMouse()
    {
        const int bothSelectedStage = 2;
        const int submittedStage = 3;
        var root = Directory.CreateTempSubdirectory("rpf-escaped-folder-mouse-");
        try
        {
            var first = root.CreateSubdirectory("quote\"and\\slash").FullName;
            var second = root.CreateSubdirectory(" spaced é ").FullName;
            var expected = new[] { first, second };
            Array.Sort(expected, StringComparer.Ordinal);
            var dialog = new OpenFolderDialog { InitialDirectory = root.FullName, Multiselect = true, AddToRecent = false };
            var events = 0;
            string[] observed = [];
            dialog.FolderOk += (_, _) =>
            {
                events++;
                observed = dialog.FolderNames;
            };

            var stage = 0;
            var selectedBeforeAccept = false;
            string? text = null;
            var result = Drive(() => dialog.ShowDialog(), (window, message, tick) =>
            {
                if (!CanUseEscapedMouse(window, message, tick, root.FullName))
                {
                    return;
                }

                var tree = FindMultipleFileList(window, expectedRows: 2);
                if (stage == 0 && SendFolderListRowClick(window, tree, 0))
                {
                    stage = 1;
                }
                else if (stage == 1 && SelectedNames(window).Length == 1 && SendFolderListModifiedClick(window, tree, range: false, finalRow: 1))
                {
                    stage = bothSelectedStage;
                }
                else if (stage == bothSelectedStage && SelectedNames(window).Order(StringComparer.Ordinal).SequenceEqual(expected))
                {
                    selectedBeforeAccept = events == 0;
                    text = EntryText(FindFolderNameEntry(window));
                    ClickFolderSelect(window);
                    stage = submittedStage;
                }
            });

            const string Text = "\"quote\\\"and\\\\slash\" \" spaced é \"";
            const string ReversedText = "\" spaced é \" \"quote\\\"and\\\\slash\"";
            await Assert.That(selectedBeforeAccept).IsTrue();
            await Assert.That(text is Text or ReversedText).IsTrue();
            await Assert.That(result).IsTrue();
            await Assert.That(dialog.FolderNames.Order(StringComparer.Ordinal).SequenceEqual(expected)).IsTrue();
            await Assert.That(observed.Order(StringComparer.Ordinal).SequenceEqual(expected)).IsTrue();
            await Assert.That(events).IsEqualTo(1);
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    /// <summary>Waits for the chooser while treating an unexpected prompt as a failure.</summary>
    /// <param name="window">The chooser or prompt.</param>
    /// <param name="message">Whether a prompt is active.</param>
    /// <param name="tick">The current automation tick.</param>
    /// <param name="directory">The expected chooser directory.</param>
    /// <returns>Whether row input can start.</returns>
    private static bool CanUseEscapedMouse(nint window, bool message, int tick, string directory)
    {
        if (message)
        {
            throw new InvalidOperationException("The escaped selection unexpectedly opened a prompt.");
        }

        return tick >= SelectionTick && CurrentFolder(window) == directory;
    }
}

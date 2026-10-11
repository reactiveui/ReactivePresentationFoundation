// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using Microsoft.Win32;

namespace RPF.Presentation.Tests;

/// <summary>Exercises real GTK chooser windows on an isolated Linux display.</summary>
public sealed partial class FileDialogNativeTests
{
    /// <summary>Accepts a root tree row before GTK finishes navigating to it.</summary>
    /// <returns>The assertion task.</returns>
    private static async Task VerifyRootTreeImmediateAcceptance()
    {
        const int cancelAfterSubmitTicks = 80;
        var parent = Directory.CreateTempSubdirectory("rpf-native-root-immediate-");
        try
        {
            var root = parent.CreateSubdirectory("root");
            var child = root.CreateSubdirectory("child").FullName;
            var dialog = new OpenFolderDialog { RootDirectory = root.FullName, InitialDirectory = parent.FullName, AddToRecent = false };
            var accepted = new List<string>();
            dialog.FolderOk += (_, _) => accepted.Add(dialog.FolderName);
            int? submitTick = null;
            string? folderAtSubmit = null;
            var messageShown = false;
            var result = Drive(() => dialog.ShowDialog(), (window, message, tick) =>
            {
                if (message)
                {
                    messageShown = true;
                    NativeMethods.Respond(window, Okay);
                    return;
                }

                if (submitTick is { } submitted)
                {
                    if (tick - submitted >= cancelAfterSubmitTicks)
                    {
                        NativeMethods.Respond(window, Cancel);
                    }

                    return;
                }

                if (tick < SelectionTick || CurrentFolder(window) != parent.FullName)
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

                ExpandAndSelect(tree, "0", "0:0");
                submitTick = tick;
                folderAtSubmit = CurrentFolder(window);
                ClickFolderSelect(window);
            });

            await Assert.That(folderAtSubmit).IsEqualTo(parent.FullName);
            await Assert.That(messageShown).IsFalse();
            await Assert.That(accepted).IsEquivalentTo([child]);
            await Assert.That(result).IsTrue();
            await Assert.That(dialog.FolderName).IsEqualTo(child);
        }
        finally
        {
            parent.Delete(recursive: true);
        }
    }
}

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using AppKit;
using Microsoft.Win32;

namespace RPF.Platform.MacOS.Tests;

/// <summary>Checks the real panel and AppKit registration from the main thread.</summary>
[NotInParallel]
public sealed class MacFolderPanelTests
{
    /// <summary>Panel presentation uses the startup settings even when callbacks edit the dialog.</summary>
    /// <param name="enabled">The option value before dispatcher reentry.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task AppliesCapturedFolderOptions(bool enabled)
    {
        const string Title = "Choose a folder";
        var result = await AppKitThread.RunAsync(() =>
        {
            var model = new OpenFolderDialog
            {
                Title = Title,
                Multiselect = enabled,
                ShowHiddenItems = enabled,
                DereferenceLinks = enabled,
            };
            var options = new MacFolderOptions(model);
            model.Reset();
            using var panel = NSOpenPanel.OpenPanel;
            MacFolderDialog.ConfigurePanel(panel, in options, "/Applications");
            return (panel.CanChooseDirectories, panel.CanChooseFiles, panel.CanCreateDirectories,
                panel.AllowsMultipleSelection, panel.ShowsHiddenFiles, panel.ResolvesAliases, panel.Title, Directory: panel.DirectoryUrl?.Path);
        });

        await Assert.That(result.CanChooseDirectories).IsTrue();
        await Assert.That(result.CanChooseFiles).IsFalse();
        await Assert.That(result.CanCreateDirectories).IsTrue();
        await Assert.That(result.AllowsMultipleSelection).IsEqualTo(enabled);
        await Assert.That(result.ShowsHiddenFiles).IsEqualTo(enabled);
        await Assert.That(result.ResolvesAliases).IsEqualTo(enabled);
        await Assert.That(result.Title).IsEqualTo(Title);
        await Assert.That(result.Directory).IsEqualTo("/Applications");
    }

    /// <summary>Only an opted-in folder reaches the recent documents of the isolated test application.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RegistersOnlyAcceptedFoldersOnAnIsolatedRunner()
    {
        if (Environment.GetEnvironmentVariable("RPF_ISOLATED_APPKIT_RECENTS") != "1")
        {
            Skip.Test("Requires an isolated application history on a disposable macOS runner.");
            return;
        }

        var folder = Directory.CreateTempSubdirectory("rpf-recent-");
        try
        {
            var result = await AppKitThread.RunAsync(() =>
            {
                var model = new OpenFolderDialog { AddToRecent = false };
                var off = new MacFolderOptions(model);
                model.AddToRecent = true;
                var on = new MacFolderOptions(model);
                string[] paths = [folder.FullName];
                _ = off.Complete(model, paths, static () => true, MacJumpListBackend.RecordRecent, CancellationToken.None);
                var before = IsRecent(folder.Name);
                _ = on.Complete(model, paths, static () => true, MacJumpListBackend.RecordRecent, CancellationToken.None);
                return (before, after: IsRecent(folder.Name));
            });

            await Assert.That(result.before).IsFalse();
            await Assert.That(result.after).IsTrue();
        }
        finally
        {
            folder.Delete();
        }
    }

    /// <summary>Matches the unique folder name regardless of /private path aliases.</summary>
    /// <param name="name">The last path component.</param>
    /// <returns>Whether AppKit recorded the folder.</returns>
    private static bool IsRecent(string name)
    {
        foreach (var url in NSDocumentController.SharedDocumentController.RecentDocumentUrls)
        {
            if (url.Path is { } path && Path.GetFileName(Path.TrimEndingDirectorySeparator(path)) == name)
            {
                return true;
            }
        }

        return false;
    }
}

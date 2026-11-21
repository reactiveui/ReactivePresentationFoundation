// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace RPF.Presentation.Tests;

/// <summary>Exercises real GTK chooser windows on an isolated Linux display.</summary>
public sealed partial class FileDialogNativeTests
{
    /// <summary>Edits the folder-name entry through an independent accessibility client.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    private static async Task VerifyAccessibleFolderNameEdit()
    {
        const string AccessibleChildName = "a 日本語 100%";
        var clientPath = Environment.GetEnvironmentVariable("RPF_FOLDER_ENTRY_ACCESSIBLE_CLIENT")
            ?? throw new InvalidOperationException("Provide the AT-SPI entry client.");
        var culture = Environment.GetEnvironmentVariable("RPF_ROOT_ACCESSIBLE_CULTURE") ?? "en-US";
        var expectedName = LocalizedFolderText(culture).Name;
        var previousCulture = CultureInfo.CurrentUICulture;
        var root = Directory.CreateTempSubdirectory("rpf-accessible-folder-edit-");
        Process? client = null;
        try
        {
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(culture);
            var selected = root.CreateSubdirectory(AccessibleChildName).FullName;
            var dialog = new OpenFolderDialog { InitialDirectory = root.FullName, FolderName = "previous", AddToRecent = false };
            var count = 0;
            string? observed = null;
            dialog.FolderOk += (_, _) =>
            {
                count++;
                observed = dialog.FolderName;
            };
            var submitted = false;
            string? accessibleName = null;
            var result = DriveAccessible(() => dialog.ShowDialog(), (window, message, tick) =>
            {
                var entry = FindFolderNameEntry(window);
                if (!AccessibleEditReady(window, message, tick, entry, root.FullName, submitted))
                {
                    return;
                }

                client ??= StartAccessibleEntryEdit(clientPath, expectedName, AccessibleChildName);
                if (!AccessibleEditCompleted(client))
                {
                    return;
                }

                if (EntryText(entry) != AccessibleChildName)
                {
                    return;
                }

                var accessible = NativeMethods.WidgetAccessible(entry);
                accessibleName = accessible == 0 ? null : Marshal.PtrToStringUTF8(NativeMethods.AccessibleName(accessible));
                submitted = true;
                ClickFolderSelect(window);
            });

            await Assert.That(submitted).IsTrue();
            await Assert.That(accessibleName).IsEqualTo(expectedName);
            await Assert.That(result).IsTrue();
            await Assert.That(count).IsEqualTo(1);
            await Assert.That(observed).IsEqualTo(selected);
            await Assert.That(dialog.FolderName).IsEqualTo(selected);
        }
        finally
        {
            StopAccessibleClient(client);
            CultureInfo.CurrentUICulture = previousCulture;
            root.Delete(recursive: true);
        }
    }

    /// <summary>Waits for the chooser while rejecting unexpected warnings.</summary>
    /// <param name="window">The chooser or prompt.</param>
    /// <param name="message">Whether the active window is a prompt.</param>
    /// <param name="tick">The automation tick.</param>
    /// <param name="entry">The folder-name entry, if found.</param>
    /// <param name="directory">The expected initial directory.</param>
    /// <param name="submitted">Whether selection was submitted.</param>
    /// <returns>Whether the entry is ready for editing.</returns>
    private static bool AccessibleEditReady(nint window, bool message, int tick, nint entry, string directory, bool submitted)
    {
        if (message)
        {
            throw new InvalidOperationException("The accessible folder edit unexpectedly opened a prompt.");
        }

        return !submitted && tick >= SelectionTick && entry != 0 && CurrentFolder(window) == directory;
    }

    /// <summary>Checks whether the independent edit finished successfully.</summary>
    /// <param name="client">The running accessibility client.</param>
    /// <returns>Whether the edit completed.</returns>
    private static bool AccessibleEditCompleted(Process client)
    {
        var exited = client.HasExited;
        if (exited && client.ExitCode != 0)
        {
            throw new InvalidOperationException($"AT-SPI entry edit failed with exit code {client.ExitCode}.");
        }

        return exited;
    }

    /// <summary>Starts the AT-SPI client with an entry name and replacement text.</summary>
    /// <param name="path">The client assembly.</param>
    /// <param name="name">The expected accessible name.</param>
    /// <param name="text">The replacement text.</param>
    /// <returns>The running client.</returns>
    private static Process StartAccessibleEntryEdit(string path, string name, string text)
    {
        var start = new ProcessStartInfo("dotnet") { UseShellExecute = false };
        start.ArgumentList.Add(path);
        start.ArgumentList.Add("--edit-entry");
        start.ArgumentList.Add(name);
        start.ArgumentList.Add(text);
        return Process.Start(start) ?? throw new InvalidOperationException("Could not start the AT-SPI entry editor.");
    }
}

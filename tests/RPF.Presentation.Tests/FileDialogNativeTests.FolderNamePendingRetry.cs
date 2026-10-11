// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Reflection;
using Microsoft.Win32;

namespace RPF.Presentation.Tests;

/// <summary>Exercises real GTK chooser windows on an isolated Linux display.</summary>
public sealed partial class FileDialogNativeTests
{
    /// <summary>The number of acceptance attempts in a veto-and-retry probe.</summary>
    private const int PendingAcceptanceAttempts = 2;

    /// <summary>Checks that a veto and retry retain a reconciled folder or child.</summary>
    /// <param name="root">The temporary test root.</param>
    /// <param name="selectChild">Whether the new folder has a selected child.</param>
    /// <returns>The accepted result and callback observations.</returns>
    private static (bool Accepted, string Expected, string[] Events) ExercisePendingNavigationVeto(string root, bool selectChild)
    {
        var parent = Directory.CreateDirectory(Path.Combine(root, selectChild ? "retry-child" : "retry-folder")).FullName;
        var old = Directory.CreateDirectory(Path.Combine(parent, "old")).FullName;
        var folder = Directory.CreateDirectory(Path.Combine(parent, "current")).FullName;
        var oldChild = Directory.CreateDirectory(Path.Combine(old, "child")).FullName;
        var child = Directory.CreateDirectory(Path.Combine(folder, "child")).FullName;
        var dialog = new OpenFolderDialog { InitialDirectory = folder, FolderName = oldChild, AddToRecent = false };
        var events = new List<string>();
        dialog.FolderOk += (_, args) =>
        {
            events.Add(dialog.FolderName);
            args.Cancel = events.Count == 1;
        };
        using var backend = CreateBackend(dialog);
        var state = Backend.GetField("_folderNameEntry", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(backend)!;
        var stateType = state.GetType();
        var currentFolder = stateType.GetField("_currentFolder", BindingFlags.NonPublic | BindingFlags.Instance)!;
        var accept = typeof(OpenFolderDialog).GetMethod("TryAccept", BindingFlags.NonPublic | BindingFlags.Instance)!;
        var accepted = false;
        for (var attempt = 0; attempt < PendingAcceptanceAttempts; attempt++)
        {
            var first = attempt == 0;
            var submitted = false;
            var shown = Drive(() => (bool)InvokeBackend(backend, "Show")!, (window, message, tick) =>
            {
                if (message)
                {
                    NativeMethods.Respond(window, Cancel);
                    return;
                }

                if (submitted || tick < SelectionTick || CurrentFolder(window) != folder || (first && selectChild && !SelectChild(window, child)))
                {
                    return;
                }

                if (first)
                {
                    currentFolder.SetValue(state, old);
                }

                submitted = true;
                ClickFolderSelect(window);
            });
            if (!shown)
            {
                break;
            }

            var names = (string[])Backend.GetProperty("FileNames", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(backend)!;
            accepted = (bool)accept.Invoke(dialog, [names])!;
            if (accepted)
            {
                break;
            }
        }

        return (accepted, selectChild ? child : folder, [.. events]);
    }
}

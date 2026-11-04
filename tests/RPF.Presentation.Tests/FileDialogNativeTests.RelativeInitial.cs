// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using Microsoft.Win32;

namespace RPF.Presentation.Tests;

/// <summary>Exercises real GTK chooser windows on an isolated Linux display.</summary>
public sealed partial class FileDialogNativeTests
{
    /// <summary>Checks relative initial and default directories on a native chooser.</summary>
    /// <param name="root">The temporary test root.</param>
    /// <returns>The assertion task.</returns>
    private static async Task VerifyRelativeInitialFolders(string root)
    {
        var directory = Directory.CreateDirectory(Path.Combine(root, "relative-start")).FullName;
        var relative = Path.GetRelativePath(Environment.CurrentDirectory, directory);
        var initial = ObserveRelativeInitialFolder(new OpenFolderDialog { InitialDirectory = relative, AddToRecent = false }, directory);
        var fallback = ObserveRelativeInitialFolder(new OpenFolderDialog { DefaultDirectory = relative, AddToRecent = false }, directory);
        var file = Path.Combine(directory, "relative-file.txt");
        CreateRelativeProbeFile(file);
        var open = ObserveRelativeInitialFolder(new OpenFileDialog { InitialDirectory = relative, FileName = Path.GetFileName(file), AddToRecent = false }, directory);
        var save = ObserveRelativeInitialFolder(new SaveFileDialog { DefaultDirectory = relative, FileName = Path.GetFileName(file), AddToRecent = false }, directory);
        await Assert.That(initial).IsEqualTo(directory);
        await Assert.That(fallback).IsEqualTo(directory);
        await Assert.That(open).IsEqualTo(directory);
        await Assert.That(save).IsEqualTo(directory);
    }

    /// <summary>Creates the file used by the native open and save probes.</summary>
    /// <param name="path">The temporary file path.</param>
    private static void CreateRelativeProbeFile(string path) => File.WriteAllText(path, "content");

    /// <summary>Waits for GTK to settle at a requested folder or report its fallback.</summary>
    /// <param name="dialog">The folder dialog.</param>
    /// <param name="expected">The expected absolute directory.</param>
    /// <returns>The observed native folder.</returns>
    private static string? ObserveRelativeInitialFolder(CommonDialog dialog, string expected)
    {
        const int LastObservationTick = 80;
        string? folder = null;
        _ = Drive(() => dialog.ShowDialog(), (window, message, tick) =>
        {
            if (message || tick < SelectionTick)
            {
                return;
            }

            folder = CurrentFolder(window);
            if (folder != expected && tick < LastObservationTick)
            {
                return;
            }

            NativeMethods.Respond(window, Cancel);
        });
        return folder;
    }
}

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using Microsoft.Win32;

namespace RPF.FolderEditNavigationOracle;

/// <summary>Displays an isolated WPF folder chooser for a manual name-edit observation.</summary>
internal static class Program
{
    /// <summary>Shows a starting directory and a child destination.</summary>
    [STAThread]
    private static void Main()
    {
        TextWriter output = Console.Out;
        var fixture = Directory.CreateTempSubdirectory("rpf-wpf-folder-edit-");
        try
        {
            var initial = Directory.CreateDirectory(Path.Combine(fixture.FullName, "first")).FullName;
            _ = Directory.CreateDirectory(Path.Combine(initial, "Destination", "edited-name"));
            var dialog = new OpenFolderDialog
            {
                Title = "RPF Folder Edit Oracle",
                InitialDirectory = initial,
                FolderName = "original-name",
                AddToRecent = false,
                ClientGuid = Guid.NewGuid(),
            };
            output.WriteLine($"Fixture: {fixture.FullName}");
            output.WriteLine("Replace the folder entry with edited-name, then open Destination.");
            var result = dialog.ShowDialog();
            output.WriteLine($"Result: {result}; FolderName: {dialog.FolderName}");
        }
        finally
        {
            fixture.Delete(recursive: true);
        }
    }
}

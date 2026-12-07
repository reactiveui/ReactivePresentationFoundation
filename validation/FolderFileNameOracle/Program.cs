// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Text.Json;
using Microsoft.Win32;

namespace FolderFileNameOracle;

/// <summary>Observes an existing file or directory submitted to the WPF folder picker.</summary>
internal static class Program
{
    /// <summary>Runs one explicit interactive case and writes a new receipt.</summary>
    /// <param name="args">The case, validation setting and new receipt path.</param>
    /// <returns>Zero when an observation was recorded.</returns>
    [STAThread]
    private static int Main(string[] args)
    {
        if (args.Length != 3 || args[0] is not ("file" or "directory") || !bool.TryParse(args[1], out var validateNames))
        {
            Console.Error.WriteLine("Usage: FolderFileNameOracle file|directory true|false <new-receipt-path>");
            return 2;
        }

        var receipt = Path.GetFullPath(args[2]);
        using var stream = new FileStream(receipt, FileMode.CreateNew, FileAccess.Write, FileShare.Read);
        var root = Path.Combine(Path.GetTempPath(), $"rpf-folder-file-oracle-{Guid.NewGuid():N}");
        Directory.CreateDirectory(root);
        var file = Path.Combine(root, "existing-file.txt");
        var directory = Path.Combine(root, "existing-folder");
        File.WriteAllText(file, "folder-picker validation fixture");
        Directory.CreateDirectory(directory);

        var selected = args[0] == "file" ? file : directory;
        var dialog = new OpenFolderDialog
        {
            Title = "RPF folder validation oracle",
            InitialDirectory = root,
            FolderName = selected,
            ValidateNames = validateNames,
            ClientGuid = Guid.NewGuid(),
        };
        var callbackCount = 0;
        string[]? callbackNames = null;
        dialog.FolderOk += (_, _) =>
        {
            callbackCount++;
            callbackNames = dialog.FolderNames;
        };

        bool? result = null;
        string? exception = null;
        try
        {
            result = dialog.ShowDialog();
        }
        catch (Exception error)
        {
            exception = error.ToString();
        }

        JsonSerializer.Serialize(stream, new
        {
            Case = args[0],
            ValidateNames = validateNames,
            Root = root,
            SubmittedPath = selected,
            Result = result,
            CallbackCount = callbackCount,
            CallbackNames = callbackNames,
            FinalFolderName = dialog.FolderName,
            FinalFolderNames = dialog.FolderNames,
            Exception = exception,
        }, new JsonSerializerOptions { WriteIndented = true });
        return exception is null ? 0 : 1;
    }
}

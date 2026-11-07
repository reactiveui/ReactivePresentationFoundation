// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using Microsoft.Win32;

namespace RPF.FileDialogRootOracle;

/// <summary>Runs one interactive WPF file-dialog root observation.</summary>
internal static class Program
{
    /// <summary>Shows a fresh native dialog with an isolated root and sibling folder.</summary>
    /// <param name="args">Pass open or save, optionally followed by inside or rootonly.</param>
    [STAThread]
    private static void Main(string[] args)
    {
        var save = args.Length > 0 && string.Equals(args[0], "save", StringComparison.OrdinalIgnoreCase);
        var inside = args.Length > 1 && string.Equals(args[1], "inside", StringComparison.OrdinalIgnoreCase);
        var rootOnly = args.Length > 1 && string.Equals(args[1], "rootonly", StringComparison.OrdinalIgnoreCase);
        TextWriter output = Console.Out;
        var parent = Directory.CreateTempSubdirectory("rpf-wpf-file-root-");
        try
        {
            var root = Directory.CreateDirectory(Path.Combine(parent.FullName, "ORACLE-ROOT")).FullName;
            var outside = Directory.CreateDirectory(Path.Combine(parent.FullName, "ORACLE-OUTSIDE")).FullName;
            _ = Directory.CreateDirectory(Path.Combine(root, "inside"));
            File.WriteAllText(Path.Combine(outside, "outside.txt"), "fixture");
            FileDialog dialog = save ? new SaveFileDialog { OverwritePrompt = false } : new OpenFileDialog();
            dialog.Title = $"RPF FILE ROOT ORACLE {(save ? "save" : "open")}";
            dialog.RootDirectory = root;
            var initial = inside ? root : outside;
            dialog.InitialDirectory = rootOnly ? string.Empty : initial;
            dialog.ClientGuid = Guid.NewGuid();
            dialog.AddToRecent = false;
            dialog.FileOk += (_, args) => output.WriteLine($"FileOk: {dialog.FileName}; cancelled: {args.Cancel}");
            output.WriteLine($"Root: {root}\nOutside: {outside}");
            var result = dialog.ShowDialog();
            output.WriteLine($"Result: {result}; FileName: {dialog.FileName}");
        }
        finally
        {
            parent.Delete(recursive: true);
        }
    }
}

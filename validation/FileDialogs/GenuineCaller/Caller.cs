// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using Microsoft.Win32;

namespace FileDialogCompatibility;

/// <summary>Uses open/save dialogs compiled only against official WPF reference assemblies.</summary>
public static class Caller
{
    /// <summary>Runs an ordinary WPF file operation without RPF-specific application code.</summary>
    /// <param name="path">The initial file path.</param>
    /// <param name="save">Whether to save instead of opening.</param>
    /// <returns>The observed content or cancellation result.</returns>
    public static string Run(string path, bool save)
    {
        FileDialog dialog = save ? new SaveFileDialog { OverwritePrompt = false } : new OpenFileDialog();
        dialog.AddToRecent = false;
        dialog.FileName = path;
        dialog.Filter = "Text|*.txt|All|*.*";
        var accepted = false;
        dialog.FileOk += (_, _) => accepted = true;
        if (dialog.ShowDialog() != true)
        {
            return "cancel";
        }

        if (save)
        {
            using var writer = new StreamWriter(((SaveFileDialog)dialog).OpenFile());
            writer.Write("binary saved");
            return $"saved:{accepted}";
        }

        using var reader = new StreamReader(((OpenFileDialog)dialog).OpenFile());
        return $"{reader.ReadToEnd()}:{accepted}";
    }
}

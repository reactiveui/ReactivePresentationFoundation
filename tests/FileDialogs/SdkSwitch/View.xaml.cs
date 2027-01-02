// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Windows.Controls;
using Microsoft.Win32;

namespace FileDialogSdkSwitch;

/// <summary>An ordinary WPF view that opens and saves using the canonical dialogs.</summary>
public partial class View : UserControl
{
    /// <summary>Initializes a new instance of the <see cref="View"/> class.</summary>
    public View()
    {
        InitializeComponent();
    }

    /// <summary>Gets or sets the path entered in the view.</summary>
    public string Path { get => PathInput.Text; set => PathInput.Text = value; }

    /// <summary>Lets the user open a selected file.</summary>
    /// <returns>The selected path, or an empty string on cancellation.</returns>
    public string Open()
    {
        var dialog = new OpenFileDialog { FileName = Path, Filter = "Text|*.txt|All|*.*", AddToRecent = false };
        return dialog.ShowDialog() == true ? dialog.FileName : string.Empty;
    }

    /// <summary>Lets the user save text into a selected file.</summary>
    /// <returns>The selected path, or an empty string on cancellation.</returns>
    public string Save()
    {
        var dialog = new SaveFileDialog { FileName = Path, DefaultExt = ".txt", OverwritePrompt = false, AddToRecent = false };
        if (dialog.ShowDialog() != true)
        {
            return string.Empty;
        }

        using var writer = new StreamWriter(dialog.OpenFile());
        writer.Write("sdk saved");
        return dialog.FileName;
    }
}

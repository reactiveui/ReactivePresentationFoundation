// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.IO;

namespace Microsoft.Win32;

/// <summary>Lets the user choose the path for saving a file.</summary>
public sealed class SaveFileDialog : FileDialog
{
    /// <summary>Initializes a new instance of the <see cref="SaveFileDialog"/> class.</summary>
    public SaveFileDialog() => OverwritePrompt = true;

    /// <summary>Gets or sets whether creation of a new file is confirmed.</summary>
    public bool CreatePrompt { get; set; }

    /// <summary>Gets or sets whether a temporary file tests creation permissions.</summary>
    public bool CreateTestFile { get; set; } = true;

    /// <summary>Gets or sets whether replacing an existing file is confirmed.</summary>
    public bool OverwritePrompt { get; set; }

    /// <summary>Creates or truncates the selected file and opens it for reading and writing.</summary>
    /// <returns>The writable file stream.</returns>
    public Stream OpenFile()
    {
        if (string.IsNullOrEmpty(FileName))
        {
            throw new InvalidOperationException(CommonDialogResources.GetString("FileNameMustNotBeNull"));
        }

        return new FileStream(FileName, FileMode.Create, FileAccess.ReadWrite);
    }

    /// <inheritdoc/>
    public override void Reset()
    {
        base.Reset();
        CreateTestFile = true;
        OverwritePrompt = true;
    }

    /// <inheritdoc/>
    internal override bool ValidateSelectedPath(string name, Func<string, bool> confirm, Action<string> message)
    {
        var exists = File.Exists(name);
        return ConfirmSelectedPath(name, exists, confirm) && (!CreateTestFile || TestWriteAccess(name, exists, message));
    }

    /// <summary>Runs WPF's managed creation or overwrite confirmation for a selected name.</summary>
    /// <param name="name">The selected file.</param>
    /// <param name="exists">Whether the file existed when confirmation began.</param>
    /// <param name="confirm">The confirmation presenter.</param>
    /// <returns>Whether the user accepted the necessary confirmation.</returns>
    internal bool ConfirmSelectedPath(string name, bool exists, Func<string, bool> confirm)
    {
        if (CreatePrompt && !exists && !confirm(string.Format(CultureInfo.CurrentCulture, CommonDialogResources.GetString("FileDialogCreatePrompt"), name)))
        {
            return false;
        }

        return !OverwritePrompt || !exists || confirm(string.Format(CultureInfo.CurrentCulture, CommonDialogResources.GetString("FileDialogOverwritePrompt"), name));
    }

    /// <summary>Checks write access without truncating an existing target.</summary>
    /// <param name="name">The selected file.</param>
    /// <param name="exists">Whether the selected file already exists.</param>
    /// <param name="message">The error presenter.</param>
    /// <returns>Whether the probe succeeded.</returns>
    private static bool TestWriteAccess(string name, bool exists, Action<string> message)
    {
        string error;
        try
        {
            var probe = exists ? name : Path.Combine(Path.GetDirectoryName(name)!, $".rpf-{Guid.NewGuid():N}.tmp");
            using var stream = new FileStream(
                probe,
                exists ? FileMode.Open : FileMode.CreateNew,
                FileAccess.Write,
                FileShare.ReadWrite,
                bufferSize: 1,
                exists ? FileOptions.None : FileOptions.DeleteOnClose);
            return true;
        }
        catch (IOException exception)
        {
            error = exception.Message;
        }
        catch (UnauthorizedAccessException exception)
        {
            error = exception.Message;
        }

        message($"The file cannot be written:\n{name}\n{error}");
        return false;
    }
}

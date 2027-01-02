// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;

namespace Microsoft.Win32;

/// <summary>Lets the user select one or more files for opening.</summary>
public sealed class OpenFileDialog : FileDialog
{
    /// <summary>Initializes a new instance of the <see cref="OpenFileDialog"/> class.</summary>
    public OpenFileDialog() => CheckFileExists = true;

    /// <summary>Gets or sets the preview-pane preference.</summary>
    public bool ForcePreviewPane { get; set; }

    /// <summary>Gets or sets whether multiple existing files can be selected.</summary>
    public bool Multiselect { get; set; }

    /// <summary>Gets or sets the retained read-only checkbox state.</summary>
    public bool ReadOnlyChecked { get; set; }

    /// <summary>Gets or sets the retained read-only checkbox preference.</summary>
    public bool ShowReadOnly { get; set; }

    /// <inheritdoc/>
    private protected override bool NativeReadOnly
    {
        get => ReadOnlyChecked;
        set => ReadOnlyChecked = value;
    }

    /// <summary>Opens the first selected file for reading.</summary>
    /// <returns>A read-only stream shared for reading.</returns>
    public Stream OpenFile()
    {
        if (string.IsNullOrEmpty(FileName))
        {
            throw new InvalidOperationException(CommonDialogResources.GetString("FileNameMustNotBeNull"));
        }

        return new FileStream(FileName, FileMode.Open, FileAccess.Read, FileShare.Read);
    }

    /// <summary>Opens every selected file for reading.</summary>
    /// <returns>The selected streams, or an empty array before selection.</returns>
    public Stream[] OpenFiles()
    {
        var streams = new List<Stream>();
        try
        {
            foreach (var name in FileNames)
            {
                if (string.IsNullOrEmpty(name))
                {
                    throw new InvalidOperationException(CommonDialogResources.GetString("FileNameMustNotBeNull"));
                }

                streams.Add(new FileStream(name, FileMode.Open, FileAccess.Read, FileShare.Read));
            }

            return [.. streams];
        }
        catch
        {
            foreach (var stream in streams)
            {
                stream.Dispose();
            }

            throw;
        }
    }

    /// <inheritdoc/>
    public override void Reset()
    {
        base.Reset();
        CheckFileExists = true;
        ForcePreviewPane = false;
        Multiselect = false;
    }
}

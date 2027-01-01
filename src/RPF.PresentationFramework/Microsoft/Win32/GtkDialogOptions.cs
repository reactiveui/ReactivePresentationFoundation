// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace Microsoft.Win32;

/// <summary>Captures the native chooser flags on the model's dispatcher before GTK startup pumps callbacks.</summary>
internal readonly record struct GtkDialogOptions
{
    /// <summary>Initializes a new instance of the <see cref="GtkDialogOptions"/> struct.</summary>
    /// <param name="model">The dialog about to be shown.</param>
    internal GtkDialogOptions(CommonItemDialog model)
    {
        ClientGuid = model.ClientGuid;
        AddToRecent = model.AddToRecent;
        DereferenceLinks = model.DereferenceLinks;
        ShowHiddenItems = model.ShowHiddenItems;
        Title = model.Title;
        Multiselect = model is OpenFileDialog { Multiselect: true } or OpenFolderDialog { Multiselect: true };
        Saving = model is SaveFileDialog or OpenFileDialog { CheckFileExists: false, Multiselect: false };
    }

    /// <summary>Gets the private history identifier.</summary>
    internal Guid? ClientGuid { get; }

    /// <summary>Gets whether an accepted result updates system history.</summary>
    internal bool AddToRecent { get; }

    /// <summary>Gets whether selected links are resolved.</summary>
    internal bool DereferenceLinks { get; }

    /// <summary>Gets whether the chooser overrides the user's hidden-file preference.</summary>
    internal bool ShowHiddenItems { get; }

    /// <summary>Gets the GTK window title.</summary>
    internal string Title { get; }

    /// <summary>Gets whether the chooser and name entry allow multiple selections.</summary>
    internal bool Multiselect { get; }

    /// <summary>Gets whether GTK must allow a new file name.</summary>
    internal bool Saving { get; }
}

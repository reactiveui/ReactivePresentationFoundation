// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using Microsoft.Win32;
using RPF.Presentation;

namespace RPF.Platform.MacOS;

/// <summary>Captures panel and history settings before the first dispatcher callback.</summary>
internal readonly record struct MacFolderOptions
{
    /// <summary>Initializes a new instance of the <see cref="MacFolderOptions"/> struct.</summary>
    /// <param name="model">The folder dialog about to be shown.</param>
    internal MacFolderOptions(OpenFolderDialog model)
    {
        DereferenceLinks = model.DereferenceLinks;
        Multiselect = model.Multiselect;
        ShowHiddenItems = model.ShowHiddenItems;
        Title = model.Title;
        FolderName = model.FolderName;
        RootDirectory = model.RootDirectory;
        Client = model.ClientGuid;
        AddToRecent = model.AddToRecent;
    }

    /// <summary>Gets whether the panel resolves aliases.</summary>
    internal bool DereferenceLinks { get; }

    /// <summary>Gets whether the panel accepts several folders.</summary>
    internal bool Multiselect { get; }

    /// <summary>Gets whether the panel displays hidden folders.</summary>
    internal bool ShowHiddenItems { get; }

    /// <summary>Gets the title of the panel.</summary>
    internal string Title { get; }

    /// <summary>Gets the initial name entry.</summary>
    internal string FolderName { get; }

    /// <summary>Gets the optional navigation root.</summary>
    internal string RootDirectory { get; }

    /// <summary>Gets the optional client identifier for private history.</summary>
    internal Guid? Client { get; }

    /// <summary>Gets whether to register accepted directories with the system.</summary>
    internal bool AddToRecent { get; }

    /// <summary>Finishes the accepted selection before notifying AppKit of the opened folders.</summary>
    /// <param name="dialog">The dialog whose selection was accepted.</param>
    /// <param name="names">The validated paths in selection order.</param>
    /// <param name="ownerClosed">Cancellation for a retiring owner.</param>
    /// <param name="commit">Persists private client history and may dispatch callbacks.</param>
    /// <param name="noteRecent">Registers one URL on the AppKit thread.</param>
    /// <returns>Whether the selection completed before the owner closed.</returns>
    internal bool Complete(OpenFolderDialog dialog, string[] names, Func<bool> commit, Action<string> noteRecent, CancellationToken ownerClosed)
    {
        if (ownerClosed.IsCancellationRequested || !PresentationRuntime.CompleteFolderDialogSelection(dialog, commit) || ownerClosed.IsCancellationRequested)
        {
            return false;
        }

        if (AddToRecent)
        {
            // AppKit puts the last registered URL first. Keep the primary selection at the top.
            for (var index = names.Length - 1; index >= 0; index--)
            {
                noteRecent(names[index]);
            }
        }

        return true;
    }
}

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Platform;

/// <summary>Captures managed-only selection inputs and detached mutable reconciliation state.</summary>
internal sealed class FolderDialogAcceptanceSnapshot
{
    /// <summary>Initializes a new instance of the <see cref="FolderDialogAcceptanceSnapshot"/> class.</summary>
    /// <param name="state">The owner-thread name state.</param>
    /// <param name="folder">The captured current folder.</param>
    /// <param name="selection">The captured selected paths.</param>
    /// <param name="entryText">The raw native entry text.</param>
    /// <param name="revision">The owner-thread state generation.</param>
    internal FolderDialogAcceptanceSnapshot(FolderDialogNameState state, string? folder, string[] selection, string entryText, long revision)
    {
        State = state.Snapshot();
        Folder = folder;
        Selection = (string[])selection.Clone();
        EntryText = entryText;
        Revision = revision;
    }

    /// <summary>Gets the detached reconciliation state.</summary>
    internal FolderDialogNameState State { get; }

    /// <summary>Gets the captured folder.</summary>
    internal string? Folder { get; }

    /// <summary>Gets the captured selected paths.</summary>
    internal string[] Selection { get; }

    /// <summary>Gets the captured entry text.</summary>
    internal string EntryText { get; }

    /// <summary>Gets the captured state generation.</summary>
    internal long Revision { get; }

    /// <summary>Checks all owner-thread state that could invalidate a worker result.</summary>
    /// <param name="folder">The current folder.</param>
    /// <param name="selection">The current selected paths.</param>
    /// <param name="entryText">The current entry text.</param>
    /// <param name="revision">The current state generation.</param>
    /// <returns>Whether the captured result is still current.</returns>
    internal bool Matches(string? folder, string[] selection, string entryText, long revision) =>
        Revision == revision && string.Equals(Folder, folder, StringComparison.Ordinal) &&
        string.Equals(EntryText, entryText, StringComparison.Ordinal) && Selection.SequenceEqual(selection, StringComparer.Ordinal);
}

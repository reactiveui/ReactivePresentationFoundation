// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace Microsoft.Win32;

/// <summary>Supplies deterministic entry observations to the linked acceptance-session tests.</summary>
internal sealed class GtkFolderNameEntry
{
    /// <summary>Gets or sets the simulated callback revision.</summary>
    internal long Revision { get; set; }

    /// <summary>Gets or sets the simulated typed-entry intent identity.</summary>
    internal (long Edit, long Selection, long Tree)? EntryIntent { get; set; }

    /// <summary>Gets the simulated tree navigation generation.</summary>
    internal long TreeNavigationGeneration => TreeNavigation?.Generation ?? 0;

    /// <summary>Gets or sets a simulated callback failure.</summary>
    internal Exception? Failure { get; set; }

    /// <summary>Gets or sets a callback invoked during selection capture.</summary>
    internal Action? OnCapture { get; set; }

    /// <summary>Gets or sets a callback invoked during chooser-state capture.</summary>
    internal Action? OnState { get; set; }

    /// <summary>Gets or sets a callback invoked when a tree request is retired.</summary>
    internal Action? OnTreeCancel { get; set; }

    /// <summary>Gets or sets a callback invoked by a simulated navigation request.</summary>
    internal Action<string>? OnNavigation { get; set; }

    /// <summary>Gets or sets whether the simulated navigation request succeeds.</summary>
    internal bool NavigationSucceeds { get; set; } = true;

    /// <summary>Gets or sets an optional simulated entry value.</summary>
    internal string? Text { get; set; }

    /// <summary>Gets or sets the simulated current folder.</summary>
    internal string? Folder { get; set; }

    /// <summary>Gets or sets whether capture reconciles navigation.</summary>
    internal bool Reconciled { get; set; }

    /// <summary>Gets or sets a simulated pending tree navigation.</summary>
    internal (string Target, long Generation, long Edit, long Selection)? TreeNavigation { get; set; }

    /// <summary>Gets or sets whether the simulated tree navigation committed.</summary>
    internal bool TreeCommitted { get; set; }

    /// <summary>Gets the simulated stale tree-selection paths.</summary>
    internal List<string> StaleTreeSelection { get; } = [];

    /// <summary>Gets or sets a simulated reconciled result.</summary>
    internal string? ResolvedName { get; set; }

    /// <summary>Captures the intent identity of a typed entry, when one owns the selection.</summary>
    /// <returns>The simulated identity, or null for native selection.</returns>
    internal (long Edit, long Selection, long Tree)? CaptureEntryIntent() => EntryIntent;

    /// <summary>Starts a simulated navigation request.</summary>
    /// <param name="folder">The validated destination.</param>
    internal void BeginTreeNavigation(string folder) => TreeNavigation = (folder, TreeNavigationGeneration + 1, 0, 0);

    /// <summary>Requests a simulated destination.</summary>
    /// <param name="folder">The validated destination.</param>
    /// <returns>Whether the request was accepted.</returns>
    internal bool RequestFolderNavigation(string folder)
    {
        OnNavigation?.Invoke(folder);
        return NavigationSucceeds;
    }

    /// <summary>Gets a pending simulated tree request.</summary>
    /// <returns>The request before simulated commit.</returns>
    internal (string Target, long Generation, long Edit, long Selection)? PendingTreeNavigation() => TreeCommitted ? null : TreeNavigation;

    /// <summary>Gets a confirmed simulated tree request.</summary>
    /// <returns>The captured request identity, if committed.</returns>
    internal (long Generation, long Edit, long Selection)? CommittedTreeNavigation() =>
        TreeCommitted && TreeNavigation is { } current ? (current.Generation, current.Edit, current.Selection) : null;

    /// <summary>Checks captured simulated request identity.</summary>
    /// <param name="generation">The request generation.</param>
    /// <param name="edit">The captured edit revision.</param>
    /// <param name="selection">The captured selection revision.</param>
    /// <returns>Whether the simulated request remains current.</returns>
    internal bool TreeNavigationIsCurrent(long generation, long edit, long selection) =>
        TreeNavigation is { } current && current.Generation == generation && current.Edit == edit && current.Selection == selection;

    /// <summary>Checks whether GTK committed the simulated request.</summary>
    /// <returns>The simulated commit state.</returns>
    internal bool TreeNavigationCommitted() => TreeCommitted;

    /// <summary>Checks whether a simulated selection is a stale tree snapshot.</summary>
    /// <param name="selected">The selected paths.</param>
    /// <param name="folder">The current folder.</param>
    /// <returns>Whether the simulated snapshot is stale.</returns>
    internal bool IsStaleTreeSelection(List<string> selected, string? folder) =>
        TreeCommitted && string.Equals(folder, Folder, StringComparison.Ordinal) &&
        StaleTreeSelection.Count != 0 && StaleTreeSelection.SequenceEqual(selected, StringComparer.Ordinal);

    /// <summary>Retires a matching simulated tree request.</summary>
    /// <param name="generation">The request generation.</param>
    internal void CancelTreeNavigation(long generation)
    {
        if (TreeNavigation is not { } current || current.Generation != generation)
        {
            return;
        }

        TreeNavigation = null;
        TreeCommitted = false;
        OnTreeCancel?.Invoke();
    }

    /// <summary>Captures stable fake chooser state.</summary>
    /// <returns>The simulated folder and entry.</returns>
    internal (string? Folder, string? Text) CaptureState()
    {
        OnState?.Invoke();
        return (Folder, Text ?? Revision.ToString(System.Globalization.CultureInfo.InvariantCulture));
    }

    /// <summary>Captures the selected paths for asynchronous validation.</summary>
    /// <param name="dialog">The unused fake chooser.</param>
    /// <param name="names">The selected paths.</param>
    /// <param name="getSelectedNames">Reads the simulated current selection.</param>
    /// <param name="isCurrent">Checks whether the response remains current.</param>
    /// <param name="state">The simulated state used by the resolver.</param>
    /// <param name="reconciled">Whether the selection was reconciled.</param>
    /// <returns>The immutable selection resolver.</returns>
    internal Func<Func<bool>, List<string>>? CaptureSelection(
        nint dialog,
        List<string> names,
        Func<List<string>> getSelectedNames,
        Func<bool> isCurrent,
        out (string? Folder, string? Text) state,
        out bool reconciled)
    {
        _ = dialog;
        _ = getSelectedNames;
        ThrowIfFailed();
        OnCapture?.Invoke();
        state = (Folder, Text ?? Revision.ToString(System.Globalization.CultureInfo.InvariantCulture));
        reconciled = Reconciled;
        if (!isCurrent())
        {
            return null;
        }

        var snapshot = ResolvedName is null ? names.ToArray() : [ResolvedName];
        return _ => [.. snapshot];
    }

    /// <summary>Provides the callback-failure contract.</summary>
    internal void ThrowIfFailed()
    {
        if (Failure is null)
        {
            return;
        }

        throw Failure;
    }
}

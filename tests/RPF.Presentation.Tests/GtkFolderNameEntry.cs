// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace Microsoft.Win32;

/// <summary>Supplies deterministic entry observations to the linked acceptance-session tests.</summary>
internal sealed class GtkFolderNameEntry
{
    /// <summary>Gets or sets the simulated callback revision.</summary>
    internal long Revision { get; set; }

    /// <summary>Gets or sets a simulated callback failure.</summary>
    internal Exception? Failure { get; set; }

    /// <summary>Gets or sets a callback invoked during selection capture.</summary>
    internal Action? OnCapture { get; set; }

    /// <summary>Gets or sets a callback invoked during chooser-state capture.</summary>
    internal Action? OnState { get; set; }

    /// <summary>Gets or sets an optional simulated entry value.</summary>
    internal string? Text { get; set; }

    /// <summary>Gets or sets the simulated current folder.</summary>
    internal string? Folder { get; set; }

    /// <summary>Gets or sets whether capture reconciles navigation.</summary>
    internal bool Reconciled { get; set; }

    /// <summary>Gets or sets a simulated reconciled result.</summary>
    internal string? ResolvedName { get; set; }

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

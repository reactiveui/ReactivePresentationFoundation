// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;

namespace Microsoft.Win32;

/// <summary>Keeps a folder acceptance transaction attached to the active GTK modal frame.</summary>
/// <param name="dialog">The owner-thread native chooser.</param>
/// <param name="entry">The owner-thread folder entry.</param>
/// <param name="getSelectedNames">Reads native selection on the owner thread.</param>
/// <param name="dereferenceLinks">Whether to resolve selected directory links.</param>
internal sealed class GtkFolderAcceptanceSession(nint dialog, GtkFolderNameEntry entry, Func<List<string>> getSelectedNames, bool dereferenceLinks) : IDisposable
{
    /// <summary>The standard GTK affirmative response.</summary>
    private const int Accept = -3;

    /// <summary>The custom affirmative folder response.</summary>
    private const int FolderAccept = 1;

    /// <summary>The current cancellable acceptance operation.</summary>
    private GtkFolderAcceptanceProbe? _pending;

    /// <summary>The entry generation captured before validation.</summary>
    private long _revision;

    /// <summary>The raw native navigation and entry state.</summary>
    private (string? Folder, string? Text) _capturedState;

    /// <summary>The native selected paths captured before validation.</summary>
    private string[] _capturedNames = [];

    /// <summary>Gets the validated selection after completion, or null for invalid input.</summary>
    internal string[]? AcceptedSelection { get; private set; }

    /// <inheritdoc/>
    public void Dispose() => _pending?.Dispose();

    /// <summary>Defers affirmative responses while leaving cancellation connected.</summary>
    /// <param name="value">The native response identifier.</param>
    /// <returns>Whether the modal frame may finish immediately.</returns>
    internal bool FilterResponse(int value)
    {
        if (value is not (FolderAccept or Accept))
        {
            return true;
        }

        entry.ThrowIfFailed();
        _pending?.Dispose();
        _pending = null;
        Func<Func<bool>, List<string>> selection;
        try
        {
            selection = entry.CaptureSelection(dialog, getSelectedNames());
        }
        catch (Exception exception) when (exception is ArgumentException or NotSupportedException or PathTooLongException)
        {
            AcceptedSelection = null;
            return true;
        }

        _revision = entry.Revision;
        _capturedState = entry.CaptureState();
        _capturedNames = [.. getSelectedNames()];
        _pending = new(selection, dereferenceLinks);
        return false;
    }

    /// <summary>Consumes validation only while the captured native state still matches.</summary>
    /// <returns>The affirmative response after validation, or null while still waiting.</returns>
    internal int? CompleteResponse()
    {
        if (_pending is null)
        {
            return null;
        }

        if (_revision != entry.Revision || _capturedState != entry.CaptureState() || !_capturedNames.SequenceEqual(getSelectedNames(), StringComparer.Ordinal))
        {
            _pending.Dispose();
            _pending = null;
            return null;
        }

        if (!_pending.TryTake(out var names))
        {
            return null;
        }

        _pending.Dispose();
        _pending = null;
        AcceptedSelection = names.Length == 0 ? null : names;
        return FolderAccept;
    }
}

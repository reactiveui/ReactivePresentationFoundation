// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls.Primitives;

/// <summary>Defers editor notifications until the outer change block closes.</summary>
public partial class TextBoxBase
{
    /// <summary>Stores the first deferred content notification.</summary>
    private TextChangedEventArgs? _changeBlockTextChanged;

    /// <summary>Combines deferred content spans in current container coordinates.</summary>
    private TextChangeAccumulator? _changeBlockChanges;

    /// <summary>Records a deferred selection notification.</summary>
    private bool _changeBlockSelectionChanged;

    /// <summary>Synchronizes the control property with the edited content.</summary>
    internal virtual void SynchronizeChangeBlock()
    {
    }

    /// <summary>Commits the edited content and publishes deferred notifications.</summary>
    private void CompleteChangeBlock()
    {
        // Property callbacks can create further edits, but WPF publishes the original container notification's spans.
        var changes = _changeBlockChanges?.Snapshot() ?? [];
        _changeBlockDepth = 1;
        try
        {
            SynchronizeChangeBlock();
        }
        catch
        {
            _changeBlockTextChanged = null;
            _changeBlockChanges = null;
            _changeBlockSelectionChanged = false;
            throw;
        }
        finally
        {
            _changeBlockDepth = 0;
        }

        var textChanged = _changeBlockTextChanged;
        var selectionChanged = _changeBlockSelectionChanged;
        _changeBlockTextChanged = null;
        _changeBlockChanges = null;
        _changeBlockSelectionChanged = false;
        if (textChanged is not null)
        {
            OnTextChanged(new(TextChangedEvent, textChanged.UndoAction, changes));
        }

        if (!selectionChanged)
        {
            return;
        }

        OnSelectionChanged(new());
    }

    /// <summary>Rejects history operations while a change transaction remains open.</summary>
    private void VerifyHistoryAccess()
    {
        if (!IsInChangeBlock)
        {
            return;
        }

        throw new InvalidOperationException("Undo and redo are unavailable while a change block is open.");
    }
}

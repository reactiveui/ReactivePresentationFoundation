// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls;

/// <summary>Maintains editable content independently from the deferred text property.</summary>
public partial class TextBox
{
    /// <summary>Stores content edited while the text property notification is deferred.</summary>
    private string? _changeBlockText;

    /// <summary>Stores spans for the next editor notification.</summary>
    private TextChange[]? _pendingTextChanges;

    /// <summary>Stores the action of the next editor notification.</summary>
    private UndoAction _pendingTextUndoAction;

    /// <summary>Identifies whether the next edit creates or merges a history unit.</summary>
    private UndoAction _nextTextUndoAction;

    /// <summary>Identifies the property value currently being published by the editor.</summary>
    private string? _editorTextValue;

    /// <summary>Stores the text a user edit left on display while the text property kept its earlier value, or null when the display follows the text property.</summary>
    private string? _unsynchronizedDisplayText;

    /// <summary>Gets the current editor content, including uncommitted edits.</summary>
    internal string EditingText => _changeBlockText ?? _unsynchronizedDisplayText ?? Text;

    /// <summary>Synchronizes the text property when the outer change block closes.</summary>
    internal override void SynchronizeChangeBlock()
    {
        try
        {
            SynchronizePendingText();
        }
        catch
        {
            try
            {
                if (_changeBlockText is { } text)
                {
                    // The physical edit survives callback failure. WPF resolves its current text reference
                    // without invoking another property callback or replacing the original exception.
                    InstallDeferredCurrentValueRequest(TextProperty, () => text);
                    _changeBlockText = null;
                }
            }
            finally
            {
                _isTextChangePending = false;
                _pendingTextChanges = null;
                _pendingTextUndoAction = UndoAction.None;
            }

            throw;
        }
    }

    /// <summary>Drains edits made by dependency property and binding callbacks.</summary>
    private void SynchronizePendingText()
    {
        while (_changeBlockText is { } text)
        {
            _changeBlockText = null;
            var applyingEdit = _isApplyingEdit;
            _isApplyingEdit = true;
            try
            {
                SetEditorTextProperty(text);
            }
            finally
            {
                _isApplyingEdit = applyingEdit;
            }
        }

        RaisePendingTextChanged();
    }

    /// <summary>Sets edited content without publishing the text property during a change block.</summary>
    /// <param name="text">The updated editor content.</param>
    /// <param name="offset">The edit position, or a negative value for synchronization.</param>
    /// <param name="removed">The deleted length.</param>
    /// <param name="added">The inserted length.</param>
    private void SetEditingText(string text, int offset = -1, int removed = 0, int added = 0)
    {
        if (offset >= 0)
        {
            RecordTextChanges(offset, removed, added);
        }

        if (IsInChangeBlock)
        {
            _changeBlockText = text;
            _isTextChangePending = true;
            return;
        }

        SetEditorTextProperty(text);
    }

    /// <summary>Distinguishes the editor's property write from assignments made by its callbacks.</summary>
    /// <param name="text">The editor's property value.</param>
    private void SetEditorTextProperty(string text)
    {
        var previous = _editorTextValue;
        var previousText = Text;
        _unsynchronizedDisplayText = null;
        _editorTextValue = text;
        try
        {
            SetCurrentValue(TextProperty, text);
            KeepDisplayWhenTextIsUnchanged(text, previousText);
        }
        finally
        {
            _editorTextValue = previous;
        }
    }

    /// <summary>Leaves the edited text on display when a binding round trip gave the text property its earlier value and the compatibility switch asks for WPF 4.0 behavior.</summary>
    /// <param name="edited">The text of the edit.</param>
    /// <param name="previousText">The value of the text property before the edit.</param>
    private void KeepDisplayWhenTextIsUnchanged(string edited, string previousText)
    {
        if (FrameworkCompatibilityPreferences.GetKeepTextBoxDisplaySynchronizedWithTextProperty())
        {
            return;
        }

        var current = Text;
        _unsynchronizedDisplayText = !string.Equals(current, edited, StringComparison.Ordinal) && string.Equals(current, previousText, StringComparison.Ordinal) ? edited : null;
    }

    /// <summary>Distinguishes an explicit property assignment from the editor's current publication.</summary>
    /// <param name="args">The property notification.</param>
    /// <returns>Whether callback code assigned its own text.</returns>
    private bool IsAssignedTextChange(DependencyPropertyChangedEventArgs args) =>
        !_isApplyingEdit || (_editorTextValue is { } expectedText && !Equals(args.NewValue, expectedText));

    /// <summary>Records public change spans and retains them with their undo unit.</summary>
    /// <param name="offset">The current edit position.</param>
    /// <param name="removed">The deleted length.</param>
    /// <param name="added">The inserted length.</param>
    private void RecordTextChanges(int offset, int removed, int added)
    {
        _pendingTextChanges = [new() { Offset = offset, RemovedLength = removed, AddedLength = added }];
        var defaultAction = IsUndoEnabled && UndoLimit != 0 ? UndoAction.Create : UndoAction.Clear;
        _pendingTextUndoAction = _nextTextUndoAction != UndoAction.None ? _nextTextUndoAction : defaultAction;
        if (_undoStates.Count == 0 || !IsUndoEnabled || UndoLimit == 0)
        {
            return;
        }

        var state = _undoStates[^1];
        var changes = new TextChangeAccumulator(state.Changes);
        changes.Add(offset, removed, added);
        _undoStates[^1] = state with { Changes = changes.Snapshot() };
    }

    /// <summary>Records a dependency property replacement within its current transaction.</summary>
    /// <param name="previousText">The previous editor content.</param>
    private void RecordAssignedText(string previousText)
    {
        _nextTextUndoAction = UndoAction.None;
        if (!IsInChangeBlock)
        {
            _undoStates.Clear();
            _redoStates.Clear();
        }
        else if (!ChangeBlockRecordedUndo && IsUndoEnabled && UndoLimit != 0)
        {
            _undoStates.Add(new(previousText, _anchor, _caret));
            TrimUndoHistory();
            _redoStates.Clear();
            ChangeBlockRecordedUndo = true;
        }

        RecordTextChanges(0, previousText.Length, Text.Length);
        if (IsInChangeBlock)
        {
            return;
        }

        _pendingTextUndoAction = UndoAction.Clear;
    }
}

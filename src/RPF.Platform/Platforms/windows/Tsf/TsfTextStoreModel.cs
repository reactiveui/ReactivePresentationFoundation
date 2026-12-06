// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/TextStore.cs.
using RPF.Presentation;

namespace RPF.Platform.Windows;

/// <summary>The document that a text store shows to the text services: the text around the caret, the selection, the composition range and the lock rules; it calls no system function.</summary>
/// <remarks>
/// The document is a mirror. The text control owns the real text and reports the text around its caret; what the text services write
/// into the mirror leaves it as input method notifications (a preedit text, a commit, a deletion around the caret), which the control applies.
/// Positions are UTF-16 code units from the first character of the reported text.
/// </remarks>
/// <param name="emit">Receives the notifications for the text control, in order.</param>
internal sealed class TsfTextStoreModel(Action<NativeTextInputEvent> emit)
{
    /// <summary>Stores the text of the document.</summary>
    private string _text = string.Empty;

    /// <summary>Stores the start of the selection.</summary>
    private int _selectionStart;

    /// <summary>Stores the end of the selection.</summary>
    private int _selectionEnd;

    /// <summary>Stores whether the caret is at the start of the selection.</summary>
    private bool _caretAtStart;

    /// <summary>Stores the start of the composition, or -1 when there is none.</summary>
    private int _compositionStart = -1;

    /// <summary>Stores the end of the composition.</summary>
    private int _compositionEnd = -1;

    /// <summary>Stores whether the composition changed since the last notification.</summary>
    private bool _compositionDirty;

    /// <summary>Stores whether the composition ended since the last notification.</summary>
    private bool _compositionEnded;

    /// <summary>Stores the text that was inserted outside a composition since the last notification, which is committed.</summary>
    private string? _pendingCommit;

    /// <summary>Stores the number of code units before the caret to delete before the pending commit.</summary>
    private int _pendingDeleteBefore;

    /// <summary>Stores the number of code units after the caret to delete before the pending commit.</summary>
    private int _pendingDeleteAfter;

    /// <summary>Gets or sets a value indicating whether the control takes no input.</summary>
    internal bool IsReadOnly { get; set; }

    /// <summary>Gets or sets the reader of the clauses of the composition text, or null when the text services give no display attributes.</summary>
    internal Func<int, int, IReadOnlyList<ImePreeditRun>?>? RunsReader { get; set; }

    /// <summary>Gets the lock flags that are held, or zero.</summary>
    internal int Lock { get; private set; }

    /// <summary>Gets a value indicating whether a composition is in progress.</summary>
    internal bool IsComposing => _compositionStart >= 0;

    /// <summary>Gets the length of the document.</summary>
    internal int Length => _text.Length;

    /// <summary>Gets the start of the selection.</summary>
    internal int SelectionStart => _selectionStart;

    /// <summary>Gets the end of the selection.</summary>
    internal int SelectionEnd => _selectionEnd;

    /// <summary>Gets the start of the composition, or -1.</summary>
    internal int CompositionStart => _compositionStart;

    /// <summary>Gets the end of the composition, or -1.</summary>
    internal int CompositionEnd => _compositionEnd;

    /// <summary>Gets the document text.</summary>
    internal string Text => _text;

    /// <summary>Gets the dynamic status flags of the document.</summary>
    internal int DynamicStatus => IsReadOnly ? TsfConstants.StatusReadOnly : 0;

    /// <summary>Replaces the text around the caret with what the control reports. While a composition is in progress the mirror already holds the composition text, so the report is ignored.</summary>
    /// <param name="text">The text around the caret, without a composition.</param>
    /// <param name="cursor">The index of the caret in the text.</param>
    /// <param name="anchor">The index of the other end of the selection.</param>
    /// <returns>True when the mirror changed.</returns>
    internal bool Synchronize(string text, int cursor, int anchor)
    {
        if (IsComposing)
        {
            return false;
        }

        var start = Math.Clamp(Math.Min(cursor, anchor), 0, text.Length);
        var end = Math.Clamp(Math.Max(cursor, anchor), 0, text.Length);
        var changed = !string.Equals(_text, text, StringComparison.Ordinal) || start != _selectionStart || end != _selectionEnd;
        _text = text;
        _selectionStart = start;
        _selectionEnd = end;
        _caretAtStart = cursor < anchor;
        return changed;
    }

    /// <summary>Takes the lock for the duration of a callback of the text services.</summary>
    /// <param name="flags">The lock flags that were granted.</param>
    internal void Acquire(int flags) => Lock = flags;

    /// <summary>Gives the lock back and sends the notifications that the callback caused.</summary>
    internal void Release()
    {
        Lock = 0;
        Flush();
    }

    /// <summary>Reads the selection.</summary>
    /// <param name="start">Receives the start of the selection.</param>
    /// <param name="end">Receives the end of the selection.</param>
    /// <param name="activeEnd">Receives the <c>TS_AE_*</c> end that holds the caret.</param>
    /// <returns>The result code.</returns>
    internal int GetSelection(out int start, out int end, out int activeEnd)
    {
        start = _selectionStart;
        end = _selectionEnd;
        activeEnd = _caretAtStart ? TsfConstants.ActiveEndStart : TsfConstants.ActiveEndEnd;
        return (Lock & TsfConstants.LockRead) == 0 ? TsfConstants.NoLock : 0;
    }

    /// <summary>Moves the selection of the mirror, as the text services ask.</summary>
    /// <param name="start">The start of the selection.</param>
    /// <param name="end">The end of the selection, where -1 means the end of the document.</param>
    /// <param name="activeEnd">The <c>TS_AE_*</c> end that holds the caret.</param>
    /// <returns>The result code.</returns>
    internal int SetSelection(int start, int end, int activeEnd)
    {
        if ((Lock & TsfConstants.LockWrite) == 0)
        {
            return TsfConstants.NoLock;
        }

        var last = end == -1 ? _text.Length : end;
        if (start < 0 || last < start || last > _text.Length)
        {
            return TsfConstants.InvalidPosition;
        }

        _selectionStart = start;
        _selectionEnd = last;
        _caretAtStart = activeEnd == TsfConstants.ActiveEndStart;
        if (IsComposing)
        {
            _compositionDirty = true;
        }

        return 0;
    }

    /// <summary>Reads a range of the text.</summary>
    /// <param name="start">The start of the range.</param>
    /// <param name="end">The end of the range, or -1 for the end of the document.</param>
    /// <param name="buffer">Receives the text.</param>
    /// <param name="copied">Receives the number of code units copied.</param>
    /// <param name="next">Receives the position after the last code unit that was copied.</param>
    /// <returns>The result code.</returns>
    internal int GetText(int start, int end, Span<char> buffer, out int copied, out int next)
    {
        copied = 0;
        next = start;
        if ((Lock & TsfConstants.LockRead) == 0)
        {
            return TsfConstants.NoLock;
        }

        var last = end == -1 ? _text.Length : end;
        if (start < 0 || last < start || last > _text.Length)
        {
            return TsfConstants.InvalidPosition;
        }

        copied = Math.Min(last - start, buffer.Length);
        _text.AsSpan(start, copied).CopyTo(buffer);
        next = start + copied;
        return 0;
    }

    /// <summary>Clips a range of the text to the document and to the characters that can be replaced, as <c>QueryInsert</c> answers.</summary>
    /// <param name="start">The start of the range.</param>
    /// <param name="end">The end of the range.</param>
    /// <param name="length">The length of the text to insert.</param>
    /// <param name="resultStart">Receives the start of the range that the text would replace.</param>
    /// <param name="resultEnd">Receives the end of the range.</param>
    /// <returns>The result code.</returns>
    internal int QueryInsert(int start, int end, int length, out int resultStart, out int resultEnd)
    {
        resultStart = start;
        resultEnd = end;
        if (start < 0 || end < start || length < 0)
        {
            return TsfConstants.InvalidPosition;
        }

        resultStart = Math.Min(start, _text.Length);
        resultEnd = Math.Min(end, _text.Length);
        return 0;
    }

    /// <summary>Replaces a range of the text.</summary>
    /// <param name="start">The start of the range.</param>
    /// <param name="end">The end of the range, or -1 for the end of the document.</param>
    /// <param name="text">The new text.</param>
    /// <param name="newEnd">Receives the end of the new text.</param>
    /// <param name="oldEnd">Receives the end of the replaced range.</param>
    /// <returns>The result code.</returns>
    internal int SetText(int start, int end, ReadOnlySpan<char> text, out int newEnd, out int oldEnd)
    {
        newEnd = start;
        oldEnd = end;
        if ((Lock & TsfConstants.LockWrite) == 0)
        {
            return TsfConstants.NoLock;
        }

        if (IsReadOnly)
        {
            return TsfConstants.ReadOnly;
        }

        var last = end == -1 ? _text.Length : end;
        if (start < 0 || last < start || last > _text.Length)
        {
            return TsfConstants.InvalidPosition;
        }

        oldEnd = last;
        Replace(start, last, text);
        newEnd = start + text.Length;
        return 0;
    }

    /// <summary>Replaces the selection.</summary>
    /// <param name="text">The new text.</param>
    /// <param name="queryOnly">Whether to answer only where the text would go.</param>
    /// <param name="start">Receives the start of the inserted text.</param>
    /// <param name="end">Receives the end of the inserted text.</param>
    /// <param name="oldEnd">Receives the end of the replaced selection.</param>
    /// <returns>The result code.</returns>
    internal int InsertTextAtSelection(ReadOnlySpan<char> text, bool queryOnly, out int start, out int end, out int oldEnd)
    {
        start = _selectionStart;
        oldEnd = _selectionEnd;
        end = queryOnly ? _selectionEnd : _selectionStart + text.Length;
        if ((Lock & TsfConstants.LockWrite) == 0)
        {
            return TsfConstants.NoLock;
        }

        if (IsReadOnly)
        {
            return TsfConstants.ReadOnly;
        }

        if (queryOnly)
        {
            return 0;
        }

        Replace(_selectionStart, _selectionEnd, text);
        return 0;
    }

    /// <summary>Starts a composition over a range.</summary>
    /// <param name="start">The start of the composition.</param>
    /// <param name="end">The end of the composition.</param>
    /// <returns>False when a composition is already in progress or the range is outside the document.</returns>
    internal bool StartComposition(int start, int end)
    {
        if (IsComposing || start < 0 || end < start || end > _text.Length)
        {
            return false;
        }

        _compositionStart = start;
        _compositionEnd = end;
        _compositionEnded = false;
        _compositionDirty = true;
        _pendingCommit = null;
        return true;
    }

    /// <summary>Moves the composition to a new range.</summary>
    /// <param name="start">The start of the composition.</param>
    /// <param name="end">The end of the composition.</param>
    internal void UpdateComposition(int start, int end)
    {
        if (!IsComposing || start < 0 || end < start || end > _text.Length)
        {
            return;
        }

        _compositionStart = start;
        _compositionEnd = end;
        _compositionDirty = true;
    }

    /// <summary>Ends the composition; the notification follows when the lock is given back.</summary>
    internal void EndComposition()
    {
        if (!IsComposing)
        {
            return;
        }

        _compositionEnded = true;
        _compositionDirty = false;
        if (Lock == 0)
        {
            Flush();
        }
    }

    /// <summary>Forgets the composition without a notification, after the control completed it.</summary>
    internal void Reset()
    {
        _compositionStart = -1;
        _compositionEnd = -1;
        _compositionDirty = false;
        _compositionEnded = false;
        _pendingCommit = null;
    }

    /// <summary>Sends the notifications that the changes of the text services caused.</summary>
    internal void Flush()
    {
        if (_compositionEnded)
        {
            EndNotification();
            return;
        }

        if (_pendingCommit is { } committed)
        {
            SendPendingCommit(committed);
        }

        if (_compositionDirty && IsComposing)
        {
            _compositionDirty = false;
            var text = _text.Substring(_compositionStart, _compositionEnd - _compositionStart);
            var caret = _selectionEnd - _compositionStart;
            emit(NativeTextInputEvent.Preedit(text, caret >= 0 && caret <= text.Length ? caret : -1, RunsReader?.Invoke(_compositionStart, _compositionEnd)));
        }
    }

    /// <summary>Moves a position after a range of the text was replaced.</summary>
    /// <param name="position">The position.</param>
    /// <param name="start">The start of the replaced range.</param>
    /// <param name="end">The end of the replaced range.</param>
    /// <param name="length">The length of the new text.</param>
    /// <param name="delta">The change of the length of the document.</param>
    /// <returns>The new position; a position inside the range goes to the end of the new text.</returns>
    private static int Shift(int position, int start, int end, int length, int delta)
    {
        if (position < start)
        {
            return position;
        }

        return position >= end ? position + delta : start + length;
    }

    /// <summary>Sends the end of the composition: the text of its range is the result, or nothing when the range is empty.</summary>
    private void EndNotification()
    {
        var text = _text.Substring(_compositionStart, _compositionEnd - _compositionStart);
        _compositionStart = -1;
        _compositionEnd = -1;
        _compositionEnded = false;
        _pendingCommit = null;
        emit(text.Length == 0 ? NativeTextInputEvent.Preedit(string.Empty) : NativeTextInputEvent.Commit(text));
    }

    /// <summary>Sends text that the text services inserted outside a composition, after the deletions that go with it.</summary>
    /// <param name="committed">The text.</param>
    private void SendPendingCommit(string committed)
    {
        if (_pendingDeleteBefore != 0 || _pendingDeleteAfter != 0)
        {
            emit(NativeTextInputEvent.Delete(_pendingDeleteBefore, _pendingDeleteAfter));
        }

        _pendingCommit = null;
        _pendingDeleteBefore = 0;
        _pendingDeleteAfter = 0;
        if (committed.Length != 0)
        {
            emit(NativeTextInputEvent.Commit(committed));
        }
    }

    /// <summary>Replaces a range of the mirror and keeps the selection, the composition and the pending commit in step.</summary>
    /// <param name="start">The start of the range.</param>
    /// <param name="end">The end of the range.</param>
    /// <param name="text">The new text.</param>
    private void Replace(int start, int end, ReadOnlySpan<char> text)
    {
        var delta = text.Length - (end - start);
        var wasSelection = start == _selectionStart && end == _selectionEnd;
        var caretBefore = _caretAtStart ? _selectionStart : _selectionEnd;
        _text = string.Concat(_text.AsSpan(0, start), text, _text.AsSpan(end));
        _selectionStart = Shift(_selectionStart, start, end, text.Length, delta);
        _selectionEnd = Shift(_selectionEnd, start, end, text.Length, delta);
        if (IsComposing)
        {
            MoveComposition(start, end, delta);
            return;
        }

        RecordCommit(start, end, text, wasSelection, caretBefore);
    }

    /// <summary>Keeps the composition range in step with a replacement: text written inside the composition or at its ends belongs to it.</summary>
    /// <param name="start">The start of the replaced range.</param>
    /// <param name="end">The end of the replaced range.</param>
    /// <param name="delta">The change of the length of the document.</param>
    private void MoveComposition(int start, int end, int delta)
    {
        _compositionDirty = true;
        if (start >= _compositionStart && end <= _compositionEnd)
        {
            _compositionEnd += delta;
            return;
        }

        if (end <= _compositionStart)
        {
            _compositionStart += delta;
            _compositionEnd += delta;
            return;
        }

        if (start >= _compositionEnd)
        {
            return;
        }

        _compositionStart = Math.Min(start, _compositionStart);
        _compositionEnd = Math.Max(end, _compositionEnd) + delta;
    }

    /// <summary>Remembers text that was inserted outside a composition, so that the control gets it as a commit.</summary>
    /// <param name="start">The start of the replaced range.</param>
    /// <param name="end">The end of the replaced range.</param>
    /// <param name="text">The new text.</param>
    /// <param name="wasSelection">Whether the range was the selection.</param>
    /// <param name="caret">The caret before the change.</param>
    private void RecordCommit(int start, int end, ReadOnlySpan<char> text, bool wasSelection, int caret)
    {
        var selectionIsCaret = _selectionStart == _selectionEnd;
        if (!wasSelection && !(selectionIsCaret && (end == caret || start == caret)))
        {
            // The range lies away from the caret, where the control has no notification for it; the mirror is corrected by the next report of the control.
            return;
        }

        _pendingDeleteBefore = wasSelection ? 0 : Math.Max(0, caret - start);
        _pendingDeleteAfter = wasSelection ? 0 : Math.Max(0, end - caret);
        _pendingCommit = (_pendingCommit ?? string.Empty) + text.ToString();
    }
}

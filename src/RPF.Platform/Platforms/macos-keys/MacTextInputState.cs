// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Platform.MacOS;

/// <summary>Holds the state that the <c>NSTextInputClient</c> methods of a window read and write, and turns their calls into input method notifications of the host, without calling AppKit.</summary>
internal sealed class MacTextInputState
{
    /// <summary>The value of <c>NSNotFound</c>, which is <c>NSIntegerMax</c>.</summary>
    internal const long NotFound = long.MaxValue;

    /// <summary>The bits of an <c>NSUnderlineStyle</c> value that hold the thickness.</summary>
    private const int UnderlineThicknessMask = 0x0F;

    /// <summary>The <c>NSUnderlineStyleThick</c> thickness.</summary>
    private const int UnderlineThick = 2;

    /// <summary>Stores the notifications that were decoded and not yet dequeued.</summary>
    private readonly Queue<NativeTextInputEvent> _events = new();

    /// <summary>Stores the marked text, which is empty when there is none.</summary>
    private string _marked = string.Empty;

    /// <summary>Stores the offset of the selection inside the marked text.</summary>
    private int _markedSelectionStart;

    /// <summary>Stores the length of the selection inside the marked text.</summary>
    private int _markedSelectionLength;

    /// <summary>Stores the text around the caret that the text control reported, without the marked text.</summary>
    private string _surrounding = string.Empty;

    /// <summary>Stores the caret index in the surrounding text.</summary>
    private int _cursor;

    /// <summary>Stores the other end of the selection in the surrounding text.</summary>
    private int _anchor;

    /// <summary>Gets whether the input method is enabled for the focused control.</summary>
    internal bool IsEnabled { get; private set; }

    /// <summary>Gets the kind of text the focused control takes.</summary>
    internal TextInputPurpose Purpose { get; private set; }

    /// <summary>Gets whether marked text is shown.</summary>
    internal bool HasMarkedText => _marked.Length > 0;

    /// <summary>Gets how many calls of the text input client changed the state or queued a notification, which tells whether the input method took a key event.</summary>
    internal int Activity { get; private set; }

    /// <summary>Gets how many commands of the text input client were requested, such as moving the caret.</summary>
    internal int Commands { get; private set; }

    /// <summary>Gets the left edge of the caret rectangle in client pixels.</summary>
    internal int CaretX { get; private set; }

    /// <summary>Gets the top edge of the caret rectangle in client pixels.</summary>
    internal int CaretY { get; private set; }

    /// <summary>Gets the width of the caret rectangle in pixels.</summary>
    internal int CaretWidth { get; private set; }

    /// <summary>Gets the height of the caret rectangle in pixels.</summary>
    internal int CaretHeight { get; private set; }

    /// <summary>Gets the range of the marked text in the surrounding text, or <see cref="NotFound"/> for its location when there is none.</summary>
    internal (long Location, long Length) MarkedRange => HasMarkedText ? (_cursor, _marked.Length) : (NotFound, 0);

    /// <summary>Gets the selected range in the surrounding text, or inside the marked text while marked text is shown.</summary>
    internal (long Location, long Length) SelectedRange =>
        HasMarkedText ? (_cursor + _markedSelectionStart, _markedSelectionLength) : (Math.Min(_cursor, _anchor), Math.Abs(_cursor - _anchor));

    /// <summary>Maps the underline of a clause of marked text to the style of the host: the thick underline marks the clause that is being converted.</summary>
    /// <param name="underlineStyle">The <c>NSUnderlineStyle</c> value of the clause, or zero when it has none.</param>
    /// <returns>The style of the clause.</returns>
    internal static ImePreeditStyle StyleOf(int underlineStyle) =>
        (underlineStyle & UnderlineThicknessMask) == UnderlineThick ? ImePreeditStyle.TargetConverted : ImePreeditStyle.Input;

    /// <summary>Takes the oldest queued notification.</summary>
    /// <param name="input">The notification.</param>
    /// <returns>True when a notification was waiting.</returns>
    internal bool TryDequeue(out NativeTextInputEvent input) => _events.TryDequeue(out input);

    /// <summary>Queues the open status after another input source was selected: an ASCII capable source is closed, any other is open.</summary>
    /// <param name="asciiCapable">Whether the selected input source can type ASCII (<c>kTISPropertyInputSourceIsASCIICapable</c>).</param>
    internal void QueueInputSourceSelected(bool asciiCapable) =>
        _events.Enqueue(NativeTextInputEvent.ModeChanged(asciiCapable ? 0 : 1, NativeTextInputMode.Unchanged, NativeTextInputMode.Unchanged));

    /// <summary>Enables or disables the input method, which ends marked text.</summary>
    /// <param name="enabled">Whether the focused control accepts composition.</param>
    /// <param name="purpose">The kind of text the control takes.</param>
    internal void SetEnabled(bool enabled, TextInputPurpose purpose)
    {
        IsEnabled = enabled && purpose != TextInputPurpose.Password;
        Purpose = purpose;
        _marked = IsEnabled ? _marked : string.Empty;
        _markedSelectionStart = IsEnabled ? _markedSelectionStart : 0;
        _markedSelectionLength = IsEnabled ? _markedSelectionLength : 0;
    }

    /// <summary>Stores the caret rectangle that the first rectangle of a character range answers with.</summary>
    /// <param name="x">The left edge in client pixels.</param>
    /// <param name="y">The top edge in client pixels.</param>
    /// <param name="width">The width in pixels.</param>
    /// <param name="height">The height in pixels.</param>
    internal void SetCaretRectangle(int x, int y, int width, int height)
    {
        CaretX = x;
        CaretY = y;
        CaretWidth = width;
        CaretHeight = height;
    }

    /// <summary>Stores the text around the caret.</summary>
    /// <param name="text">The text without the marked text.</param>
    /// <param name="cursor">The caret index in the text.</param>
    /// <param name="anchor">The other end of the selection in the text.</param>
    internal void SetSurroundingText(string text, int cursor, int anchor)
    {
        _surrounding = text;
        _cursor = Math.Clamp(cursor, 0, text.Length);
        _anchor = Math.Clamp(anchor, 0, text.Length);
    }

    /// <summary>Forgets the marked text without a notification, after the host completed or cancelled the composition itself.</summary>
    internal void Discard()
    {
        _marked = string.Empty;
        _markedSelectionStart = 0;
        _markedSelectionLength = 0;
    }

    /// <summary>Handles <c>setMarkedText:selectedRange:replacementRange:</c>.</summary>
    /// <param name="text">The marked text.</param>
    /// <param name="selectedStart">The offset of the selection in the marked text.</param>
    /// <param name="selectedLength">The length of the selection in the marked text.</param>
    /// <param name="replacementStart">The start of the text to replace, or <see cref="NotFound"/>.</param>
    /// <param name="replacementLength">The length of the text to replace.</param>
    /// <param name="runs">The clauses of the marked text, or null.</param>
    internal void SetMarkedText(string text, long selectedStart, long selectedLength, long replacementStart, long replacementLength, IReadOnlyList<ImePreeditRun>? runs)
    {
        Activity++;
        if (text.Length == 0)
        {
            EndMarkedText();
            return;
        }

        QueueReplacement(replacementStart, replacementLength);
        _marked = text;
        _markedSelectionStart = (int)Math.Clamp(selectedStart, 0, text.Length);
        _markedSelectionLength = (int)Math.Clamp(selectedLength, 0, text.Length - _markedSelectionStart);
        _events.Enqueue(NativeTextInputEvent.Preedit(text, _markedSelectionStart, runs));
    }

    /// <summary>Handles <c>insertText:replacementRange:</c>.</summary>
    /// <param name="text">The text to insert, which replaces the marked text.</param>
    /// <param name="replacementStart">The start of the text to replace, or <see cref="NotFound"/>.</param>
    /// <param name="replacementLength">The length of the text to replace.</param>
    internal void InsertText(string text, long replacementStart, long replacementLength)
    {
        Activity++;
        if (text.Length == 0)
        {
            EndMarkedText();
            return;
        }

        QueueReplacement(replacementStart, replacementLength);
        Discard();
        _events.Enqueue(NativeTextInputEvent.Commit(text));
    }

    /// <summary>Handles <c>unmarkText</c>, which accepts the marked text as final text.</summary>
    internal void UnmarkText()
    {
        Activity++;
        if (!HasMarkedText)
        {
            return;
        }

        var text = _marked;
        Discard();
        _events.Enqueue(NativeTextInputEvent.Commit(text));
    }

    /// <summary>Answers <c>characterIndexForPoint:</c>: the marked text is the only text that the window can place.</summary>
    /// <returns>The start of the marked text, or <see cref="NotFound"/> when there is none.</returns>
    internal long CharacterIndexAt() => HasMarkedText ? _cursor : NotFound;

    /// <summary>Handles <c>doCommandBySelector:</c>, which the input method sends for keys that are no text, such as the arrows.</summary>
    internal void NoteCommand() => Commands++;

    /// <summary>Handles <c>attributedSubstringForProposedRange:actualRange:</c>.</summary>
    /// <param name="start">The start of the range in the surrounding text.</param>
    /// <param name="length">The length of the range.</param>
    /// <param name="actualStart">The start of the range that the text covers.</param>
    /// <param name="actualLength">The length of the range that the text covers.</param>
    /// <returns>The text of the range, clipped to the surrounding text, or null when the range is outside it.</returns>
    internal string? Substring(long start, long length, out long actualStart, out long actualLength)
    {
        actualStart = NotFound;
        actualLength = 0;
        if (start < 0 || start > _surrounding.Length || length < 0)
        {
            return null;
        }

        var first = (int)start;
        var count = (int)Math.Min(length, _surrounding.Length - first);
        actualStart = first;
        actualLength = count;
        return _surrounding.Substring(first, count);
    }

    /// <summary>Decides what the input method did with a key event.</summary>
    /// <param name="activityBefore"><see cref="Activity"/> before the event was given to the input method.</param>
    /// <param name="commandsBefore"><see cref="Commands"/> before the event was given to the input method.</param>
    /// <param name="hadMarkedText">Whether marked text was shown before the event.</param>
    /// <returns>The outcome.</returns>
    internal MacKeyOutcome Classify(int activityBefore, int commandsBefore, bool hadMarkedText)
    {
        if (Activity != activityBefore)
        {
            return hadMarkedText || HasMarkedText ? MacKeyOutcome.Composing : MacKeyOutcome.Inserted;
        }

        return Commands != commandsBefore ? MacKeyOutcome.Command : MacKeyOutcome.NotHandled;
    }

    /// <summary>Ends marked text without a result, as <c>setMarkedText:</c> and <c>insertText:</c> with an empty string do.</summary>
    private void EndMarkedText()
    {
        if (!HasMarkedText)
        {
            return;
        }

        Discard();
        _events.Enqueue(NativeTextInputEvent.Preedit(string.Empty));
    }

    /// <summary>Queues the deletion of the text that a replacement range covers around the caret, which the host expresses as text to delete before and after the caret.</summary>
    /// <param name="start">The start of the range in the surrounding text, or <see cref="NotFound"/>.</param>
    /// <param name="length">The length of the range.</param>
    private void QueueReplacement(long start, long length)
    {
        if (HasMarkedText || start == NotFound || length <= 0)
        {
            return;
        }

        var end = start + length;
        if (start > _cursor || end < _cursor || start < 0 || end > _surrounding.Length)
        {
            return;
        }

        _events.Enqueue(NativeTextInputEvent.Delete((int)(_cursor - start), (int)(end - _cursor)));
    }
}

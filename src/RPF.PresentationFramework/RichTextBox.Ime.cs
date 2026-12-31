// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/ImmComposition.cs.
using System.Windows.Input;
using RPF.Presentation;

namespace System.Windows.Controls;

/// <summary>Shows the composition of a native input method inside the document and tells the input method where the caret is.</summary>
public partial class RichTextBox : IImeCompositionEditor, IImeSurroundingTextEditor
{
    /// <summary>The number of UTF-16 code units of surrounding text that are reported on each side of the caret.</summary>
    private const int SurroundingTextRadius = 1000;

    /// <summary>The width of the caret rectangle that is reported to the input method.</summary>
    private const double ImeCaretWidth = 1;

    /// <summary>Stores the offset of the composition text in <see cref="Text"/>, or -1 when no composition is shown.</summary>
    private int _imeStart = -1;

    /// <summary>Stores the length of the composition text.</summary>
    private int _imeLength;

    /// <summary>Stores the number of undo states before the first edit of the composition, or -1 when no edit was made.</summary>
    private int _imeUndoDepth = -1;

    /// <summary>Stores whether the editor is changing the document for the composition, which is not a change by someone else.</summary>
    private bool _imeEditing;

    /// <summary>Stores whether the composition start event is being delivered before its text is applied.</summary>
    private bool _imeStartPending;

    /// <summary>Stores the clause styles of the composition text.</summary>
    private IReadOnlyList<ImePreeditRun>? _imeRuns;

    /// <summary>Stores the text before the events of a composition step, to see whether a handler changed it.</summary>
    private string? _imeSnapshotText;

    /// <summary>Stores the selection anchor before the events of a composition step.</summary>
    private int _imeSnapshotAnchor;

    /// <summary>Stores the caret before the events of a composition step.</summary>
    private int _imeSnapshotCaret;

    /// <summary>Stores the caret rectangle that was reported to the input method last.</summary>
    private Rect _imeReportedCaret;

    /// <summary>Stores the host that was told to enable the input method, so it can be told to disable it.</summary>
    private ITextInputWindowHost? _imeHost;

    /// <summary>Stores the generation of the last input-state report to the host.</summary>
    private long _imeGeneration;

    /// <summary>Gets whether a composition is shown in the document.</summary>
    internal bool IsImeComposing => _imeStart >= 0;

    /// <inheritdoc/>
    bool IImeCompositionEditor.CanCompose => IsEnabled && !IsReadOnly && IsImeAllowed();

    /// <inheritdoc/>
    void IImeCompositionEditor.PrepareComposition(Documents.FrameworkTextComposition composition, ImeCompositionStep step)
    {
        if (step == ImeCompositionStep.Start)
        {
            _imeStartPending = true;
        }

        if (step != ImeCompositionStep.Complete)
        {
            _imeSnapshotText = Text;
            _imeSnapshotAnchor = _anchor;
            _imeSnapshotCaret = _caret;
        }

        if (step == ImeCompositionStep.Start || (step == ImeCompositionStep.Update && !IsImeComposing))
        {
            composition.SetCompositionPositions(Selection.Start, Selection.End, composition.CompositionText);
            return;
        }

        if (!IsImeComposing)
        {
            return;
        }

        var start = Pointer(_imeStart);
        var end = Pointer(_imeStart + _imeLength);
        if (step == ImeCompositionStep.Update)
        {
            composition.SetCompositionPositions(start, end, composition.CompositionText);
            return;
        }

        composition.SetResultPositions(start, end, composition.Text);
    }

    /// <inheritdoc/>
    bool IImeCompositionEditor.ApplyComposition(Documents.FrameworkTextComposition composition, ImeCompositionStep step)
    {
        _imeStartPending = false;

        if (step == ImeCompositionStep.Complete)
        {
            return false;
        }

        if (!string.Equals(_imeSnapshotText, Text, StringComparison.Ordinal) || _imeSnapshotAnchor != _anchor || _imeSnapshotCaret != _caret)
        {
            return true;
        }

        var updating = step == ImeCompositionStep.Update && IsImeComposing;
        var start = updating ? _imeStart : SelectedStart;
        var length = updating ? _imeLength : SelectedLength;
        var preedit = composition.CompositionText;
        var caret = composition.PreeditCaret >= 0 ? start + Math.Min(composition.PreeditCaret, preedit.Length) : start + preedit.Length;
        _imeStart = start;
        _imeLength = preedit.Length;
        _imeRuns = composition.PreeditRuns;
        ApplyImeEdit(start, length, preedit, caret);
        return false;
    }

    /// <inheritdoc/>
    void IImeCompositionEditor.EndComposition() => ClearImeState();

    /// <inheritdoc/>
    bool IImeSurroundingTextEditor.DeleteSurroundingText(int before, int after)
    {
        if (IsReadOnly || IsImeComposing || (before == 0 && after == 0))
        {
            return false;
        }

        var text = Text;
        var selectionStart = SelectedStart;
        var selectionEnd = selectionStart + SelectedLength;
        var start = Boundary(Math.Max(0, selectionStart - before), false);
        var end = Boundary(Math.Min(text.Length, selectionEnd + after), true);
        var depth = _undo.Count;
        _imeEditing = true;
        try
        {
            RemoveImeRange(selectionEnd, end - selectionEnd);
            RemoveImeRange(start, selectionStart - start);
            _anchor = start;
            _caret = start + (selectionEnd - selectionStart);
            UpdateSelection();
        }
        finally
        {
            _imeEditing = false;
        }

        TrimImeUndo(depth);
        ReportImeCaret(true);
        return true;
    }

    /// <summary>Tells the input method about the focused rich text box.</summary>
    /// <param name="e">The focus change.</param>
    protected override void OnGotKeyboardFocus(KeyboardFocusChangedEventArgs e)
    {
        base.OnGotKeyboardFocus(e);
        if (!IsKeyboardFocused)
        {
            return;
        }

        LayoutUpdated += OnImeLayoutUpdated;
        InputMethod.Current.StateChanged += OnInputMethodStateChanged;
        ReportImeState();
    }

    /// <summary>Completes the composition and tells the input method that the rich text box lost focus.</summary>
    /// <param name="e">The focus change.</param>
    protected override void OnLostKeyboardFocus(KeyboardFocusChangedEventArgs e)
    {
        CancelColumnResize();
        var host = _imeHost;
        var generation = _imeGeneration;
        _imeHost = null;
        LayoutUpdated -= OnImeLayoutUpdated;
        InputMethod.Current.StateChanged -= OnInputMethodStateChanged;
        Exception? failure = null;
        try
        {
            CompleteImeComposition();
        }
        catch (Exception exception)
        {
            failure = exception;
        }

        failure = ImeFocusOwnership.ReleaseAndCapture(host, generation, failure);

        try
        {
            base.OnLostKeyboardFocus(e);
        }
        catch (Exception exception)
        {
            failure = ImeFocusOwnership.CombineFailure(failure, exception);
        }

        if (failure is not null)
        {
            System.Runtime.ExceptionServices.ExceptionDispatchInfo.Throw(failure);
        }
    }

    /// <summary>Tells the input method where the caret is after the selection changed.</summary>
    /// <param name="e">The selection change.</param>
    protected override void OnSelectionChanged(RoutedEventArgs e)
    {
        base.OnSelectionChanged(e);
        ReportImeCaret(true);
    }

    /// <summary>Completes the composition in progress, which keeps its text, and tells the input method to forget it.</summary>
    private void CompleteImeComposition() => (IsImeComposing || _imeStartPending ? TextInputWindowHosts.Find(this) : null)?.ResetTextInput();

    /// <summary>Forgets the composition after the document changed under it, and tells the input method to forget it.</summary>
    private void AbandonImeComposition()
    {
        if (!IsImeComposing)
        {
            return;
        }

        ClearImeState();
        TextInputWindowHosts.Find(this)?.ResetTextInput();
    }

    /// <summary>Forgets where the composition is and that its undo state was recorded.</summary>
    private void ClearImeState()
    {
        _imeStartPending = false;
        ClearImeRange();
        _imeUndoDepth = -1;
    }

    /// <summary>Forgets where the composition is.</summary>
    private void ClearImeRange()
    {
        _imeStart = -1;
        _imeLength = 0;
        _imeRuns = null;
        InvalidateContent();
    }

    /// <summary>Reports a property change that affects the input method.</summary>
    /// <param name="property">The property that changed.</param>
    private void OnImePropertyChanged(DependencyProperty property)
    {
        if (property != IsReadOnlyProperty && property != InputMethod.IsInputMethodEnabledProperty && property != InputMethod.IsInputMethodSuspendedProperty
            && property != InputMethod.PreferredImeStateProperty && property != InputMethod.InputScopeProperty && property != IsEnabledProperty
            && property != InputMethod.PreferredImeConversionModeProperty && property != InputMethod.PreferredImeSentenceModeProperty)
        {
            return;
        }

        ReportImeState();
    }

    /// <summary>Returns whether the attached input method properties allow the input method.</summary>
    /// <returns>True when the input method is enabled, not suspended and not preferred off.</returns>
    private bool IsImeAllowed() => InputMethod.GetIsInputMethodEnabled(this) && !InputMethod.GetIsInputMethodSuspended(this)
        && InputMethod.GetPreferredImeState(this) != InputMethodState.Off;

    /// <summary>Returns the kind of text that the input scope asks for.</summary>
    /// <returns>The purpose that matches the first name of the input scope.</returns>
    private TextInputPurpose ImePurpose() => ImeContentType.Purpose(this);

    /// <summary>Tells the input method the state and the hints that the application asked for when the state of the input method changed.</summary>
    /// <param name="sender">The input method.</param>
    /// <param name="e">The change.</param>
    private void OnInputMethodStateChanged(object sender, InputMethodStateChangedEventArgs e)
    {
        // A state that the user set in the native input method is already there; sending it back would override it with the preference of the control.
        if (!InputMethod.IsReportingNativeState)
        {
            ReportImeMode();
        }
    }

    /// <summary>Tells the input method of the window the state, conversion mode, sentence mode and hints that this control asks for.</summary>
    private void ReportImeMode()
    {
        if (!IsKeyboardFocused || TextInputWindowHosts.Find(this) is not { } host)
        {
            return;
        }

        host.SetTextInputMode(ImeContentType.Mode(this, AcceptsReturn, SpellCheck.GetIsEnabled(this)));
    }

    /// <summary>Tells the input method of the window whether this rich text box takes composition, and where the caret and the text are.</summary>
    private void ReportImeState()
    {
        if (!IsKeyboardFocused || TextInputWindowHosts.Find(this) is not { } host)
        {
            return;
        }

        _imeHost = host;
        _imeGeneration = ImeFocusOwnership.Acquire(host);
        host.SetTextInputEnabled(((IImeCompositionEditor)this).CanCompose, ImePurpose());
        host.SetTextInputMode(ImeContentType.Mode(this, AcceptsReturn, SpellCheck.GetIsEnabled(this)));
        ReportImeSurroundingText(host);
        ReportImeCaret(false);
    }

    /// <summary>Tells the input method about the text around the caret, without the composition text.</summary>
    /// <param name="host">The host of the window, or null when the window has none.</param>
    private void ReportImeSurroundingText(ITextInputWindowHost? host)
    {
        if (host is null)
        {
            return;
        }

        var text = Text;
        var cursor = Math.Min(_caret, text.Length);
        var anchor = Math.Min(_anchor, text.Length);
        if (IsImeComposing)
        {
            text = string.Concat(text.AsSpan(0, _imeStart), text.AsSpan(_imeStart + _imeLength));
            cursor = _imeStart;
            anchor = _imeStart;
        }

        var low = Math.Max(0, Math.Min(cursor, anchor) - SurroundingTextRadius);
        var high = Math.Min(text.Length, Math.Max(cursor, anchor) + SurroundingTextRadius);
        low = low > 0 && char.IsLowSurrogate(text[low]) ? low - 1 : low;
        high = high < text.Length && char.IsLowSurrogate(text[high]) ? high + 1 : high;
        host.SetTextInputSurroundingText(text[low..high], cursor - low, anchor - low);
    }

    /// <summary>Tells the input method where the caret is in the client area of the window.</summary>
    /// <param name="includeSurroundingText">Whether to report the text around the caret too, which a selection change makes stale.</param>
    private void ReportImeCaret(bool includeSurroundingText)
    {
        if (_imeEditing || !IsKeyboardFocused || TextInputWindowHosts.Find(this, out var root) is not { } host || root is null)
        {
            return;
        }

        if (includeSurroundingText && !IsImeComposing)
        {
            ReportImeSurroundingText(host);
        }

        var caret = GetCharacterRect(Math.Min(_caret, Text.Length));
        var rectangle = TextInputWindowHosts.ToRoot(this, root, new(caret.X, caret.Y, ImeCaretWidth, caret.Height));
        if (rectangle == _imeReportedCaret)
        {
            return;
        }

        _imeReportedCaret = rectangle;
        host.SetTextInputCursorRectangle(rectangle);
    }

    /// <summary>Reports the caret after layout, which is when scrolling and resizing move it.</summary>
    /// <param name="sender">The rich text box.</param>
    /// <param name="e">The event data.</param>
    private void OnImeLayoutUpdated(object? sender, EventArgs e) => ReportImeCaret(false);

    /// <summary>Replaces a range of the document for the input method and moves the caret, as one edit of the undo unit of the composition.</summary>
    /// <param name="start">The offset of the range.</param>
    /// <param name="length">The length of the range.</param>
    /// <param name="replacement">The new text of the range.</param>
    /// <param name="caret">The caret after the edit.</param>
    private void ApplyImeEdit(int start, int length, string replacement, int caret)
    {
        VerifyAccess();
        var depth = _imeUndoDepth >= 0 ? _imeUndoDepth : _undo.Count;
        _imeUndoDepth = depth;
        _imeEditing = true;
        try
        {
            _anchor = start;
            _caret = start + length;
            UpdateSelection();
            ReplaceSelection(replacement);
            MoveCaret(caret, false);
        }
        finally
        {
            _imeEditing = false;
        }

        TrimImeUndo(depth);
        ReportImeCaret(false);
    }

    /// <summary>Deletes a range of the document for the input method.</summary>
    /// <param name="start">The offset of the range.</param>
    /// <param name="length">The length of the range.</param>
    private void RemoveImeRange(int start, int length)
    {
        if (length <= 0)
        {
            return;
        }

        _anchor = start;
        _caret = start + length;
        UpdateSelection();
        ReplaceSelection(string.Empty);
    }

    /// <summary>Merges the undo states that the edits of one composition pushed into the first of them, the state from before the composition.</summary>
    /// <param name="depth">The number of undo states before the first edit.</param>
    private void TrimImeUndo(int depth)
    {
        while (_undo.Count > depth + 1)
        {
            _ = _undo.Pop();
        }
    }

    /// <summary>Replaces the composition text with the committed text of a completed composition.</summary>
    /// <param name="composition">The completed composition.</param>
    private void CompleteIme(Documents.FrameworkTextComposition composition)
    {
        if (!IsImeComposing)
        {
            return;
        }

        var start = _imeStart;
        var length = _imeLength;
        var result = IsReadOnly ? Text.Substring(start, length) : FilterInput(composition.Text);
        ClearImeRange();
        ApplyImeEdit(start, length, result, start + result.Length);
        _imeUndoDepth = -1;
        if (IsKeyboardFocused && _imeHost is { } host)
        {
            ReportImeSurroundingText(host);
        }
    }

    /// <summary>Draws the underline of the composition text under the clusters that it covers, one line for each clause on each line of text.</summary>
    /// <param name="drawingContext">The drawing context.</param>
    /// <param name="glyphs">The clusters of the document.</param>
    private void DrawImeUnderlines(DrawingContext drawingContext, List<RichGlyph> glyphs)
    {
        if (!IsImeComposing)
        {
            return;
        }

        if (_imeRuns is not { Count: > 0 } runs)
        {
            DrawImeRun(drawingContext, glyphs, new(0, _imeLength, ImePreeditStyle.Input));
            return;
        }

        for (var i = 0; i < runs.Count; i++)
        {
            DrawImeRun(drawingContext, glyphs, runs[i]);
        }
    }

    /// <summary>Draws the underline of one clause under the clusters that it covers.</summary>
    /// <param name="drawingContext">The drawing context.</param>
    /// <param name="glyphs">The clusters of the document.</param>
    /// <param name="run">The clause.</param>
    private void DrawImeRun(DrawingContext drawingContext, List<RichGlyph> glyphs, in ImePreeditRun run)
    {
        var runStart = _imeStart + run.Start;
        var runEnd = runStart + run.Length;
        var open = false;
        var segment = Rect.Empty;
        var brush = Foreground;
        foreach (var glyph in glyphs)
        {
            if (glyph.Start >= runEnd || glyph.Start + glyph.Length <= runStart)
            {
                continue;
            }

            var rectangle = GlyphRect(glyph);
            if (open && Math.Abs(rectangle.Y - segment.Y) <= 1 && Math.Abs(rectangle.Height - segment.Height) <= 1)
            {
                segment.Union(rectangle);
                continue;
            }

            if (open)
            {
                ImeCompositionUnderline.Draw(drawingContext, brush, run, segment.Left, segment.Right, segment.Bottom, segment.Height);
            }

            brush = glyph.Element.Foreground ?? Foreground;
            segment = rectangle;
            open = true;
        }

        if (!open)
        {
            return;
        }

        ImeCompositionUnderline.Draw(drawingContext, brush, run, segment.Left, segment.Right, segment.Bottom, segment.Height);
    }
}

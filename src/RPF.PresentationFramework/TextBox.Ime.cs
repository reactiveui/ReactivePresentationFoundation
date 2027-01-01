// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/ImmComposition.cs.
#nullable disable annotations
using System.Windows.Documents;
using System.Windows.Input;
using RPF.Presentation;

namespace System.Windows.Controls;

/// <summary>Shows the composition of a native input method inside the text and tells the input method where the caret is.</summary>
public partial class TextBox : IImeCompositionEditor, IImeSurroundingTextEditor
{
    /// <summary>The number of UTF-16 code units of surrounding text that are reported on each side of the caret.</summary>
    private const int SurroundingTextRadius = 1000;

    /// <summary>Stores the offset of the composition text in <see cref="Text"/>, or -1 when no composition is shown.</summary>
    private int _imeStart = -1;

    /// <summary>Stores the length of the composition text.</summary>
    private int _imeLength;

    /// <summary>Stores whether the undo state before the composition was recorded.</summary>
    private bool _imeUndoRecorded;

    /// <summary>Stores whether the composition start event is being delivered before its text is applied.</summary>
    private bool _imeStartPending;

    /// <summary>Stores the clause styles of the composition text.</summary>
    private IReadOnlyList<ImePreeditRun> _imeRuns;

    /// <summary>Stores the text before the events of a composition step, to see whether a handler changed it.</summary>
    private string _imeSnapshotText;

    /// <summary>Stores the selection anchor before the events of a composition step.</summary>
    private int _imeSnapshotAnchor;

    /// <summary>Stores the caret before the events of a composition step.</summary>
    private int _imeSnapshotCaret;

    /// <summary>Stores the caret rectangle that was reported to the input method last.</summary>
    private Rect _imeReportedCaret;

    /// <summary>Stores the host that was told to enable the input method, so it can be told to disable it.</summary>
    private ITextInputWindowHost _imeHost;

    /// <summary>Stores the generation of the last input-state report to the host.</summary>
    private long _imeGeneration;

    /// <summary>Gets whether a composition is shown in the text.</summary>
    internal bool IsImeComposing => _imeStart >= 0;

    /// <inheritdoc/>
    bool IImeCompositionEditor.CanCompose => IsEnabled && !IsReadOnly && IsImeAllowed();

    /// <inheritdoc/>
    void IImeCompositionEditor.PrepareComposition(FrameworkTextComposition composition, ImeCompositionStep step)
    {
        if (step == ImeCompositionStep.Start)
        {
            _imeStartPending = true;
        }

        if (step != ImeCompositionStep.Complete)
        {
            _imeSnapshotText = EditingText;
            _imeSnapshotAnchor = _anchor;
            _imeSnapshotCaret = _caret;
        }

        if (step == ImeCompositionStep.Start || (step == ImeCompositionStep.Update && !IsImeComposing))
        {
            composition.SetCompositionOffsets(SelectionStart, SelectionLength, composition.CompositionText);
            return;
        }

        if (!IsImeComposing)
        {
            return;
        }

        if (step == ImeCompositionStep.Update)
        {
            composition.SetCompositionOffsets(_imeStart, _imeLength, composition.CompositionText);
            return;
        }

        composition.SetResultOffsets(_imeStart, _imeLength, composition.Text);
    }

    /// <inheritdoc/>
    bool IImeCompositionEditor.ApplyComposition(FrameworkTextComposition composition, ImeCompositionStep step)
    {
        _imeStartPending = false;

        if (step == ImeCompositionStep.Complete)
        {
            return false;
        }

        if (!string.Equals(_imeSnapshotText, EditingText, StringComparison.Ordinal) || _imeSnapshotAnchor != _anchor || _imeSnapshotCaret != _caret)
        {
            return true;
        }

        var updating = step == ImeCompositionStep.Update && IsImeComposing;
        var start = updating ? _imeStart : SelectionStart;
        var length = updating ? _imeLength : SelectionLength;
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

        var start = Boundary(Math.Max(0, SelectionStart - before), false);
        var end = Boundary(Math.Min(EditingText.Length, SelectionStart + SelectionLength + after), true);
        var selection = SelectionLength;
        var updated = string.Concat(EditingText.AsSpan(0, start), EditingText.AsSpan(SelectionStart, selection), EditingText.AsSpan(end));
        RecordUndo(false);
        _isApplyingEdit = true;
        try
        {
            SetEditingText(updated, start, end - start, selection);
        }
        finally
        {
            _isApplyingEdit = false;
        }

        _typingCaret = -1;
        _anchor = start;
        MoveCaret(start + selection, true);
        return true;
    }

    /// <summary>Tells the input method about the focused text box.</summary>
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

    /// <summary>Completes the composition and tells the input method that the text box lost focus.</summary>
    /// <param name="e">The focus change.</param>
    protected override void OnLostKeyboardFocus(KeyboardFocusChangedEventArgs e)
    {
        var host = _imeHost;
        var generation = _imeGeneration;
        _imeHost = null;
        LayoutUpdated -= OnImeLayoutUpdated;
        InputMethod.Current.StateChanged -= OnInputMethodStateChanged;
        Exception failure = null;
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

    /// <summary>Forgets the composition after the text changed under it, and tells the input method to forget it.</summary>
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
        _imeUndoRecorded = false;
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

    /// <summary>Tells the input method of the window whether this text box takes composition, and where the caret and the text are.</summary>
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
    /// <param name="host">The host of the window.</param>
    private void ReportImeSurroundingText(ITextInputWindowHost host)
    {
        var text = EditingText;
        var cursor = _caret;
        var anchor = _anchor;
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
        if (!IsKeyboardFocused || TextInputWindowHosts.Find(this, out var root) is not { } host || root is null)
        {
            return;
        }

        if (includeSurroundingText && !IsImeComposing)
        {
            ReportImeSurroundingText(host);
        }

        var caret = GetRectFromCharacterIndex(Math.Min(_caret, EditingText.Length));
        var rectangle = TextInputWindowHosts.ToRoot(this, root, new(caret.X, caret.Y, Math.Max(caret.Width, CaretWidth), caret.Height));
        if (rectangle == _imeReportedCaret)
        {
            return;
        }

        _imeReportedCaret = rectangle;
        host.SetTextInputCursorRectangle(rectangle);
    }

    /// <summary>Reports the caret after layout, which is when scrolling and resizing move it.</summary>
    /// <param name="sender">The text box.</param>
    /// <param name="e">The event data.</param>
    private void OnImeLayoutUpdated(object sender, EventArgs e) => ReportImeCaret(false);

    /// <summary>Replaces a range of the text for the input method and moves the caret, as one edit of the undo unit of the composition.</summary>
    /// <param name="start">The offset of the range.</param>
    /// <param name="length">The length of the range.</param>
    /// <param name="replacement">The new text of the range.</param>
    /// <param name="caret">The caret after the edit.</param>
    private void ApplyImeEdit(int start, int length, string replacement, int caret)
    {
        var updated = string.Concat(EditingText.AsSpan(0, start), replacement, EditingText.AsSpan(start + length));
        if (!string.Equals(updated, EditingText, StringComparison.Ordinal))
        {
            if (!_imeUndoRecorded)
            {
                RecordUndo(false);
                _imeUndoRecorded = true;
            }

            _isApplyingEdit = true;
            try
            {
                SetEditingText(updated, start, length, replacement.Length);
            }
            finally
            {
                _isApplyingEdit = false;
            }
        }

        _typingCaret = -1;
        MoveCaret(caret, false);
        ReportImeCaret(false);
    }

    /// <summary>Replaces the composition text with the committed text of a completed composition.</summary>
    /// <param name="composition">The completed composition.</param>
    private void CompleteIme(FrameworkTextComposition composition)
    {
        if (!IsImeComposing)
        {
            return;
        }

        var start = _imeStart;
        var length = _imeLength;
        var result = IsReadOnly ? EditingText.Substring(start, length) : FilterImeResult(composition.Text, length);
        ClearImeRange();
        ApplyImeEdit(start, length, result, start + result.Length);
        _imeUndoRecorded = false;
        _typingCaret = -1;
        if (IsKeyboardFocused && _imeHost is { } host)
        {
            ReportImeSurroundingText(host);
        }
    }

    /// <summary>Filters the result of a composition as the text box filters typed text, as the editor of WPF does.</summary>
    /// <param name="value">The committed text.</param>
    /// <param name="replacedLength">The length of the composition text that the result replaces.</param>
    /// <returns>The text that is inserted.</returns>
    private string FilterImeResult(string value, int replacedLength)
    {
        if (MaxLength > 0)
        {
            value = LimitToMaxLength(value, replacedLength);
        }

        value = CaseUserInput(value);
        if (!AcceptsReturn)
        {
            var lineEnd = value.AsSpan().IndexOfAny('\r', '\n');
            value = lineEnd >= 0 ? value[..lineEnd] : value;
        }

        return AcceptsTab ? value : value.Replace("\t", string.Empty, StringComparison.Ordinal);
    }

    /// <summary>Draws the underline of the composition text on a line.</summary>
    /// <param name="drawingContext">The drawing context.</param>
    /// <param name="visualLine">The line.</param>
    /// <param name="line">The text of the line.</param>
    /// <param name="x">The left edge of the line.</param>
    /// <param name="y">The top edge of the line.</param>
    private void DrawImeUnderline(DrawingContext drawingContext, TextBoxVisualLine visualLine, ReadOnlySpan<char> line, double x, double y)
    {
        if (!IsImeComposing)
        {
            return;
        }

        var runs = _imeRuns;
        var count = runs is { Count: > 0 } ? runs.Count : 1;
        for (var i = 0; i < count; i++)
        {
            var run = runs is { Count: > 0 } ? runs[i] : new(0, _imeLength, ImePreeditStyle.Input);
            var start = Math.Clamp(_imeStart + run.Start - visualLine.Start, 0, line.Length);
            var end = Math.Clamp(_imeStart + run.Start + run.Length - visualLine.Start, 0, line.Length);
            if (end > start)
            {
                DrawUnderline(drawingContext, run, x + WidthOf(line[..start]), WidthOf(line[start..end]), y + LineHeight);
            }
        }
    }

    /// <summary>Draws one underline as the composition adorner of WPF does: dotted for text being input or converted, solid for the clause being worked on, bold for the converted target.</summary>
    /// <param name="drawingContext">The drawing context.</param>
    /// <param name="run">The decorated clause.</param>
    /// <param name="x">The left edge.</param>
    /// <param name="width">The width.</param>
    /// <param name="bottom">The bottom edge of the line of text.</param>
    private void DrawUnderline(DrawingContext drawingContext, in ImePreeditRun run, double x, double width, double bottom) =>
        ImeCompositionUnderline.Draw(drawingContext, Foreground, run, x, x + width, bottom, LineHeight);
}

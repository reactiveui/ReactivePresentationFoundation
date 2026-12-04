// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Windows.Documents;
using System.Windows.Markup;
#nullable disable annotations

namespace System.Windows.Controls;

/// <summary>Line, scroll, undo and clipboard members of the plain text box.</summary>
public partial class TextBox
{
    /// <summary>Identifies the maximum number of visible lines.</summary>
    public static readonly DependencyProperty MaxLinesProperty = DependencyProperty.Register(
        nameof(MaxLines),
        typeof(int),
        typeof(TextBox),
        new FrameworkPropertyMetadata(int.MaxValue, FrameworkPropertyMetadataOptions.AffectsMeasure),
        static value => value is int lines && lines >= 1);

    /// <summary>Identifies the minimum number of visible lines.</summary>
    public static readonly DependencyProperty MinLinesProperty = DependencyProperty.Register(
        nameof(MinLines),
        typeof(int),
        typeof(TextBox),
        new FrameworkPropertyMetadata(1, FrameworkPropertyMetadataOptions.AffectsMeasure),
        static value => value is int lines && lines >= 1);

    /// <summary>Identifies the horizontal alignment of the text.</summary>
    public static readonly DependencyProperty TextAlignmentProperty = Block.TextAlignmentProperty.AddOwner(typeof(TextBox));

    /// <summary>Identifies the decorations applied to the text.</summary>
    public static readonly DependencyProperty TextDecorationsProperty = Inline.TextDecorationsProperty.AddOwner(typeof(TextBox), CreateTextDecorationsMetadata());

    /// <summary>Divides free space for centered text.</summary>
    private const double CenterDivisor = 2;

    /// <summary>Stores the states that Undo restores.</summary>
    private readonly List<EditState> _undoStates = [];

    /// <summary>Stores the states that Redo restores.</summary>
    private readonly List<EditState> _redoStates = [];

    /// <summary>Stores the caret after the latest merged typing edit, or -1.</summary>
    private int _typingCaret = -1;

    /// <summary>Tracks whether an edit is applying to the text.</summary>
    private bool _isApplyingEdit;

    /// <summary>Tracks whether an edit changed the text and its caret has not been updated yet, so the text change is not yet published.</summary>
    private bool _isTextChangePending;

    /// <summary>Gets the number of visual lines.</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public int LineCount => UpdateLines().Count;

    /// <summary>Gets or sets the maximum number of visible lines.</summary>
    [DefaultValue(int.MaxValue)]
    public int MaxLines
    {
        get => (int)GetValue(MaxLinesProperty);
        set => SetValue(MaxLinesProperty, value);
    }

    /// <summary>Gets or sets the minimum number of visible lines.</summary>
    [DefaultValue(1)]
    public int MinLines
    {
        get => (int)GetValue(MinLinesProperty);
        set => SetValue(MinLinesProperty, value);
    }

    /// <summary>Gets or sets the horizontal alignment of the text.</summary>
    public TextAlignment TextAlignment
    {
        get => (TextAlignment)GetValue(TextAlignmentProperty);
        set => SetValue(TextAlignmentProperty, value);
    }

    /// <summary>Gets or sets the decorations applied to the text.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Usage", "SST2305:Collection properties should be read-only", Justification = "Exact WPF public API exposes a settable TextDecorations.")]
    public TextDecorationCollection TextDecorations
    {
        get => (TextDecorationCollection)GetValue(TextDecorationsProperty);
        set => SetValue(TextDecorationsProperty, value);
    }

    /// <inheritdoc/>
    internal override bool CanUndoCore => _undoStates.Count > 0;

    /// <inheritdoc/>
    internal override bool CanRedoCore => _redoStates.Count > 0;

    /// <inheritdoc/>
    internal override bool HasSelectionCore => SelectionLength > 0;

    /// <inheritdoc/>
    internal override Size ExtentSize
    {
        get
        {
            var lines = UpdateLines();
            return new(_lineLayout.GetMaxWidth(), lines.Count * LineHeight);
        }
    }

    /// <inheritdoc/>
    internal override Size ViewportSize => _view is not null ? ContentViewport : new(
        Math.Max(0, RenderSize.Width - BorderThickness.Left - BorderThickness.Right - Padding.Left - Padding.Right),
        Math.Max(0, RenderSize.Height - BorderThickness.Top - BorderThickness.Bottom - Padding.Top - Padding.Bottom));

    /// <inheritdoc/>
    internal override double ScrollLineHeight => LineHeight;

    /// <summary>Gets the character index of the first character of a line.</summary>
    /// <param name="lineIndex">The zero-based line index.</param>
    /// <returns>The character index.</returns>
    public int GetCharacterIndexFromLineIndex(int lineIndex)
    {
        var lines = UpdateLines();
        ArgumentOutOfRangeException.ThrowIfNegative(lineIndex);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(lineIndex, lines.Count);
        return lines[lineIndex].Start;
    }

    /// <summary>Gets the character index closest to a point.</summary>
    /// <param name="point">The point relative to the control.</param>
    /// <param name="snapToText">Whether points outside the text map to the nearest character.</param>
    /// <returns>The character index, or -1 when the point is outside the text and snapping is off.</returns>
    public int GetCharacterIndexFromPoint(Point point, bool snapToText) => IndexFromPoint(point, snapToText, out _);

    /// <summary>Gets the index of the first visible line.</summary>
    /// <returns>The line index, or -1 before the control is arranged.</returns>
    public int GetFirstVisibleLineIndex() =>
        _hasArranged ? Math.Clamp((int)(VerticalOffset / LineHeight), 0, UpdateLines().Count - 1) : -1;

    /// <summary>Gets the index of the last visible line.</summary>
    /// <returns>The line index, or -1 before the control is arranged.</returns>
    public int GetLastVisibleLineIndex()
    {
        var last = (int)Math.Ceiling((VerticalOffset + ViewportSize.Height) / LineHeight) - 1;
        return _hasArranged ? Math.Clamp(last, GetFirstVisibleLineIndex(), UpdateLines().Count - 1) : -1;
    }

    /// <summary>Gets the line that contains a character.</summary>
    /// <param name="charIndex">The zero-based character index.</param>
    /// <returns>The zero-based line index.</returns>
    public int GetLineIndexFromCharacterIndex(int charIndex)
    {
        ValidateCharacterIndex(charIndex);
        return LineOfCharacter(UpdateLines(), charIndex);
    }

    /// <summary>Gets the length of a line, including its line break.</summary>
    /// <param name="lineIndex">The zero-based line index.</param>
    /// <returns>The number of characters.</returns>
    public int GetLineLength(int lineIndex)
    {
        var lines = UpdateLines();
        ValidateLineIndex(lines, lineIndex);
        return LineSpanEnd(lines, lineIndex) - lines[lineIndex].Start;
    }

    /// <summary>Gets the text of a line, including its line break.</summary>
    /// <param name="lineIndex">The zero-based line index.</param>
    /// <returns>The line text.</returns>
    public string GetLineText(int lineIndex)
    {
        var lines = UpdateLines();
        ValidateLineIndex(lines, lineIndex);
        var start = lines[lineIndex].Start;
        return EditingText[start..LineSpanEnd(lines, lineIndex)];
    }

    /// <summary>Gets the rectangle of the leading edge of a character.</summary>
    /// <param name="charIndex">The zero-based character index.</param>
    /// <returns>The rectangle relative to the control.</returns>
    public Rect GetRectFromCharacterIndex(int charIndex) => GetRectFromCharacterIndex(charIndex, false);

    /// <summary>Gets the rectangle of an edge of a character.</summary>
    /// <param name="charIndex">The zero-based character index.</param>
    /// <param name="trailingEdge">Whether to use the trailing edge.</param>
    /// <returns>The rectangle relative to the control.</returns>
    public Rect GetRectFromCharacterIndex(int charIndex, bool trailingEdge)
    {
        ValidateCharacterIndex(charIndex);
        var lines = UpdateLines();
        var index = trailingEdge && charIndex < EditingText.Length ? Boundary(charIndex + 1, true) : charIndex;
        var row = LineOfCharacter(lines, charIndex);
        var visualLine = lines[row];
        var line = EditingText.AsSpan(visualLine.Start, visualLine.Length);
        var column = Math.Clamp(index - visualLine.Start, 0, line.Length);
        var origin = TextOrigin;
        var x = origin.X + (PlaceLine(visualLine) is { Count: > 0 } runs ? GetRunCaretX(runs, visualLine.Start + column) : AlignmentOffset(_lineLayout.GetLineWidth(row)) + WidthOf(line[..column]));
        var y = origin.Y + (row * LineHeight);
        var corner = FromTextSpace(new(x, y));
        return new(corner.X, corner.Y, 0, LineHeight);
    }

    /// <summary>Scrolls a line to the top of the viewport.</summary>
    /// <param name="lineIndex">The zero-based line index.</param>
    public void ScrollToLine(int lineIndex)
    {
        ValidateLineIndex(UpdateLines(), lineIndex);
        ScrollToVerticalOffset(lineIndex * LineHeight);
    }

    /// <summary>Determines whether the text should be serialized.</summary>
    /// <param name="manager">The serialization manager.</param>
    /// <returns>Whether the text should be serialized.</returns>
    public bool ShouldSerializeText(XamlDesignerSerializationManager manager) => manager is not null && manager.XmlWriter is null;

    /// <inheritdoc/>
    internal override bool PrepareContextMenuAt(Point position)
    {
        var index = IndexFromPoint(position, true, out var upstream);
        if (index >= SelectionStart && index < SelectionStart + SelectionLength)
        {
            return true;
        }

        if (IsReadOnly)
        {
            return false;
        }

        Select(index, 0);
        _caretHasUpstreamAffinity = upstream;
        InvalidateContent();
        return false;
    }

    /// <inheritdoc/>
    internal override void SelectAllCore() => Select(0, EditingText.Length);

    /// <inheritdoc/>
    internal override void AppendTextCore(string text)
    {
        if (text.Length == 0)
        {
            return;
        }

        RecordUndo(false);
        _isApplyingEdit = true;
        try
        {
            SetEditingText(string.Concat(EditingText, text), EditingText.Length, 0, text.Length);
        }
        finally
        {
            _isApplyingEdit = false;
        }

        RaisePendingTextChanged();
        InvalidateContent();
    }

    /// <inheritdoc/>
    internal override void CopyCore()
    {
        if (SelectionLength == 0)
        {
            return;
        }

        _ = TryCopySelection();
    }

    /// <inheritdoc/>
    internal override void CutCore()
    {
        if (IsReadOnly || SelectionLength == 0 || !TryCopySelection())
        {
            return;
        }

        ReplaceSelection(string.Empty, true);
    }

    /// <inheritdoc/>
    internal override void PasteCore()
    {
        if (IsReadOnly)
        {
            return;
        }

        var source = Clipboard.GetDataObject();
        var format = source.GetDataPresent(DataFormats.UnicodeText) ? DataFormats.UnicodeText : DataFormats.Text;
        DataObjectPastingEventArgs pasting;
        try
        {
            pasting = new(source, false, format);
        }
        catch (ArgumentException)
        {
            // No text is on the clipboard, or it changed while the event was prepared.
            return;
        }

        RaiseEvent(pasting);
        if (pasting.CommandCancelled || pasting.DataObject.GetData(pasting.FormatToApply, true) is not string text)
        {
            return;
        }

        if (!AcceptsReturn)
        {
            text = text.Replace("\r", string.Empty, StringComparison.Ordinal).Replace("\n", string.Empty, StringComparison.Ordinal);
        }

        if (text.Length == 0)
        {
            return;
        }

        ReplaceSelection(text, true);
    }

    /// <inheritdoc/>
    internal override bool UndoCore()
    {
        if (_undoStates.Count == 0)
        {
            return false;
        }

        var state = _undoStates[^1];
        _undoStates.RemoveAt(_undoStates.Count - 1);
        _redoStates.Add(new(EditingText, _anchor, _caret, TextChangeAccumulator.Invert(state.Changes)));
        Restore(state, UndoAction.Undo);
        return true;
    }

    /// <inheritdoc/>
    internal override bool RedoCore()
    {
        if (_redoStates.Count == 0)
        {
            return false;
        }

        var state = _redoStates[^1];
        _redoStates.RemoveAt(_redoStates.Count - 1);
        _undoStates.Add(new(EditingText, _anchor, _caret, TextChangeAccumulator.Invert(state.Changes)));
        Restore(state, UndoAction.Redo);
        return true;
    }

    /// <inheritdoc/>
    internal override void CloseUndoUnit() => _typingCaret = -1;

    /// <summary>Finds the line that contains a character.</summary>
    /// <param name="lines">The visual lines.</param>
    /// <param name="charIndex">The character index.</param>
    /// <returns>The line index.</returns>
    private static int LineOfCharacter(IReadOnlyList<TextBoxVisualLine> lines, int charIndex)
    {
        for (var i = 0; i < lines.Count - 1; i++)
        {
            if (charIndex < lines[i + 1].Start)
            {
                return i;
            }
        }

        return lines.Count - 1;
    }

    /// <summary>Checks a line index.</summary>
    /// <param name="lines">The visual lines.</param>
    /// <param name="lineIndex">The index to check.</param>
    private static void ValidateLineIndex(IReadOnlyList<TextBoxVisualLine> lines, int lineIndex)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(lineIndex);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(lineIndex, lines.Count);
    }

    /// <summary>Rebuilds the visual lines for the current width.</summary>
    /// <returns>The visual lines.</returns>
    private IReadOnlyList<TextBoxVisualLine> UpdateLines()
    {
        _lineLayout.Update(EditingText, TextWrapping, InputLayoutWidth(), TextStyle);
        return _lineLayout.Lines;
    }

    /// <summary>Gets the offset that aligns a line within the viewport.</summary>
    /// <param name="lineWidth">The measured line width.</param>
    /// <returns>The horizontal offset.</returns>
    private double AlignmentOffset(double lineWidth)
    {
        var free = Math.Max(0, AlignmentWidth - lineWidth);
        return TextAlignment switch
        {
            TextAlignment.Right => free,
            TextAlignment.Center => free / CenterDivisor,
            _ => 0,
        };
    }

    /// <summary>Gets the character index at a point.</summary>
    /// <param name="position">The point relative to the control.</param>
    /// <param name="snapToText">Whether points outside the text map to the nearest character.</param>
    /// <param name="upstream">Whether the caret belongs to the preceding soft-wrapped line.</param>
    /// <returns>The character index, or -1.</returns>
    private int IndexFromPoint(Point position, bool snapToText, out bool upstream)
    {
        upstream = false;
        var lines = UpdateLines();
        position = ToTextSpace(position);
        var origin = TextOrigin;
        var rawRow = (int)Math.Floor((position.Y - origin.Y) / LineHeight);
        if (!snapToText && (rawRow < 0 || rawRow >= lines.Count))
        {
            return -1;
        }

        var lineIndex = Math.Clamp(rawRow, 0, lines.Count - 1);
        var visualLine = lines[lineIndex];
        if (PlaceLine(visualLine) is { Count: > 0 } runs)
        {
            var placed = GetPlacedIndex(runs, position.X - origin.X, snapToText);
            upstream = placed == visualLine.End && !visualLine.EndsParagraph;
            return placed;
        }

        var line = EditingText.AsSpan(visualLine.Start, visualLine.Length);
        var lineWidth = _lineLayout.GetLineWidth(lineIndex);
        var x = position.X - (origin.X + AlignmentOffset(lineWidth));
        if (!snapToText && (x < 0 || x > lineWidth))
        {
            return -1;
        }

        var column = ColumnAt(line, x, lineWidth);
        upstream = column == visualLine.Length && !visualLine.EndsParagraph;
        return visualLine.Start + column;
    }

    /// <summary>Gets the cluster boundary nearest to the left of a horizontal position.</summary>
    /// <param name="line">The line text.</param>
    /// <param name="x">The position relative to the line start.</param>
    /// <param name="lineWidth">The measured line width.</param>
    /// <returns>The column within the line.</returns>
    private int ColumnAt(ReadOnlySpan<char> line, double x, double lineWidth)
    {
        if (x >= lineWidth)
        {
            return line.Length;
        }

        var column = 0;
        foreach (var boundary in System.Globalization.StringInfo.ParseCombiningCharacters(line.ToString()))
        {
            if (WidthOf(line[..boundary]) <= x)
            {
                column = boundary;
            }
        }

        return column;
    }

    /// <summary>Gets the end of a line including its line break.</summary>
    /// <param name="lines">The visual lines.</param>
    /// <param name="lineIndex">The line index.</param>
    /// <returns>The exclusive end offset.</returns>
    private int LineSpanEnd(IReadOnlyList<TextBoxVisualLine> lines, int lineIndex) =>
        lineIndex + 1 < lines.Count ? lines[lineIndex + 1].Start : EditingText.Length;

    /// <summary>Checks a character index.</summary>
    /// <param name="charIndex">The index to check.</param>
    private void ValidateCharacterIndex(int charIndex)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(charIndex);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(charIndex, EditingText.Length);
    }

    /// <summary>Records the current state before an edit.</summary>
    /// <param name="mergeable">Whether the edit can merge into the preceding typing unit.</param>
    private void RecordUndo(bool mergeable)
    {
        if (!CanRecordUndo(mergeable))
        {
            var recordedAction = IsInChangeBlock ? UndoAction.Create : UndoAction.Merge;
            _nextTextUndoAction = !IsUndoEnabled || UndoLimit == 0 ? UndoAction.Clear : recordedAction;
            return;
        }

        _nextTextUndoAction = UndoAction.Create;
        _undoStates.Add(new(EditingText, _anchor, _caret));
        _redoStates.Clear();
        TrimUndoHistory();
    }

    /// <summary>Applies the configured limit to recorded history.</summary>
    private void TrimUndoHistory()
    {
        if (UndoLimit <= 0 || _undoStates.Count <= UndoLimit)
        {
            return;
        }

        _undoStates.RemoveAt(0);
    }

    /// <summary>Determines whether an edit starts a new undo unit.</summary>
    /// <param name="mergeable">Whether the edit can merge into the preceding typing unit.</param>
    /// <returns>Whether a state must be recorded.</returns>
    private bool CanRecordUndo(bool mergeable)
    {
        if (!IsUndoEnabled || UndoLimit == 0)
        {
            return false;
        }

        if (!IsInChangeBlock)
        {
            return !mergeable || _caret != _typingCaret;
        }

        if (ChangeBlockRecordedUndo)
        {
            return false;
        }

        ChangeBlockRecordedUndo = true;
        return true;
    }

    /// <summary>Restores a recorded state.</summary>
    /// <param name="state">The state to restore.</param>
    /// <param name="action">The history direction.</param>
    private void Restore(EditState state, UndoAction action)
    {
        _pendingTextChanges = TextChangeAccumulator.Invert(state.Changes);
        _pendingTextUndoAction = action;
        _isTextChangePending = true;
        _typingCaret = -1;
        _isApplyingEdit = true;
        try
        {
            SetEditingText(state.Text);
        }
        finally
        {
            _isApplyingEdit = false;
        }

        _anchor = Boundary(Math.Min(state.Anchor, EditingText.Length), false);
        _caret = Boundary(Math.Min(state.Caret, EditingText.Length), false);
        RaisePendingTextChanged();
        OnSelectionChanged(new());
        InvalidateContent();
    }

    /// <summary>Publishes the selected text, asking the SettingData and Copying events first.</summary>
    /// <returns>Whether the text was published, which a handler cancelling the command prevents.</returns>
    private bool TryCopySelection()
    {
        var data = new DataObject();
        var text = SelectedText;
        if (ConfirmFormat(data, DataFormats.UnicodeText))
        {
            data.SetData(DataFormats.UnicodeText, text, true);
        }

        if (ConfirmFormat(data, DataFormats.Text))
        {
            data.SetData(DataFormats.Text, text, true);
        }

        var copying = new DataObjectCopyingEventArgs(data, false);
        RaiseEvent(copying);
        if (copying.CommandCancelled)
        {
            return false;
        }

        Clipboard.SetDataObject(data, true);
        return true;
    }

    /// <summary>Raises the SettingData event for a format about to be added to the copied data.</summary>
    /// <param name="data">The data object.</param>
    /// <param name="format">The format.</param>
    /// <returns>Whether no handler cancelled the format.</returns>
    private bool ConfirmFormat(IDataObject data, string format)
    {
        var setting = new DataObjectSettingDataEventArgs(data, format);
        RaiseEvent(setting);
        return !setting.CommandCancelled;
    }

    /// <summary>Captures the text and selection of an edit state.</summary>
    /// <param name="Text">The text.</param>
    /// <param name="Anchor">The selection anchor.</param>
    /// <param name="Caret">The caret.</param>
    /// <param name="Changes">The edits recorded since this state.</param>
    private readonly record struct EditState(string Text, int Anchor, int Caret, TextChange[] Changes = null);
}

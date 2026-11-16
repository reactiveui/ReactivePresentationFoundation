// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;

#nullable disable annotations
using System.Windows.Documents;

namespace System.Windows.Controls;

/// <summary>Edits plain text with UTF-16 selection offsets and text-element navigation.</summary>
[TemplatePart(Name = ContentHostTemplatePart, Type = typeof(FrameworkElement))]
public partial class TextBox : Primitives.TextBoxBase
{
    /// <summary>Identifies the text.</summary>
    public static readonly DependencyProperty TextProperty = DependencyProperty.Register(
        nameof(Text),
        typeof(string),
        typeof(TextBox),
        new FrameworkPropertyMetadata(string.Empty, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault) { DefaultUpdateSourceTrigger = Data.UpdateSourceTrigger.LostFocus });

    /// <summary>Identifies the maximum user-entered text length.</summary>
    public static readonly DependencyProperty MaxLengthProperty = DependencyProperty.Register(nameof(MaxLength), typeof(int), typeof(TextBox), new(0));

    /// <summary>Identifies the casing applied to manually entered characters.</summary>
    public static readonly DependencyProperty CharacterCasingProperty = DependencyProperty.Register(
        nameof(CharacterCasing),
        typeof(CharacterCasing),
        typeof(TextBox),
        new FrameworkPropertyMetadata(CharacterCasing.Normal, FrameworkPropertyMetadataOptions.None),
        static value => value is CharacterCasing.Normal or CharacterCasing.Lower or CharacterCasing.Upper);

    /// <summary>Identifies whether text wraps at the available width.</summary>
    public static readonly DependencyProperty TextWrappingProperty = TextBlock.TextWrappingProperty.AddOwner(
        typeof(TextBox),
        new FrameworkPropertyMetadata(TextWrapping.NoWrap, FrameworkPropertyMetadataOptions.AffectsMeasure));

    /// <summary>Defines the default inset between the border and editable text.</summary>
    private const double DefaultContentInset = 3;

    /// <summary>Defines the line height relative to the font size.</summary>
    private const double LineHeightRatio = 1.4;

    /// <summary>Builds visual lines while retaining source offsets for editing.</summary>
    private readonly TextBoxLineLayout _lineLayout = new();

    /// <summary>Stores the selection anchor.</summary>
    private int _anchor;

    /// <summary>Stores the active insertion offset.</summary>
    private int _caret;

    /// <summary>Tracks whether a caret shared by two soft-wrapped lines belongs to the preceding line.</summary>
    private bool _caretHasUpstreamAffinity;

    /// <summary>Tracks whether a rendered viewport has been established, including a zero-width viewport.</summary>
    private bool _hasArranged;

    /// <summary>Initializes text chrome defaults independently of ancestor text brushes.</summary>
    static TextBox()
    {
        BorderBrushProperty.OverrideMetadata(typeof(TextBox), new FrameworkPropertyMetadata(Brushes.Black, FrameworkPropertyMetadataOptions.AffectsRender));
        BorderThicknessProperty.OverrideMetadata(
            typeof(TextBox),
            new FrameworkPropertyMetadata(new Thickness(1), FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender));
        PaddingProperty.OverrideMetadata(
            typeof(TextBox),
            new FrameworkPropertyMetadata(new Thickness(DefaultContentInset), FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender));
        DefaultControlStyle.Register(typeof(TextBox), Brushes.Black, Brushes.White);
    }

    /// <summary>Gets or sets the text.</summary>
    [DefaultValue("")]
    public string Text { get => (string)GetValue(TextProperty) ?? string.Empty; set => SetValue(TextProperty, value); }

    /// <summary>Gets or sets the casing of manually entered characters; programmatic edits retain their case.</summary>
    public CharacterCasing CharacterCasing { get => (CharacterCasing)GetValue(CharacterCasingProperty)!; set => SetValue(CharacterCasingProperty, value); }

    /// <summary>Gets or sets the maximum user input length, or zero for unlimited input.</summary>
    [DefaultValue(0)]
    public int MaxLength
    {
        get => (int?)GetValue(MaxLengthProperty) ?? 0;
        set
        {
            ArgumentOutOfRangeException.ThrowIfNegative(value);
            SetValue(MaxLengthProperty, value);
        }
    }

    /// <summary>Gets or sets whether text wraps at the available width.</summary>
    public TextWrapping TextWrapping { get => (TextWrapping)GetValue(TextWrappingProperty)!; set => SetValue(TextWrappingProperty, value); }

    /// <summary>Gets or sets the insertion offset.</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public int CaretIndex { get => _caret; set => Select(value, 0); }

    /// <summary>Gets or sets the first selected offset.</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    [DefaultValue(0)]
    public int SelectionStart { get => Math.Min(_anchor, _caret); set => Select(value, SelectionLength); }

    /// <summary>Gets or sets the selected UTF-16 length.</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    [DefaultValue(0)]
    public int SelectionLength { get => Math.Abs(_anchor - _caret); set => Select(SelectionStart, value); }

    /// <summary>Gets or sets the selected text.</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string SelectedText
    {
        get => Text.Substring(SelectionStart, SelectionLength);
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            ReplaceSelection(value, false);
        }
    }

    /// <summary>Gets the height of each text line.</summary>
    private double LineHeight => FontSize * LineHeightRatio;

    /// <summary>Selects a range without splitting a text element.</summary>
    /// <param name="start">The UTF-16 start offset.</param>
    /// <param name="length">The UTF-16 length.</param>
    public void Select(int start, int length)
    {
        VerifyAccess();
        ArgumentOutOfRangeException.ThrowIfNegative(start);
        ArgumentOutOfRangeException.ThrowIfNegative(length);
        _anchor = Boundary(Math.Min(start, Text.Length), false);
        _caret = length == 0 ? _anchor : Boundary((int)Math.Min((long)start + length, Text.Length), true);
        _caretHasUpstreamAffinity = false;
        OnSelectionChanged(new());
        InvalidateContent();
    }

    /// <summary>Removes all text.</summary>
    public void Clear()
    {
        SelectAll();
        ReplaceSelection(string.Empty, false);
    }

    /// <summary>Creates the automation peer for this text box.</summary>
    /// <returns>The peer.</returns>
    protected override Automation.Peers.AutomationPeer OnCreateAutomationPeer() => new Automation.Peers.TextBoxAutomationPeer(this);

    /// <summary>Measures the editable content.</summary>
    /// <param name="constraint">The available size.</param>
    /// <returns>The content size.</returns>
    protected override Size MeasureOverride(Size constraint)
    {
        if (Template is not null)
        {
            _ = ApplyTemplate();
        }

        if (_view is not null)
        {
            return base.MeasureOverride(constraint);
        }

        var contentWidth = ContentWidth(constraint.Width);
        _lineLayout.Update(Text, TextWrapping, contentWidth, FontSize);
        var width = MaxLineWidth(_lineLayout.Lines);

        var visibleLines = Math.Min(Math.Max(_lineLayout.Lines.Count, MinLines), MaxLines);
        return new(
            width + Padding.Left + Padding.Right + BorderThickness.Left + BorderThickness.Right,
            (visibleLines * LineHeight) + Padding.Top + Padding.Bottom + BorderThickness.Top + BorderThickness.Bottom);
    }

    /// <summary>Records that input can use the arranged viewport width.</summary>
    /// <param name="arrangeBounds">The arranged size.</param>
    /// <returns>The size the element was given.</returns>
    protected override Size ArrangeOverride(Size arrangeBounds)
    {
        _ = base.ArrangeOverride(arrangeBounds);
        _hasArranged = true;

        return arrangeBounds;
    }

    /// <summary>Draws text, selection and the focused caret.</summary>
    /// <param name="drawingContext">The drawing context.</param>
    protected override void OnRender(DrawingContext drawingContext)
    {
        if (_view is not null)
        {
            return;
        }

        var left = BorderThickness.Left + Padding.Left;
        var top = BorderThickness.Top + Padding.Top;
        drawingContext.DrawRectangle(Background ?? Brushes.White, null, new(0, 0, RenderSize.Width, RenderSize.Height));
        DrawBorder(drawingContext);
        DrawText(
            drawingContext,
            new(left, top, Math.Max(0, RenderSize.Width - left - BorderThickness.Right - Padding.Right), Math.Max(0, RenderSize.Height - top - BorderThickness.Bottom - Padding.Bottom)),
            new(left - HorizontalOffset, top - VerticalOffset),
            ContentWidth(RenderSize.Width));
    }

    /// <summary>Handles text insertion.</summary>
    /// <param name="e">The input event.</param>
    protected override void OnTextInput(TextCompositionEventArgs e)
    {
        base.OnTextInput(e);
        if (e.TextComposition is FrameworkTextComposition composition && ReferenceEquals(composition.Owner, this))
        {
            CompleteIme(composition);
            e.Handled = true;
            return;
        }

        if (IsReadOnly)
        {
            return;
        }

        var text = e.Text;
        if (!AcceptsReturn)
        {
            text = text.Replace("\r", string.Empty, StringComparison.Ordinal).Replace("\n", string.Empty, StringComparison.Ordinal);
        }

        if (!AcceptsTab)
        {
            text = text.Replace("\t", string.Empty, StringComparison.Ordinal);
        }

        if (text.Length == 0)
        {
            return;
        }

        ReplaceSelection(text, true);
        e.Handled = true;
    }

    /// <summary>Handles navigation, selection and deletion.</summary>
    /// <param name="e">The key event.</param>
    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        var shift = (e.Modifiers & System.Windows.Input.ModifierKeys.Shift) != 0;
        var control = (e.Modifiers & System.Windows.Input.ModifierKeys.Control) != 0;
        if (control && HandleShortcutKey(e))
        {
            return;
        }

        if (HandleHorizontalKey(e, shift))
        {
            return;
        }

        int? target = e.Key switch
        {
            System.Windows.Input.Key.Home => control ? 0 : LineStart(_caret),
            System.Windows.Input.Key.End => control ? Text.Length : LineEnd(_caret),
            _ => null,
        };
        if (target is { } position)
        {
            MoveCaret(position, shift, e.Key == System.Windows.Input.Key.End && !control && IsSoftBoundary(position));
            e.Handled = true;
            return;
        }

        HandleEditingKey(e, shift);
    }

    /// <summary>Places the caret at a pointer location.</summary>
    /// <param name="position">The local pointer location.</param>
    protected override void OnPointerPressed(Point position)
    {
        CompleteImeComposition();
        base.OnPointerPressed(position);
        _ = Focus();
        if (TryBeginSelectionDrag(position))
        {
            return;
        }

        var index = IndexFromPoint(position, true, out var upstream);
        Select(index, 0);
        _caretHasUpstreamAffinity = upstream;
        InvalidateContent();
    }

    /// <summary>Updates selection and publishes text changes.</summary>
    /// <param name="e">The property change.</param>
    protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
    {
        base.OnPropertyChanged(e);
        NotifyContentView(e.Property);
        OnImePropertyChanged(e.Property);
        if (e.Property != TextProperty)
        {
            return;
        }

        if (!_isApplyingEdit)
        {
            AbandonImeComposition();
            _undoStates.Clear();
            _redoStates.Clear();
            _typingCaret = -1;
        }

        _anchor = Boundary(Math.Min(_anchor, Text.Length), false);
        _caret = Boundary(Math.Min(_caret, Text.Length), false);
        _caretHasUpstreamAffinity = false;
        if (_isApplyingEdit)
        {
            // The edit moves the caret next and then publishes the change, as WPF does, so a handler sees the final selection.
            _isTextChangePending = true;
            return;
        }

        OnTextChanged(new(TextChangedEvent, UndoAction.None));
        OnSelectionChanged(new());
    }

    /// <summary>Measures a text prefix.</summary>
    /// <param name="text">The text prefix.</param>
    /// <returns>The prefix width.</returns>
    private double WidthOf(ReadOnlySpan<char> text) => TextServices.Measure(text.ToString(), FontSize).Width;

    /// <summary>Computes the editable viewport width from the outer control width.</summary>
    /// <param name="width">The outer width.</param>
    /// <returns>The non-negative content width, or positive infinity.</returns>
    private double ContentWidth(double width) => double.IsFinite(width)
        ? Math.Max(0, width - Padding.Left - Padding.Right - BorderThickness.Left - BorderThickness.Right)
        : double.PositiveInfinity;

    /// <summary>Gets a stable width for caret navigation before and after arrangement.</summary>
    /// <returns>The arranged content width, or positive infinity before layout.</returns>
    private double InputLayoutWidth()
    {
        if (!_hasArranged)
        {
            return double.PositiveInfinity;
        }

        return _view is null ? ContentWidth(RenderSize.Width) : _view.RenderSize.Width;
    }

    /// <summary>Draws each border edge so asymmetric WPF thickness values remain observable.</summary>
    /// <param name="drawingContext">The drawing context.</param>
    private void DrawBorder(DrawingContext drawingContext)
    {
        if (BorderBrush is not { } brush)
        {
            return;
        }

        var width = RenderSize.Width;
        var height = RenderSize.Height;
        drawingContext.DrawRectangle(brush, null, new(0, 0, width, Math.Min(height, BorderThickness.Top)));
        drawingContext.DrawRectangle(brush, null, new(0, Math.Max(0, height - BorderThickness.Bottom), width, Math.Min(height, BorderThickness.Bottom)));
        var middleHeight = Math.Max(0, height - BorderThickness.Top - BorderThickness.Bottom);
        drawingContext.DrawRectangle(brush, null, new(0, BorderThickness.Top, Math.Min(width, BorderThickness.Left), middleHeight));
        drawingContext.DrawRectangle(
            brush,
            null,
            new(Math.Max(0, width - BorderThickness.Right), BorderThickness.Top, Math.Min(width, BorderThickness.Right), middleHeight));
    }

    /// <summary>Finds a text-element boundary around a UTF-16 offset.</summary>
    /// <param name="position">The UTF-16 offset.</param>
    /// <param name="forward">Whether to round forward.</param>
    /// <returns>The safe offset.</returns>
    private int Boundary(int position, bool forward)
    {
        if (position == Text.Length)
        {
            return position;
        }

        var previous = 0;
        foreach (var boundary in System.Globalization.StringInfo.ParseCombiningCharacters(Text))
        {
            if (boundary == position)
            {
                return position;
            }

            if (boundary > position)
            {
                return forward ? boundary : previous;
            }

            previous = boundary;
        }

        return forward ? Text.Length : previous;
    }

    /// <summary>Moves the active caret and optionally retains the anchor.</summary>
    /// <param name="position">The safe offset.</param>
    /// <param name="extend">Whether to extend selection.</param>
    /// <param name="upstreamAffinity">Whether a soft-wrap boundary belongs to the preceding visual line.</param>
    private void MoveCaret(int position, bool extend, bool upstreamAffinity = false)
    {
        _caret = position;
        _caretHasUpstreamAffinity = upstreamAffinity;
        if (!extend)
        {
            _anchor = position;
        }

        RaisePendingTextChanged();
        OnSelectionChanged(new());
        InvalidateContent();
    }

    /// <summary>Publishes the text change of an edit whose caret and selection are updated.</summary>
    private void RaisePendingTextChanged()
    {
        if (!_isTextChangePending)
        {
            return;
        }

        _isTextChangePending = false;
        OnTextChanged(new(TextChangedEvent, UndoAction.None));
    }

    /// <summary>Moves horizontally through source positions and both visual positions at a soft wrap.</summary>
    /// <param name="extend">Whether selection is extended.</param>
    /// <param name="forward">Whether navigation moves forward.</param>
    private void MoveHorizontal(bool extend, bool forward)
    {
        if (!extend && SelectionLength > 0)
        {
            var edge = forward ? SelectionStart + SelectionLength : SelectionStart;
            MoveCaret(edge, false, forward && IsSoftBoundary(edge));
            return;
        }

        if (SelectionLength == 0 && TryMoveAcrossSoftBoundary(forward))
        {
            return;
        }

        var target = Boundary(Math.Clamp(_caret + (forward ? 1 : -1), 0, Text.Length), forward);
        MoveCaret(target, extend, forward && IsSoftBoundary(target));
    }

    /// <summary>Handles a horizontal navigation key.</summary>
    /// <param name="e">The key event.</param>
    /// <param name="extend">Whether selection is extended.</param>
    /// <returns>True when the key was handled.</returns>
    private bool HandleHorizontalKey(KeyEventArgs e, bool extend)
    {
        if (e.Key is not (System.Windows.Input.Key.Left or System.Windows.Input.Key.Right))
        {
            return false;
        }

        MoveHorizontal(extend, (e.Key == System.Windows.Input.Key.Right) != (FlowDirection == FlowDirection.RightToLeft));
        e.Handled = true;
        return true;
    }

    /// <summary>Moves between two visual caret positions that share one source offset.</summary>
    /// <param name="forward">Whether navigation moves forward.</param>
    /// <returns>True when affinity changed without changing the source offset.</returns>
    private bool TryMoveAcrossSoftBoundary(bool forward)
    {
        if (!IsSoftBoundary(_caret) || forward != _caretHasUpstreamAffinity)
        {
            return false;
        }

        _caretHasUpstreamAffinity = !forward;
        InvalidateContent();
        return true;
    }

    /// <summary>Finds the beginning of the current line.</summary>
    /// <param name="position">The current offset.</param>
    /// <returns>The line start.</returns>
    private int LineStart(int position)
    {
        _lineLayout.Update(Text, TextWrapping, InputLayoutWidth(), FontSize);
        return _lineLayout.Lines[FindVisualLine(position)].Start;
    }

    /// <summary>Finds the end of the current line before its delimiter.</summary>
    /// <param name="position">The current offset.</param>
    /// <returns>The line end.</returns>
    private int LineEnd(int position)
    {
        _lineLayout.Update(Text, TextWrapping, InputLayoutWidth(), FontSize);
        return _lineLayout.Lines[FindVisualLine(position)].End;
    }

    /// <summary>Moves to an adjacent line at the same UTF-16 column.</summary>
    /// <param name="direction">The line direction.</param>
    /// <param name="extend">Whether to extend selection.</param>
    private void MoveVertical(int direction, bool extend)
    {
        _lineLayout.Update(Text, TextWrapping, InputLayoutWidth(), FontSize);
        var currentRow = FindVisualLine(_caret);
        var current = _lineLayout.Lines[currentRow];
        var targetRow = Math.Clamp(currentRow + direction, 0, _lineLayout.Lines.Count - 1);
        var target = _lineLayout.Lines[targetRow];
        var column = Math.Clamp(_caret - current.Start, 0, current.Length);
        var position = Boundary(target.Start + Math.Min(column, target.Length), false);
        MoveCaret(position, extend, position == target.End && !target.EndsParagraph);
    }

    /// <summary>Finds the visual line containing a caret offset.</summary>
    /// <param name="position">The caret offset.</param>
    /// <returns>The zero-based line index.</returns>
    private int FindVisualLine(int position)
    {
        for (var index = 0; index < _lineLayout.Lines.Count; index++)
        {
            var line = _lineLayout.Lines[index];
            if (position < line.End || (position == line.End && (line.EndsParagraph || _caretHasUpstreamAffinity)))
            {
                return index;
            }
        }

        return _lineLayout.Lines.Count - 1;
    }

    /// <summary>Determines whether the supplied source offset joins two visual lines.</summary>
    /// <param name="position">The source offset.</param>
    /// <returns>True when the offset is a soft-wrap boundary.</returns>
    private bool IsSoftBoundary(int position)
    {
        _lineLayout.Update(Text, TextWrapping, InputLayoutWidth(), FontSize);
        foreach (var line in _lineLayout.Lines)
        {
            if (line.End == position && !line.EndsParagraph)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Determines whether the active caret belongs on one visual line.</summary>
    /// <param name="lineIndex">The visual line index.</param>
    /// <returns>True when the caret should render on the line.</returns>
    private bool IsCaretOnLine(int lineIndex)
    {
        var line = _lineLayout.Lines[lineIndex];
        if (_caret > line.Start && _caret < line.End)
        {
            return true;
        }

        if (_caret == line.End && (line.EndsParagraph || _caretHasUpstreamAffinity))
        {
            return true;
        }

        var beginsAtSoftWrap = lineIndex > 0 && _lineLayout.Lines[lineIndex - 1].End == line.Start && !_lineLayout.Lines[lineIndex - 1].EndsParagraph;
        return _caret == line.Start && (!beginsAtSoftWrap || !_caretHasUpstreamAffinity);
    }

    /// <summary>Handles vertical navigation and editable keys.</summary>
    /// <param name="e">The key event.</param>
    /// <param name="shift">Whether to extend selection.</param>
    private void HandleEditingKey(KeyEventArgs e, bool shift)
    {
        if (e.Key is System.Windows.Input.Key.Up or System.Windows.Input.Key.Down)
        {
            MoveVertical(e.Key == System.Windows.Input.Key.Up ? -1 : 1, shift);
            e.Handled = true;
            return;
        }

        if (IsReadOnly)
        {
            return;
        }

        if (e.Key is System.Windows.Input.Key.Back or System.Windows.Input.Key.Delete)
        {
            Delete(e.Key == System.Windows.Input.Key.Back);
            e.Handled = true;
            return;
        }

        var insertion = e.Key switch
        {
            System.Windows.Input.Key.Return when AcceptsReturn => "\r\n",
            System.Windows.Input.Key.Tab when AcceptsTab => "\t",
            _ => null,
        };
        if (insertion is null)
        {
            return;
        }

        ReplaceSelection(insertion, true);
        e.Handled = true;
    }

    /// <summary>Deletes the selection or an adjacent text element.</summary>
    /// <param name="backwards">Whether to delete before the caret.</param>
    private void Delete(bool backwards)
    {
        if (SelectionLength == 0)
        {
            var other = Boundary(backwards ? Math.Max(0, _caret - 1) : Math.Min(Text.Length, _caret + 1), !backwards);
            Select(Math.Min(other, _caret), Math.Abs(other - _caret));
        }

        ReplaceSelection(string.Empty, true);
    }

    /// <summary>Converts committed user characters under the current culture.</summary>
    /// <param name="value">The committed characters.</param>
    /// <returns>The characters in the selected casing.</returns>
    private string CaseUserInput(string value) => CharacterCasing switch
    {
        CharacterCasing.Lower => value.ToLower(System.Globalization.CultureInfo.CurrentCulture),
        CharacterCasing.Upper => value.ToUpper(System.Globalization.CultureInfo.CurrentCulture),
        _ => value,
    };

    /// <summary>Replaces the selection while retaining bindings.</summary>
    /// <param name="value">The replacement text.</param>
    /// <param name="userInput">Whether to apply character casing and input limits.</param>
    private void ReplaceSelection(string value, bool userInput)
    {
        VerifyAccess();
        var start = SelectionStart;
        var length = SelectionLength;
        if (userInput && value.Length > 0)
        {
            value = CaseUserInput(value);
        }

        if (userInput && MaxLength > 0)
        {
            value = LimitToMaxLength(value, length);
        }

        var updated = string.Concat(Text.AsSpan(0, start), value, Text.AsSpan(start + length));
        var typing = false;
        if (!string.Equals(updated, Text, StringComparison.Ordinal))
        {
            typing = userInput && value.Length > 0 && length == 0;
            RecordUndo(typing);
            _isApplyingEdit = true;
            try
            {
                SetCurrentValue(TextProperty, updated);
            }
            finally
            {
                _isApplyingEdit = false;
            }
        }

        MoveCaret(Boundary(start + value.Length, true), false);
        _typingCaret = typing ? _caret : -1;
    }

    /// <summary>Trims input so the text stays within <see cref="MaxLength"/>.</summary>
    /// <param name="value">The replacement text.</param>
    /// <param name="replacedLength">The length of the replaced selection.</param>
    /// <returns>The permitted prefix of the replacement text.</returns>
    private string LimitToMaxLength(string value, int replacedLength)
    {
        var available = Math.Max(0, MaxLength - Text.Length + replacedLength);
        if (value.Length <= available)
        {
            return value;
        }

        var end = 0;
        foreach (var boundary in System.Globalization.StringInfo.ParseCombiningCharacters(value))
        {
            if (boundary <= available)
            {
                end = boundary;
            }
        }

        return value[..end];
    }
}

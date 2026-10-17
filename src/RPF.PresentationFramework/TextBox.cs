// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls;

/// <summary>Edits plain text with UTF-16 selection offsets and text-element navigation.</summary>
public class TextBox : Primitives.TextBoxBase
{
    /// <summary>Identifies the text.</summary>
    public static readonly DependencyProperty TextProperty = DependencyProperty.Register(
        nameof(Text),
        typeof(string),
        typeof(TextBox),
        new FrameworkPropertyMetadata(string.Empty, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault) { DefaultUpdateSourceTrigger = Data.UpdateSourceTrigger.LostFocus });

    /// <summary>Identifies whether return inserts a new line.</summary>
    public static readonly DependencyProperty AcceptsReturnProperty = DependencyProperty.Register(nameof(AcceptsReturn), typeof(bool), typeof(TextBox), new(false));

    /// <summary>Identifies the maximum user-entered text length.</summary>
    public static readonly DependencyProperty MaxLengthProperty = DependencyProperty.Register(nameof(MaxLength), typeof(int), typeof(TextBox), new(0));

    /// <summary>Identifies the casing applied to manually entered characters.</summary>
    public static readonly DependencyProperty CharacterCasingProperty = DependencyProperty.Register(
        nameof(CharacterCasing),
        typeof(CharacterCasing),
        typeof(TextBox),
        new FrameworkPropertyMetadata(CharacterCasing.Normal, FrameworkPropertyMetadataOptions.None),
        static value => value is CharacterCasing.Normal or CharacterCasing.Lower or CharacterCasing.Upper);

    /// <summary>Defines the default inset between the border and editable text.</summary>
    private const double DefaultContentInset = 3;

    /// <summary>Defines the line height relative to the font size.</summary>
    private const double LineHeightRatio = 1.4;

    /// <summary>Stores the selection highlight brush.</summary>
    private static readonly Brush SelectionBrush = RPF.Presentation.FrozenBrushes.Create(Color.Parse("#6E4682E6"));

    /// <summary>Stores the selection anchor.</summary>
    private int _anchor;

    /// <summary>Stores the active insertion offset.</summary>
    private int _caret;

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
    public string Text { get => (string?)GetValue(TextProperty) ?? string.Empty; set => SetValue(TextProperty, value); }

    /// <summary>Gets or sets whether return inserts a new line.</summary>
    public bool AcceptsReturn { get => (bool?)GetValue(AcceptsReturnProperty) ?? false; set => SetValue(AcceptsReturnProperty, value); }

    /// <summary>Gets or sets the casing of manually entered characters; programmatic edits retain their case.</summary>
    public CharacterCasing CharacterCasing { get => (CharacterCasing)GetValue(CharacterCasingProperty)!; set => SetValue(CharacterCasingProperty, value); }

    /// <summary>Gets or sets the maximum user input length, or zero for unlimited input.</summary>
    public int MaxLength
    {
        get => (int?)GetValue(MaxLengthProperty) ?? 0;
        set
        {
            ArgumentOutOfRangeException.ThrowIfNegative(value);
            SetValue(MaxLengthProperty, value);
        }
    }

    /// <summary>Gets or sets the insertion offset.</summary>
    public int CaretIndex { get => _caret; set => Select(value, 0); }

    /// <summary>Gets or sets the first selected offset.</summary>
    public int SelectionStart { get => Math.Min(_anchor, _caret); set => Select(value, SelectionLength); }

    /// <summary>Gets or sets the selected UTF-16 length.</summary>
    public int SelectionLength { get => Math.Abs(_anchor - _caret); set => Select(SelectionStart, value); }

    /// <summary>Gets or sets the selected text.</summary>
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
        OnSelectionChanged(new());
        InvalidateVisual();
    }

    /// <summary>Selects all text.</summary>
    public void SelectAll() => Select(0, Text.Length);

    /// <summary>Appends text to the end.</summary>
    /// <param name="text">The appended text.</param>
    public void AppendText(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        Select(Text.Length, 0);
        ReplaceSelection(text, false);
    }

    /// <summary>Removes all text.</summary>
    public void Clear()
    {
        SelectAll();
        ReplaceSelection(string.Empty, false);
    }

    /// <summary>Measures the editable content.</summary>
    /// <param name="availableSize">The available size.</param>
    /// <returns>The content size.</returns>
    protected override Size MeasureCore(Size availableSize)
    {
        var width = 0.0;
        var lines = Text.Split('\n');
        foreach (var line in lines)
        {
            width = Math.Max(width, TextServices.Measure(line.TrimEnd('\r'), FontSize).Width);
        }

        return new(
            width + Padding.Left + Padding.Right + BorderThickness.Left + BorderThickness.Right,
            (Math.Max(1, lines.Length) * LineHeight) + Padding.Top + Padding.Bottom + BorderThickness.Top + BorderThickness.Bottom);
    }

    /// <summary>Draws text, selection and the focused caret.</summary>
    /// <param name="drawingContext">The drawing context.</param>
    protected override void OnRender(DrawingContext drawingContext)
    {
        var left = BorderThickness.Left + Padding.Left;
        var top = BorderThickness.Top + Padding.Top;
        drawingContext.DrawRectangle(Background ?? Brushes.White, null, new(0, 0, RenderSize.Width, RenderSize.Height));
        DrawBorder(drawingContext);
        drawingContext.PushClip(new(
            left,
            top,
            Math.Max(0, RenderSize.Width - left - BorderThickness.Right - Padding.Right),
            Math.Max(0, RenderSize.Height - top - BorderThickness.Bottom - Padding.Bottom)));
        var offset = 0;
        var row = 0;
        foreach (var raw in Text.Split('\n'))
        {
            var line = raw.TrimEnd('\r');
            var start = Math.Clamp(SelectionStart - offset, 0, line.Length);
            var end = Math.Clamp(SelectionStart + SelectionLength - offset, 0, line.Length);
            var y = top + (row * LineHeight);
            if (end > start)
            {
                drawingContext.DrawRectangle(SelectionBrush, null, new(left + WidthOf(line[..start]), y, WidthOf(line[start..end]), LineHeight));
            }

            drawingContext.DrawText(line, Foreground, FontSize, new(left, y));
            if (IsKeyboardFocused && _caret >= offset && _caret <= offset + line.Length)
            {
                drawingContext.DrawRectangle(Foreground, null, new(left + WidthOf(line[..(_caret - offset)]), y, 1, LineHeight));
            }

            offset += raw.Length + 1;
            row++;
        }

        drawingContext.Pop();
    }

    /// <summary>Handles text insertion.</summary>
    /// <param name="e">The input event.</param>
    protected override void OnTextInput(TextCompositionEventArgs e)
    {
        base.OnTextInput(e);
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
        if (e.Key == System.Windows.Input.Key.A && control)
        {
            SelectAll();
            e.Handled = true;
            return;
        }

        int? target = e.Key switch
        {
            System.Windows.Input.Key.Left => HorizontalTarget(shift, false),
            System.Windows.Input.Key.Right => HorizontalTarget(shift, true),
            System.Windows.Input.Key.Home => control ? 0 : LineStart(_caret),
            System.Windows.Input.Key.End => control ? Text.Length : LineEnd(_caret),
            _ => null,
        };
        if (target is { } position)
        {
            MoveCaret(position, shift);
            e.Handled = true;
            return;
        }

        HandleEditingKey(e, shift);
    }

    /// <summary>Places the caret at a pointer location.</summary>
    /// <param name="position">The local pointer location.</param>
    protected override void OnPointerPressed(Point position)
    {
        base.OnPointerPressed(position);
        _ = Focus();
        var lines = Text.Split('\n');
        var top = BorderThickness.Top + Padding.Top;
        var left = BorderThickness.Left + Padding.Left;
        var row = Math.Clamp((int)((position.Y - top) / LineHeight), 0, lines.Length - 1);
        var offset = 0;
        for (var index = 0; index < row; index++)
        {
            offset += lines[index].Length + 1;
        }

        var line = lines[row].TrimEnd('\r');
        var column = 0;
        foreach (var boundary in System.Globalization.StringInfo.ParseCombiningCharacters(line))
        {
            if (WidthOf(line[..boundary]) <= position.X - left)
            {
                column = boundary;
            }
        }

        if (position.X - left >= WidthOf(line))
        {
            column = line.Length;
        }

        Select(offset + column, 0);
    }

    /// <summary>Updates selection and publishes text changes.</summary>
    /// <param name="e">The property change.</param>
    protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
    {
        base.OnPropertyChanged(e);
        if (e.Property != TextProperty)
        {
            return;
        }

        _anchor = Boundary(Math.Min(_anchor, Text.Length), false);
        _caret = Boundary(Math.Min(_caret, Text.Length), false);
        OnTextChanged(new());
        OnSelectionChanged(new());
    }

    /// <summary>Measures a text prefix.</summary>
    /// <param name="text">The text prefix.</param>
    /// <returns>The prefix width.</returns>
    private double WidthOf(string text) => TextServices.Measure(text, FontSize).Width;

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
    private void MoveCaret(int position, bool extend)
    {
        _caret = position;
        if (!extend)
        {
            _anchor = position;
        }

        OnSelectionChanged(new());
        InvalidateVisual();
    }

    /// <summary>Finds an adjacent caret position or a collapsed selection edge.</summary>
    /// <param name="extend">Whether selection is extended.</param>
    /// <param name="forward">Whether navigation moves forward.</param>
    /// <returns>The safe target offset.</returns>
    private int HorizontalTarget(bool extend, bool forward)
    {
        if (!extend && SelectionLength > 0)
        {
            return forward ? SelectionStart + SelectionLength : SelectionStart;
        }

        return Boundary(Math.Clamp(_caret + (forward ? 1 : -1), 0, Text.Length), forward);
    }

    /// <summary>Finds the beginning of the current line.</summary>
    /// <param name="position">The current offset.</param>
    /// <returns>The line start.</returns>
    private int LineStart(int position) => position == 0 ? 0 : Text.LastIndexOf('\n', position - 1) + 1;

    /// <summary>Finds the end of the current line before its delimiter.</summary>
    /// <param name="position">The current offset.</param>
    /// <returns>The line end.</returns>
    private int LineEnd(int position)
    {
        var end = Text.IndexOf('\n', position);
        if (end < 0)
        {
            return Text.Length;
        }

        return end > 0 && Text[end - 1] == '\r' ? end - 1 : end;
    }

    /// <summary>Moves to an adjacent line at the same UTF-16 column.</summary>
    /// <param name="direction">The line direction.</param>
    /// <param name="extend">Whether to extend selection.</param>
    private void MoveVertical(int direction, bool extend)
    {
        var start = LineStart(_caret);
        var column = _caret - start;
        var end = LineEnd(_caret);
        var delimiterLength = Text.AsSpan(end).StartsWith("\r\n", StringComparison.Ordinal) ? "\r\n".Length : 1;
        var previous = start == 0 ? 0 : LineStart(start - 1);
        var next = direction < 0 ? previous : Math.Min(Text.Length, end + delimiterLength);
        MoveCaret(Boundary(Math.Min(LineEnd(next), next + column), false), extend);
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
            var available = Math.Max(0, MaxLength - Text.Length + length);
            if (value.Length > available)
            {
                var end = 0;
                foreach (var boundary in System.Globalization.StringInfo.ParseCombiningCharacters(value))
                {
                    if (boundary <= available)
                    {
                        end = boundary;
                    }
                }

                value = value[..end];
            }
        }

        var updated = string.Concat(Text.AsSpan(0, start), value, Text.AsSpan(start + length));
        SetCurrentValue(TextProperty, updated);
        MoveCaret(Boundary(start + value.Length, true), false);
    }
}

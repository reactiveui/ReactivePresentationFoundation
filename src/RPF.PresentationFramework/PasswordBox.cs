// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Windows.Input;
using RPF.Presentation;

namespace System.Windows.Controls;

/// <summary>Edits a single-line password with masked drawing and no bindable plaintext property.</summary>
/// <remarks>
/// Clipboard export, undo history, drag-and-drop and native IME composition are unsupported.
/// Retained characters use mutable storage; managed runtime memory is not guaranteed to be encrypted.
/// Reading Password creates a caller-owned immutable plaintext string.
/// </remarks>
public sealed partial class PasswordBox : Control
{
    /// <summary>Identifies the character used to conceal each UTF-16 password unit.</summary>
    public static readonly DependencyProperty PasswordCharProperty = DependencyProperty.Register(
        nameof(PasswordChar),
        typeof(char),
        typeof(PasswordBox),
        new FrameworkPropertyMetadata('\u25CF', FrameworkPropertyMetadataOptions.AffectsMeasure),
        static value => value is char);

    /// <summary>Identifies the maximum length of user-entered passwords.</summary>
    public static readonly DependencyProperty MaxLengthProperty = DependencyProperty.Register(
        nameof(MaxLength),
        typeof(int),
        typeof(PasswordBox),
        new(0),
        static value => value is int length && length >= 0);

    /// <summary>Identifies the caret brush.</summary>
    public static readonly DependencyProperty CaretBrushProperty = DependencyProperty.Register(nameof(CaretBrush), typeof(Brush), typeof(PasswordBox));

    /// <summary>Identifies the selection background brush.</summary>
    public static readonly DependencyProperty SelectionBrushProperty = DependencyProperty.Register(
        nameof(SelectionBrush),
        typeof(Brush),
        typeof(PasswordBox),
        new(new SolidColorBrush(Color.Parse("#FF4682E6"))));

    /// <summary>Identifies the selected mask foreground.</summary>
    public static readonly DependencyProperty SelectionTextBrushProperty = DependencyProperty.Register(nameof(SelectionTextBrush), typeof(Brush), typeof(PasswordBox), new(Brushes.White));

    /// <summary>Identifies the selection background opacity.</summary>
    public static readonly DependencyProperty SelectionOpacityProperty = DependencyProperty.Register(
        nameof(SelectionOpacity),
        typeof(double),
        typeof(PasswordBox),
        new(0.4),
        static value => value is double opacity && double.IsFinite(opacity) && opacity is >= 0 and <= 1);

    /// <summary>Identifies whether selection remains highlighted after focus leaves.</summary>
    public static readonly DependencyProperty IsInactiveSelectionHighlightEnabledProperty = DependencyProperty.Register(
        nameof(IsInactiveSelectionHighlightEnabled),
        typeof(bool),
        typeof(PasswordBox),
        new(false));

    /// <summary>Identifies whether the selection has keyboard focus.</summary>
    public static readonly DependencyProperty IsSelectionActiveProperty;

    /// <summary>Identifies a change to the secret characters.</summary>
    public static readonly RoutedEvent PasswordChangedEvent = EventManager.RegisterRoutedEvent(
        nameof(PasswordChanged),
        RoutingStrategy.Bubble,
        typeof(RoutedEventHandler),
        typeof(PasswordBox));

    /// <summary>The default content inset.</summary>
    private const double TextInset = 4;

    /// <summary>The line height relative to the font size.</summary>
    private const double LineHeightRatio = 1.4;

    /// <summary>The fraction used to choose the nearer masked boundary.</summary>
    private const double BoundaryMidpoint = 0.5;

    /// <summary>Authorizes the focus-dependent selection state.</summary>
    private static readonly DependencyPropertyKey IsSelectionActivePropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(IsSelectionActive),
        typeof(bool),
        typeof(PasswordBox),
        new(false));

    /// <summary>The single retained secret buffer.</summary>
    private readonly PasswordBuffer _password = new();

    /// <summary>The selection anchor.</summary>
    private int _anchor;

    /// <summary>The active UTF-16 insertion position.</summary>
    private int _caret;

    /// <summary>Whether a pointer selection gesture is active.</summary>
    private bool _selecting;

    /// <summary>The horizontal mask viewport offset.</summary>
    private double _horizontalOffset;

    /// <summary>Initializes independent default password chrome.</summary>
    static PasswordBox()
    {
        TextCursorQuery.Register(typeof(PasswordBox));
        IsSelectionActiveProperty = IsSelectionActivePropertyKey.DependencyProperty;
        InputMethod.IsInputMethodEnabledProperty.OverrideMetadata(typeof(PasswordBox), new(false));
        DefaultControlStyle.Register(typeof(PasswordBox), Brushes.Black, Brushes.White);
    }

    /// <summary>Gets or sets the password. Assignment bypasses MaxLength and resets selection to the end; null clears it.</summary>
    /// <remarks>This is deliberately not a dependency property. Each read creates a plaintext string whose lifetime the caller controls.</remarks>
    [global::System.Diagnostics.CodeAnalysis.AllowNull]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    [DefaultValue("")]
    public string Password
    {
        get
        {
            VerifyAccess();
            return new(_password.Characters);
        }

        set
        {
            VerifyAccess();
            var changed = _password.Replace(0, _password.Length, value.AsSpan());
            MoveCaret(_password.Length, false);
            PublishChange(changed);
        }
    }

    /// <summary>Gets an independent read-only secure-string snapshot which the caller must dispose.</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Security.SecureString SecurePassword
    {
        get
        {
            VerifyAccess();
            var snapshot = new Security.SecureString();
            try
            {
                foreach (var character in _password.Characters)
                {
                    snapshot.AppendChar(character);
                }

                snapshot.MakeReadOnly();
                return snapshot;
            }
            catch
            {
                snapshot.Dispose();
                throw;
            }
        }
    }

    /// <summary>Gets or sets the masking character.</summary>
    public char PasswordChar { get => (char)GetValue(PasswordCharProperty)!; set => SetValue(PasswordCharProperty, value); }

    /// <summary>Gets or sets the maximum UTF-16 user-input length, or zero for unlimited input within secure-string capacity.</summary>
    /// <remarks>Changing this value never truncates an existing password, and Password assignment bypasses this input limit.</remarks>
    [DefaultValue(0)]
    public int MaxLength { get => (int)GetValue(MaxLengthProperty)!; set => SetValue(MaxLengthProperty, value); }

    /// <summary>Gets or sets the caret brush, or null to use Foreground.</summary>
    public Brush? CaretBrush { get => (Brush?)GetValue(CaretBrushProperty); set => SetValue(CaretBrushProperty, value); }

    /// <summary>Gets or sets the selection background brush.</summary>
    public Brush? SelectionBrush { get => (Brush?)GetValue(SelectionBrushProperty); set => SetValue(SelectionBrushProperty, value); }

    /// <summary>Gets or sets the selected mask foreground brush.</summary>
    public Brush? SelectionTextBrush { get => (Brush?)GetValue(SelectionTextBrushProperty); set => SetValue(SelectionTextBrushProperty, value); }

    /// <summary>Gets or sets the selection background opacity between zero and one.</summary>
    public double SelectionOpacity { get => (double)GetValue(SelectionOpacityProperty)!; set => SetValue(SelectionOpacityProperty, value); }

    /// <summary>Gets or sets whether an unfocused selection is highlighted.</summary>
    public bool IsInactiveSelectionHighlightEnabled { get => (bool)GetValue(IsInactiveSelectionHighlightEnabledProperty)!; set => SetValue(IsInactiveSelectionHighlightEnabledProperty, value); }

    /// <summary>Gets whether this control has keyboard focus.</summary>
    public bool IsSelectionActive => (bool)GetValue(IsSelectionActiveProperty)!;

    /// <summary>Gets the first selected offset.</summary>
    private int SelectionStart => Math.Min(_anchor, _caret);

    /// <summary>Gets the selected UTF-16 length.</summary>
    private int SelectionLength => Math.Abs(_anchor - _caret);

    /// <summary>Gets the single-line height.</summary>
    private double LineHeight => FontSize * LineHeightRatio;

    /// <summary>Removes all password characters.</summary>
    public void Clear()
    {
        VerifyAccess();
        Password = string.Empty;
    }

    /// <summary>Selects all password characters without exposing their contents.</summary>
    public void SelectAll()
    {
        VerifyAccess();
        _anchor = 0;
        MoveCaret(_password.Length, true);
    }

    /// <summary>Replaces the selection with Unicode clipboard text, respecting MaxLength and excluding control characters.</summary>
    public void Paste()
    {
        VerifyAccess();
        _ = Insert(Clipboard.GetText());
    }

    /// <inheritdoc/>
    protected override Automation.Peers.AutomationPeer? OnCreateAutomationPeer() => new Automation.Peers.PasswordBoxAutomationPeer(this);

    /// <inheritdoc/>
    protected override Size MeasureOverride(Size constraint) => new(
        TextServices.MeasureFormatted(Mask(), FontSize, MaskTypeface()).Width + TextInset + TextInset + Padding.Left + Padding.Right,
        LineHeight + TextInset + TextInset + Padding.Top + Padding.Bottom);

    /// <inheritdoc/>
    protected override void OnRender(DrawingContext drawingContext)
    {
        VerifyAccess();
        drawingContext.DrawRectangle(Background ?? Brushes.White, new(Foreground, 1), new(0, 0, RenderSize.Width, RenderSize.Height));
        var mask = Mask();
        var left = TextInset + Padding.Left;
        var top = TextInset + Padding.Top;
        var width = Math.Max(0, RenderSize.Width - left - TextInset - Padding.Right);
        var caretX = WidthOf(mask.AsSpan(0, _caret));
        _horizontalOffset = Math.Clamp(_horizontalOffset, Math.Max(0, caretX - Math.Max(1, width) + 1), caretX);
        drawingContext.PushClip(new Rect(left, top, width, Math.Max(0, RenderSize.Height - top - TextInset - Padding.Bottom)));
        var selected = SelectionLength > 0 && (IsSelectionActive || IsInactiveSelectionHighlightEnabled);
        if (selected)
        {
            var selectionX = WidthOf(mask.AsSpan(0, SelectionStart));
            var selectionWidth = WidthOf(mask.AsSpan(SelectionStart, SelectionLength));
            drawingContext.DrawRectangle(SelectionBackground(), null, new(left + selectionX - _horizontalOffset, top, selectionWidth, LineHeight));
        }

        drawingContext.DrawText(FormatMask(mask, Foreground), new(left - _horizontalOffset, top));
        if (selected && SelectionTextBrush is { } selectionForeground)
        {
            var selectionX = WidthOf(mask.AsSpan(0, SelectionStart));
            drawingContext.DrawText(FormatMask(mask.Substring(SelectionStart, SelectionLength), selectionForeground), new(left + selectionX - _horizontalOffset, top));
        }

        if (IsKeyboardFocused)
        {
            drawingContext.DrawRectangle(CaretBrush ?? Foreground, null, new(left + caretX - _horizontalOffset, top, 1, LineHeight));
        }

        drawingContext.Pop();
    }

    /// <inheritdoc/>
    protected override void OnTextInput(TextCompositionEventArgs e)
    {
        VerifyAccess();
        base.OnTextInput(e);
        if (e.Handled || !IsEnabled)
        {
            return;
        }

        e.Handled = Insert(e.Text);
    }

    /// <inheritdoc/>
    protected override void OnKeyDown(KeyEventArgs e)
    {
        VerifyAccess();
        base.OnKeyDown(e);
        if (e.Handled || !IsEnabled)
        {
            return;
        }

        var shift = (e.Modifiers & Input.ModifierKeys.Shift) != 0;
        var control = (e.Modifiers & Input.ModifierKeys.Control) != 0;
        if (HandleShortcut(e.Key, shift, control))
        {
            e.Handled = true;
            return;
        }

        var target = NavigationTarget(e.Key, shift);
        if (target is { } position)
        {
            MoveCaret(position, shift);
            e.Handled = true;
            return;
        }

        if (e.Key is not (Input.Key.Back or Input.Key.Delete))
        {
            return;
        }

        Delete(e.Key == Input.Key.Back);
        e.Handled = true;
    }

    /// <inheritdoc/>
    protected override void OnPointerPressed(Point position)
    {
        VerifyAccess();
        base.OnPointerPressed(position);
        _selecting = true;
        MoveCaret(HitOffset(position), (Input.Keyboard.Modifiers & Input.ModifierKeys.Shift) != 0);
    }

    /// <inheritdoc/>
    protected override void OnPointerMoved(Point position)
    {
        VerifyAccess();
        base.OnPointerMoved(position);
        if (!_selecting)
        {
            return;
        }

        MoveCaret(HitOffset(position), true);
    }

    /// <inheritdoc/>
    protected override void OnPointerReleased(Point position)
    {
        VerifyAccess();
        base.OnPointerReleased(position);
        if (!_selecting)
        {
            return;
        }

        _selecting = false;
        if (!IsEnabled)
        {
            return;
        }

        MoveCaret(HitOffset(position), true);
    }

    /// <inheritdoc/>
    protected override void OnGotKeyboardFocus(KeyboardFocusChangedEventArgs e)
    {
        VerifyAccess();
        base.OnGotKeyboardFocus(e);
        SetValue(IsSelectionActivePropertyKey, true);
    }

    /// <inheritdoc/>
    protected override void OnLostKeyboardFocus(KeyboardFocusChangedEventArgs e)
    {
        VerifyAccess();
        base.OnLostKeyboardFocus(e);
        _selecting = false;
        SetValue(IsSelectionActivePropertyKey, false);
    }

    /// <summary>Creates mask text without materializing secret characters.</summary>
    /// <returns>The concealed UTF-16 run.</returns>
    private string Mask() => new(PasswordChar, _password.Length);

    /// <summary>Measures only mask characters.</summary>
    /// <param name="mask">The concealed prefix.</param>
    /// <returns>The measured width.</returns>
    private double WidthOf(ReadOnlySpan<char> mask) => TextServices.MeasureFormatted(new(mask), FontSize, MaskTypeface()).Width;

    /// <summary>Resolves the current control font without retaining a stale mask typeface.</summary>
    /// <returns>The requested font face.</returns>
    private Typeface MaskTypeface() => new(FontFamily, FontStyle, FontWeight, FontStretch);

    /// <summary>Formats only concealed characters with the current control font.</summary>
    /// <param name="mask">The mask run.</param>
    /// <param name="foreground">The run foreground.</param>
    /// <returns>The retained mask descriptor.</returns>
    private FormattedText FormatMask(string mask, Brush foreground) => new(mask, Globalization.CultureInfo.CurrentCulture, FlowDirection.LeftToRight, MaskTypeface(), FontSize, foreground);

    /// <summary>Applies selection opacity to a supported solid selection brush.</summary>
    /// <returns>The selection brush.</returns>
    private Brush? SelectionBackground() => SelectionBrush is SolidColorBrush brush
        ? new SolidColorBrush(brush.Color) { Opacity = brush.Opacity * SelectionOpacity }
        : SelectionBrush;

    /// <summary>Finds a complete text-element boundary from masked glyph positions.</summary>
    /// <param name="position">The local pointer position.</param>
    /// <returns>The nearest safe insertion offset.</returns>
    private int HitOffset(Point position)
    {
        var mask = Mask();
        var x = position.X - TextInset - Padding.Left + _horizontalOffset;
        var previous = 0;
        while (previous < _password.Length)
        {
            var next = _password.Boundary(previous + 1, true);
            if (x < (WidthOf(mask.AsSpan(0, previous)) + WidthOf(mask.AsSpan(0, next))) * BoundaryMidpoint)
            {
                return previous;
            }

            previous = next;
        }

        return previous;
    }

    /// <summary>Moves the caret and optionally retains the selection anchor.</summary>
    /// <param name="position">The safe insertion position.</param>
    /// <param name="extend">Whether to extend the selection.</param>
    private void MoveCaret(int position, bool extend)
    {
        VerifyAccess();
        _caret = position;
        if (!extend)
        {
            _anchor = position;
        }

        InvalidateVisual();
    }

    /// <summary>Removes a selection or adjacent complete text element.</summary>
    /// <param name="backwards">Whether to remove before the caret.</param>
    private void Delete(bool backwards)
    {
        VerifyAccess();
        if (SelectionLength == 0)
        {
            _anchor = _password.Boundary(_caret + (backwards ? -1 : 1), !backwards);
        }

        ReplaceSelection([]);
    }

    /// <summary>Filters committed or pasted input in temporary mutable storage.</summary>
    /// <param name="value">The incoming text.</param>
    /// <returns>Whether the input contains accepted single-line characters, even when the length limit blocks insertion.</returns>
    private bool Insert(string value)
    {
        VerifyAccess();
        var filtered = new char[value.Length];
        try
        {
            var count = 0;
            foreach (var character in value)
            {
                if (!char.IsControl(character))
                {
                    filtered[count] = character;
                    count++;
                }
            }

            if (count == 0)
            {
                return false;
            }

            var capacity = MaxLength == 0 ? PasswordBuffer.MaximumLength : Math.Min(MaxLength, PasswordBuffer.MaximumLength);
            var available = Math.Max(0, capacity - _password.Length + SelectionLength);
            var accepted = 0;
            while (accepted < count)
            {
                var next = accepted + Globalization.StringInfo.GetNextTextElementLength(filtered.AsSpan(accepted, count - accepted));
                if (next > available)
                {
                    break;
                }

                accepted = next;
            }

            if (accepted > 0)
            {
                ReplaceSelection(filtered.AsSpan(0, accepted));
            }

            return true;
        }
        finally
        {
            PasswordBuffer.Wipe(filtered);
        }
    }

    /// <summary>Replaces selected characters and publishes an atomic change.</summary>
    /// <param name="value">The incoming characters.</param>
    private void ReplaceSelection(ReadOnlySpan<char> value)
    {
        VerifyAccess();
        var start = SelectionStart;
        var changed = _password.Replace(start, SelectionLength, value);
        MoveCaret(_password.Boundary(start + value.Length, true), false);
        PublishChange(changed);
    }

    /// <summary>Publishes a password change without including secret characters in its arguments.</summary>
    /// <param name="e">The routed notification.</param>
    private void OnPasswordChanged(RoutedEventArgs e)
    {
        VerifyAccess();
        ArgumentNullException.ThrowIfNull(e);
        e.RoutedEvent = PasswordChangedEvent;
        e.Source = this;
        RaiseEvent(e);
    }

    /// <summary>Invalidates geometry and raises one routed notification for an actual change.</summary>
    /// <param name="changed">Whether characters changed.</param>
    private void PublishChange(bool changed)
    {
        if (!changed)
        {
            return;
        }

        InvalidateMeasure();
        OnPasswordChanged(new());
    }

    /// <summary>Handles clipboard and select-all shortcuts without exporting secrets.</summary>
    /// <param name="key">The physical key.</param>
    /// <param name="shift">Whether Shift is held.</param>
    /// <param name="control">Whether Control is held.</param>
    /// <returns>Whether the shortcut is consumed.</returns>
    private bool HandleShortcut(Key key, bool shift, bool control)
    {
        if (shift && key == Input.Key.Delete)
        {
            return true;
        }

        if (control)
        {
            return HandleControlShortcut(key);
        }

        if (!shift || key != Input.Key.Insert)
        {
            return false;
        }

        Paste();
        return true;
    }

    /// <summary>Handles Control shortcuts and consumes copy or cut attempts.</summary>
    /// <param name="key">The physical key.</param>
    /// <returns>Whether the key is consumed.</returns>
    private bool HandleControlShortcut(Key key)
    {
        if (key == Input.Key.A)
        {
            SelectAll();
            return true;
        }

        if (key == Input.Key.V)
        {
            Paste();
            return true;
        }

        return key is Input.Key.C or Input.Key.X or Input.Key.Insert;
    }

    /// <summary>Finds a navigation destination without splitting a text element.</summary>
    /// <param name="key">The physical key.</param>
    /// <param name="shift">Whether selection is extended.</param>
    /// <returns>The safe position, or null for another key.</returns>
    private int? NavigationTarget(Key key, bool shift) => key switch
    {
        Input.Key.Left => HorizontalTarget(shift, FlowDirection == FlowDirection.RightToLeft),
        Input.Key.Right => HorizontalTarget(shift, FlowDirection != FlowDirection.RightToLeft),
        Input.Key.Home => 0,
        Input.Key.End => _password.Length,
        _ => null,
    };

    /// <summary>Finds an adjacent boundary or collapses the current selection.</summary>
    /// <param name="extend">Whether selection is extended.</param>
    /// <param name="forward">Whether navigation moves toward the end.</param>
    /// <returns>The safe insertion offset.</returns>
    private int HorizontalTarget(bool extend, bool forward)
    {
        if (!extend && SelectionLength > 0)
        {
            return forward ? SelectionStart + SelectionLength : SelectionStart;
        }

        return _password.Boundary(_caret + (forward ? 1 : -1), forward);
    }
}

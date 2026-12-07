// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Input;

namespace System.Windows.Controls.Primitives;

#nullable disable

/// <summary>Provides the editing, selection, undo and scrolling surface shared by text editing controls.</summary>
public partial class TextBoxBase
{
    /// <summary>Identifies whether return inserts a new line. As in WPF this is <see cref="KeyboardNavigation.AcceptsReturnProperty"/> with this class as an owner.</summary>
    public static readonly DependencyProperty AcceptsReturnProperty = KeyboardNavigation.AcceptsReturnProperty.AddOwner(typeof(TextBoxBase));

    /// <summary>Identifies whether a drag selects whole words.</summary>
    public static readonly DependencyProperty AutoWordSelectionProperty = DependencyProperty.Register(
        nameof(AutoWordSelection),
        typeof(bool),
        typeof(TextBoxBase),
        new FrameworkPropertyMetadata(false));

    /// <summary>Identifies the brush of the caret.</summary>
    public static readonly DependencyProperty CaretBrushProperty = DependencyProperty.Register(nameof(CaretBrush), typeof(Brush), typeof(TextBoxBase), new FrameworkPropertyMetadata(null));

    /// <summary>Identifies whether the selection is highlighted while the control is not focused.</summary>
    public static readonly DependencyProperty IsInactiveSelectionHighlightEnabledProperty = DependencyProperty.Register(
        nameof(IsInactiveSelectionHighlightEnabled),
        typeof(bool),
        typeof(TextBoxBase),
        new FrameworkPropertyMetadata(false));

    /// <summary>Identifies whether the caret is shown in a read-only control.</summary>
    public static readonly DependencyProperty IsReadOnlyCaretVisibleProperty = DependencyProperty.Register(
        nameof(IsReadOnlyCaretVisible),
        typeof(bool),
        typeof(TextBoxBase),
        new FrameworkPropertyMetadata(false));

    /// <summary>Identifies whether the selection is active.</summary>
    public static readonly DependencyProperty IsSelectionActiveProperty;

    /// <summary>Identifies whether undo is enabled.</summary>
    public static readonly DependencyProperty IsUndoEnabledProperty = DependencyProperty.Register(nameof(IsUndoEnabled), typeof(bool), typeof(TextBoxBase), new FrameworkPropertyMetadata(true));

    /// <summary>Identifies the brush that paints the selection.</summary>
    public static readonly DependencyProperty SelectionBrushProperty = DependencyProperty.Register(
        nameof(SelectionBrush),
        typeof(Brush),
        typeof(TextBoxBase),
        new FrameworkPropertyMetadata(SystemColors.HighlightBrush));

    /// <summary>Identifies the opacity of the selection brush.</summary>
    public static readonly DependencyProperty SelectionOpacityProperty = DependencyProperty.Register(
        nameof(SelectionOpacity),
        typeof(double),
        typeof(TextBoxBase),
        new FrameworkPropertyMetadata(DefaultSelectionOpacity));

    /// <summary>Identifies the brush that paints selected text.</summary>
    public static readonly DependencyProperty SelectionTextBrushProperty = DependencyProperty.Register(
        nameof(SelectionTextBrush),
        typeof(Brush),
        typeof(TextBoxBase),
        new FrameworkPropertyMetadata(SystemColors.HighlightTextBrush));

    /// <summary>Identifies the maximum number of retained undo units.</summary>
    public static readonly DependencyProperty UndoLimitProperty = DependencyProperty.Register(
        nameof(UndoLimit),
        typeof(int),
        typeof(TextBoxBase),
        new FrameworkPropertyMetadata(UnlimitedUndo),
        static value => value is int limit && limit >= UnlimitedUndo);

    /// <summary>Defines the default selection opacity.</summary>
    private const double DefaultSelectionOpacity = 0.4;

    /// <summary>Defines the undo limit that retains every unit.</summary>
    private const int UnlimitedUndo = -1;

    /// <summary>Defines the distance scrolled by a horizontal line command.</summary>
    private const double HorizontalLineScrollAmount = 16;

    /// <summary>Defines the line height relative to the font size when a derived control supplies none.</summary>
    private const double DefaultLineHeightRatio = 1.4;

    /// <summary>Authorizes the focus-dependent selection state.</summary>
    private static readonly DependencyPropertyKey IsSelectionActivePropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(IsSelectionActive),
        typeof(bool),
        typeof(TextBoxBase),
        new FrameworkPropertyMetadata(false));

    /// <summary>Stores the lazily created spell-check settings.</summary>
    private SpellCheck _spellCheck;

    /// <summary>Stores the horizontal scroll offset.</summary>
    private double _horizontalOffset;

    /// <summary>Stores the vertical scroll offset.</summary>
    private double _verticalOffset;

    /// <summary>Stores the nesting depth of change blocks.</summary>
    private int _changeBlockDepth;

    /// <summary>Initializes static state.</summary>
    static TextBoxBase()
    {
        IsSelectionActiveProperty = IsSelectionActivePropertyKey.DependencyProperty;
        AllowDropProperty.OverrideMetadata(typeof(TextBoxBase), new FrameworkPropertyMetadata(true, FrameworkPropertyMetadataOptions.Inherits));
        TextCursorQuery.Register(typeof(TextBoxBase));
        RegisterClipboardCommands();
        RegisterEditingCommands();
        RegisterSpellingCommands();
    }

    /// <summary>Gets or sets whether return inserts a new line.</summary>
    public bool AcceptsReturn
    {
        get => (bool)GetValue(AcceptsReturnProperty);
        set => SetValue(AcceptsReturnProperty, value);
    }

    /// <summary>Gets or sets whether a drag selects whole words.</summary>
    public bool AutoWordSelection
    {
        get => (bool)GetValue(AutoWordSelectionProperty);
        set => SetValue(AutoWordSelectionProperty, value);
    }

    /// <summary>Gets whether the latest edit can be undone.</summary>
    public bool CanUndo => CanUndoCore;

    /// <summary>Gets whether an undone edit can be redone.</summary>
    public bool CanRedo => CanRedoCore;

    /// <summary>Gets or sets the brush of the caret.</summary>
    public Brush CaretBrush
    {
        get => (Brush)GetValue(CaretBrushProperty);
        set => SetValue(CaretBrushProperty, value);
    }

    /// <summary>Gets the height of the scrollable content.</summary>
    public double ExtentHeight => GetLayoutRounder().RoundY(ExtentSize.Height);

    /// <summary>Gets the width of the scrollable content.</summary>
    public double ExtentWidth => GetLayoutRounder().RoundX(ExtentSize.Width);

    /// <summary>Gets the horizontal scroll offset.</summary>
    public double HorizontalOffset => HorizontalOffsetCore;

    /// <summary>Gets or sets whether the selection is highlighted while the control is not focused.</summary>
    public bool IsInactiveSelectionHighlightEnabled
    {
        get => (bool)GetValue(IsInactiveSelectionHighlightEnabledProperty);
        set => SetValue(IsInactiveSelectionHighlightEnabledProperty, value);
    }

    /// <summary>Gets or sets whether the caret is shown in a read-only control.</summary>
    public bool IsReadOnlyCaretVisible
    {
        get => (bool)GetValue(IsReadOnlyCaretVisibleProperty);
        set => SetValue(IsReadOnlyCaretVisibleProperty, value);
    }

    /// <summary>Gets whether the selection is active.</summary>
    public bool IsSelectionActive => (bool)GetValue(IsSelectionActiveProperty);

    /// <summary>Gets or sets whether undo is enabled.</summary>
    public bool IsUndoEnabled
    {
        get => (bool)GetValue(IsUndoEnabledProperty);
        set => SetValue(IsUndoEnabledProperty, value);
    }

    /// <summary>Gets or sets the brush that paints the selection.</summary>
    public Brush SelectionBrush
    {
        get => (Brush)GetValue(SelectionBrushProperty);
        set => SetValue(SelectionBrushProperty, value);
    }

    /// <summary>Gets or sets the opacity of the selection brush.</summary>
    public double SelectionOpacity
    {
        get => (double)GetValue(SelectionOpacityProperty);
        set => SetValue(SelectionOpacityProperty, value);
    }

    /// <summary>Gets or sets the brush that paints selected text.</summary>
    public Brush SelectionTextBrush
    {
        get => (Brush)GetValue(SelectionTextBrushProperty);
        set => SetValue(SelectionTextBrushProperty, value);
    }

    /// <summary>Gets the spell-check settings of the control.</summary>
    public SpellCheck SpellCheck => _spellCheck ??= new(this);

    /// <summary>Gets or sets the maximum number of retained undo units, or -1 for no limit.</summary>
    public int UndoLimit
    {
        get => (int)GetValue(UndoLimitProperty);
        set => SetValue(UndoLimitProperty, value);
    }

    /// <summary>Gets the vertical scroll offset.</summary>
    public double VerticalOffset => VerticalOffsetCore;

    /// <summary>Gets the height of the visible content area.</summary>
    public double ViewportHeight => ViewportSize.Height;

    /// <summary>Gets the width of the visible content area.</summary>
    public double ViewportWidth => ViewportSize.Width;

    /// <summary>Gets whether a change block is open.</summary>
    internal bool IsInChangeBlock => _changeBlockDepth > 0;

    /// <summary>Gets or sets whether the open change block already recorded its undo unit.</summary>
    internal bool ChangeBlockRecordedUndo { get; set; }

    /// <summary>Gets whether the latest edit can be undone.</summary>
    internal virtual bool CanUndoCore => false;

    /// <summary>Gets whether an undone edit can be redone.</summary>
    internal virtual bool CanRedoCore => false;

    /// <summary>Gets the size of the scrollable content.</summary>
    internal virtual Size ExtentSize => ViewportSize;

    /// <summary>Gets the size of the visible content area.</summary>
    internal virtual Size ViewportSize => RenderSize;

    /// <summary>Gets the distance scrolled by a vertical line command.</summary>
    internal virtual double ScrollLineHeight => FontSize * DefaultLineHeightRatio;

    /// <summary>Gets the scroll viewer that scrolls the text of a templated control, or null when the control scrolls its own text.</summary>
    internal virtual ScrollViewer ScrollHostCore => null;

    /// <summary>Gets the current horizontal offset.</summary>
    internal virtual double HorizontalOffsetCore => _horizontalOffset;

    /// <summary>Gets the current vertical offset.</summary>
    internal virtual double VerticalOffsetCore => _verticalOffset;

    /// <summary>Appends text to the end of the content.</summary>
    /// <param name="textData">The text to append.</param>
    public void AppendText(string textData)
    {
        ArgumentNullException.ThrowIfNull(textData);
        VerifyAccess();
        AppendTextCore(textData);
    }

    /// <summary>Begins a change block that groups edits into one undo unit.</summary>
    public void BeginChange()
    {
        VerifyAccess();
        if (_changeBlockDepth == 0)
        {
            ChangeBlockRecordedUndo = false;
        }

        _changeBlockDepth++;
    }

    /// <summary>Copies the selection to the clipboard.</summary>
    public void Copy()
    {
        VerifyAccess();
        CopyCore();
    }

    /// <summary>Copies the selection to the clipboard and removes it.</summary>
    public void Cut()
    {
        VerifyAccess();
        CutCore();
    }

    /// <summary>Opens a change block that closes when the returned object is disposed.</summary>
    /// <returns>An object that ends the change block.</returns>
    public IDisposable DeclareChangeBlock()
    {
        BeginChange();
        return new ChangeBlock(this);
    }

    /// <summary>Ends the innermost change block.</summary>
    public void EndChange()
    {
        VerifyAccess();
        if (_changeBlockDepth == 0)
        {
            throw new InvalidOperationException("There is no open change block.");
        }

        _changeBlockDepth--;
        if (_changeBlockDepth != 0)
        {
            return;
        }

        CompleteChangeBlock();
    }

    /// <summary>Scrolls up by one line.</summary>
    public void LineUp() => ScrollTo(_horizontalOffset, _verticalOffset - ScrollLineHeight);

    /// <summary>Scrolls down by one line.</summary>
    public void LineDown() => ScrollTo(_horizontalOffset, _verticalOffset + ScrollLineHeight);

    /// <summary>Scrolls left by one line.</summary>
    public void LineLeft() => ScrollTo(_horizontalOffset - HorizontalLineScrollAmount, _verticalOffset);

    /// <summary>Scrolls right by one line.</summary>
    public void LineRight() => ScrollTo(_horizontalOffset + HorizontalLineScrollAmount, _verticalOffset);

    /// <summary>Prevents later edits from merging into the current undo unit.</summary>
    public void LockCurrentUndoUnit()
    {
        VerifyAccess();
        CloseUndoUnit();
    }

    /// <summary>Scrolls up by one viewport.</summary>
    public void PageUp() => ScrollTo(_horizontalOffset, _verticalOffset - ViewportHeight);

    /// <summary>Scrolls down by one viewport.</summary>
    public void PageDown() => ScrollTo(_horizontalOffset, _verticalOffset + ViewportHeight);

    /// <summary>Scrolls left by one viewport.</summary>
    public void PageLeft() => ScrollTo(_horizontalOffset - ViewportWidth, _verticalOffset);

    /// <summary>Scrolls right by one viewport.</summary>
    public void PageRight() => ScrollTo(_horizontalOffset + ViewportWidth, _verticalOffset);

    /// <summary>Replaces the selection with clipboard content.</summary>
    public void Paste()
    {
        VerifyAccess();
        PasteCore();
    }

    /// <summary>Restores the next undone edit.</summary>
    /// <returns>Whether an edit was restored.</returns>
    public bool Redo()
    {
        VerifyAccess();
        if (!CanRedoCore)
        {
            return false;
        }

        VerifyHistoryAccess();
        return RedoCore();
    }

    /// <summary>Selects all content.</summary>
    public void SelectAll()
    {
        VerifyAccess();
        SelectAllCore();
    }

    /// <summary>Scrolls to the end of the content.</summary>
    public void ScrollToEnd() => ScrollTo(double.MaxValue, double.MaxValue);

    /// <summary>Scrolls to the start of the content.</summary>
    public void ScrollToHome() => ScrollTo(0, 0);

    /// <summary>Scrolls to a horizontal offset.</summary>
    /// <param name="offset">The horizontal offset.</param>
    public void ScrollToHorizontalOffset(double offset)
    {
        if (double.IsNaN(offset))
        {
            throw new ArgumentOutOfRangeException(nameof(offset));
        }

        ScrollToHorizontalOffsetCore(offset);
    }

    /// <summary>Scrolls to a vertical offset.</summary>
    /// <param name="offset">The vertical offset.</param>
    public void ScrollToVerticalOffset(double offset)
    {
        if (double.IsNaN(offset))
        {
            throw new ArgumentOutOfRangeException(nameof(offset));
        }

        ScrollToVerticalOffsetCore(offset);
    }

    /// <summary>Restores the latest undone state.</summary>
    /// <returns>Whether an edit was undone.</returns>
    public bool Undo()
    {
        VerifyAccess();
        VerifyHistoryAccess();
        return UndoCore();
    }

    /// <summary>Scrolls to a horizontal offset.</summary>
    /// <param name="offset">The requested offset.</param>
    internal virtual void ScrollToHorizontalOffsetCore(double offset) => ScrollTo(offset, _verticalOffset);

    /// <summary>Scrolls to a vertical offset.</summary>
    /// <param name="offset">The requested offset.</param>
    internal virtual void ScrollToVerticalOffsetCore(double offset) => ScrollTo(_horizontalOffset, offset);

    /// <summary>Appends text to the content.</summary>
    /// <param name="text">The text to append.</param>
    internal virtual void AppendTextCore(string text)
    {
    }

    /// <summary>Copies the selection to the clipboard.</summary>
    internal virtual void CopyCore()
    {
    }

    /// <summary>Copies the selection to the clipboard and removes it.</summary>
    internal virtual void CutCore()
    {
    }

    /// <summary>Replaces the selection with clipboard content.</summary>
    internal virtual void PasteCore()
    {
    }

    /// <summary>Selects all content.</summary>
    internal virtual void SelectAllCore()
    {
    }

    /// <summary>Restores the latest undone state.</summary>
    /// <returns>Whether an edit was undone.</returns>
    internal virtual bool UndoCore() => false;

    /// <summary>Restores the next undone edit.</summary>
    /// <returns>Whether an edit was restored.</returns>
    internal virtual bool RedoCore() => false;

    /// <summary>Closes the current undo unit.</summary>
    internal virtual void CloseUndoUnit()
    {
    }

    /// <summary>Reacts to a change of the scroll offsets.</summary>
    internal virtual void OnScrollOffsetsChanged() => InvalidateVisual();

    /// <summary>Moves the text box to the common state that its properties represent, with a read only state instead of the pressed state of a button, and to its focus state.</summary>
    /// <param name="useTransitions">Whether the state change should use transitions.</param>
    internal override void ChangeVisualState(bool useTransitions)
    {
        _ = VisualStateManager.GoToState(this, GetCommonState(), useTransitions);
        _ = VisualStateManager.GoToState(this, IsKeyboardFocused ? VisualStates.StateFocused : VisualStates.StateUnfocused, useTransitions);
        base.ChangeVisualState(useTransitions);
    }

    /// <summary>Scrolls to offsets limited to the scrollable range.</summary>
    /// <param name="horizontal">The requested horizontal offset.</param>
    /// <param name="vertical">The requested vertical offset.</param>
    internal void ScrollTo(double horizontal, double vertical)
    {
        VerifyAccess();
        var extent = ExtentSize;
        var viewport = ViewportSize;
        horizontal = Math.Clamp(horizontal, 0, Math.Max(0, extent.Width - viewport.Width));
        vertical = Math.Clamp(vertical, 0, Math.Max(0, extent.Height - viewport.Height));
        if (ScrollHostCore is { } host)
        {
            host.ScrollToHorizontalOffset(horizontal);
            host.ScrollToVerticalOffset(vertical);
            return;
        }

        if (Math.Abs(horizontal - _horizontalOffset) <= double.Epsilon && Math.Abs(vertical - _verticalOffset) <= double.Epsilon)
        {
            return;
        }

        _horizontalOffset = horizontal;
        _verticalOffset = vertical;
        OnScrollOffsetsChanged();
    }

    /// <summary>Moves the text box to its visual state when a property that the state depends on changed.</summary>
    /// <param name="e">The property change.</param>
    protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
    {
        base.OnPropertyChanged(e);
        NotifySpellProperty(e.Property);
        if (IsCommandStateProperty(e.Property))
        {
            System.Windows.Input.CommandManager.InvalidateRequerySuggested();
        }

        if (IsSelectionAppearanceProperty(e.Property))
        {
            InvalidateSelectionAppearance();
        }

        if (e.Property != IsEnabledProperty && e.Property != IsMouseOverProperty && e.Property != IsReadOnlyProperty)
        {
            return;
        }

        UpdateVisualState();
    }

    /// <summary>Tracks that the selection became active.</summary>
    /// <param name="e">The focus change.</param>
    protected override void OnGotKeyboardFocus(KeyboardFocusChangedEventArgs e)
    {
        base.OnGotKeyboardFocus(e);
        SetValue(IsSelectionActivePropertyKey, IsKeyboardFocused);
    }

    /// <summary>Tracks that the selection became inactive.</summary>
    /// <param name="e">The focus change.</param>
    protected override void OnLostKeyboardFocus(KeyboardFocusChangedEventArgs e)
    {
        base.OnLostKeyboardFocus(e);
        SetValue(IsSelectionActivePropertyKey, IsKeyboardFocused);
    }

    /// <summary>Gets the name of the common state that the properties of the text box represent.</summary>
    /// <returns>The name of the state.</returns>
    private string GetCommonState()
    {
        if (!IsEnabled)
        {
            return VisualStates.StateDisabled;
        }

        if (IsReadOnly)
        {
            return VisualStates.StateReadOnly;
        }

        return IsMouseOver ? VisualStates.StateMouseOver : VisualStates.StateNormal;
    }

    /// <summary>Ends a change block when disposed.</summary>
    private sealed class ChangeBlock : IDisposable
    {
        /// <summary>Stores the owning control.</summary>
        private readonly TextBoxBase _owner;

        /// <summary>Tracks whether the block already ended.</summary>
        private bool _disposed;

        /// <summary>Initializes a new instance of the <see cref="ChangeBlock"/> class.</summary>
        /// <param name="owner">The owning control.</param>
        internal ChangeBlock(TextBoxBase owner) => _owner = owner;

        /// <inheritdoc/>
        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            _owner.EndChange();
        }
    }
}

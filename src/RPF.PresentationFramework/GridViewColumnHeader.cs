// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;
using System.Windows.Automation.Peers;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;

namespace System.Windows.Controls;

/// <summary>Represents the header of a <see cref="GridViewColumn"/>.</summary>
/// <remarks>
/// A normal header hosts a gripper at its right edge that resizes the column; a double click on the gripper returns the column to automatic width.
/// Dragging a header to reorder columns and the floating header of the WPF header are not implemented.
/// </remarks>
public class GridViewColumnHeader : ButtonBase
{
    /// <summary>Identifies the <see cref="Column"/> dependency property.</summary>
    public static readonly DependencyProperty ColumnProperty;

    /// <summary>Identifies the <see cref="Role"/> dependency property.</summary>
    public static readonly DependencyProperty RoleProperty;

    /// <summary>Authorizes updates to the column.</summary>
    internal static readonly DependencyPropertyKey ColumnPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(Column),
        typeof(GridViewColumn),
        typeof(GridViewColumnHeader),
        new FrameworkPropertyMetadata(null));

    /// <summary>Authorizes updates to the role.</summary>
    internal static readonly DependencyPropertyKey RolePropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(Role),
        typeof(GridViewColumnHeaderRole),
        typeof(GridViewColumnHeader),
        new FrameworkPropertyMetadata(GridViewColumnHeaderRole.Normal, static (d, _) => ((GridViewColumnHeader)d).EnsureGripper()));

    /// <summary>Stores the width of the resize gripper.</summary>
    private const double GripperWidth = 8;

    /// <summary>Stores the horizontal content padding.</summary>
    private const double HorizontalPadding = 6;

    /// <summary>Stores the click count that resets a column width.</summary>
    private const int DoubleClickCount = 2;

    /// <summary>Stores the resize gripper.</summary>
    private Thumb? _gripper;

    /// <summary>Stores the requested column width when a resize began.</summary>
    private double _originalWidth = double.NaN;

    /// <summary>Initializes static members of the <see cref="GridViewColumnHeader"/> class.</summary>
    static GridViewColumnHeader()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(GridViewColumnHeader), new FrameworkPropertyMetadata(typeof(GridViewColumnHeader)));
        ColumnProperty = ColumnPropertyKey.DependencyProperty;
        RoleProperty = RolePropertyKey.DependencyProperty;
        FocusableProperty.OverrideMetadata(typeof(GridViewColumnHeader), new FrameworkPropertyMetadata(false));
        PaddingProperty.OverrideMetadata(typeof(GridViewColumnHeader), new FrameworkPropertyMetadata(new Thickness(HorizontalPadding, 0, HorizontalPadding, 0)));
    }

    /// <summary>Initializes a new instance of the <see cref="GridViewColumnHeader"/> class.</summary>
    public GridViewColumnHeader() => EnsureGripper();

    /// <summary>Gets the column that the header describes.</summary>
    public GridViewColumn? Column => (GridViewColumn?)GetValue(ColumnProperty);

    /// <summary>Gets the role of the header.</summary>
    public GridViewColumnHeaderRole Role => (GridViewColumnHeaderRole)GetValue(RoleProperty)!;

    /// <summary>Gets or sets a value indicating whether the presenter generated this header.</summary>
    internal bool IsInternalGenerated { get; set; }

    /// <summary>Gets or sets a value indicating whether the click event is suppressed.</summary>
    internal bool SuppressClickEvent { get; set; }

    /// <summary>Gets the resize gripper, or null for a header that cannot be resized.</summary>
    internal Thumb? Gripper => _gripper;

    /// <summary>Gets the width the column occupies.</summary>
    private double ColumnActualWidth => Column?.ActualWidth ?? ActualWidth;

    /// <inheritdoc/>
    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        EnsureGripper();
    }

    /// <summary>Clicks the header on behalf of an automation client.</summary>
    internal void AutomationClick() => OnClick();

    /// <summary>Copies a value that the presenter controls onto the header.</summary>
    /// <param name="dp">The property to set.</param>
    /// <param name="value">The value, or <see cref="DependencyProperty.UnsetValue"/> to clear the local value.</param>
    internal void UpdateProperty(DependencyProperty dp, object? value)
    {
        if (!ReferenceEquals(value, DependencyProperty.UnsetValue))
        {
            SetValue(dp, value);
            return;
        }

        ClearValue(dp);
    }

    /// <summary>Sets the width of the column.</summary>
    /// <param name="width">The new width.</param>
    internal void UpdateColumnHeaderWidth(double width) => Column?.Width = width;

    /// <inheritdoc/>
    internal override Size MeasureControlContent(Size availableSize)
    {
        var size = base.MeasureControlContent(availableSize);
        _gripper?.Measure(new(GripperWidth, availableSize.Height));
        if (Column is { } column && Role == GridViewColumnHeaderRole.Normal && double.IsNaN(column.Width))
        {
            _ = column.EnsureWidth(size.Width);
        }

        return size;
    }

    /// <inheritdoc/>
    internal override Size ArrangeControlContent(Size finalSize)
    {
        var size = base.ArrangeControlContent(finalSize);
        _gripper?.Arrange(new(Math.Max(0, finalSize.Width - GripperWidth), 0, GripperWidth, finalSize.Height));
        return size;
    }

    /// <inheritdoc/>
    [SuppressMessage("Maintainability", "SST1181", Justification = "WPF 10.0 declares this protected internal override on GridViewColumnHeader, so the public surface must keep it.")]
    protected internal override void OnRenderSizeChanged(SizeChangedInfo sizeInfo) => base.OnRenderSizeChanged(sizeInfo);

    /// <inheritdoc/>
    protected internal override bool ShouldSerializeProperty(DependencyProperty dp) => !IsInternalGenerated && base.ShouldSerializeProperty(dp);

    /// <inheritdoc/>
    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        base.OnMouseLeftButtonDown(e);
        e.Handled = false;
        _ = ClickMode == ClickMode.Hover && e.ButtonState == MouseButtonState.Pressed && CaptureMouse();
    }

    /// <inheritdoc/>
    protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
    {
        base.OnMouseLeftButtonUp(e);
        e.Handled = false;
        ReleaseHoverCapture();
    }

    /// <inheritdoc/>
    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (ClickMode != ClickMode.Hover && IsMouseCaptured && e.LeftButton == MouseButtonState.Pressed)
        {
            IsPressed = true;
        }

        e.Handled = false;
    }

    /// <inheritdoc/>
    protected override void OnMouseEnter(MouseEventArgs e)
    {
        base.OnMouseEnter(e);
        e.Handled = ClickMode == ClickMode.Hover;
    }

    /// <inheritdoc/>
    protected override void OnMouseLeave(MouseEventArgs e)
    {
        base.OnMouseLeave(e);
        e.Handled = ClickMode == ClickMode.Hover;
    }

    /// <inheritdoc/>
    protected override void OnLostKeyboardFocus(KeyboardFocusChangedEventArgs e)
    {
        base.OnLostKeyboardFocus(e);
        ReleaseHoverCapture();
    }

    /// <inheritdoc/>
    [SuppressMessage("Maintainability", "SST1181", Justification = "WPF 10.0 declares this protected override on GridViewColumnHeader, so the public surface must keep it.")]
    protected override void OnAccessKey(AccessKeyEventArgs e) => base.OnAccessKey(e);

    /// <inheritdoc/>
    protected override void OnClick()
    {
        if (SuppressClickEvent)
        {
            return;
        }

        base.OnClick();
    }

    /// <inheritdoc/>
    protected override AutomationPeer? OnCreateAutomationPeer() => new GridViewColumnHeaderAutomationPeer(this);

    /// <summary>Releases the capture taken by a hover-mode press.</summary>
    private void ReleaseHoverCapture()
    {
        if (ClickMode != ClickMode.Hover || !IsMouseCaptured)
        {
            return;
        }

        ReleaseMouseCapture();
    }

    /// <summary>Creates or removes the gripper to match the role.</summary>
    private void EnsureGripper()
    {
        var wanted = Role == GridViewColumnHeaderRole.Normal;
        if (wanted == (_gripper is not null))
        {
            return;
        }

        if (_gripper is not null)
        {
            RemoveChildVisual(_gripper);
            _gripper = null;
            return;
        }

        _gripper = new Thumb { Width = GripperWidth, Background = Brushes.Transparent };
        _gripper.DragStarted += OnGripperDragStarted;
        _gripper.DragDelta += OnGripperDragDelta;
        _gripper.DragCompleted += OnGripperDragCompleted;
        _gripper.MouseLeftButtonDown += OnGripperMouseLeftButtonDown;
        AddChildVisual(_gripper);
    }

    /// <summary>Remembers the width before a resize.</summary>
    /// <param name="sender">The gripper.</param>
    /// <param name="e">The event data.</param>
    private void OnGripperDragStarted(object sender, DragStartedEventArgs e) => _originalWidth = Column?.Width ?? double.NaN;

    /// <summary>Resizes the column while the gripper is dragged.</summary>
    /// <param name="sender">The gripper.</param>
    /// <param name="e">The event data.</param>
    private void OnGripperDragDelta(object sender, DragDeltaEventArgs e) => UpdateColumnHeaderWidth(Math.Max(0, ColumnActualWidth + e.HorizontalChange));

    /// <summary>Restores the original width when the resize was canceled.</summary>
    /// <param name="sender">The gripper.</param>
    /// <param name="e">The event data.</param>
    private void OnGripperDragCompleted(object sender, DragCompletedEventArgs e)
    {
        if (!e.Canceled)
        {
            return;
        }

        UpdateColumnHeaderWidth(_originalWidth);
    }

    /// <summary>Returns the column to automatic width after a double click.</summary>
    /// <param name="sender">The gripper.</param>
    /// <param name="e">The event data.</param>
    private void OnGripperMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ClickCount < DoubleClickCount || Column is not { } column)
        {
            return;
        }

        column.Width = double.NaN;
        column.ResetPrivateData();
        e.Handled = true;
    }
}

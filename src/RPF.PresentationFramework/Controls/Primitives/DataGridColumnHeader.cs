// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.ComponentModel;
using System.Windows.Input;
using System.Windows.Media;

namespace System.Windows.Controls.Primitives;

/// <summary>Represents the header of one <see cref="DataGridColumn"/>.</summary>
/// <remarks>The header takes its look from the theme template. The grippers of the template resize the columns; reordering a column by dragging its header is not available.</remarks>
public class DataGridColumnHeader : ButtonBase
{
    /// <summary>Identifies the <see cref="CanUserSort"/> property.</summary>
    public static readonly DependencyProperty CanUserSortProperty;

    /// <summary>Identifies the <see cref="DisplayIndex"/> property.</summary>
    public static readonly DependencyProperty DisplayIndexProperty;

    /// <summary>Identifies the <see cref="IsFrozen"/> property.</summary>
    public static readonly DependencyProperty IsFrozenProperty;

    /// <summary>Identifies the <see cref="SeparatorBrush"/> property.</summary>
    public static readonly DependencyProperty SeparatorBrushProperty =
        DependencyProperty.Register(nameof(SeparatorBrush), typeof(Brush), typeof(DataGridColumnHeader), new(null));

    /// <summary>Identifies the <see cref="SeparatorVisibility"/> property.</summary>
    public static readonly DependencyProperty SeparatorVisibilityProperty =
        DependencyProperty.Register(nameof(SeparatorVisibility), typeof(Visibility), typeof(DataGridColumnHeader), new(Visibility.Visible));

    /// <summary>Identifies the <see cref="SortDirection"/> property.</summary>
    public static readonly DependencyProperty SortDirectionProperty;

    /// <summary>Stores the key of the <see cref="CanUserSort"/> property.</summary>
    private static readonly DependencyPropertyKey CanUserSortPropertyKey =
        DependencyProperty.RegisterReadOnly(nameof(CanUserSort), typeof(bool), typeof(DataGridColumnHeader), new FrameworkPropertyMetadata(true));

    /// <summary>Stores the key of the <see cref="DisplayIndex"/> property.</summary>
    private static readonly DependencyPropertyKey DisplayIndexPropertyKey =
        DependencyProperty.RegisterReadOnly(nameof(DisplayIndex), typeof(int), typeof(DataGridColumnHeader), new FrameworkPropertyMetadata(-1));

    /// <summary>Stores the key of the <see cref="IsFrozen"/> property.</summary>
    private static readonly DependencyPropertyKey IsFrozenPropertyKey =
        DependencyProperty.RegisterReadOnly(nameof(IsFrozen), typeof(bool), typeof(DataGridColumnHeader), new FrameworkPropertyMetadata(false));

    /// <summary>Stores the key of the <see cref="SortDirection"/> property.</summary>
    private static readonly DependencyPropertyKey SortDirectionPropertyKey =
        DependencyProperty.RegisterReadOnly(nameof(SortDirection), typeof(ListSortDirection?), typeof(DataGridColumnHeader), new FrameworkPropertyMetadata(null));

    /// <summary>Stores the gripper at the left edge of the template.</summary>
    private Thumb? _leftGripper;

    /// <summary>Stores the gripper at the right edge of the template.</summary>
    private Thumb? _rightGripper;

    /// <summary>Stores the column that a drag of a gripper resizes.</summary>
    private DataGridColumn? _resizedColumn;

    /// <summary>Stores the width that the resized column had when the drag started.</summary>
    private DataGridLength _originalWidth;

    /// <summary>Initializes static members of the <see cref="DataGridColumnHeader"/> class.</summary>
    static DataGridColumnHeader()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(DataGridColumnHeader), new FrameworkPropertyMetadata(typeof(DataGridColumnHeader)));
        ClipProperty.OverrideMetadata(typeof(DataGridColumnHeader), new FrameworkPropertyMetadata(null, null, DataGridCellsPanel.CoerceFrozenClip));
        CanUserSortProperty = CanUserSortPropertyKey.DependencyProperty;
        DisplayIndexProperty = DisplayIndexPropertyKey.DependencyProperty;
        IsFrozenProperty = IsFrozenPropertyKey.DependencyProperty;
        SortDirectionProperty = SortDirectionPropertyKey.DependencyProperty;
    }

    /// <summary>Gets the key of the style of the floating header shown while a header is dragged.</summary>
    public static ComponentResourceKey ColumnFloatingHeaderStyleKey { get; } = new(typeof(DataGrid), "ColumnFloatingHeaderStyleKey");

    /// <summary>Gets the key of the style of the drop separator shown while a header is dragged.</summary>
    public static ComponentResourceKey ColumnHeaderDropSeparatorStyleKey { get; } = new(typeof(DataGrid), "ColumnHeaderDropSeparatorStyleKey");

    /// <summary>Gets a value indicating whether the column can be sorted from this header.</summary>
    public bool CanUserSort => (bool)GetValue(CanUserSortProperty)!;

    /// <summary>Gets the column that this header represents.</summary>
    public DataGridColumn? Column { get; private set; }

    /// <summary>Gets the display index of the column.</summary>
    public int DisplayIndex => (int)GetValue(DisplayIndexProperty)!;

    /// <summary>Gets a value indicating whether the column is frozen.</summary>
    public bool IsFrozen => (bool)GetValue(IsFrozenProperty)!;

    /// <summary>Gets or sets the brush of the separator between headers.</summary>
    public Brush? SeparatorBrush { get => (Brush?)GetValue(SeparatorBrushProperty); set => SetValue(SeparatorBrushProperty, value); }

    /// <summary>Gets or sets the visibility of the separator between headers.</summary>
    public Visibility SeparatorVisibility { get => (Visibility)GetValue(SeparatorVisibilityProperty)!; set => SetValue(SeparatorVisibilityProperty, value); }

    /// <summary>Gets the sort direction of the column.</summary>
    public ListSortDirection? SortDirection => (ListSortDirection?)GetValue(SortDirectionProperty);

    /// <summary>Gets or sets a value indicating whether a click is not raised, which is the case while the header is dragged.</summary>
    internal bool SuppressClickEvent { get; set; }

    /// <summary>Gets the presenter that shows the header, or null for a header outside of a presenter.</summary>
    private DataGridColumnHeadersPresenter? ParentPresenter
    {
        get
        {
            for (var parent = VisualTreeHelper.GetParent(this); parent is not null; parent = VisualTreeHelper.GetParent(parent))
            {
                if (parent is DataGridColumnHeadersPresenter presenter)
                {
                    return presenter;
                }
            }

            return null;
        }
    }

    /// <summary>Finds the grippers of the template and lets them resize the columns.</summary>
    public override void OnApplyTemplate()
    {
        UnhookGripper(_leftGripper);
        UnhookGripper(_rightGripper);
        base.OnApplyTemplate();
        _leftGripper = GetTemplateChild("PART_LeftHeaderGripper") as Thumb;
        _rightGripper = GetTemplateChild("PART_RightHeaderGripper") as Thumb;
        HookGripper(_leftGripper);
        HookGripper(_rightGripper);
        UpdateGripperVisibility();
    }

    /// <summary>Releases the mouse capture that the press of the header took, after a drag was canceled.</summary>
    internal void ReleaseDragCapture()
    {
        if (!IsMouseCaptured)
        {
            return;
        }

        ReleaseMouseCapture();
    }

    /// <summary>Binds the header to a column.</summary>
    /// <param name="column">The column to represent.</param>
    internal void PrepareHeader(DataGridColumn column)
    {
        Column = column;
        Content = column.Header;
        ContentTemplate = column.HeaderTemplate;
        ContentTemplateSelector = column.HeaderTemplateSelector;
        ContentStringFormat = column.HeaderStringFormat;
        if (column.HeaderStyle is { } style)
        {
            Style = style;
        }

        SetValue(CanUserSortPropertyKey, column.CanUserSort);
        SetValue(DisplayIndexPropertyKey, column.DisplayIndex);
        SetValue(IsFrozenPropertyKey, column.IsFrozen);
        SetValue(SortDirectionPropertyKey, column.SortDirection);
        if (column.Owner is { } owner && !double.IsNaN(owner.ColumnHeaderHeight))
        {
            Height = owner.ColumnHeaderHeight;
        }

        UpdateGripperVisibility();
        InvalidateMeasure();
    }

    /// <summary>Releases the column.</summary>
    internal void ClearHeader()
    {
        Column = null;
        Content = null;
    }

    /// <inheritdoc/>
    protected override Automation.Peers.AutomationPeer? OnCreateAutomationPeer() => new Automation.Peers.DataGridColumnHeaderAutomationPeer(this);

    /// <inheritdoc/>
    protected override Size MeasureOverride(Size constraint)
    {
        var column = Column;
        if (column is null)
        {
            return base.MeasureOverride(constraint);
        }

        if (column.Width.IsAbsolute)
        {
            column.SetActualWidth(column.Width.Value);
        }

        var fixedWidth = column.Width.IsAbsolute || column.Width.IsStar;
        var desired = base.MeasureOverride(fixedWidth ? new(column.ActualWidth, constraint.Height) : constraint);
        if (column.Width.UnitType != DataGridLengthUnitType.SizeToCells)
        {
            column.ReportDesiredWidth(desired.Width);
        }

        return new(column.ActualWidth, desired.Height);
    }

    /// <inheritdoc/>
    protected override void OnClick()
    {
        if (SuppressClickEvent)
        {
            return;
        }

        base.OnClick();
        Column?.Owner?.ColumnHeaderClicked(Column);
    }

    /// <inheritdoc/>
    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        base.OnMouseLeftButtonDown(e);
        if (ParentPresenter is not { } presenter)
        {
            return;
        }

        if (ClickMode == ClickMode.Hover && e.ButtonState == MouseButtonState.Pressed)
        {
            _ = CaptureMouse();
        }

        presenter.OnHeaderMouseLeftButtonDown(e);
        e.Handled = true;
    }

    /// <inheritdoc/>
    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (ParentPresenter is not { } presenter)
        {
            return;
        }

        presenter.OnHeaderMouseMove(e);
        e.Handled = true;
    }

    /// <inheritdoc/>
    protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
    {
        base.OnMouseLeftButtonUp(e);
        if (ParentPresenter is not { } presenter)
        {
            return;
        }

        if (ClickMode == ClickMode.Hover && IsMouseCaptured)
        {
            ReleaseMouseCapture();
        }

        presenter.OnHeaderMouseLeftButtonUp(e);
        e.Handled = true;
    }

    /// <inheritdoc/>
    protected override void OnLostMouseCapture(MouseEventArgs e)
    {
        base.OnLostMouseCapture(e);
        if (ParentPresenter is not { } presenter)
        {
            return;
        }

        presenter.OnHeaderLostMouseCapture();
        e.Handled = true;
    }

    /// <summary>Connects a gripper to the resizing.</summary>
    /// <param name="gripper">The gripper, or null.</param>
    private void HookGripper(Thumb? gripper)
    {
        gripper?.DragStarted += OnGripperDragStarted;
        gripper?.DragDelta += OnGripperDragDelta;
        gripper?.DragCompleted += OnGripperDragCompleted;
    }

    /// <summary>Disconnects a gripper from the resizing.</summary>
    /// <param name="gripper">The gripper, or null.</param>
    private void UnhookGripper(Thumb? gripper)
    {
        gripper?.DragStarted -= OnGripperDragStarted;
        gripper?.DragDelta -= OnGripperDragDelta;
        gripper?.DragCompleted -= OnGripperDragCompleted;
    }

    /// <summary>Gets the column that a gripper resizes: the column of the header for the right gripper, and the column before it for the left one.</summary>
    /// <param name="gripper">The gripper.</param>
    /// <returns>The column, or null when no column can be resized.</returns>
    private DataGridColumn? GetColumnToResize(object? gripper)
    {
        var column = Column;
        if (column?.Owner is not { CanUserResizeColumns: true } owner)
        {
            return null;
        }

        if (!ReferenceEquals(gripper, _leftGripper))
        {
            return column.CanUserResize ? column : null;
        }

        var visible = owner.VisibleColumns;
        for (var index = visible.Count - 1; index > 0; index--)
        {
            if (ReferenceEquals(visible[index], column))
            {
                return visible[index - 1].CanUserResize ? visible[index - 1] : null;
            }
        }

        return null;
    }

    /// <summary>Shows the grippers that can resize a column and hides the others.</summary>
    private void UpdateGripperVisibility()
    {
        _leftGripper?.Visibility = GetColumnToResize(_leftGripper) is null ? Visibility.Collapsed : Visibility.Visible;
        _rightGripper?.Visibility = GetColumnToResize(_rightGripper) is null ? Visibility.Collapsed : Visibility.Visible;
    }

    /// <summary>Remembers the column that a drag of a gripper resizes, and its width, so that a canceled drag can restore it.</summary>
    /// <param name="sender">The gripper.</param>
    /// <param name="e">The start of the drag.</param>
    private void OnGripperDragStarted(object sender, DragStartedEventArgs e)
    {
        _resizedColumn = GetColumnToResize(sender);
        _originalWidth = _resizedColumn?.Width ?? default;
    }

    /// <summary>Restores the width of the resized column when the drag was canceled.</summary>
    /// <param name="sender">The gripper.</param>
    /// <param name="e">The end of the drag.</param>
    private void OnGripperDragCompleted(object sender, DragCompletedEventArgs e)
    {
        if (e.Canceled && _resizedColumn is { } column)
        {
            column.Width = _originalWidth;
        }

        _resizedColumn = null;
    }

    /// <summary>Resizes the column of a gripper by the distance it was dragged, within the limits of the column.</summary>
    /// <param name="sender">The gripper.</param>
    /// <param name="e">The drag.</param>
    private void OnGripperDragDelta(object sender, DragDeltaEventArgs e)
    {
        if (GetColumnToResize(sender) is not { } column)
        {
            return;
        }

        var change = FlowDirection == FlowDirection.RightToLeft ? -e.HorizontalChange : e.HorizontalChange;
        column.Width = new(Math.Clamp(column.ActualWidth + change, column.MinWidth, column.MaxWidth));
    }
}

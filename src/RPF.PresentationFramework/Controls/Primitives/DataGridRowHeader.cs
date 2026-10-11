// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace System.Windows.Controls.Primitives;

/// <summary>Represents the header of a <see cref="DataGridRow"/>.</summary>
public class DataGridRowHeader : ButtonBase
{
    /// <summary>Identifies the <see cref="IsRowSelected"/> property.</summary>
    public static readonly DependencyProperty IsRowSelectedProperty;

    /// <summary>Identifies the <see cref="SeparatorBrush"/> property.</summary>
    public static readonly DependencyProperty SeparatorBrushProperty =
        DependencyProperty.Register(nameof(SeparatorBrush), typeof(Brush), typeof(DataGridRowHeader), new(null));

    /// <summary>Identifies the <see cref="SeparatorVisibility"/> property.</summary>
    public static readonly DependencyProperty SeparatorVisibilityProperty =
        DependencyProperty.Register(nameof(SeparatorVisibility), typeof(Visibility), typeof(DataGridRowHeader), new(Visibility.Visible));

    /// <summary>Stores the key of the <see cref="IsRowSelected"/> property.</summary>
    private static readonly DependencyPropertyKey IsRowSelectedPropertyKey =
        DependencyProperty.RegisterReadOnly(nameof(IsRowSelected), typeof(bool), typeof(DataGridRowHeader), new FrameworkPropertyMetadata(false));

    /// <summary>Stores the gripper at the top edge of the template.</summary>
    private Thumb? _topGripper;

    /// <summary>Stores the gripper at the bottom edge of the template.</summary>
    private Thumb? _bottomGripper;

    /// <summary>Initializes static members of the <see cref="DataGridRowHeader"/> class.</summary>
    static DataGridRowHeader()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(DataGridRowHeader), new FrameworkPropertyMetadata(typeof(DataGridRowHeader)));
        IsRowSelectedProperty = IsRowSelectedPropertyKey.DependencyProperty;
    }

    /// <summary>Gets a value indicating whether the row of the header is selected.</summary>
    public bool IsRowSelected => (bool)GetValue(IsRowSelectedProperty)!;

    /// <summary>Gets or sets the brush of the separator.</summary>
    public Brush? SeparatorBrush { get => (Brush?)GetValue(SeparatorBrushProperty); set => SetValue(SeparatorBrushProperty, value); }

    /// <summary>Gets or sets the visibility of the separator.</summary>
    public Visibility SeparatorVisibility { get => (Visibility)GetValue(SeparatorVisibilityProperty)!; set => SetValue(SeparatorVisibilityProperty, value); }

    /// <summary>Finds the grippers of the template and lets them resize the rows.</summary>
    public override void OnApplyTemplate()
    {
        UnhookGripper(_topGripper);
        UnhookGripper(_bottomGripper);
        base.OnApplyTemplate();
        _topGripper = GetTemplateChild("PART_TopHeaderGripper") as Thumb;
        _bottomGripper = GetTemplateChild("PART_BottomHeaderGripper") as Thumb;
        HookGripper(_topGripper);
        HookGripper(_bottomGripper);
        UpdateGripperVisibility();
    }

    /// <summary>Updates the selected state shown by the header.</summary>
    /// <param name="selected">Whether the row is selected.</param>
    internal void SetRowSelected(bool selected)
    {
        SetValue(IsRowSelectedPropertyKey, selected);
    }

    /// <summary>Shows the grippers that can resize a row and hides the others.</summary>
    internal void UpdateGripperVisibility()
    {
        _topGripper?.Visibility = GetRowToResize(_topGripper) is null ? Visibility.Collapsed : Visibility.Visible;
        _bottomGripper?.Visibility = GetRowToResize(_bottomGripper) is null ? Visibility.Collapsed : Visibility.Visible;
    }

    /// <inheritdoc/>
    protected override Automation.Peers.AutomationPeer? OnCreateAutomationPeer() => new Automation.Peers.DataGridRowHeaderAutomationPeer(this);

    /// <summary>Measures the header at the width of the row headers of the data grid.</summary>
    /// <param name="constraint">The available size.</param>
    /// <returns>The size of the header.</returns>
    protected override Size MeasureOverride(Size constraint)
    {
        var desired = base.MeasureOverride(constraint);
        var width = DataGridRow.GetRowContainingElement(this)?.Owner?.RowHeaderActualWidth ?? 0;
        return new(Math.Max(desired.Width, width), desired.Height);
    }

    /// <inheritdoc/>
    protected override void OnClick()
    {
        base.OnClick();
        DataGridRow.GetRowContainingElement(this)?.SelectFromHeader();
    }

    /// <summary>Connects a gripper to the resizing.</summary>
    /// <param name="gripper">The gripper, or null.</param>
    private void HookGripper(Thumb? gripper)
    {
        gripper?.DragDelta += OnGripperDragDelta;
    }

    /// <summary>Disconnects a gripper from the resizing.</summary>
    /// <param name="gripper">The gripper, or null.</param>
    private void UnhookGripper(Thumb? gripper)
    {
        gripper?.DragDelta -= OnGripperDragDelta;
    }

    /// <summary>Gets the row that a gripper resizes: the row of the header for the bottom gripper, and the row before it for the top one.</summary>
    /// <param name="gripper">The gripper.</param>
    /// <returns>The row, or null when no row can be resized.</returns>
    private DataGridRow? GetRowToResize(object? gripper)
    {
        if (DataGridRow.GetRowContainingElement(this) is not { Owner: { CanUserResizeRows: true } owner } row)
        {
            return null;
        }

        if (!ReferenceEquals(gripper, _topGripper))
        {
            return row;
        }

        var index = row.GetIndex();
        return index > 0 ? owner.RowAt(index - 1) : null;
    }

    /// <summary>Resizes the row of a gripper by the distance it was dragged, within the minimum height of the rows.</summary>
    /// <param name="sender">The gripper.</param>
    /// <param name="e">The drag.</param>
    private void OnGripperDragDelta(object sender, DragDeltaEventArgs e)
    {
        if (GetRowToResize(sender) is not { } row)
        {
            return;
        }

        row.Height = Math.Max(row.MinHeight, row.ActualHeight + e.VerticalChange);
    }
}

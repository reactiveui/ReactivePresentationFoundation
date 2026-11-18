// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Controls/GridViewColumnHeader.cs.
using System.Diagnostics.CodeAnalysis;
using System.Windows.Automation.Peers;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;

namespace System.Windows.Controls;

/// <summary>Represents the header of a <see cref="GridViewColumn"/>.</summary>
/// <remarks>
/// The template of a normal header has the thumb <c>PART_HeaderGripper</c>, which resizes the column; a double click on it returns the column to
/// automatic width. The template of a floating header has the canvas <c>PART_FloatingHeaderCanvas</c>, which shows the header that is dragged.
/// Dragging a header to reorder columns, which creates the floating header, is not implemented.
/// </remarks>
[TemplatePart(Name = HeaderGripperTemplateName, Type = typeof(Thumb))]
[TemplatePart(Name = FloatingHeaderCanvasTemplateName, Type = typeof(Canvas))]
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
        new FrameworkPropertyMetadata(GridViewColumnHeaderRole.Normal));

    /// <summary>The name of the thumb of the template that resizes the column.</summary>
    private const string HeaderGripperTemplateName = "PART_HeaderGripper";

    /// <summary>The name of the canvas of the template of a floating header.</summary>
    private const string FloatingHeaderCanvasTemplateName = "PART_FloatingHeaderCanvas";

    /// <summary>The click count of a double click.</summary>
    private const int DoubleClickCount = 2;

    /// <summary>Stores the thumb of the template that resizes the column.</summary>
    private Thumb? _headerGripper;

    /// <summary>Stores the canvas of the template of a floating header.</summary>
    private Canvas? _floatingHeaderCanvas;

    /// <summary>Stores the width of the column when a resize began.</summary>
    private double _originalWidth = double.NaN;

    /// <summary>Initializes static members of the <see cref="GridViewColumnHeader"/> class.</summary>
    static GridViewColumnHeader()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(GridViewColumnHeader), new FrameworkPropertyMetadata(typeof(GridViewColumnHeader)));
        ColumnProperty = ColumnPropertyKey.DependencyProperty;
        RoleProperty = RolePropertyKey.DependencyProperty;
        FocusableProperty.OverrideMetadata(typeof(GridViewColumnHeader), new FrameworkPropertyMetadata(false));
    }

    /// <summary>Gets the column that the header describes.</summary>
    public GridViewColumn? Column => (GridViewColumn?)GetValue(ColumnProperty);

    /// <summary>Gets the role of the header.</summary>
    public GridViewColumnHeaderRole Role => (GridViewColumnHeaderRole)GetValue(RoleProperty)!;

    /// <summary>Gets or sets the header that comes before this one, whose gripper this header hides while it has no width.</summary>
    internal GridViewColumnHeader? PreviousVisualHeader { get; set; }

    /// <summary>Gets or sets the header that a floating header shows.</summary>
    internal GridViewColumnHeader? FloatSourceHeader { get; set; }

    /// <summary>Gets or sets a value indicating whether the presenter generated this header.</summary>
    internal bool IsInternalGenerated { get; set; }

    /// <summary>Gets or sets a value indicating whether the click event is suppressed.</summary>
    internal bool SuppressClickEvent { get; set; }

    /// <summary>Gets the resize gripper of the template, or null for a header whose template has none.</summary>
    internal Thumb? Gripper => _headerGripper;

    /// <summary>Gets the width the column occupies.</summary>
    private double ColumnActualWidth => Column?.ActualWidth ?? ActualWidth;

    /// <summary>Finds the parts of the template that the role of the header uses.</summary>
    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        var role = Role;
        if (role == GridViewColumnHeaderRole.Normal)
        {
            HookupGripperEvents();
            return;
        }

        if (role != GridViewColumnHeaderRole.Floating)
        {
            return;
        }

        _floatingHeaderCanvas = GetTemplateChild(FloatingHeaderCanvasTemplateName) as Canvas;
        UpdateFloatingHeaderCanvas();
    }

    /// <summary>Clicks the header on behalf of an automation client.</summary>
    internal void AutomationClick() => OnClick();

    /// <summary>Hides the right half of the gripper of the previous header while this header has no width, and sets the cursor of the gripper.</summary>
    internal void CheckWidthForPreviousHeaderGripper()
    {
        var hideGripperRightHalf = _headerGripper is not null && ActualWidth < _headerGripper.Width;
        PreviousVisualHeader?.HideGripperRightHalf(hideGripperRightHalf);
        UpdateGripperCursor();
    }

    /// <summary>Removes the picture of the dragged header from the canvas of a floating header.</summary>
    internal void ResetFloatingHeaderCanvasBackground() => _floatingHeaderCanvas?.Background = null;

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

    /// <summary>Sets the width of the column, or the width of the header when it has no column.</summary>
    /// <param name="width">The new width.</param>
    internal void UpdateColumnHeaderWidth(double width)
    {
        if (Column is { } column)
        {
            column.Width = width;
            return;
        }

        Width = width;
    }

    /// <summary>Cancels the resize of the column when Escape is pressed.</summary>
    /// <param name="sender">The sender of the key event.</param>
    /// <param name="e">The key event.</param>
    internal void OnColumnHeaderKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Escape || _headerGripper is not { IsDragging: true } gripper)
        {
            return;
        }

        gripper.CancelDrag();
        e.Handled = true;
    }

    /// <inheritdoc/>
    [SuppressMessage("Maintainability", "SST1181", Justification = "WPF 10.0 declares this protected internal override on GridViewColumnHeader, so the public surface must keep it.")]
    protected internal override void OnRenderSizeChanged(SizeChangedInfo sizeInfo)
    {
        base.OnRenderSizeChanged(sizeInfo);
        CheckWidthForPreviousHeaderGripper();
    }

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

    /// <summary>Clips the right half of the gripper of the header, or shows all of it again.</summary>
    /// <param name="hide">Whether the right half is hidden.</param>
    private void HideGripperRightHalf(bool hide)
    {
        if (_headerGripper?.Parent is not FrameworkElement gripperContainer)
        {
            return;
        }

        gripperContainer.ClipToBounds = hide;
    }

    /// <summary>Finds the gripper of the template and listens to its drag and mouse events.</summary>
    private void HookupGripperEvents()
    {
        UnhookGripperEvents();
        _headerGripper = GetTemplateChild(HeaderGripperTemplateName) as Thumb;
        if (_headerGripper is not { } gripper)
        {
            return;
        }

        gripper.DragStarted += OnColumnHeaderGripperDragStarted;
        gripper.DragDelta += OnColumnHeaderResize;
        gripper.DragCompleted += OnColumnHeaderGripperDragCompleted;
        gripper.MouseLeftButtonDown += OnGripperMouseLeftButtonDown;
        gripper.Cursor = Cursors.SizeWE;
    }

    /// <summary>Stops listening to the events of the gripper of the template that was replaced.</summary>
    private void UnhookGripperEvents()
    {
        if (_headerGripper is not { } gripper)
        {
            return;
        }

        gripper.DragStarted -= OnColumnHeaderGripperDragStarted;
        gripper.DragDelta -= OnColumnHeaderResize;
        gripper.DragCompleted -= OnColumnHeaderGripperDragCompleted;
        gripper.MouseLeftButtonDown -= OnGripperMouseLeftButtonDown;
        _headerGripper = null;
    }

    /// <summary>Remembers the width before a resize.</summary>
    /// <param name="sender">The gripper.</param>
    /// <param name="e">The event data.</param>
    private void OnColumnHeaderGripperDragStarted(object sender, DragStartedEventArgs e)
    {
        _originalWidth = ColumnActualWidth;
        e.Handled = true;
    }

    /// <summary>Resizes the column while the gripper is dragged.</summary>
    /// <param name="sender">The gripper.</param>
    /// <param name="e">The event data.</param>
    private void OnColumnHeaderResize(object sender, DragDeltaEventArgs e)
    {
        UpdateColumnHeaderWidth(Math.Max(0.0, ColumnActualWidth + e.HorizontalChange));
        e.Handled = true;
    }

    /// <summary>Restores the original width when the resize was canceled.</summary>
    /// <param name="sender">The gripper.</param>
    /// <param name="e">The event data.</param>
    private void OnColumnHeaderGripperDragCompleted(object sender, DragCompletedEventArgs e)
    {
        if (e.Canceled)
        {
            UpdateColumnHeaderWidth(_originalWidth);
        }

        UpdateGripperCursor();
        e.Handled = true;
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

    /// <summary>Gives the gripper the cursor that tells whether the column can be dragged wider again.</summary>
    private void UpdateGripperCursor()
    {
        if (_headerGripper is not { IsDragging: false } gripper)
        {
            return;
        }

        gripper.Cursor = Cursors.SizeWE;
    }

    /// <summary>Shows a picture of the header that is dragged in the canvas of a floating header.</summary>
    private void UpdateFloatingHeaderCanvas()
    {
        if (_floatingHeaderCanvas is not { } canvas || FloatSourceHeader is not { } source)
        {
            return;
        }

        var offset = VisualTreeHelper.GetOffset(source);
        canvas.Background = new VisualBrush(source)
        {
            ViewboxUnits = BrushMappingMode.Absolute,
            Viewbox = new(offset.X, offset.Y, source.ActualWidth, source.ActualHeight),
        };
        FloatSourceHeader = null;
    }
}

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
/// The <see cref="GridViewHeaderRowPresenter"/> creates the floating header while a header is dragged to another position.
/// The style, the template, the template selector, the string format, the context menu and the tool tip of a header that the presenter generated come from the column
/// or from the grid view; on a header that the application supplied they apply unless the application set the property itself.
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

    /// <summary>The name of the resource of the cursor of a gripper that can be dragged.</summary>
    private const string SplitCursorResourceName = "split.cur";

    /// <summary>The name of the resource of the cursor of a gripper of a column without width.</summary>
    private const string SplitOpenCursorResourceName = "splitopen.cur";

    /// <summary>Stores the cursor of a gripper that can be dragged, which is loaded when it is first needed.</summary>
    private static Cursor? _splitCursor;

    /// <summary>Stores the cursor of the gripper of a column without width, which is loaded when it is first needed.</summary>
    private static Cursor? _splitOpenCursor;

    /// <summary>Stores the thumb of the template that resizes the column.</summary>
    private Thumb? _headerGripper;

    /// <summary>Stores the canvas of the template of a floating header.</summary>
    private Canvas? _floatingHeaderCanvas;

    /// <summary>Stores the width of the column when a resize began.</summary>
    private double _originalWidth = double.NaN;

    /// <summary>Stores which properties the application set and which the presenter is setting.</summary>
    private Flags _flags;

    /// <summary>Stores whether the release of the pointer ends the suppression of the click event.</summary>
    private bool _releaseEndsSuppression;

    /// <summary>Stores whether the next click comes from an access key or an automation client, which need no pointer over the header.</summary>
    private bool _isAccessKeyOrAutomation;

    /// <summary>Initializes static members of the <see cref="GridViewColumnHeader"/> class.</summary>
    static GridViewColumnHeader()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(GridViewColumnHeader), new FrameworkPropertyMetadata(typeof(GridViewColumnHeader)));
        ColumnProperty = ColumnPropertyKey.DependencyProperty;
        RoleProperty = RolePropertyKey.DependencyProperty;
        FocusableProperty.OverrideMetadata(typeof(GridViewColumnHeader), new FrameworkPropertyMetadata(false));
        StyleProperty.OverrideMetadata(typeof(GridViewColumnHeader), new FrameworkPropertyMetadata(null, OnPresenterPropertyChanged));
        ContentTemplateProperty.OverrideMetadata(typeof(GridViewColumnHeader), new FrameworkPropertyMetadata(null, OnPresenterPropertyChanged));
        ContentTemplateSelectorProperty.OverrideMetadata(typeof(GridViewColumnHeader), new FrameworkPropertyMetadata(null, OnPresenterPropertyChanged));
        ContextMenuProperty.OverrideMetadata(typeof(GridViewColumnHeader), new FrameworkPropertyMetadata(null, OnPresenterPropertyChanged));
        ToolTipProperty.OverrideMetadata(typeof(GridViewColumnHeader), new FrameworkPropertyMetadata(null, OnPresenterPropertyChanged));
    }

    /// <summary>Records which properties of the header the application set, and which the presenter is setting.</summary>
    [Flags]
    private enum Flags
    {
        /// <summary>No flag.</summary>
        None = 0,

        /// <summary>The application set the style.</summary>
        StyleSetByUser = 0x1,

        /// <summary>The presenter is setting the style.</summary>
        IgnoreStyle = 0x2,

        /// <summary>The application set the content template.</summary>
        ContentTemplateSetByUser = 0x4,

        /// <summary>The presenter is setting the content template.</summary>
        IgnoreContentTemplate = 0x8,

        /// <summary>The application set the content template selector.</summary>
        ContentTemplateSelectorSetByUser = 0x10,

        /// <summary>The presenter is setting the content template selector.</summary>
        IgnoreContentTemplateSelector = 0x20,

        /// <summary>The application set the context menu.</summary>
        ContextMenuSetByUser = 0x40,

        /// <summary>The presenter is setting the context menu.</summary>
        IgnoreContextMenu = 0x80,

        /// <summary>The application set the tool tip.</summary>
        ToolTipSetByUser = 0x100,

        /// <summary>The presenter is setting the tool tip.</summary>
        IgnoreToolTip = 0x200,

        /// <summary>The click event is suppressed.</summary>
        SuppressClickEvent = 0x400,

        /// <summary>The presenter generated the header.</summary>
        IsInternalGenerated = 0x800,

        /// <summary>The application set the content string format.</summary>
        ContentStringFormatSetByUser = 0x2000,

        /// <summary>The presenter is setting the content string format.</summary>
        IgnoreContentStringFormat = 0x4000,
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
    internal bool IsInternalGenerated
    {
        get => GetFlag(Flags.IsInternalGenerated);
        set => SetFlag(Flags.IsInternalGenerated, value);
    }

    /// <summary>Gets or sets a value indicating whether the click event is suppressed.</summary>
    internal bool SuppressClickEvent
    {
        get => GetFlag(Flags.SuppressClickEvent);
        set => SetFlag(Flags.SuppressClickEvent, value);
    }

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
    internal void AutomationClick()
    {
        _isAccessKeyOrAutomation = true;
        OnClick();
    }

    /// <summary>Hides the right half of the gripper of the previous header while this header has no width, and sets the cursor of the gripper.</summary>
    internal void CheckWidthForPreviousHeaderGripper()
    {
        var hideGripperRightHalf = _headerGripper is not null && ActualWidth < _headerGripper.Width;
        PreviousVisualHeader?.HideGripperRightHalf(hideGripperRightHalf);
        UpdateGripperCursor();
    }

    /// <summary>Removes the picture of the dragged header from the canvas of a floating header.</summary>
    internal void ResetFloatingHeaderCanvasBackground() => _floatingHeaderCanvas?.Background = null;

    /// <summary>Lets the click event be raised again when the pointer is released, after a drag that moved the column.</summary>
    internal void EndClickSuppressionAtRelease() => _releaseEndsSuppression = true;

    /// <summary>Copies a value that the presenter controls onto the header, unless the application set the property on a header that it supplied.</summary>
    /// <param name="dp">The property to set.</param>
    /// <param name="value">The value, or null to clear the local value.</param>
    internal void UpdateProperty(DependencyProperty dp, object? value)
    {
        var ignoreFlag = Flags.None;
        if (!IsInternalGenerated)
        {
            PropertyToFlags(dp, out var flag, out ignoreFlag);
            if (GetFlag(flag))
            {
                return;
            }

            SetFlag(ignoreFlag, true);
        }

        if (value is not null)
        {
            SetValue(dp, value);
        }
        else
        {
            ClearValue(dp);
        }

        SetFlag(ignoreFlag, false);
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
    protected internal override bool ShouldSerializeProperty(DependencyProperty dp)
    {
        if (IsInternalGenerated)
        {
            return false;
        }

        PropertyToFlags(dp, out var flag, out _);
        return (flag == Flags.None || GetFlag(flag)) && base.ShouldSerializeProperty(dp);
    }

    /// <inheritdoc/>
    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        SuppressClickEvent = false;
        _releaseEndsSuppression = false;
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
        e.Handled |= HandleIsMouseOverChanged();
    }

    /// <inheritdoc/>
    protected override void OnMouseLeave(MouseEventArgs e)
    {
        e.Handled |= HandleIsMouseOverChanged();
    }

    /// <inheritdoc/>
    protected override void OnLostKeyboardFocus(KeyboardFocusChangedEventArgs e)
    {
        base.OnLostKeyboardFocus(e);
        ReleaseHoverCapture();
    }

    /// <inheritdoc/>
    protected override void OnPointerReleased(Point position)
    {
        base.OnPointerReleased(position);
        if (!_releaseEndsSuppression)
        {
            return;
        }

        _releaseEndsSuppression = false;
        SuppressClickEvent = false;
    }

    /// <inheritdoc/>
    [SuppressMessage("Maintainability", "SST1181", Justification = "WPF 10.0 declares this protected override on GridViewColumnHeader, so the public surface must keep it.")]
    protected override void OnAccessKey(AccessKeyEventArgs e)
    {
        _isAccessKeyOrAutomation = true;
        base.OnAccessKey(e);
    }

    /// <inheritdoc/>
    protected override void OnClick()
    {
        if (SuppressClickEvent || (!_isAccessKeyOrAutomation && IsMouseOutside()))
        {
            return;
        }

        _isAccessKeyOrAutomation = false;
        if (AutomationPeer.ListenerExists(AutomationEvents.InvokePatternOnInvoked))
        {
            UIElementAutomationPeer.CreatePeerForElement(this)?.RaiseAutomationEvent(AutomationEvents.InvokePatternOnInvoked);
        }

        base.OnClick();
        (Parent as GridViewHeaderRowPresenter)?.MakeParentItemsControlGotFocus();
    }

    /// <inheritdoc/>
    protected override AutomationPeer? OnCreateAutomationPeer() => new GridViewColumnHeaderAutomationPeer(this);

    /// <summary>Finds which flags describe a property that the presenter controls.</summary>
    /// <param name="dp">The property.</param>
    /// <param name="flag">The flag that tells that the application set the property.</param>
    /// <param name="ignoreFlag">The flag that tells that the presenter is setting the property.</param>
    private static void PropertyToFlags(DependencyProperty dp, out Flags flag, out Flags ignoreFlag)
    {
        if (dp == StyleProperty)
        {
            flag = Flags.StyleSetByUser;
            ignoreFlag = Flags.IgnoreStyle;
        }
        else if (dp == ContentTemplateProperty)
        {
            flag = Flags.ContentTemplateSetByUser;
            ignoreFlag = Flags.IgnoreContentTemplate;
        }
        else if (dp == ContentTemplateSelectorProperty)
        {
            flag = Flags.ContentTemplateSelectorSetByUser;
            ignoreFlag = Flags.IgnoreContentTemplateSelector;
        }
        else if (dp == ContentStringFormatProperty)
        {
            flag = Flags.ContentStringFormatSetByUser;
            ignoreFlag = Flags.IgnoreContentStringFormat;
        }
        else if (dp == ContextMenuProperty)
        {
            flag = Flags.ContextMenuSetByUser;
            ignoreFlag = Flags.IgnoreContextMenu;
        }
        else if (dp == ToolTipProperty)
        {
            flag = Flags.ToolTipSetByUser;
            ignoreFlag = Flags.IgnoreToolTip;
        }
        else
        {
            flag = Flags.None;
            ignoreFlag = Flags.None;
        }
    }

    /// <summary>Remembers that the application set or cleared a property of a header that it supplied, and lets the presenter fill the property again after a clear.</summary>
    /// <param name="d">The header.</param>
    /// <param name="e">The change data.</param>
    private static void OnPresenterPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var header = (GridViewColumnHeader)d;
        if (header.IsInternalGenerated)
        {
            return;
        }

        PropertyToFlags(e.Property, out var flag, out var ignoreFlag);
        if (header.GetFlag(ignoreFlag))
        {
            return;
        }

        if (!ReferenceEquals(header.ReadLocalValue(e.Property), DependencyProperty.UnsetValue))
        {
            header.SetFlag(flag, true);
            return;
        }

        header.SetFlag(flag, false);
        (header.Parent as GridViewHeaderRowPresenter)?.UpdateHeaderProperty(header, e.Property);
    }

    /// <summary>Gets one of the cursors of the gripper, which is loaded from the resources of the assembly when it is first needed.</summary>
    /// <param name="cache">The field that holds the cursor.</param>
    /// <param name="resourceName">The name of the resource.</param>
    /// <returns>The cursor, or the horizontal size cursor when the resource is missing.</returns>
    private static Cursor GetCursor(ref Cursor? cache, string resourceName)
    {
        if (Volatile.Read(ref cache) is { } cached)
        {
            return cached;
        }

        using var stream = typeof(GridViewColumnHeader).Assembly.GetManifestResourceStream(resourceName);
        if (stream is null)
        {
            return Cursors.SizeWE;
        }

        var cursor = new Cursor(stream);
        return Interlocked.CompareExchange(ref cache, cursor, null) ?? cursor;
    }

    /// <summary>Gets a flag.</summary>
    /// <param name="flag">The flag.</param>
    /// <returns>True when the flag is set.</returns>
    private bool GetFlag(Flags flag) => (_flags & flag) == flag;

    /// <summary>Sets or clears a flag.</summary>
    /// <param name="flag">The flag.</param>
    /// <param name="set">True to set the flag.</param>
    private void SetFlag(Flags flag, bool set)
    {
        if (set)
        {
            _flags |= flag;
            return;
        }

        _flags &= ~flag;
    }

    /// <summary>Releases the capture taken by a hover-mode press.</summary>
    private void ReleaseHoverCapture()
    {
        if (ClickMode != ClickMode.Hover || !IsMouseCaptured)
        {
            return;
        }

        ReleaseMouseCapture();
    }

    /// <summary>Presses the header while the pointer is over it in hover mode, or releases it again.</summary>
    /// <returns>True when the click mode is hover and the event is handled.</returns>
    private bool HandleIsMouseOverChanged()
    {
        if (ClickMode != ClickMode.Hover)
        {
            return false;
        }

        if (IsMouseOver && _headerGripper?.IsMouseOver != true)
        {
            IsPressed = true;
            OnClick();
            return true;
        }

        IsPressed = false;
        return true;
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
        gripper.MouseDoubleClick += OnGripperDoubleClicked;
        gripper.MouseEnter += OnGripperMouseEnterLeave;
        gripper.MouseLeave += OnGripperMouseEnterLeave;
        UpdateGripperCursor();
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
        gripper.MouseDoubleClick -= OnGripperDoubleClicked;
        gripper.MouseEnter -= OnGripperMouseEnterLeave;
        gripper.MouseLeave -= OnGripperMouseEnterLeave;
        _headerGripper = null;
    }

    /// <summary>Remembers the width before a resize.</summary>
    /// <param name="sender">The gripper.</param>
    /// <param name="e">The event data.</param>
    private void OnColumnHeaderGripperDragStarted(object sender, DragStartedEventArgs e)
    {
        (Parent as GridViewHeaderRowPresenter)?.MakeParentItemsControlGotFocus();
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

    /// <summary>Sizes the column to its content after a double click on the gripper.</summary>
    /// <param name="sender">The gripper.</param>
    /// <param name="e">The event data.</param>
    private void OnGripperDoubleClicked(object sender, MouseButtonEventArgs e)
    {
        if (Column is not { } column)
        {
            return;
        }

        if (double.IsNaN(column.Width))
        {
            column.Width = column.ActualWidth;
        }

        column.Width = double.NaN;
        e.Handled = true;
    }

    /// <summary>Presses or releases the header in hover mode when the pointer enters or leaves the gripper.</summary>
    /// <param name="sender">The gripper.</param>
    /// <param name="e">The event data.</param>
    private void OnGripperMouseEnterLeave(object sender, MouseEventArgs e) => HandleIsMouseOverChanged();

    /// <summary>Gives the gripper the cursor that tells whether the column can be dragged wider again.</summary>
    private void UpdateGripperCursor()
    {
        if (_headerGripper is not { IsDragging: false } gripper)
        {
            return;
        }

        gripper.Cursor = ActualWidth == 0 ? GetCursor(ref _splitOpenCursor, SplitOpenCursorResourceName) : GetCursor(ref _splitCursor, SplitCursorResourceName);
    }

    /// <summary>Checks whether the pointer is outside the bounds of the header.</summary>
    /// <returns>True when the pointer is outside.</returns>
    private bool IsMouseOutside()
    {
        var position = Mouse.PrimaryDevice.GetPosition(this);
        return position.X < 0 || position.X > ActualWidth || position.Y < 0 || position.Y > ActualHeight;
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

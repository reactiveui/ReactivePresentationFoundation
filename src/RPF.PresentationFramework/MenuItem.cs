// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.ExceptionServices;
using System.Windows.Input;
using RPF.Presentation;

namespace System.Windows.Controls;

/// <summary>Displays a command or a header owning a genuine desktop popup submenu.</summary>
public partial class MenuItem : HeaderedItemsControl
{
    /// <summary>Identifies leaf activation.</summary>
    public static readonly RoutedEvent ClickEvent = EventManager.RegisterRoutedEvent(
        nameof(Click),
        RoutingStrategy.Bubble,
        typeof(RoutedEventHandler),
        typeof(MenuItem));

    /// <summary>Identifies checking.</summary>
    public static readonly RoutedEvent CheckedEvent = EventManager.RegisterRoutedEvent(
        nameof(Checked),
        RoutingStrategy.Bubble,
        typeof(RoutedEventHandler),
        typeof(MenuItem));

    /// <summary>Identifies unchecking.</summary>
    public static readonly RoutedEvent UncheckedEvent = EventManager.RegisterRoutedEvent(
        nameof(Unchecked),
        RoutingStrategy.Bubble,
        typeof(RoutedEventHandler),
        typeof(MenuItem));

    /// <summary>Identifies submenu presentation.</summary>
    public static readonly RoutedEvent SubmenuOpenedEvent = EventManager.RegisterRoutedEvent(
        nameof(SubmenuOpened),
        RoutingStrategy.Bubble,
        typeof(RoutedEventHandler),
        typeof(MenuItem));

    /// <summary>Identifies submenu dismissal.</summary>
    public static readonly RoutedEvent SubmenuClosedEvent = EventManager.RegisterRoutedEvent(
        nameof(SubmenuClosed),
        RoutingStrategy.Bubble,
        typeof(RoutedEventHandler),
        typeof(MenuItem));

    /// <summary>Identifies whether activation toggles checked state.</summary>
    public static readonly DependencyProperty IsCheckableProperty = DependencyProperty.Register(
        nameof(IsCheckable),
        typeof(bool),
        typeof(MenuItem),
        new FrameworkPropertyMetadata(false, static (owner, _) => ((MenuItem)owner).UpdateRole()));

    /// <summary>Identifies checked state.</summary>
    public static readonly DependencyProperty IsCheckedProperty = DependencyProperty.Register(
        nameof(IsChecked),
        typeof(bool),
        typeof(MenuItem),
        new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault | FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>Identifies whether the child popup is open.</summary>
    public static readonly DependencyProperty IsSubmenuOpenProperty = DependencyProperty.Register(
        nameof(IsSubmenuOpen),
        typeof(bool),
        typeof(MenuItem),
        new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault));

    /// <summary>Identifies whether leaf activation preserves the menu.</summary>
    public static readonly DependencyProperty StaysOpenOnClickProperty = DependencyProperty.Register(
        nameof(StaysOpenOnClick),
        typeof(bool),
        typeof(MenuItem),
        new(false));

    /// <summary>Identifies whether this item is selected by menu interaction.</summary>
    public static readonly DependencyProperty IsHighlightedProperty;

    /// <summary>Centers the default adornment in its available extent.</summary>
    private const double CenterDivisor = 2;

    /// <summary>Defines the default submenu gutter in logical units.</summary>
    private const double SubmenuGutter = 32;

    /// <summary>Defines the default header inset in logical units.</summary>
    private const double HeaderInset = 20;

    /// <summary>Defines the default arrow gutter in logical units.</summary>
    private const double ArrowGutter = 12;

    /// <summary>Defines the default minimum header height in logical units.</summary>
    private const double MinimumHeaderHeight = 22;

    /// <summary>Defines the default mark inset in logical units.</summary>
    private const double MarkInset = 6;

    /// <summary>Defines the default mark half size in logical units.</summary>
    private const double MarkHalfSize = 3;

    /// <summary>Defines the default arrow inset in logical units.</summary>
    private const double ArrowInset = 8;

    /// <summary>Authorizes interaction state updates.</summary>
    private static readonly DependencyPropertyKey IsHighlightedPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(IsHighlighted),
        typeof(bool),
        typeof(MenuItem),
        new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>Draws portable menu selection without retaining application resources.</summary>
    private static readonly Brush SelectionBrush = RPF.Presentation.FrozenBrushes.Create(Color.Parse("#DCEBFA"));

    /// <summary>Stores the independent child surface.</summary>
    private readonly Primitives.Popup _submenu;

    /// <summary>Stores child selection independently of popup ancestry.</summary>
    private readonly MenuNavigation _navigation;

    /// <summary>Stores a physical pointer activation gesture.</summary>
    private bool _pointerHeld;

    /// <summary>Prevents a click callback from recursively activating itself.</summary>
    private bool _activating;

    /// <summary>Bounds property changes made by popup callbacks.</summary>
    private bool _updatingSubmenu;

    /// <summary>Suppresses property synchronization while completing popup callbacks.</summary>
    private bool _synchronizing;

    /// <summary>Initializes static members of the <see cref="MenuItem"/> class.</summary>
    static MenuItem()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(MenuItem), new FrameworkPropertyMetadata(typeof(MenuItem)));
        IsHighlightedProperty = IsHighlightedPropertyKey.DependencyProperty;
        IsPressedProperty = _isPressedKey.DependencyProperty;
        RoleProperty = _roleKey.DependencyProperty;
        FocusableProperty.OverrideMetadata(typeof(MenuItem), new FrameworkPropertyMetadata(true));
        InitializeCommandMetadata();
        EventManager.RegisterClassHandler(typeof(MenuItem), AccessKeyManager.AccessKeyPressedEvent, new AccessKeyPressedEventHandler(OnAccessKeyPressed));
    }

    /// <summary>Initializes a new instance of the <see cref="MenuItem"/> class.</summary>
    [SuppressMessage("Safety", "SST2403", Justification = "The private coordinator and owned Popup only retain this reference; neither exposes callbacks before construction finishes.")]
    public MenuItem()
    {
        _navigation = new(this);
        HeaderPresentation.Focusable = false;
        RemoveChildVisual(ItemsHostPanel);
        _submenu = new() { Child = ItemsHostPanel, PlacementTarget = this, StaysOpen = false };
        _submenu.Opened += HandleSubmenuOpened;
        _submenu.Closed += HandleSubmenuPopupClosed;
        Unloaded += (_, _) => CloseBranch();
    }

    /// <summary>Gets or sets whether activation toggles the check.</summary>
    public bool IsCheckable { get => (bool)GetValue(IsCheckableProperty)!; set => SetValue(IsCheckableProperty, value); }

    /// <summary>Gets or sets checked state.</summary>
    public bool IsChecked { get => (bool)GetValue(IsCheckedProperty)!; set => SetValue(IsCheckedProperty, value); }

    /// <summary>Gets or sets whether this item's child popup is open.</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool IsSubmenuOpen { get => (bool)GetValue(IsSubmenuOpenProperty)!; set => SetValue(IsSubmenuOpenProperty, value); }

    /// <summary>Gets or sets whether leaf activation preserves open menus.</summary>
    public bool StaysOpenOnClick { get => (bool)GetValue(StaysOpenOnClickProperty)!; set => SetValue(StaysOpenOnClickProperty, value); }

    /// <summary>Gets whether menu interaction highlights this item.</summary>
    public bool IsHighlighted { get => (bool)GetValue(IsHighlightedProperty)!; protected set => SetValue(IsHighlightedPropertyKey, value); }

    /// <inheritdoc/>
    internal override bool PresentsItemsInline => false;

    /// <summary>Gets or sets the current retained-container owner.</summary>
    internal MenuNavigation? ParentMenu
    {
        get;
        set
        {
            field = value;
            UpdateRole();
        }
    }

    /// <summary>Gets whether the item and every desktop menu owner permit activation.</summary>
    internal bool CanActivate => IsTreeEnabled() && IsMenuOwnerEnabled();

    /// <summary>Closes descendants before releasing the parent popup.</summary>
    internal void CloseBranch()
    {
        _pointerHeld = false;
        ExceptionDispatchInfo? failure = null;
        try
        {
            _navigation.Dismiss();
        }
        catch (Exception exception)
        {
            failure = ExceptionDispatchInfo.Capture(exception);
        }

        try
        {
            SetCurrentValue(IsSubmenuOpenProperty, false);
        }
        catch (Exception exception)
        {
            failure ??= ExceptionDispatchInfo.Capture(exception);
        }

        failure?.Throw();
    }

    /// <summary>Publishes selection without replacing application values.</summary>
    /// <param name="value">The new interaction state.</param>
    internal void SetHighlight(bool value) => SetValue(IsHighlightedPropertyKey, value);

    /// <summary>Activates the item as a click or a submenu open would, on behalf of an automation client.</summary>
    internal void PerformAutomationActivate()
    {
        VerifyAccess();
        Activate();
    }

    /// <inheritdoc/>
    protected override Automation.Peers.AutomationPeer? OnCreateAutomationPeer() => new Automation.Peers.MenuItemAutomationPeer(this);

    /// <inheritdoc/>
    protected override DependencyObject GetContainerForItemOverride() => new MenuItem();

    /// <inheritdoc/>
    protected override bool IsItemItsOwnContainerOverride(object item) => item is MenuItem or Separator;

    /// <inheritdoc/>
    protected override void PrepareContainerForItemOverride(DependencyObject element, object item) => _navigation.Prepare(element, item);

    /// <inheritdoc/>
    protected override void ClearContainerForItemOverride(DependencyObject element, object item) => _navigation.Clear(element, item);

    /// <summary>Measures the header while retaining generated child containers outside owner layout.</summary>
    /// <param name="constraint">The available space.</param>
    /// <returns>The header size.</returns>
    protected override Size MeasureOverride(Size constraint)
    {
        RefreshItemContainers();
        _ = MeasureControlContent(constraint);
        if (Template is not null)
        {
            return TemplateRoot?.DesiredSize ?? default;
        }

        var gutter = ParentMenu?.Owner is Menu ? 0 : SubmenuGutter;
        return new(
            HeaderPresentation.DesiredSize.Width + Padding.Left + Padding.Right + gutter,
            Math.Max(MinimumHeaderHeight, HeaderPresentation.DesiredSize.Height + Padding.Top + Padding.Bottom));
    }

    /// <inheritdoc/>
    protected override Size ArrangeOverride(Size arrangeBounds)
    {
        if (Template is not null)
        {
            TemplateRoot?.Arrange(new(0, 0, arrangeBounds.Width, arrangeBounds.Height));
            return arrangeBounds;
        }

        var inset = (ParentMenu?.Owner is Menu ? 0 : HeaderInset) + Padding.Left;
        var trailing = (ParentMenu?.Owner is Menu ? 0 : ArrowGutter) + Padding.Right;
        HeaderPresentation.Arrange(new(
            inset,
            Padding.Top,
            Math.Max(0, arrangeBounds.Width - inset - trailing),
            Math.Max(0, arrangeBounds.Height - Padding.Top - Padding.Bottom)));

        return arrangeBounds;
    }

    /// <summary>Draws the default selection, checked mark and submenu direction.</summary>
    /// <param name="drawingContext">The drawing collector.</param>
    protected override void OnRender(DrawingContext drawingContext)
    {
        base.OnRender(drawingContext);
        if (Template is not null)
        {
            return;
        }

        var bounds = new Rect(0, 0, RenderSize.Width, RenderSize.Height);
        drawingContext.DrawRectangle(IsHighlighted ? SelectionBrush : Background, null, bounds);
        var brush = IsEnabled ? Foreground ?? Brushes.Black : Brushes.Gray;
        var mid = RenderSize.Height / CenterDivisor;
        if (IsChecked)
        {
            drawingContext.DrawRectangle(brush, null, new(MarkInset, Math.Max(0, mid - MarkHalfSize), MarkInset, MarkInset));
        }

        if (Items.IsEmpty || ParentMenu?.Owner is Menu)
        {
            return;
        }

        var x = Math.Max(0, RenderSize.Width - ArrowInset);
        drawingContext.DrawText("›", brush, FontSize, new(x, Math.Max(0, (RenderSize.Height - FontSize) / CenterDivisor)));
    }

    /// <summary>Raises the checked-state event.</summary>
    /// <param name="e">The routed event.</param>
    protected virtual void OnChecked(RoutedEventArgs e)
    {
        e.RoutedEvent ??= CheckedEvent;
        RaiseEvent(e);
    }

    /// <summary>Raises the unchecked-state event.</summary>
    /// <param name="e">The routed event.</param>
    protected virtual void OnUnchecked(RoutedEventArgs e)
    {
        e.RoutedEvent ??= UncheckedEvent;
        RaiseEvent(e);
    }

    /// <summary>Raises the submenu presentation event.</summary>
    /// <param name="e">The routed event.</param>
    protected virtual void OnSubmenuOpened(RoutedEventArgs e)
    {
        e.RoutedEvent ??= SubmenuOpenedEvent;
        RaiseEvent(e);
    }

    /// <summary>Raises the submenu dismissal event.</summary>
    /// <param name="e">The routed event.</param>
    protected virtual void OnSubmenuClosed(RoutedEventArgs e)
    {
        e.RoutedEvent ??= SubmenuClosedEvent;
        RaiseEvent(e);
    }

    /// <summary>Raises the leaf event after updating checked state.</summary>
    protected virtual void OnClick()
    {
        if (IsCheckable)
        {
            SetCurrentValue(IsCheckedProperty, !IsChecked);
        }

        RaiseEvent(new(ClickEvent) { Source = this });
        ExecuteCommand();
    }

    /// <inheritdoc/>
    protected override void OnPointerPressed(Point position)
    {
        EnterMenuModeForPointer(position);
        base.OnPointerPressed(position);
        _pointerHeld = CanActivate && Contains(position);
        SetPressed(_pointerHeld);
        if (!_pointerHeld)
        {
            return;
        }

        ParentMenu?.Select(this, true);
        if (Items.IsEmpty)
        {
            return;
        }

        var wasOpen = IsSubmenuOpen;
        SetCurrentValue(IsSubmenuOpenProperty, !wasOpen);
        LeaveTopLevelMenuMode(wasOpen);
    }

    /// <inheritdoc/>
    protected override void OnPointerReleased(Point position)
    {
        base.OnPointerReleased(position);
        var held = _pointerHeld;
        _pointerHeld = false;
        SetPressed(false);
        if (!held || !Contains(position) || !Items.IsEmpty)
        {
            return;
        }

        Activate();
    }

    /// <inheritdoc/>
    protected override void OnPointerCanceled()
    {
        _pointerHeld = false;
        SetPressed(false);
        base.OnPointerCanceled();
    }

    /// <inheritdoc/>
    protected override void OnPointerEntered(Point position)
    {
        base.OnPointerEntered(position);
        if (!CanActivate)
        {
            return;
        }

        ParentMenu?.Select(this, false, true);
    }

    /// <inheritdoc/>
    protected override void OnPointerExited(Point position)
    {
        base.OnPointerExited(position);
        if (IsSubmenuOpen || ReferenceEquals(Keyboard.FocusedElement, this))
        {
            return;
        }

        ParentMenu?.Unselect(this);
    }

    /// <inheritdoc/>
    protected override void OnLostKeyboardFocus(KeyboardFocusChangedEventArgs e)
    {
        base.OnLostKeyboardFocus(e);
        LeaveMenuModeWhenFocusLeaves(e);
        if (!ReferenceEquals(e.Source, this) || IsSubmenuOpen)
        {
            return;
        }

        ParentMenu?.Unselect(this);
    }

    /// <inheritdoc/>
    protected override void OnGotKeyboardFocus(KeyboardFocusChangedEventArgs e)
    {
        base.OnGotKeyboardFocus(e);
        if (!ReferenceEquals(e.Source, this))
        {
            return;
        }

        ParentMenu?.Select(this, false);
        EnterMenuModeOnFocus(e.OldFocus);
    }

    /// <inheritdoc/>
    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.Handled || !CanActivate)
        {
            return;
        }

        e.Handled = HandleKey(e);
    }

    /// <inheritdoc/>
    protected override void OnItemsChanged(NotifyCollectionChangedEventArgs e)
    {
        base.OnItemsChanged(e);
        UpdateRole();
        if (!Items.IsEmpty || !IsSubmenuOpen)
        {
            return;
        }

        CloseBranch();
    }

    /// <inheritdoc/>
    protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
    {
        base.OnPropertyChanged(e);
        if (e.Property == DataContextProperty && _submenu is not null)
        {
            _submenu.DataContext = DataContext;
            ItemsHostPanel.DataContext = DataContext;
            RefreshItemContainers();
        }

        if (e.Property == IsSubmenuOpenProperty && !_synchronizing && _submenu is not null)
        {
            UpdateSubmenu();
        }
        else if (e.Property == TemplateProperty && _submenu is not null)
        {
            // The popup of the previous template no longer shows the submenu; the next template supplies its own when it is applied.
            UseTemplateSubmenu(null);
        }
        else if (e.Property == IsCheckedProperty)
        {
            UpdateCheckedState();
        }
        else if (IsInputDisabled(e))
        {
            CloseBranch();
        }
    }

    /// <summary>Publishes closed state before invoking callbacks that can fail or reenter.</summary>
    /// <param name="sender">The retained popup.</param>
    /// <param name="args">The completed surface transition.</param>
    [SuppressMessage("Safety", "SST2490", Justification = "Cleanup, selection retirement and notification must all run before the first failure propagates.")]
    private void HandleSubmenuClosed(object? sender, EventArgs args)
    {
        ExceptionDispatchInfo? failure = null;
        _synchronizing = true;
        try
        {
            SetCurrentValue(IsSubmenuOpenProperty, false);
        }
        catch (Exception exception)
        {
            failure = ExceptionDispatchInfo.Capture(exception);
        }
        finally
        {
            _synchronizing = false;
        }

        try
        {
            _navigation.Dismiss();
        }
        catch (Exception exception)
        {
            failure ??= ExceptionDispatchInfo.Capture(exception);
        }

        try
        {
            ParentMenu?.Unselect(this);
        }
        catch (Exception exception)
        {
            failure ??= ExceptionDispatchInfo.Capture(exception);
        }

        try
        {
            OnSubmenuClosed(new(SubmenuClosedEvent) { Source = this });
        }
        catch (Exception exception)
        {
            failure ??= ExceptionDispatchInfo.Capture(exception);
        }

        try
        {
            if (!_updatingSubmenu && IsSubmenuOpen != ActiveSubmenu.IsOpen)
            {
                UpdateSubmenu();
            }
        }
        catch (Exception exception)
        {
            failure ??= ExceptionDispatchInfo.Capture(exception);
        }

        failure?.Throw();
    }

    /// <summary>Checks whether this change made the header ineligible for input.</summary>
    /// <param name="args">The completed property change.</param>
    /// <returns>Whether active gestures must be dismissed.</returns>
    private bool IsInputDisabled(DependencyPropertyChangedEventArgs args) =>
        (args.Property == IsEnabledProperty && !IsEnabled) || (args.Property == VisibilityProperty && Visibility != Visibility.Visible);

    /// <summary>Publishes the distinct virtual checked-state hooks.</summary>
    private void UpdateCheckedState()
    {
        if (IsChecked)
        {
            OnChecked(new(CheckedEvent) { Source = this });
            return;
        }

        OnUnchecked(new(UncheckedEvent) { Source = this });
    }

    /// <summary>Applies the orientation-specific menu keyboard contract.</summary>
    /// <param name="e">The routed physical transition.</param>
    /// <returns>Whether the key belongs to menu interaction.</returns>
    private bool HandleKey(KeyEventArgs e) => e.Key switch
    {
        Key.Escape => RetreatKey(),
        Key.Enter or Key.Space => ActivateKey(e),
        Key.Home => SelectFirstKey(),
        _ => ParentMenu?.Owner is Menu ? HandleTopLevelKey(ToLogicalHorizontalKey(e.Key, FlowDirection)) : HandleSubmenuKey(ToLogicalHorizontalKey(e.Key, FlowDirection)),
    };

    /// <summary>Handles the common branch retreat key.</summary>
    /// <returns>Whether the key was consumed.</returns>
    private bool RetreatKey()
    {
        Retreat();
        return true;
    }

    /// <summary>Handles a physical activation key without native-repeat duplication.</summary>
    /// <param name="e">The key transition.</param>
    /// <returns>Whether the key was consumed.</returns>
    private bool ActivateKey(KeyEventArgs e)
    {
        if (e.IsRepeat)
        {
            return true;
        }

        Activate();
        return true;
    }

    /// <summary>Handles the Home navigation key.</summary>
    /// <returns>Whether the key was consumed.</returns>
    private bool SelectFirstKey()
    {
        ParentMenu?.Move(0);
        return true;
    }

    /// <summary>Interprets horizontal top-level menu navigation.</summary>
    /// <param name="key">The physical key.</param>
    /// <returns>Whether menu interaction consumed the key.</returns>
    private bool HandleTopLevelKey(Key key)
    {
        if (key == Key.Down)
        {
            OpenAndFocus();
            return true;
        }

        if (key is not (Key.Left or Key.Right))
        {
            return false;
        }

        ParentMenu?.Move(key == Key.Left ? -1 : 1);
        return true;
    }

    /// <summary>Interprets vertical sibling navigation and nested branch retreat.</summary>
    /// <param name="key">The physical key.</param>
    /// <returns>Whether menu interaction consumed the key.</returns>
    private bool HandleSubmenuKey(Key key)
    {
        if (key == Key.Left)
        {
            Retreat();
            return true;
        }

        if (key == Key.Right)
        {
            OpenAndFocus();
            return true;
        }

        if (key is not (Key.Up or Key.Down))
        {
            return false;
        }

        ParentMenu?.Move(key == Key.Up ? -1 : 1);
        return true;
    }

    /// <summary>Closes one submenu level and restores the corresponding header focus.</summary>
    private void Retreat()
    {
        if (IsSubmenuOpen)
        {
            CloseBranch();
            StopOpeningOnMouseEnter();
            return;
        }

        if (ParentMenu?.Owner is MenuItem parent)
        {
            parent.CloseBranch();
            _ = parent.Focus();
            StopOpeningOnMouseEnter();
            return;
        }

        ParentMenu?.Dismiss();
    }

    /// <summary>Rejects activation through disabled or actively dismissing logical menu owners.</summary>
    /// <returns>Whether the explicit menu ownership chain permits input.</returns>
    private bool IsMenuOwnerEnabled() => ParentMenu is not { IsDismissing: true } && (ParentMenu?.Owner is not MenuItem parent || parent.CanActivate);

    /// <summary>Checks effective state through the current independent visual tree.</summary>
    /// <returns>Whether all visual ancestors permit input.</returns>
    private bool IsTreeEnabled()
    {
        for (Visual? current = this; current is not null; current = current.VisualParent)
        {
            if (current is UIElement { IsEnabled: false } or UIElement { Visibility: not Visibility.Visible })
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Checks owner-local pointer bounds.</summary>
    /// <param name="point">The pointer position.</param>
    /// <returns>Whether the point lies within the header.</returns>
    private bool Contains(Point point) => point.X >= 0 && point.Y >= 0 && point.X <= RenderSize.Width && point.Y <= RenderSize.Height;

    /// <summary>Completes one bounded leaf or header activation.</summary>
    private void Activate()
    {
        if (!CanActivate || _activating)
        {
            return;
        }

        if (!Items.IsEmpty)
        {
            OpenAndFocus();
            return;
        }

        _activating = true;
        try
        {
            ExceptionDispatchInfo? failure = null;
            try
            {
                OnClick();
            }
            catch (Exception exception)
            {
                failure = ExceptionDispatchInfo.Capture(exception);
            }

            if (!StaysOpenOnClick)
            {
                DismissAfterActivation(ref failure);
            }

            failure?.Throw();
        }
        finally
        {
            _activating = false;
        }
    }

    /// <summary>Preserves the activation failure while still releasing the owning branch.</summary>
    /// <param name="failure">The first failure, if any.</param>
    private void DismissAfterActivation(ref ExceptionDispatchInfo? failure)
    {
        try
        {
            DismissOwnerBranch();
        }
        catch (Exception exception)
        {
            failure ??= ExceptionDispatchInfo.Capture(exception);
        }
    }

    /// <summary>Finds the root before callbacks can change ancestry, then dismisses it once.</summary>
    private void DismissOwnerBranch()
    {
        var owner = ParentMenu;
        MenuItem? root = null;
        while (owner?.Owner is MenuItem parent)
        {
            root = parent;
            owner = parent.ParentMenu;
        }

        if (owner is not null)
        {
            owner.Dismiss();
            return;
        }

        root?.CloseBranch();
    }

    /// <summary>Opens a header and transfers focus into the first eligible child.</summary>
    private void OpenAndFocus()
    {
        if (Items.IsEmpty)
        {
            return;
        }

        ParentMenu?.RootMenu?.EnterMenuMode(false, Keyboard.FocusedElement);
        SetCurrentValue(IsSubmenuOpenProperty, true);
        if (!IsSubmenuOpen)
        {
            return;
        }

        _navigation.Move(0);
    }

    /// <summary>Releases the parent surface even when a descendant transition callback fails.</summary>
    private void CloseSubmenuSurface()
    {
        ExceptionDispatchInfo? failure = null;
        try
        {
            _navigation.Dismiss();
        }
        catch (Exception exception)
        {
            failure = ExceptionDispatchInfo.Capture(exception);
        }

        try
        {
            ActiveSubmenu.SetCurrentValue(Primitives.Popup.IsOpenProperty, false);
        }
        catch (Exception exception)
        {
            failure ??= ExceptionDispatchInfo.Capture(exception);
        }

        failure?.Throw();
    }

    /// <summary>Synchronizes dependency-property state with real popup ownership.</summary>
    private void UpdateSubmenu()
    {
        if (_updatingSubmenu)
        {
            return;
        }

        _updatingSubmenu = true;
        try
        {
            ExceptionDispatchInfo? failure = null;
            TryUpdateSubmenuCore(ref failure);
            if (IsSubmenuOpen != ActiveSubmenu.IsOpen)
            {
                TryUpdateSubmenuCore(ref failure);
            }

            if (IsSubmenuOpen != ActiveSubmenu.IsOpen)
            {
                TrySynchronizeSubmenuState(ref failure);
            }

            failure?.Throw();
        }
        finally
        {
            _updatingSubmenu = false;
        }
    }

    /// <summary>Completes a bounded presentation pass without replacing an earlier callback failure.</summary>
    /// <param name="failure">The first transition or synchronization failure.</param>
    private void TryUpdateSubmenuCore(ref ExceptionDispatchInfo? failure)
    {
        try
        {
            UpdateSubmenuCore();
        }
        catch (Exception exception)
        {
            failure ??= ExceptionDispatchInfo.Capture(exception);
        }
    }

    /// <summary>Restores actual popup state without replacing the original operation failure.</summary>
    /// <param name="failure">Any synchronization callback failure.</param>
    private void TrySynchronizeSubmenuState(ref ExceptionDispatchInfo? failure)
    {
        try
        {
            SetCurrentValue(IsSubmenuOpenProperty, ActiveSubmenu.IsOpen);
        }
        catch (Exception exception)
        {
            failure ??= ExceptionDispatchInfo.Capture(exception);
        }
    }

    /// <summary>Performs one presentation pass using the current property state.</summary>
    private void UpdateSubmenuCore()
    {
        if (!IsSubmenuOpen)
        {
            CloseSubmenuSurface();
            return;
        }

        if (!CanActivate || Items.IsEmpty || ParentMenu is { IsDismissing: true })
        {
            SetCurrentValue(IsSubmenuOpenProperty, false);
            return;
        }

        try
        {
            ParentMenu?.Select(this, false);
        }
        catch
        {
            ExceptionDispatchInfo? synchronizationFailure = null;
            TrySynchronizeSubmenuState(ref synchronizationFailure);
            throw;
        }

        if (!IsSubmenuOpen || !CanActivate)
        {
            return;
        }

        Measure(new(double.PositiveInfinity, double.PositiveInfinity));
        _submenu.Placement = ParentMenu?.Owner is Menu ? Primitives.PlacementMode.Bottom : Primitives.PlacementMode.Right;
        try
        {
            ActiveSubmenu.SetCurrentValue(Primitives.Popup.IsOpenProperty, true);
        }
        catch
        {
            ExceptionDispatchInfo? synchronizationFailure = null;
            TrySynchronizeSubmenuState(ref synchronizationFailure);
            throw;
        }
    }
}

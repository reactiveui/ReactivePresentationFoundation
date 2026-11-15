// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Windows.Controls.Ribbon/Microsoft/Windows/Controls/Ribbon/RibbonQuickAccessToolBar.cs.
using System.Collections.Specialized;
using System.ComponentModel;
using System.Windows.Automation.Peers;
using System.Windows.Controls.Primitives;
using System.Windows.Controls.Ribbon.Primitives;
using System.Windows.Input;

namespace System.Windows.Controls.Ribbon;

#nullable disable annotations

/// <summary>
/// The quick access toolbar of the ribbon: a row of controls the user chose, which does not wrap. The controls that do not fit are shown in a popup
/// that opens from a button at the end of the toolbar, together with the customize menu.
/// </summary>
[TemplatePart(Name = MainPanelTemplatePartName, Type = typeof(ItemsPresenter))]
[TemplatePart(Name = OverflowPanelTemplatePartName, Type = typeof(RibbonQuickAccessToolBarOverflowPanel))]
[TemplatePart(Name = OverflowPopupTemplatePartName, Type = typeof(Popup))]
[TemplatePart(Name = OverflowButtonTemplatePartName, Type = typeof(RibbonToggleButton))]
public partial class RibbonQuickAccessToolBar : ItemsControl
{
    /// <summary>Identifies the <see cref="Ribbon"/> dependency property.</summary>
    public static readonly DependencyProperty RibbonProperty = RibbonControlService.RibbonProperty.AddOwner(typeof(RibbonQuickAccessToolBar));

    /// <summary>Identifies the <see cref="IsOverflowOpen"/> dependency property.</summary>
    public static readonly DependencyProperty IsOverflowOpenProperty = DependencyProperty.Register(
        nameof(IsOverflowOpen),
        typeof(bool),
        typeof(RibbonQuickAccessToolBar),
        new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnIsOverflowOpenChanged, static (d, value) => CoerceIsOverflowOpen(d, value)));

    /// <summary>Identifies the <see cref="HasOverflowItems"/> dependency property.</summary>
    public static readonly DependencyProperty HasOverflowItemsProperty;

    /// <summary>Identifies the IsOverflowItem attached dependency property.</summary>
    public static readonly DependencyProperty IsOverflowItemProperty;

    /// <summary>Identifies the <see cref="CustomizeMenuButton"/> dependency property.</summary>
    public static readonly DependencyProperty CustomizeMenuButtonProperty =
        DependencyProperty.Register(nameof(CustomizeMenuButton), typeof(RibbonMenuButton), typeof(RibbonQuickAccessToolBar));

    /// <summary>Identifies the clone routed event, which asks for the copy of a control that is added to the toolbar.</summary>
    public static readonly RoutedEvent CloneEvent =
        EventManager.RegisterRoutedEvent("Clone", RoutingStrategy.Bubble, typeof(RibbonQuickAccessToolBarCloneEventHandler), typeof(RibbonQuickAccessToolBar));

    /// <summary>Stores the key that writes the IsOverflowItem attached dependency property.</summary>
    internal static readonly DependencyPropertyKey IsOverflowItemPropertyKey = DependencyProperty.RegisterAttachedReadOnly(
        "IsOverflowItem",
        typeof(bool),
        typeof(RibbonQuickAccessToolBar),
        new FrameworkPropertyMetadata(false));

    /// <summary>The name of the part of the template that presents the controls that fit into the toolbar.</summary>
    private const string MainPanelTemplatePartName = "PART_MainPanel";

    /// <summary>The name of the part of the template that is the panel of the controls that do not fit.</summary>
    private const string OverflowPanelTemplatePartName = "PART_OverflowPanel";

    /// <summary>The name of the part of the template that is the popup of the controls that do not fit.</summary>
    private const string OverflowPopupTemplatePartName = "PART_OverflowPopup";

    /// <summary>The name of the part of the template that is the button that opens the popup of the controls that do not fit.</summary>
    private const string OverflowButtonTemplatePartName = "PART_OverflowButton";

    /// <summary>Stores the key that writes the <see cref="HasOverflowItems"/> dependency property.</summary>
    private static readonly DependencyPropertyKey HasOverflowItemsPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(HasOverflowItems),
        typeof(bool),
        typeof(RibbonQuickAccessToolBar),
        new FrameworkPropertyMetadata(false, OnHasOverflowItemsChanged));

    /// <summary>The panel of the controls that do not fit.</summary>
    private RibbonQuickAccessToolBarOverflowPanel _overflowPanel;

    /// <summary>The popup that shows the overflow panel.</summary>
    private Popup _overflowPopup;

    /// <summary>The button that opens the overflow popup.</summary>
    private RibbonToggleButton _overflowButton;

    /// <summary>Whether a context menu of the toolbar is open.</summary>
    private bool _inContextMenu;

    /// <summary>Whether Escape returns the focus to the overflow button.</summary>
    private bool _retainFocusOnEscape;

    /// <summary>Initializes static members of the <see cref="RibbonQuickAccessToolBar"/> class.</summary>
    static RibbonQuickAccessToolBar()
    {
        HasOverflowItemsProperty = HasOverflowItemsPropertyKey.DependencyProperty;
        IsOverflowItemProperty = IsOverflowItemPropertyKey.DependencyProperty;
        var ownerType = typeof(RibbonQuickAccessToolBar);
        DefaultStyleKeyProperty.OverrideMetadata(ownerType, new FrameworkPropertyMetadata(ownerType));
        FocusableProperty.OverrideMetadata(ownerType, new FrameworkPropertyMetadata(false));

        // Without this the first tab header is closer to the first control of the toolbar than the second control, in the classic theme,
        // and the right arrow key would leave the toolbar. A local search in the toolbar is made before a search in the whole ribbon.
        KeyboardNavigation.DirectionalNavigationProperty.OverrideMetadata(ownerType, new FrameworkPropertyMetadata(KeyboardNavigationMode.Local));

        // The items control generates the controls into its host and reconciles the host with them. That needs every control to be a child of the
        // host, so the controls of the overflow panel are brought back before anything makes the items control reconcile them.
        var template = new ItemsPanelTemplate { StandaloneFactory = static () => new RibbonQuickAccessToolBarPanel() };
        template.Seal();
        ItemsPanelProperty.OverrideMetadata(ownerType, new FrameworkPropertyMetadata(template, OnItemPresentationChanged));
        RegisterPresentationHandlers(ownerType);
        RegisterClassHandlers(ownerType);
        DefaultControlStyle.RegisterStyle(ownerType, CreateDefaultStyle());
    }

    /// <summary>Gets or sets the menu button that customizes the toolbar. It is shown after the controls, or in the overflow popup while there are controls in it.</summary>
    public RibbonMenuButton CustomizeMenuButton
    {
        get => (RibbonMenuButton)GetValue(CustomizeMenuButtonProperty);
        set => SetValue(CustomizeMenuButtonProperty, value);
    }

    /// <summary>Gets a value indicating whether controls do not fit into the toolbar and are in the overflow popup.</summary>
    public bool HasOverflowItems
    {
        get => (bool)GetValue(HasOverflowItemsProperty);
        internal set => SetValue(HasOverflowItemsPropertyKey, value);
    }

    /// <summary>Gets or sets a value indicating whether the overflow popup is open. It stays closed while there are no controls in it.</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool IsOverflowOpen
    {
        get => (bool)GetValue(IsOverflowOpenProperty);
        set => SetValue(IsOverflowOpenProperty, value);
    }

    /// <summary>Gets the ribbon the toolbar belongs to; the toolbar takes its visual style brushes from it.</summary>
    public Ribbon Ribbon => RibbonControlService.GetRibbon(this);

    /// <summary>Gets the panel that hosts the controls that fit into the toolbar.</summary>
    internal RibbonQuickAccessToolBarPanel MainPanel => ItemsHostPanel as RibbonQuickAccessToolBarPanel;

    /// <summary>Gets the panel of the controls that do not fit.</summary>
    internal RibbonQuickAccessToolBarOverflowPanel OverflowPanel => _overflowPanel;

    /// <summary>Gets whether the element is shown in the overflow popup of the toolbar.</summary>
    /// <param name="element">The element.</param>
    /// <returns>Whether the element is in the overflow popup.</returns>
    public static bool GetIsOverflowItem(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (bool)element.GetValue(IsOverflowItemProperty);
    }

    /// <summary>Adds a handler of the clone event to an element.</summary>
    /// <param name="element">The element.</param>
    /// <param name="handler">The handler.</param>
    public static void AddCloneHandler(DependencyObject element, RibbonQuickAccessToolBarCloneEventHandler handler) => RibbonHelper.AddHandler(element, CloneEvent, handler);

    /// <summary>Removes a handler of the clone event from an element.</summary>
    /// <param name="element">The element.</param>
    /// <param name="handler">The handler.</param>
    public static void RemoveCloneHandler(DependencyObject element, RibbonQuickAccessToolBarCloneEventHandler handler) => RibbonHelper.RemoveHandler(element, CloneEvent, handler);

    /// <summary>Finds the parts of the template and gives the key tips of the controls of the toolbar, and of the overflow popup, to the key tip service.</summary>
    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();

        // The controls in the previous overflow panel go back to the host, which presents them in the toolbar again.
        MainPanel?.ReclaimOverflowChildren();
        _overflowPanel = GetTemplateChild(OverflowPanelTemplatePartName) as RibbonQuickAccessToolBarOverflowPanel;
        _overflowPopup = GetTemplateChild(OverflowPopupTemplatePartName) as Popup;
        _overflowButton = GetTemplateChild(OverflowButtonTemplatePartName) as RibbonToggleButton;
        _overflowButton?.ToolTipTitle = RibbonStrings.QuickAccessToolBarOverflowButtonToolTip;

        // The key tips of the controls are generated for the controls the enumeration lists, in the toolbar and in the overflow popup.
        IEnumerable<DependencyObject> keyTipAutoGenerationElements = new KeyTipAutoGenerationElements(this);
        KeyTipService.SetKeyTipAutoGenerationElements(this, keyTipAutoGenerationElements);
        if (_overflowPanel is null)
        {
            return;
        }

        KeyTipService.SetKeyTipAutoGenerationElements(_overflowPanel, keyTipAutoGenerationElements);
    }

    /// <summary>Writes the attached property that tells whether an element is shown in the overflow popup.</summary>
    /// <param name="element">The element.</param>
    /// <param name="value">The value.</param>
    internal static void SetIsOverflowItem(DependencyObject element, object value) => element.SetValue(IsOverflowItemPropertyKey, value);

    /// <summary>Determines whether the toolbar contains a control with an identifier.</summary>
    /// <param name="targetID">The identifier.</param>
    /// <returns>Whether a control has the identifier.</returns>
    internal bool ContainsId(object targetID)
    {
        foreach (var item in Items)
        {
            if (item is DependencyObject dependencyObject && Equals(RibbonControlService.GetQuickAccessToolBarId(dependencyObject), targetID))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Gives the toolbar and its items host the chance to lay out again, and brings the controls of the overflow popup back to the host before they are reconciled.</summary>
    /// <param name="e">The change.</param>
    protected override void OnItemsChanged(NotifyCollectionChangedEventArgs e)
    {
        MainPanel?.ReclaimOverflowChildren();
        InvalidateLayout();
        base.OnItemsChanged(e);
    }

    /// <summary>Creates the automation peer of the toolbar.</summary>
    /// <returns>The peer.</returns>
    protected override AutomationPeer OnCreateAutomationPeer() => new RibbonQuickAccessToolBarAutomationPeer(this);

    /// <summary>Handles the keys that open and close the overflow popup.</summary>
    /// <param name="e">The event data.</param>
    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.Handled)
        {
            return;
        }

        RibbonHelper.HandleDropDownKeyDown(
            this,
            e,
            () => IsOverflowOpen,
            value => IsOverflowOpen = value,
            _retainFocusOnEscape ? _overflowButton : null,
            RibbonHelper.TryGetChild(_overflowPopup));
    }

    /// <summary>Creates the container of an item: a ribbon control that presents it.</summary>
    /// <returns>The container.</returns>
    protected override DependencyObject GetContainerForItemOverride() => new RibbonControl();

    /// <summary>Determines whether an item is its own container, which a ribbon control is.</summary>
    /// <param name="item">The item.</param>
    /// <returns>Whether the item is a ribbon control.</returns>
    protected override bool IsItemItsOwnContainerOverride(object item) => item is RibbonControl;

    /// <summary>Marks the container as being in the toolbar and gives it the item as its content.</summary>
    /// <param name="element">The container.</param>
    /// <param name="item">The item.</param>
    protected override void PrepareContainerForItemOverride(DependencyObject element, object item)
    {
        base.PrepareContainerForItemOverride(element, item);
        var ribbonControl = (RibbonControl)element;
        ribbonControl.IsInQuickAccessToolBar = true;

        // A ribbon control that is an item is its own container, and cannot be its own content.
        if (ReferenceEquals(ribbonControl, item))
        {
            return;
        }

        ribbonControl.Content = item;
    }

    /// <summary>Clears the properties the container took from the toolbar.</summary>
    /// <param name="element">The container.</param>
    /// <param name="item">The item.</param>
    protected override void ClearContainerForItemOverride(DependencyObject element, object item)
    {
        base.ClearContainerForItemOverride(element, item);
        RibbonHelper.ClearPseudoInheritedProperties(element);
    }

    /// <summary>Gives the key tips of the controls of the overflow popup the placement of the toolbar, and hides the key tip of the overflow button while it is not shown.</summary>
    /// <param name="e">The event data.</param>
    protected virtual void OnActivatingKeyTip(ActivatingKeyTipEventArgs e)
    {
        if (!ReferenceEquals(e.OriginalSource, _overflowButton))
        {
            return;
        }

        if (_overflowButton.IsVisible)
        {
            RibbonHelper.SetDefaultQatKeyTipPlacement(e);
        }
        else
        {
            e.KeyTipVisibility = Visibility.Collapsed;
        }
    }

    /// <summary>Opens the overflow popup when the key tip of the overflow button is accessed, and makes the popup the next key tip scope.</summary>
    /// <param name="e">The event data.</param>
    protected virtual void OnPreviewKeyTipAccessed(KeyTipAccessedEventArgs e)
    {
        if (!ReferenceEquals(e.OriginalSource, _overflowButton))
        {
            return;
        }

        if (HasOverflowItems && !IsOverflowOpen)
        {
            IsOverflowOpen = true;
            var popupChild = RibbonHelper.TryGetChild(_overflowPopup);
            if (popupChild is not null)
            {
                KeyTipService.SetIsKeyTipScope(popupChild, true);
                e.TargetKeyTipScope = popupChild;
            }
        }

        e.Handled = true;
    }

    /// <summary>Closes the overflow popup while there are no controls in it.</summary>
    /// <param name="d">The toolbar.</param>
    /// <param name="baseValue">The value that was set.</param>
    /// <returns>Whether the popup is open.</returns>
    private static bool CoerceIsOverflowOpen(DependencyObject d, object baseValue) => ((RibbonQuickAccessToolBar)d).HasOverflowItems && (bool)baseValue;

    /// <summary>Moves the focus and the capture into the overflow popup, and tells the automation clients.</summary>
    /// <param name="sender">The toolbar.</param>
    /// <param name="e">The change.</param>
    private static void OnIsOverflowOpenChanged(DependencyObject sender, DependencyPropertyChangedEventArgs e)
    {
        var qat = (RibbonQuickAccessToolBar)sender;

        // A popup closed by an action of a context menu, or by the context menu of a parent that was opened on the toolbar, never raises
        // the closing event of the context menu, so the flag is reset here.
        qat._inContextMenu = false;
        var popupChild = RibbonHelper.TryGetChild(qat._overflowPopup);
        RibbonHelper.HandleIsDropDownChanged(qat, () => qat.IsOverflowOpen, popupChild, popupChild);
        if ((bool)e.NewValue)
        {
            qat._retainFocusOnEscape = RibbonHelper.IsKeyboardMostRecentInputDevice();
        }

        (UIElementAutomationPeer.FromElement(qat) as RibbonQuickAccessToolBarAutomationPeer)?.RaiseExpandCollapseAutomationEvent((bool)e.OldValue, (bool)e.NewValue);
    }

    /// <summary>Closes the overflow popup when the last control leaves it.</summary>
    /// <param name="sender">The toolbar.</param>
    /// <param name="e">The change.</param>
    private static void OnHasOverflowItemsChanged(DependencyObject sender, DependencyPropertyChangedEventArgs e) => sender.CoerceValue(IsOverflowOpenProperty);

    /// <summary>Brings the controls of the overflow popup back to the items host, as the items control reconciles its containers after a change of their presentation.</summary>
    /// <param name="d">The toolbar.</param>
    /// <param name="e">The change.</param>
    private static void OnItemPresentationChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) => ((RibbonQuickAccessToolBar)d).MainPanel?.ReclaimOverflowChildren();

    /// <summary>Makes the toolbar bring its controls back from the overflow popup before a change of a property that makes the items control present its containers again.</summary>
    /// <param name="ownerType">The type of the toolbar.</param>
    private static void RegisterPresentationHandlers(Type ownerType)
    {
        ItemContainerStyleProperty.OverrideMetadata(ownerType, new FrameworkPropertyMetadata(OnItemPresentationChanged));
        ItemContainerStyleSelectorProperty.OverrideMetadata(ownerType, new FrameworkPropertyMetadata(OnItemPresentationChanged));
        ItemStringFormatProperty.OverrideMetadata(ownerType, new FrameworkPropertyMetadata(OnItemPresentationChanged));
        AlternationCountProperty.OverrideMetadata(ownerType, new FrameworkPropertyMetadata(OnItemPresentationChanged));
        ItemTemplateProperty.OverrideMetadata(ownerType, new FrameworkPropertyMetadata(OnItemPresentationChanged));
        ItemTemplateSelectorProperty.OverrideMetadata(ownerType, new FrameworkPropertyMetadata(OnItemPresentationChanged));
        DisplayMemberPathProperty.OverrideMetadata(ownerType, new FrameworkPropertyMetadata(OnItemPresentationChanged));
    }

    /// <summary>Registers the handlers of the events that close the overflow popup, and the key tip handlers.</summary>
    /// <param name="ownerType">The type of the toolbar.</param>
    private static void RegisterClassHandlers(Type ownerType)
    {
        EventManager.RegisterClassHandler(ownerType, Mouse.PreviewMouseDownOutsideCapturedElementEvent, new MouseButtonEventHandler(OnClickThroughThunk));
        EventManager.RegisterClassHandler(ownerType, Mouse.LostMouseCaptureEvent, new MouseEventHandler(OnLostMouseCaptureThunk), true);
        EventManager.RegisterClassHandler(ownerType, RibbonControlService.DismissPopupEvent, new RibbonDismissPopupEventHandler(OnDismissPopupThunk));
        EventManager.RegisterClassHandler(ownerType, Mouse.MouseDownEvent, new MouseButtonEventHandler(OnMouseDownThunk), true);
        EventManager.RegisterClassHandler(ownerType, ContextMenuOpeningEvent, new ContextMenuEventHandler(OnContextMenuOpeningThunk), true);
        EventManager.RegisterClassHandler(ownerType, ContextMenuClosingEvent, new ContextMenuEventHandler(OnContextMenuClosingThunk), true);
        EventManager.RegisterClassHandler(ownerType, KeyTipService.ActivatingKeyTipEvent, new ActivatingKeyTipEventHandler(OnActivatingKeyTipThunk));
        EventManager.RegisterClassHandler(ownerType, KeyTipService.PreviewKeyTipAccessedEvent, new KeyTipAccessedEventHandler(OnPreviewKeyTipAccessedThunk));
    }

    /// <summary>Hands a click outside the captured element to the helper that dismisses the popups.</summary>
    /// <param name="sender">The toolbar.</param>
    /// <param name="e">The event data.</param>
    private static void OnClickThroughThunk(object sender, MouseButtonEventArgs e) =>
        RibbonHelper.HandleClickThrough(sender, e, RibbonHelper.TryGetChild(((RibbonQuickAccessToolBar)sender)._overflowPopup));

    /// <summary>Hands the loss of the mouse capture to the helper that closes the overflow popup.</summary>
    /// <param name="sender">The toolbar.</param>
    /// <param name="e">The event data.</param>
    private static void OnLostMouseCaptureThunk(object sender, MouseEventArgs e)
    {
        var qat = (RibbonQuickAccessToolBar)sender;
        var popupChild = RibbonHelper.TryGetChild(qat._overflowPopup);
        RibbonHelper.HandleLostMouseCapture(qat, e, () => qat.IsOverflowOpen && !qat._inContextMenu, value => qat.IsOverflowOpen = value, popupChild, popupChild);
    }

    /// <summary>Closes the overflow popup when the popups are dismissed.</summary>
    /// <param name="sender">The toolbar.</param>
    /// <param name="e">The event data.</param>
    private static void OnDismissPopupThunk(object sender, RibbonDismissPopupEventArgs e)
    {
        var qat = (RibbonQuickAccessToolBar)sender;
        RibbonHelper.HandleDismissPopup(e, value => qat.IsOverflowOpen = value, d => ReferenceEquals(d, qat._overflowButton), RibbonHelper.TryGetChild(qat._overflowPopup), qat);
    }

    /// <summary>Stops Escape from returning the focus to the overflow button once the mouse is used.</summary>
    /// <param name="sender">The toolbar.</param>
    /// <param name="e">The event data.</param>
    private static void OnMouseDownThunk(object sender, MouseButtonEventArgs e) => ((RibbonQuickAccessToolBar)sender)._retainFocusOnEscape = false;

    /// <summary>Notes that a context menu of the toolbar is open, so that it does not close the overflow popup.</summary>
    /// <param name="sender">The toolbar.</param>
    /// <param name="e">The event data.</param>
    private static void OnContextMenuOpeningThunk(object sender, ContextMenuEventArgs e) => ((RibbonQuickAccessToolBar)sender)._inContextMenu = true;

    /// <summary>Gives the focus and the capture back to the overflow popup when the context menu of the toolbar closes.</summary>
    /// <param name="sender">The toolbar.</param>
    /// <param name="e">The event data.</param>
    private static void OnContextMenuClosingThunk(object sender, ContextMenuEventArgs e)
    {
        var qat = (RibbonQuickAccessToolBar)sender;
        qat._inContextMenu = false;
        if (!qat.IsOverflowOpen)
        {
            return;
        }

        var popupChild = RibbonHelper.TryGetChild(qat._overflowPopup);
        RibbonHelper.AsyncSetFocusAndCapture(qat, () => qat.IsOverflowOpen, popupChild, popupChild);
    }

    /// <summary>Hands the activating key tip event to the virtual method.</summary>
    /// <param name="sender">The toolbar.</param>
    /// <param name="e">The event data.</param>
    private static void OnActivatingKeyTipThunk(object sender, ActivatingKeyTipEventArgs e) => ((RibbonQuickAccessToolBar)sender).OnActivatingKeyTip(e);

    /// <summary>Hands the preview key tip accessed event to the virtual method.</summary>
    /// <param name="sender">The toolbar.</param>
    /// <param name="e">The event data.</param>
    private static void OnPreviewKeyTipAccessedThunk(object sender, KeyTipAccessedEventArgs e) => ((RibbonQuickAccessToolBar)sender).OnPreviewKeyTipAccessed(e);

    /// <summary>Lays the toolbar and its items host out again.</summary>
    private void InvalidateLayout()
    {
        InvalidateMeasure();
        MainPanel?.InvalidateMeasure();
    }
}

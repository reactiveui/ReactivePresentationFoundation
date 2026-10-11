// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Windows.Controls.Ribbon/Microsoft/Windows/Controls/Ribbon/RibbonTab.cs.
using System.Collections.Specialized;
using System.ComponentModel;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Controls.Primitives;
using System.Windows.Controls.Ribbon.Primitives;
using System.Windows.Input;
using Microsoft.Windows.Controls;

namespace System.Windows.Controls.Ribbon;

#nullable disable annotations

/// <summary>
/// A tab of the ribbon: its groups, which it shows while it is selected. Its header is shown by a <see cref="RibbonTabHeader"/>, and a tab that belongs to a
/// contextual tab group shows only while that group is visible.
/// </summary>
[StyleTypedProperty(Property = nameof(HeaderStyle), StyleTargetType = typeof(RibbonTabHeader))]
public partial class RibbonTab : HeaderedItemsControl
{
    /// <summary>Identifies the <see cref="ContextualTabGroupHeader"/> dependency property.</summary>
    public static readonly DependencyProperty ContextualTabGroupHeaderProperty =
        DependencyProperty.Register(nameof(ContextualTabGroupHeader), typeof(object), typeof(RibbonTab), new FrameworkPropertyMetadata(null, OnContextualTabGroupHeaderChanged));

    /// <summary>Identifies the <see cref="ContextualTabGroup"/> dependency property.</summary>
    public static readonly DependencyProperty ContextualTabGroupProperty;

    /// <summary>Identifies the <see cref="GroupSizeReductionOrder"/> dependency property.</summary>
    public static readonly DependencyProperty GroupSizeReductionOrderProperty =
        DependencyProperty.Register(nameof(GroupSizeReductionOrder), typeof(StringCollection), typeof(RibbonTab), new FrameworkPropertyMetadata(null));

    /// <summary>Identifies the <see cref="HeaderStyle"/> dependency property.</summary>
    public static readonly DependencyProperty HeaderStyleProperty = DependencyProperty.Register(
        nameof(HeaderStyle),
        typeof(Style),
        typeof(RibbonTab),
        new FrameworkPropertyMetadata(null, OnNotifyHeaderPropertyChanged, CoerceHeaderStyle));

    /// <summary>Identifies the <see cref="IsSelected"/> dependency property.</summary>
    public static readonly DependencyProperty IsSelectedProperty = Selector.IsSelectedProperty.AddOwner(
        typeof(RibbonTab),
        new FrameworkPropertyMetadata(
            false,
            FrameworkPropertyMetadataOptions.BindsTwoWayByDefault | FrameworkPropertyMetadataOptions.AffectsParentMeasure | FrameworkPropertyMetadataOptions.Journal,
            OnIsSelectedChanged));

    /// <summary>Identifies the <see cref="KeyTip"/> dependency property.</summary>
    public static readonly DependencyProperty KeyTipProperty = KeyTipService.KeyTipProperty.AddOwner(typeof(RibbonTab));

    /// <summary>Identifies the <see cref="Ribbon"/> dependency property.</summary>
    public static readonly DependencyProperty RibbonProperty = RibbonControlService.RibbonProperty.AddOwner(typeof(RibbonTab));

    /// <summary>Identifies the <see cref="TabHeaderLeft"/> dependency property.</summary>
    public static readonly DependencyProperty TabHeaderLeftProperty;

    /// <summary>Identifies the <see cref="TabHeaderRight"/> dependency property.</summary>
    public static readonly DependencyProperty TabHeaderRightProperty;

    /// <summary>Stores the key that writes the <see cref="ContextualTabGroup"/> dependency property.</summary>
    private static readonly DependencyPropertyKey ContextualTabGroupPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(ContextualTabGroup),
        typeof(RibbonContextualTabGroup),
        typeof(RibbonTab),
        new FrameworkPropertyMetadata(null, OnNotifyHeaderPropertyChanged));

    /// <summary>Stores the key that writes the <see cref="TabHeaderLeft"/> dependency property.</summary>
    private static readonly DependencyPropertyKey TabHeaderLeftPropertyKey =
        DependencyProperty.RegisterReadOnly(nameof(TabHeaderLeft), typeof(double), typeof(RibbonTab), new FrameworkPropertyMetadata(0.0));

    /// <summary>Stores the key that writes the <see cref="TabHeaderRight"/> dependency property.</summary>
    private static readonly DependencyPropertyKey TabHeaderRightPropertyKey =
        DependencyProperty.RegisterReadOnly(nameof(TabHeaderRight), typeof(double), typeof(RibbonTab), new FrameworkPropertyMetadata(0.0));

    /// <summary>Initializes static members of the <see cref="RibbonTab"/> class.</summary>
    static RibbonTab()
    {
        ContextualTabGroupProperty = ContextualTabGroupPropertyKey.DependencyProperty;
        TabHeaderLeftProperty = TabHeaderLeftPropertyKey.DependencyProperty;
        TabHeaderRightProperty = TabHeaderRightPropertyKey.DependencyProperty;
        var ownerType = typeof(RibbonTab);
        IsEnabledProperty.OverrideMetadata(ownerType, new FrameworkPropertyMetadata(OnIsEnabledChanged));
        DefaultStyleKeyProperty.OverrideMetadata(ownerType, new FrameworkPropertyMetadata(ownerType));
        var itemsPanel = new ItemsPanelTemplate { StandaloneFactory = static () => new RibbonGroupsPanel() };
        itemsPanel.Seal();
        ItemsPanelProperty.OverrideMetadata(ownerType, new FrameworkPropertyMetadata(itemsPanel));
        HeaderProperty.OverrideMetadata(ownerType, new FrameworkPropertyMetadata(OnHeaderChanged));
        VisibilityProperty.OverrideMetadata(ownerType, new FrameworkPropertyMetadata(Visibility.Visible, OnVisibilityChanged, CoerceVisibility));
        HeaderTemplateProperty.OverrideMetadata(ownerType, new FrameworkPropertyMetadata(OnNotifyHeaderPropertyChanged, CoerceHeaderTemplate));
        HeaderTemplateSelectorProperty.OverrideMetadata(ownerType, new FrameworkPropertyMetadata(OnNotifyHeaderPropertyChanged));
        HeaderStringFormatProperty.OverrideMetadata(ownerType, new FrameworkPropertyMetadata(OnNotifyHeaderPropertyChanged));
        FocusableProperty.OverrideMetadata(ownerType, new FrameworkPropertyMetadata(false));
        EventManager.RegisterClassHandler(ownerType, KeyTipService.ActivatingKeyTipEvent, new ActivatingKeyTipEventHandler(OnActivatingKeyTipThunk));
        EventManager.RegisterClassHandler(ownerType, KeyTipService.KeyTipAccessedEvent, new KeyTipAccessedEventHandler(OnKeyTipAccessedThunk));
        KeyTipService.KeyTipProperty.OverrideMetadata(ownerType, new FrameworkPropertyMetadata(OnKeyTipChanged));
        AutomationProperties.IsOffscreenBehaviorProperty.OverrideMetadata(ownerType, new FrameworkPropertyMetadata(IsOffscreenBehavior.FromClip));
        DefaultControlStyle.RegisterStyle(ownerType, CreateDefaultStyle());
    }

    /// <summary>Gets the contextual tab group the tab belongs to, or null when the tab is not contextual or the ribbon has no group with its header.</summary>
    public RibbonContextualTabGroup ContextualTabGroup
    {
        get => (RibbonContextualTabGroup)GetValue(ContextualTabGroupProperty);
        internal set => SetValue(ContextualTabGroupPropertyKey, value);
    }

    /// <summary>Gets or sets the header of the contextual tab group the tab belongs to.</summary>
    public object ContextualTabGroupHeader
    {
        get => GetValue(ContextualTabGroupHeaderProperty);
        set => SetValue(ContextualTabGroupHeaderProperty, value);
    }

    /// <summary>Gets or sets the names of the groups in the order they are reduced when the tab does not fit.</summary>
    [TypeConverter(typeof(StringCollectionConverter))]
    public StringCollection GroupSizeReductionOrder
    {
        get => (StringCollection)GetValue(GroupSizeReductionOrderProperty);
        set => SetValue(GroupSizeReductionOrderProperty, value);
    }

    /// <summary>Gets or sets the style of the tab header; a style of the ribbon is used while this is not set.</summary>
    public Style HeaderStyle
    {
        get => (Style)GetValue(HeaderStyleProperty);
        set => SetValue(HeaderStyleProperty, value);
    }

    /// <summary>Gets or sets a value indicating whether the tab is selected.</summary>
    public bool IsSelected
    {
        get => (bool)GetValue(IsSelectedProperty);
        set => SetValue(IsSelectedProperty, value);
    }

    /// <summary>Gets or sets the key tip, which the header of the tab shows.</summary>
    public string KeyTip
    {
        get => KeyTipService.GetKeyTip(this);
        set => KeyTipService.SetKeyTip(this, value);
    }

    /// <summary>Gets the ribbon the tab belongs to.</summary>
    public Ribbon Ribbon => RibbonControlService.GetRibbon(this);

    /// <summary>Gets the position of the left edge of the header of the tab, in the coordinate space of the tab.</summary>
    public double TabHeaderLeft
    {
        get => (double)GetValue(TabHeaderLeftProperty);
        internal set => SetValue(TabHeaderLeftPropertyKey, value);
    }

    /// <summary>Gets the position of the right edge of the header of the tab, in the coordinate space of the tab.</summary>
    public double TabHeaderRight
    {
        get => (double)GetValue(TabHeaderRightProperty);
        internal set => SetValue(TabHeaderRightPropertyKey, value);
    }

    /// <summary>Gets a value indicating whether the tab belongs to a contextual tab group.</summary>
    internal bool IsContextualTab => ContextualTabGroupHeader is not null;

    /// <summary>Gets the header of the tab, which the ribbon shows in its tab header items control; null when there is none.</summary>
    internal RibbonTabHeader RibbonTabHeader
    {
        get
        {
            var ribbon = Ribbon;
            if (ribbon is null)
            {
                return null;
            }

            var index = ribbon.ItemContainerGenerator.IndexFromContainer(this);
            return index >= 0 ? ribbon.RibbonTabHeaderItemsControl?.ItemContainerGenerator.ContainerFromIndex(index) as RibbonTabHeader : null;
        }
    }

    /// <summary>Gets a value indicating whether the tab scrolls on its own: its scroll viewer does not scroll with the keyboard.</summary>
    protected internal override bool HandlesScrolling => true;

    /// <summary>Takes the contextual tab group of the tab from the ribbon, and lets the header know the tab is shown.</summary>
    internal void PrepareRibbonTab()
    {
        if (ContextualTabGroupHeader is not null && Ribbon?.ContextualTabGroupItemsControl is { } groups)
        {
            ContextualTabGroup = groups.FindHeader(ContextualTabGroupHeader);
        }

        CoerceValue(VisibilityProperty);
        RibbonTabHeader?.InitializeTransferProperties();
    }

    /// <summary>Takes over the header style or template of the tab or its ribbon when one of them changed.</summary>
    /// <param name="e">The change of the property.</param>
    internal void NotifyPropertyChanged(DependencyPropertyChangedEventArgs e)
    {
        if (e.Property == HeaderStyleProperty || e.Property == Ribbon.TabHeaderStyleProperty)
        {
            PropertyHelper.TransferProperty(this, HeaderStyleProperty);
        }
        else if (e.Property == HeaderTemplateProperty || e.Property == Ribbon.TabHeaderTemplateProperty)
        {
            PropertyHelper.TransferProperty(this, HeaderTemplateProperty);
        }
    }

    /// <summary>Creates a group as the container of an item.</summary>
    /// <returns>The group.</returns>
    protected override DependencyObject GetContainerForItemOverride() => new RibbonGroup();

    /// <summary>Determines whether an item is its own container: a group is.</summary>
    /// <param name="item">The item.</param>
    /// <returns>True for a group.</returns>
    protected override bool IsItemItsOwnContainerOverride(object item) => item is RibbonGroup;

    /// <summary>Prepares a group to show an item. A group is an items control, which does not take the item properties of the tab.</summary>
    /// <param name="element">The container.</param>
    /// <param name="item">The item.</param>
    protected override void PrepareContainerForItemOverride(DependencyObject element, object item)
    {
        if (element is ItemsControl childItemsControl)
        {
            // The group takes these from the tab when it is prepared, which is wrong as its items are no groups.
            var saved = RibbonHelper.CaptureItemProperties(childItemsControl);
            base.PrepareContainerForItemOverride(element, item);
            RibbonHelper.RestoreItemPropertiesTakenFromParent(childItemsControl, this, saved);
        }
        else
        {
            base.PrepareContainerForItemOverride(element, item);
        }

        (element as RibbonGroup)?.PrepareRibbonGroup();
    }

    /// <summary>Clears a group the tab no longer shows an item in.</summary>
    /// <param name="element">The container.</param>
    /// <param name="item">The item.</param>
    protected override void ClearContainerForItemOverride(DependencyObject element, object item)
    {
        base.ClearContainerForItemOverride(element, item);
        (element as RibbonGroup)?.ClearRibbonGroup();
    }

    /// <summary>Raises the event that tells the tab was selected.</summary>
    /// <param name="e">The event data.</param>
    protected virtual void OnSelected(RoutedEventArgs e) => RaiseEvent(e);

    /// <summary>Raises the event that tells the tab is no longer selected.</summary>
    /// <param name="e">The event data.</param>
    protected virtual void OnUnselected(RoutedEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        RaiseEvent(e);
    }

    /// <summary>Moves the focus to the header of the tab when the up arrow would take it out of the tab.</summary>
    /// <param name="e">The event data.</param>
    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.Handled || e.Key != Key.Up || Keyboard.FocusedElement is not DependencyObject focusedElement || RibbonTabHeader is not { } tabHeader)
        {
            return;
        }

        // On arrow up key press, if the focus goes out of the tab, then force it to move to the corresponding tab header.
        var upObj = RibbonHelper.PredictFocus(focusedElement, FocusNavigationDirection.Up);
        if (RibbonHelper.IsAncestorOf(this, upObj) || !tabHeader.Focus())
        {
            return;
        }

        e.Handled = true;
    }

    /// <summary>Creates the automation peer of the tab.</summary>
    /// <returns>The automation peer.</returns>
    protected override AutomationPeer OnCreateAutomationPeer() => new RibbonTabAutomationPeer(this);

    /// <summary>Hides the key tip of the tab itself: the header of the tab shows it.</summary>
    /// <param name="e">The event data.</param>
    protected virtual void OnActivatingKeyTip(ActivatingKeyTipEventArgs e)
    {
        if (e.OriginalSource != this)
        {
            return;
        }

        e.KeyTipVisibility = Visibility.Collapsed;
    }

    /// <summary>Responds to the key tip of the tab being used, which the header takes care of.</summary>
    /// <param name="e">The event data.</param>
    protected virtual void OnKeyTipAccessed(KeyTipAccessedEventArgs e)
    {
    }

    /// <summary>Coerces the visibility: a tab shows only while its contextual tab group is visible.</summary>
    /// <param name="d">The tab.</param>
    /// <param name="value">The visibility that was set.</param>
    /// <returns>Visible or collapsed.</returns>
    private static object CoerceVisibility(DependencyObject d, object value)
    {
        var tab = (RibbonTab)d;
        var contextualHeaderSet = tab.ContextualTabGroupHeader is not null;
        if (tab.ContextualTabGroup is null && contextualHeaderSet && tab.Ribbon?.ContextualTabGroupItemsControl is { } groups)
        {
            tab.ContextualTabGroup = groups.FindHeader(tab.ContextualTabGroupHeader);
        }

        var contextualVisibility = Visibility.Visible;
        if (tab.ContextualTabGroup is { } group)
        {
            contextualVisibility = group.Visibility;
        }
        else if (contextualHeaderSet)
        {
            contextualVisibility = Visibility.Collapsed;
        }

        return (Visibility)value != Visibility.Visible || contextualVisibility != Visibility.Visible ? Visibility.Collapsed : Visibility.Visible;
    }

    /// <summary>Coerces the style of the header: the tab, else the ribbon, decides while the header asks for it.</summary>
    /// <param name="d">The tab.</param>
    /// <param name="baseValue">The style that was set.</param>
    /// <returns>The style.</returns>
    private static object CoerceHeaderStyle(DependencyObject d, object baseValue)
    {
        var ribbonTab = (RibbonTab)d;
        return PropertyHelper.GetCoercedTransferPropertyValue(ribbonTab, baseValue, HeaderStyleProperty, ribbonTab.Ribbon, Ribbon.TabHeaderStyleProperty);
    }

    /// <summary>Coerces the template of the header: the tab, else the ribbon, decides while the header asks for it.</summary>
    /// <param name="d">The tab.</param>
    /// <param name="baseValue">The template that was set.</param>
    /// <returns>The template.</returns>
    private static object CoerceHeaderTemplate(DependencyObject d, object baseValue)
    {
        var ribbonTab = (RibbonTab)d;
        return PropertyHelper.GetCoercedTransferPropertyValue(ribbonTab, baseValue, HeaderTemplateProperty, ribbonTab.Ribbon, Ribbon.TabHeaderTemplateProperty);
    }

    /// <summary>Lets the header of the tab follow the visibility, and picks another tab when the selected tab is hidden.</summary>
    /// <param name="sender">The tab.</param>
    /// <param name="e">The change.</param>
    private static void OnVisibilityChanged(DependencyObject sender, DependencyPropertyChangedEventArgs e)
    {
        var tab = (RibbonTab)sender;
        tab.RibbonTabHeader?.CoerceValue(VisibilityProperty);

        // If the selected tab goes from visible to no longer visible, then reset the selected tab of the ribbon.
        if (tab.Ribbon is not { } ribbon || !tab.IsSelected || (Visibility)e.OldValue != Visibility.Visible || (Visibility)e.NewValue == Visibility.Visible)
        {
            return;
        }

        ribbon.ResetSelection();
    }

    /// <summary>Tells the ribbon the header changed, and the header of the tab.</summary>
    /// <param name="d">The tab.</param>
    /// <param name="e">The change.</param>
    private static void OnHeaderChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((RibbonTab)d).Ribbon?.NotifyTabHeaderChanged();
        OnNotifyHeaderPropertyChanged(d, e);
    }

    /// <summary>Raises the selection events, and lets the header and the UI Automation clients know.</summary>
    /// <param name="sender">The tab.</param>
    /// <param name="args">The change.</param>
    private static void OnIsSelectedChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
    {
        var ribbonTab = (RibbonTab)sender;
        if (ribbonTab.IsSelected)
        {
            ribbonTab.OnSelected(new(Selector.SelectedEvent, ribbonTab));
        }
        else
        {
            ribbonTab.OnUnselected(new(Selector.UnselectedEvent, ribbonTab));
        }

        ribbonTab.RibbonTabHeader?.CoerceValue(RibbonTabHeader.IsRibbonTabSelectedProperty);
        if (!AutomationPeer.ListenerExists(AutomationEvents.SelectionItemPatternOnElementSelected)
            && !AutomationPeer.ListenerExists(AutomationEvents.SelectionItemPatternOnElementRemovedFromSelection))
        {
            return;
        }

        (UIElementAutomationPeer.CreatePeerForElement(ribbonTab) as RibbonTabAutomationPeer)?.RaiseTabSelectionEvents();
    }

    /// <summary>Gives the enabled state of the tab to its header.</summary>
    /// <param name="sender">The tab.</param>
    /// <param name="args">The change.</param>
    private static void OnIsEnabledChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args) =>
        ((RibbonTab)sender).RibbonTabHeader?.CoerceValue(IsEnabledProperty);

    /// <summary>Looks up the contextual tab group of the tab again, and lays out the tab headers again.</summary>
    /// <param name="d">The tab.</param>
    /// <param name="e">The change.</param>
    private static void OnContextualTabGroupHeaderChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var ribbonTab = (RibbonTab)d;
        var ribbon = ribbonTab.Ribbon;
        if (ribbon is null)
        {
            return;
        }

        ribbon.NotifyTabContextualTabGroupHeaderChanged();
        ribbonTab.ContextualTabGroup = e.NewValue is not null && ribbon.ContextualTabGroupItemsControl is { } groups ? groups.FindHeader(e.NewValue) : null;
        OnNotifyHeaderPropertyChanged(d, e);
        ribbonTab.CoerceValue(VisibilityProperty);
    }

    /// <summary>Tells the tab and its header that a property they share changed.</summary>
    /// <param name="d">The tab.</param>
    /// <param name="e">The change.</param>
    private static void OnNotifyHeaderPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var tab = (RibbonTab)d;
        tab.NotifyPropertyChanged(e);
        tab.RibbonTabHeader?.NotifyPropertyChanged(e);
    }

    /// <summary>Gives the key tip of the tab to its header.</summary>
    /// <param name="d">The tab.</param>
    /// <param name="e">The change.</param>
    private static void OnKeyTipChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ((RibbonTab)d).RibbonTabHeader?.CoerceValue(KeyTipService.KeyTipProperty);

    /// <summary>Hands the activating key tip event to the virtual method.</summary>
    /// <param name="sender">The tab.</param>
    /// <param name="e">The event data.</param>
    private static void OnActivatingKeyTipThunk(object sender, ActivatingKeyTipEventArgs e) => ((RibbonTab)sender).OnActivatingKeyTip(e);

    /// <summary>Hands the key tip accessed event to the virtual method.</summary>
    /// <param name="sender">The tab.</param>
    /// <param name="e">The event data.</param>
    private static void OnKeyTipAccessedThunk(object sender, KeyTipAccessedEventArgs e) => ((RibbonTab)sender).OnKeyTipAccessed(e);
}

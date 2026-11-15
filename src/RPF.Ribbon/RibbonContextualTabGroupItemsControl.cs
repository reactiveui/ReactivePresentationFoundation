// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Windows.Controls.Ribbon/Microsoft/Windows/Controls/Ribbon/RibbonContextualTabGroupItemsControl.cs.
using System.Windows.Automation.Peers;
using System.Windows.Controls.Primitives;
using System.Windows.Controls.Ribbon.Primitives;
using Microsoft.Windows.Controls;

namespace System.Windows.Controls.Ribbon;

#nullable disable annotations

/// <summary>
/// The items control that hosts the headers of the contextual tab groups of the ribbon, in a panel that places each above the headers of its tabs. Its
/// item template and item container style are the ones of the ribbon, while it has none.
/// </summary>
public partial class RibbonContextualTabGroupItemsControl : ItemsControl
{
    /// <summary>Identifies the <see cref="Ribbon"/> dependency property.</summary>
    public static readonly DependencyProperty RibbonProperty = RibbonControlService.RibbonProperty.AddOwner(typeof(RibbonContextualTabGroupItemsControl));

    /// <summary>Whether the headers of the groups are collapsed, because the headers of the tabs do not fit.</summary>
    private bool _forceCollapse;

    /// <summary>Initializes static members of the <see cref="RibbonContextualTabGroupItemsControl"/> class.</summary>
    static RibbonContextualTabGroupItemsControl()
    {
        var ownerType = typeof(RibbonContextualTabGroupItemsControl);
        DefaultStyleKeyProperty.OverrideMetadata(ownerType, new FrameworkPropertyMetadata(ownerType));
        ItemTemplateProperty.OverrideMetadata(ownerType, new FrameworkPropertyMetadata(null, OnNotifyPropertyChanged, CoerceItemTemplate));
        ItemContainerStyleProperty.OverrideMetadata(ownerType, new FrameworkPropertyMetadata(null, OnNotifyPropertyChanged, CoerceItemContainerStyle));
        VisibilityProperty.OverrideMetadata(ownerType, new FrameworkPropertyMetadata(null, CoerceVisibility));
        FocusableProperty.OverrideMetadata(ownerType, new FrameworkPropertyMetadata(false));
        var itemsPanel = new ItemsPanelTemplate { StandaloneFactory = static () => new RibbonContextualTabGroupsPanel() };
        itemsPanel.Seal();
        ItemsPanelProperty.OverrideMetadata(ownerType, new FrameworkPropertyMetadata(itemsPanel));
        DefaultControlStyle.RegisterStyle(ownerType, CreateDefaultStyle());
    }

    /// <summary>Initializes a new instance of the <see cref="RibbonContextualTabGroupItemsControl"/> class.</summary>
    public RibbonContextualTabGroupItemsControl() => ItemContainerGenerator.StatusChanged += OnGeneratorStatusChanged;

    /// <summary>Gets the ribbon the control belongs to.</summary>
    public Ribbon Ribbon => RibbonControlService.GetRibbon(this);

    /// <summary>Gets or sets the panel that hosts the headers of the groups.</summary>
    internal Panel InternalItemsHost { get; set; }

    /// <summary>Gets the first group header that has a visible tab.</summary>
    internal RibbonContextualTabGroup FirstContextualTabHeader => RibbonHelper.FindContainer(this, 0, 1, null, HasTabs) as RibbonContextualTabGroup;

    /// <summary>Gets the last group header that has a visible tab.</summary>
    internal RibbonContextualTabGroup LastContextualTabHeader => RibbonHelper.FindContainer(this, Items.Count - 1, -1, null, HasTabs) as RibbonContextualTabGroup;

    /// <summary>Gets or sets a value indicating whether the group headers are collapsed, which they are while the headers of the tabs do not fit.</summary>
    internal bool ForceCollapse
    {
        get => _forceCollapse;
        set
        {
            if (_forceCollapse == value)
            {
                return;
            }

            _forceCollapse = value;
            CoerceValue(VisibilityProperty);
        }
    }

    /// <summary>Forgets the panel of the group headers when it is not in the new template, and takes the item template and the container style from the ribbon.</summary>
    public override void OnApplyTemplate()
    {
        // If a new template was just generated, a stale reference to the panel of the old one must go.
        if (InternalItemsHost is not null && !IsAncestorOf(InternalItemsHost))
        {
            InternalItemsHost = null;
        }

        base.OnApplyTemplate();
        SyncProperties();
    }

    /// <summary>Takes the item template and the item container style from the ribbon, when the ribbon says they changed.</summary>
    /// <param name="e">The change.</param>
    internal void NotifyPropertyChanged(DependencyPropertyChangedEventArgs e)
    {
        if (e.Property == ItemTemplateProperty || e.Property == Ribbon.ContextualTabGroupHeaderTemplateProperty)
        {
            PropertyHelper.TransferProperty(this, ItemTemplateProperty);
        }
        else if (e.Property == ItemContainerStyleProperty || e.Property == Ribbon.ContextualTabGroupStyleProperty)
        {
            PropertyHelper.TransferProperty(this, ItemContainerStyleProperty);
        }
    }

    /// <summary>Finds the group whose header is a content.</summary>
    /// <param name="content">The header to look for.</param>
    /// <returns>The group; null when there is none.</returns>
    internal RibbonContextualTabGroup FindHeader(object content)
    {
        var count = Items.Count;
        for (var i = 0; i < count; i++)
        {
            if (ItemContainerGenerator.ContainerFromIndex(i) is RibbonContextualTabGroup tabGroup && Equals(tabGroup.Header, content))
            {
                return tabGroup;
            }
        }

        return null;
    }

    /// <summary>Creates a group as the container of an item.</summary>
    /// <returns>The group.</returns>
    protected override DependencyObject GetContainerForItemOverride() => new RibbonContextualTabGroup();

    /// <summary>Determines whether an item is its own container: a group is.</summary>
    /// <param name="item">The item.</param>
    /// <returns>True for a group.</returns>
    protected override bool IsItemItsOwnContainerOverride(object item) => item is RibbonContextualTabGroup;

    /// <summary>Creates the automation peer of the control.</summary>
    /// <returns>The automation peer.</returns>
    protected override AutomationPeer OnCreateAutomationPeer() => new RibbonContextualTabGroupItemsControlAutomationPeer(this);

    /// <summary>Prepares a group to show an item.</summary>
    /// <param name="element">The container.</param>
    /// <param name="item">The item.</param>
    protected override void PrepareContainerForItemOverride(DependencyObject element, object item)
    {
        base.PrepareContainerForItemOverride(element, item);
        (element as RibbonContextualTabGroup)?.PrepareTabGroupHeader(item, ItemTemplate, ItemTemplateSelector, ItemStringFormat);
    }

    /// <summary>Takes a group off its tabs.</summary>
    /// <param name="element">The container.</param>
    /// <param name="item">The item.</param>
    protected override void ClearContainerForItemOverride(DependencyObject element, object item)
    {
        base.ClearContainerForItemOverride(element, item);
        (element as RibbonContextualTabGroup)?.ClearTabGroupHeader();
    }

    /// <summary>Tells the control that a property changed that it transfers.</summary>
    /// <param name="d">The control.</param>
    /// <param name="e">The change.</param>
    private static void OnNotifyPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) => ((RibbonContextualTabGroupItemsControl)d).NotifyPropertyChanged(e);

    /// <summary>Coerces the item template: the one of the ribbon, while the control has none of its own.</summary>
    /// <param name="d">The control.</param>
    /// <param name="baseValue">The value that was set.</param>
    /// <returns>The item template.</returns>
    private static object CoerceItemTemplate(DependencyObject d, object baseValue)
    {
        var me = (RibbonContextualTabGroupItemsControl)d;
        return PropertyHelper.GetCoercedTransferPropertyValue(me, baseValue, ItemTemplateProperty, me.Ribbon, Ribbon.ContextualTabGroupHeaderTemplateProperty);
    }

    /// <summary>Coerces the item container style: the one of the ribbon, while the control has none of its own.</summary>
    /// <param name="d">The control.</param>
    /// <param name="baseValue">The value that was set.</param>
    /// <returns>The style.</returns>
    private static object CoerceItemContainerStyle(DependencyObject d, object baseValue)
    {
        var me = (RibbonContextualTabGroupItemsControl)d;
        return PropertyHelper.GetCoercedTransferPropertyValue(me, baseValue, ItemContainerStyleProperty, me.Ribbon, Ribbon.ContextualTabGroupStyleProperty);
    }

    /// <summary>Coerces the visibility: the group headers are collapsed while they are forced to be.</summary>
    /// <param name="d">The control.</param>
    /// <param name="baseValue">The visibility that was set.</param>
    /// <returns>Collapsed while the headers are collapsed by force; else the visibility that was set.</returns>
    private static object CoerceVisibility(DependencyObject d, object baseValue) => ((RibbonContextualTabGroupItemsControl)d).ForceCollapse ? Visibility.Collapsed : baseValue;

    /// <summary>Tells whether a group header is visible and has a visible tab.</summary>
    /// <param name="container">The container.</param>
    /// <returns>Whether it has a visible tab.</returns>
    private static bool HasTabs(FrameworkElement container)
    {
        if (container is not RibbonContextualTabGroup { IsVisible: true } tabGroupHeader)
        {
            return false;
        }

        foreach (var tab in tabGroupHeader.Tabs)
        {
            // The visibility of the tab decides, as its IsVisible is false while the tab is collapsed to hide its content but its header is still shown.
            if (tab.Visibility == Visibility.Visible)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Gives the groups to their tabs again once the groups are generated. WPF prepares a group after its panel has it, so the group finds its ribbon then;
    /// RPF prepares it before the group is in the tree.
    /// </summary>
    /// <param name="sender">The generator.</param>
    /// <param name="e">The event data.</param>
    private void OnGeneratorStatusChanged(object sender, EventArgs e)
    {
        if (ItemContainerGenerator.Status != GeneratorStatus.ContainersGenerated)
        {
            return;
        }

        for (var i = 0; i < Items.Count; i++)
        {
            (ItemContainerGenerator.ContainerFromIndex(i) as RibbonContextualTabGroup)?.RefreshTabs();
        }
    }

    /// <summary>Takes the item template and the item container style from the ribbon.</summary>
    private void SyncProperties()
    {
        PropertyHelper.TransferProperty(this, ItemTemplateProperty);
        PropertyHelper.TransferProperty(this, ItemContainerStyleProperty);
    }
}

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Windows.Controls.Ribbon/Microsoft/Windows/Controls/Ribbon/RibbonApplicationSplitMenuItem.cs.
using System.Globalization;
using System.Text;
using System.Windows.Input;

namespace System.Windows.Controls.Ribbon;

#nullable disable annotations

/// <summary>A split menu item of the application menu of the ribbon; its level decides how it looks and where its submenu opens.</summary>
[StyleTypedProperty(Property = nameof(ItemContainerStyle), StyleTargetType = typeof(RibbonApplicationMenuItem))]
public partial class RibbonApplicationSplitMenuItem : RibbonSplitMenuItem
{
    /// <summary>Identifies the <see cref="Level"/> dependency property.</summary>
    public static readonly DependencyProperty LevelProperty;

    /// <summary>Stores the key that writes the level dependency property.</summary>
    private static readonly DependencyPropertyKey LevelPropertyKey =
        DependencyProperty.RegisterReadOnly(
            nameof(Level),
            typeof(RibbonApplicationMenuItemLevel),
            typeof(RibbonApplicationSplitMenuItem),
            new FrameworkPropertyMetadata(RibbonApplicationMenuItemLevel.Top));

    /// <summary>The format of the message of the exception for a container of a type the item cannot host.</summary>
    private static readonly CompositeFormat InvalidContainerFormat = CompositeFormat.Parse(RibbonStrings.InvalidApplicationMenuOrItemContainer);

    /// <summary>The item the container being generated is for, which a template of containers may need.</summary>
    private object _currentItem;

    /// <summary>Initializes static members of the <see cref="RibbonApplicationSplitMenuItem"/> class.</summary>
    static RibbonApplicationSplitMenuItem()
    {
        LevelProperty = LevelPropertyKey.DependencyProperty;
        var ownerType = typeof(RibbonApplicationSplitMenuItem);
        DefaultStyleKeyProperty.OverrideMetadata(ownerType, new FrameworkPropertyMetadata(ownerType));
        IsSubmenuOpenProperty.OverrideMetadata(ownerType, new FrameworkPropertyMetadata(null, CoerceIsSubmenuOpen));
        DefaultControlStyle.RegisterStyle(ownerType, CreateDefaultStyle());
    }

    /// <summary>Gets the level of the item, which decides how the item looks.</summary>
    public RibbonApplicationMenuItemLevel Level
    {
        get => (RibbonApplicationMenuItemLevel)GetValue(LevelProperty);
        internal set => SetValue(LevelPropertyKey, value);
    }

    /// <summary>
    /// Gets the milliseconds the timer that closes the submenu waits in addition to the delay of the menus. A top level item that opens a submenu
    /// closes it after the submenu of the next item opened, so the auxiliary pane does not show for a moment when the selection moves between two items.
    /// </summary>
    internal override int CloseSubmenuTimerDelayBuffer =>
        Level == RibbonApplicationMenuItemLevel.Top && CanOpenSubMenu ? RibbonApplicationMenuItem.CloseSubmenuTimerDelay : base.CloseSubmenuTimerDelayBuffer;

    /// <summary>Gets the items control the item is in.</summary>
    private ItemsControl ParentItemsControl => ItemsControlFromItemContainer(this);

    /// <summary>Moves the popup of a top level item over the auxiliary pane of the application menu.</summary>
    public override void OnApplyTemplate()
    {
        if (Level == RibbonApplicationMenuItemLevel.Top)
        {
            RibbonHelper.UnhookPopupForTopLevelMenuItem(this);
        }

        base.OnApplyTemplate();
        if (Level != RibbonApplicationMenuItemLevel.Top)
        {
            return;
        }

        // The placement, the width and the height of the popup follow the submenu placeholder of the application menu.
        RibbonHelper.HookPopupForTopLevelMenuItem(this, ParentItemsControl);
    }

    /// <summary>Places the key tip of the item at its arrow, and the key tip of the header at the left edge of the item.</summary>
    /// <param name="e">The event data.</param>
    protected override void OnActivatingKeyTip(ActivatingKeyTipEventArgs e)
    {
        if (ReferenceEquals(e.OriginalSource, this))
        {
            if (!CanOpenSubMenu)
            {
                e.KeyTipVisibility = Visibility.Collapsed;
                return;
            }

            e.KeyTipHorizontalPlacement = KeyTipHorizontalPlacement.KeyTipCenterAtTargetCenter;
            e.KeyTipVerticalPlacement = KeyTipVerticalPlacement.KeyTipTopAtTargetCenter;
            e.KeyTipHorizontalOffset = 0;
            e.KeyTipVerticalOffset = 0;
            e.PlacementTarget = ArrowToggleButton;
            return;
        }

        if (!ReferenceEquals(e.OriginalSource, HeaderButton))
        {
            return;
        }

        e.KeyTipHorizontalPlacement = KeyTipHorizontalPlacement.KeyTipLeftAtTargetLeft;
        e.KeyTipVerticalPlacement = KeyTipVerticalPlacement.KeyTipTopAtTargetCenter;
        e.KeyTipHorizontalOffset = RibbonApplicationMenuItem.KeyTipHorizontalOffet;
        e.KeyTipVerticalOffset = 0;
        e.PlacementTarget = this;
    }

    /// <summary>Moves the focus out of the items pane when the up or down key is pressed on the last or the first item.</summary>
    /// <param name="e">The event data.</param>
    protected override void OnKeyDown(KeyEventArgs e)
    {
        RibbonHelper.OnApplicationMenuItemUpDownKeyDown(e, this);
        base.OnKeyDown(e);
    }

    /// <inheritdoc/>
    protected override bool IsItemItsOwnContainerOverride(object item)
    {
        var isContainer = item is RibbonApplicationMenuItem or RibbonApplicationSplitMenuItem or RibbonSeparator or RibbonGallery;
        if (!isContainer)
        {
            _currentItem = item;
        }

        return isContainer;
    }

    /// <inheritdoc/>
    protected override DependencyObject GetContainerForItemOverride()
    {
        var currentItem = _currentItem;
        _currentItem = null;
        if (!UsesItemContainerTemplate || ItemContainerTemplateSelector?.SelectTemplate(currentItem, this) is not { } itemContainerTemplate)
        {
            return new RibbonApplicationMenuItem();
        }

        var itemContainer = itemContainerTemplate.LoadContent();
        return itemContainer is RibbonApplicationMenuItem or RibbonApplicationSplitMenuItem or RibbonSeparator or RibbonGallery
            ? itemContainer
            : throw new InvalidOperationException(string.Format(CultureInfo.CurrentCulture, InvalidContainerFormat, GetType().Name, itemContainer));
    }

    /// <inheritdoc/>
    protected override bool ShouldApplyItemContainerStyle(DependencyObject container, object item) =>
        container is not (RibbonApplicationSplitMenuItem or RibbonSeparator or RibbonGallery) && base.ShouldApplyItemContainerStyle(container, item);

    /// <inheritdoc/>
    protected override void PrepareContainerForItemOverride(DependencyObject element, object item)
    {
        base.PrepareContainerForItemOverride(element, item);
        RibbonHelper.SetApplicationMenuLevel(Level == RibbonApplicationMenuItemLevel.Top, element);
    }

    /// <summary>Keeps the submenu of a top level item open while the timer that closes it runs and the selection moved to another item with a submenu.</summary>
    /// <param name="d">The item.</param>
    /// <param name="baseValue">The value to coerce.</param>
    /// <returns>The value.</returns>
    private static object CoerceIsSubmenuOpen(DependencyObject d, object baseValue)
    {
        var menuItem = (RibbonApplicationSplitMenuItem)d;
        return menuItem.Level == RibbonApplicationMenuItemLevel.Top
            ? RibbonHelper.CoerceIsSubmenuOpenForTopLevelItem(menuItem, menuItem.ParentItemsControl, (bool)baseValue)
            : baseValue;
    }
}

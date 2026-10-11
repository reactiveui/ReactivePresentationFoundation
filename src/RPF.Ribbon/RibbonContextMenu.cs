// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Windows.Controls.Ribbon/Microsoft/Windows/Controls/Ribbon/RibbonContextMenu.cs.
using System.Globalization;
using System.Text;
using System.Windows.Automation.Peers;
using System.Windows.Controls.Primitives;
using System.Windows.Controls.Ribbon.Primitives;
using System.Windows.Input;
using System.Windows.Threading;
using Microsoft.Windows.Controls;

namespace System.Windows.Controls.Ribbon;

#nullable disable annotations

/// <summary>The context menu of the controls of a ribbon.</summary>
[StyleTypedProperty(Property = nameof(ItemContainerStyle), StyleTargetType = typeof(RibbonMenuItem))]
public partial class RibbonContextMenu : ContextMenu
{
    /// <summary>Identifies the property that tells whether the menu has a gallery among its items.</summary>
    public static readonly DependencyProperty HasGalleryProperty = RibbonMenuButton.HasGalleryPropertyKey.DependencyProperty.AddOwner(typeof(RibbonContextMenu));

    /// <summary>The message for a container template whose root cannot be a container of the menu.</summary>
    private static readonly CompositeFormat InvalidContainerFormat = CompositeFormat.Parse(RibbonStrings.InvalidMenuButtonOrItemContainer);

    /// <summary>The number of galleries among the item containers.</summary>
    private int _galleryCount;

    /// <summary>The popup that shows the menu, once found.</summary>
    private Popup _popup;

    /// <summary>Whether the next close leaves the popups around the control the menu was opened for open.</summary>
    private bool _ignoreDismissPopupsOnNextClose;

    /// <summary>The item a container is about to be created for.</summary>
    private object _currentItem;

    /// <summary>Initializes static members of the <see cref="RibbonContextMenu"/> class.</summary>
    static RibbonContextMenu()
    {
        var ownerType = typeof(RibbonContextMenu);
        DefaultStyleKeyProperty.OverrideMetadata(ownerType, new FrameworkPropertyMetadata(ownerType));
        IsOpenProperty.OverrideMetadata(ownerType, new FrameworkPropertyMetadata(OnIsOpenChanged));
        EventManager.RegisterClassHandler(ownerType, Mouse.PreviewMouseDownOutsideCapturedElementEvent, new MouseButtonEventHandler(OnClickThroughThunk));
        var template = new ItemsPanelTemplate { StandaloneFactory = static () => new RibbonMenuItemsPanel() };
        template.Seal();
        ItemsPanelProperty.OverrideMetadata(ownerType, new FrameworkPropertyMetadata(template));
        DefaultControlStyle.RegisterStyle(ownerType, CreateDefaultStyle());
    }

    /// <summary>Initializes a new instance of the <see cref="RibbonContextMenu"/> class.</summary>
    public RibbonContextMenu() => Loaded += OnLoaded;

    /// <summary>Gets a value indicating whether the menu has at least one gallery among its items.</summary>
    public bool HasGallery
    {
        get => (bool)GetValue(HasGalleryProperty);
        private set => SetValue(RibbonMenuButton.HasGalleryPropertyKey, value);
    }

    /// <summary>Creates the automation peer of the menu.</summary>
    /// <returns>The automation peer.</returns>
    protected override AutomationPeer OnCreateAutomationPeer() => new RibbonContextMenuAutomationPeer(this);

    /// <summary>Closes the menu on Escape without dismissing the popups around the control it was opened for.</summary>
    /// <param name="e">The key.</param>
    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.Key != Key.Escape)
        {
            base.OnKeyDown(e);
            return;
        }

        _ignoreDismissPopupsOnNextClose = true;
        try
        {
            base.OnKeyDown(e);
        }
        finally
        {
            // The key may have closed something else than the menu.
            _ignoreDismissPopupsOnNextClose = false;
        }
    }

    /// <summary>Tells whether an item is shown as it is: a ribbon menu item, a ribbon separator or a ribbon gallery.</summary>
    /// <param name="item">The item.</param>
    /// <returns>Whether the item is its own container.</returns>
    protected override bool IsItemItsOwnContainerOverride(object item)
    {
        var isContainer = item is RibbonMenuItem or RibbonSeparator or RibbonGallery;
        if (!isContainer)
        {
            _currentItem = item;
        }

        return isContainer;
    }

    /// <summary>Creates the container of an item: the one its container template describes, or a ribbon menu item.</summary>
    /// <returns>The container.</returns>
    protected override DependencyObject GetContainerForItemOverride()
    {
        var currentItem = _currentItem;
        _currentItem = null;
        if (!UsesItemContainerTemplate || ItemContainerTemplateSelector?.SelectTemplate(currentItem, this) is not { } template)
        {
            return new RibbonMenuItem();
        }

        var container = template.LoadContent();
        return container is RibbonMenuItem or RibbonGallery or RibbonSeparator
            ? container
            : throw new InvalidOperationException(string.Format(CultureInfo.CurrentCulture, InvalidContainerFormat, GetType().Name, container));
    }

    /// <summary>Keeps the item container style from separators and galleries.</summary>
    /// <param name="container">The container.</param>
    /// <param name="item">The item.</param>
    /// <returns>Whether the item container style applies to the container.</returns>
    protected override bool ShouldApplyItemContainerStyle(DependencyObject container, object item) =>
        container is not (RibbonSeparator or RibbonGallery) && base.ShouldApplyItemContainerStyle(container, item);

    /// <summary>Counts a gallery, and gives a separator the style of a separator in a menu.</summary>
    /// <param name="element">The container.</param>
    /// <param name="item">The item.</param>
    protected override void PrepareContainerForItemOverride(DependencyObject element, object item)
    {
        base.PrepareContainerForItemOverride(element, item);
        if (element is RibbonGallery)
        {
            _galleryCount++;
            HasGallery = _galleryCount > 0;
            return;
        }

        if (element is not RibbonSeparator separator)
        {
            return;
        }

        if (DependencyPropertyHelper.GetValueSource(separator, StyleProperty).BaseValueSource <= BaseValueSource.ImplicitStyleReference)
        {
            separator.SetResourceReference(StyleProperty, MenuItem.SeparatorStyleKey);
        }

        separator.DefaultStyleKeyInternal = MenuItem.SeparatorStyleKey;
    }

    /// <summary>Stops counting a gallery that leaves the menu.</summary>
    /// <param name="element">The container.</param>
    /// <param name="item">The item.</param>
    protected override void ClearContainerForItemOverride(DependencyObject element, object item)
    {
        base.ClearContainerForItemOverride(element, item);
        if (element is not RibbonGallery)
        {
            return;
        }

        _galleryCount--;
        HasGallery = _galleryCount > 0;
    }

    /// <summary>Tells whether closing the menu may dismiss the popups around an element: only for an element of a ribbon inside an open popup.</summary>
    /// <param name="dismissPopupSource">The element.</param>
    /// <returns>Whether the dismiss popup event may be raised on the element.</returns>
    private static bool CanRaiseDismissPopups(UIElement dismissPopupSource) =>
        dismissPopupSource is not null && RibbonControlService.GetRibbon(dismissPopupSource) is not null &&
        TreeHelper.FindAncestor(dismissPopupSource, static element => element is Popup) is Popup { IsOpen: true };

    /// <summary>Dismisses the popups around the control the menu was opened for when the menu closes, unless Escape or a click through closed it.</summary>
    /// <param name="d">The menu.</param>
    /// <param name="e">The change.</param>
    private static void OnIsOpenChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var contextMenu = (RibbonContextMenu)d;
        if ((bool)e.NewValue)
        {
            contextMenu._ignoreDismissPopupsOnNextClose = false;
            return;
        }

        if (contextMenu._ignoreDismissPopupsOnNextClose)
        {
            contextMenu.RestoreFocusToRibbon();
            contextMenu._ignoreDismissPopupsOnNextClose = false;
            return;
        }

        var dismissPopupSource = contextMenu.GetDismissPopupSource();
        if (!CanRaiseDismissPopups(dismissPopupSource))
        {
            return;
        }

        dismissPopupSource.RaiseEvent(new RibbonDismissPopupEventArgs(RibbonDismissPopupMode.Always));
        RibbonControlService.GetRibbon(dismissPopupSource).RestoreFocusOnContextMenuClose();
    }

    /// <summary>Handles a mouse button pressed outside the menu while the menu has the mouse capture.</summary>
    /// <param name="sender">The menu.</param>
    /// <param name="e">The mouse button.</param>
    private static void OnClickThroughThunk(object sender, MouseButtonEventArgs e) => ((RibbonContextMenu)sender).OnClickThrough();

    /// <summary>Gives the keyboard focus back to the nearest focusable ancestor of the control the menu was opened for, when the ribbon lost it.</summary>
    private void RestoreFocusToRibbon()
    {
        DependencyObject current = GetDismissPopupSource();
        if (current is null || RibbonControlService.GetRibbon(current) is not { } ribbon)
        {
            return;
        }

        while (current is not null)
        {
            if (current is UIElement { Focusable: true } element)
            {
                _ = element.Dispatcher.BeginInvoke(
                    () =>
                    {
                        if (ribbon.IsKeyboardFocusWithin)
                        {
                            return;
                        }

                        _ = element.Focus();
                    },
                    DispatcherPriority.Input);
                return;
            }

            current = TreeHelper.GetParent(current);
        }
    }

    /// <summary>Gets the element the dismiss popup event is raised on: the one the context menu was opened on, or else the placement target.</summary>
    /// <returns>The element; null for a menu whose placement target is not in a ribbon.</returns>
    private UIElement GetDismissPopupSource() =>
        PlacementTarget is { } placementTarget && RibbonControlService.GetRibbon(placementTarget) is { } ribbon
            ? ribbon.ContextMenuOriginalSource ?? placementTarget
            : null;

    /// <summary>Dismisses the popups the mouse is not over when a click outside the menu closes it.</summary>
    private void OnClickThrough()
    {
        var dismissPopupSource = GetDismissPopupSource();
        if (!ReferenceEquals(Mouse.Captured, this) || !CanRaiseDismissPopups(dismissPopupSource))
        {
            return;
        }

        _ = dismissPopupSource.Dispatcher.BeginInvoke(
            () =>
            {
                if (!CanRaiseDismissPopups(dismissPopupSource))
                {
                    return;
                }

                dismissPopupSource.RaiseEvent(new RibbonDismissPopupEventArgs(RibbonDismissPopupMode.MousePhysicallyNotOver));
            },
            DispatcherPriority.Input);
        if (!IsOpen)
        {
            return;
        }

        _ignoreDismissPopupsOnNextClose = true;
    }

    /// <summary>Finds the popup that shows the menu and lets it appear without animation.</summary>
    /// <param name="sender">The menu.</param>
    /// <param name="e">The event data.</param>
    private void OnLoaded(object sender, RoutedEventArgs e) => RibbonHelper.FindAndHookPopup(this, ref _popup);
}

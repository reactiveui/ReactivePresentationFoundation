// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Windows.Controls.Ribbon/Microsoft/Windows/Controls/Ribbon/RibbonMenuItem.cs.
using System.Collections.Specialized;
using System.Globalization;
using System.Text;
using System.Windows.Automation.Peers;
using System.Windows.Controls.Primitives;
using System.Windows.Controls.Ribbon.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using ContextMenuControl = System.Windows.Controls.ContextMenu;

namespace System.Windows.Controls.Ribbon;

#nullable disable annotations

/// <summary>A menu item of the ribbon: it handles the mouse and the keyboard differently than a menu item and can hold galleries.</summary>
[TemplatePart(Name = ResizeThumbTemplatePartName, Type = typeof(Thumb))]
[TemplatePart(Name = PopupTemplatePartName, Type = typeof(Popup))]
[TemplatePart(Name = SideBarBorderTemplatePartName, Type = typeof(Border))]
[TemplatePart(Name = SubMenuScrollViewerTemplatePartName, Type = typeof(ScrollViewer))]
[StyleTypedProperty(Property = nameof(ItemContainerStyle), StyleTargetType = typeof(RibbonMenuItem))]
public partial class RibbonMenuItem : MenuItem, ISyncKeyTipAndContent
{
    /// <summary>Identifies the <see cref="ToolTipTitle"/> dependency property.</summary>
    public static readonly DependencyProperty ToolTipTitleProperty =
        RibbonControlService.ToolTipTitleProperty.AddOwner(typeof(RibbonMenuItem), new FrameworkPropertyMetadata(RibbonHelper.OnRibbonToolTipPropertyChanged));

    /// <summary>Identifies the <see cref="ToolTipDescription"/> dependency property.</summary>
    public static readonly DependencyProperty ToolTipDescriptionProperty =
        RibbonControlService.ToolTipDescriptionProperty.AddOwner(typeof(RibbonMenuItem), new FrameworkPropertyMetadata(RibbonHelper.OnRibbonToolTipPropertyChanged));

    /// <summary>Identifies the <see cref="ToolTipImageSource"/> dependency property.</summary>
    public static readonly DependencyProperty ToolTipImageSourceProperty =
        RibbonControlService.ToolTipImageSourceProperty.AddOwner(typeof(RibbonMenuItem), new FrameworkPropertyMetadata(RibbonHelper.OnRibbonToolTipPropertyChanged));

    /// <summary>Identifies the <see cref="ToolTipFooterTitle"/> dependency property.</summary>
    public static readonly DependencyProperty ToolTipFooterTitleProperty =
        RibbonControlService.ToolTipFooterTitleProperty.AddOwner(typeof(RibbonMenuItem), new FrameworkPropertyMetadata(RibbonHelper.OnRibbonToolTipPropertyChanged));

    /// <summary>Identifies the <see cref="ToolTipFooterDescription"/> dependency property.</summary>
    public static readonly DependencyProperty ToolTipFooterDescriptionProperty =
        RibbonControlService.ToolTipFooterDescriptionProperty.AddOwner(typeof(RibbonMenuItem), new FrameworkPropertyMetadata(RibbonHelper.OnRibbonToolTipPropertyChanged));

    /// <summary>Identifies the <see cref="ToolTipFooterImageSource"/> dependency property.</summary>
    public static readonly DependencyProperty ToolTipFooterImageSourceProperty =
        RibbonControlService.ToolTipFooterImageSourceProperty.AddOwner(typeof(RibbonMenuItem), new FrameworkPropertyMetadata(RibbonHelper.OnRibbonToolTipPropertyChanged));

    /// <summary>Identifies the <see cref="ImageSource"/> dependency property.</summary>
    public static readonly DependencyProperty ImageSourceProperty =
        DependencyProperty.Register(nameof(ImageSource), typeof(ImageSource), typeof(RibbonMenuItem), new FrameworkPropertyMetadata(OnImageSourceChanged));

    /// <summary>Identifies the <see cref="QuickAccessToolBarImageSource"/> dependency property.</summary>
    public static readonly DependencyProperty QuickAccessToolBarImageSourceProperty =
        DependencyProperty.Register(nameof(QuickAccessToolBarImageSource), typeof(ImageSource), typeof(RibbonMenuItem), new FrameworkPropertyMetadata(null, null, CoerceQuickAccessToolBarImageSource));

    /// <summary>Identifies the <see cref="IsDropDownPositionedLeft"/> dependency property.</summary>
    public static readonly DependencyProperty IsDropDownPositionedLeftProperty;

    /// <summary>Identifies the <see cref="CanUserResizeVertically"/> dependency property.</summary>
    public static readonly DependencyProperty CanUserResizeVerticallyProperty =
        RibbonMenuButton.CanUserResizeVerticallyProperty.AddOwner(typeof(RibbonMenuItem), new FrameworkPropertyMetadata(false, null, CoerceCanUserResizeProperty));

    /// <summary>Identifies the <see cref="CanUserResizeHorizontally"/> dependency property.</summary>
    public static readonly DependencyProperty CanUserResizeHorizontallyProperty =
        RibbonMenuButton.CanUserResizeHorizontallyProperty.AddOwner(typeof(RibbonMenuItem), new FrameworkPropertyMetadata(false, null, CoerceCanUserResizeProperty));

    /// <summary>Identifies the <see cref="DropDownHeight"/> dependency property.</summary>
    public static readonly DependencyProperty DropDownHeightProperty =
        RibbonMenuButton.DropDownHeightProperty.AddOwner(typeof(RibbonMenuItem), new FrameworkPropertyMetadata(double.NaN, null, CoerceDropDownHeightProperty));

    /// <summary>Identifies the <see cref="HasGallery"/> dependency property.</summary>
    public static readonly DependencyProperty HasGalleryProperty = RibbonMenuButton.HasGalleryPropertyKey.DependencyProperty.AddOwner(typeof(RibbonMenuItem));

    /// <summary>Identifies the <see cref="Ribbon"/> dependency property.</summary>
    public static readonly DependencyProperty RibbonProperty = RibbonControlService.RibbonProperty.AddOwner(typeof(RibbonMenuItem));

    /// <summary>Identifies the <see cref="MouseOverBorderBrush"/> dependency property.</summary>
    public static readonly DependencyProperty MouseOverBorderBrushProperty = RibbonControlService.MouseOverBorderBrushProperty.AddOwner(typeof(RibbonMenuItem));

    /// <summary>Identifies the <see cref="MouseOverBackground"/> dependency property.</summary>
    public static readonly DependencyProperty MouseOverBackgroundProperty = RibbonControlService.MouseOverBackgroundProperty.AddOwner(typeof(RibbonMenuItem));

    /// <summary>Identifies the <see cref="PressedBorderBrush"/> dependency property.</summary>
    public static readonly DependencyProperty PressedBorderBrushProperty = RibbonControlService.PressedBorderBrushProperty.AddOwner(typeof(RibbonMenuItem));

    /// <summary>Identifies the <see cref="PressedBackground"/> dependency property.</summary>
    public static readonly DependencyProperty PressedBackgroundProperty = RibbonControlService.PressedBackgroundProperty.AddOwner(typeof(RibbonMenuItem));

    /// <summary>Identifies the <see cref="CheckedBackground"/> dependency property.</summary>
    public static readonly DependencyProperty CheckedBackgroundProperty = RibbonControlService.CheckedBackgroundProperty.AddOwner(typeof(RibbonMenuItem));

    /// <summary>Identifies the <see cref="CheckedBorderBrush"/> dependency property.</summary>
    public static readonly DependencyProperty CheckedBorderBrushProperty = RibbonControlService.CheckedBorderBrushProperty.AddOwner(typeof(RibbonMenuItem));

    /// <summary>Identifies the <see cref="QuickAccessToolBarId"/> dependency property.</summary>
    public static readonly DependencyProperty QuickAccessToolBarIdProperty = RibbonControlService.QuickAccessToolBarIdProperty.AddOwner(typeof(RibbonMenuItem));

    /// <summary>Identifies the <see cref="CanAddToQuickAccessToolBarDirectly"/> dependency property.</summary>
    public static readonly DependencyProperty CanAddToQuickAccessToolBarDirectlyProperty =
        RibbonControlService.CanAddToQuickAccessToolBarDirectlyProperty.AddOwner(typeof(RibbonMenuItem), new FrameworkPropertyMetadata(true));

    /// <summary>Identifies the <see cref="KeyTip"/> dependency property.</summary>
    public static readonly DependencyProperty KeyTipProperty =
        KeyTipService.KeyTipProperty.AddOwner(typeof(RibbonMenuItem), new FrameworkPropertyMetadata(null, OnKeyTipChanged, CoerceKeyTip));

    /// <summary>The name of the template part that is the thumb that resizes the drop down.</summary>
    internal const string ResizeThumbTemplatePartName = "PART_ResizeThumb";

    /// <summary>The name of the template part that is the popup of the submenu.</summary>
    internal const string PopupTemplatePartName = "PART_Popup";

    /// <summary>The name of the template part that is the border behind the images of the items.</summary>
    internal const string SideBarBorderTemplatePartName = "PART_SideBarBorder";

    /// <summary>The name of the template part that is the scroll viewer around the items of the submenu.</summary>
    internal const string SubMenuScrollViewerTemplatePartName = "PART_SubMenuScrollViewer";

    /// <summary>The name of the template part that is the presenter of the items.</summary>
    internal const string ItemsPresenterTemplatePartName = "ItemsPresenter";

    /// <summary>
    /// Identifies the property that tells whether the item, or a gallery in the item, is the current selection of the ribbon menu.
    /// The ribbon prefix tells it from the selection of the menu item of WPF.
    /// </summary>
    internal static readonly DependencyProperty RibbonIsSelectedProperty =
        DependencyProperty.Register(nameof(RibbonIsSelected), typeof(bool), typeof(RibbonMenuItem), new FrameworkPropertyMetadata(false, OnRibbonIsSelectedChanged));

    /// <summary>The format of the message of the exception for a container that a menu cannot host.</summary>
    private static readonly CompositeFormat InvalidContainerFormat = CompositeFormat.Parse(RibbonStrings.InvalidMenuButtonOrItemContainer);

    /// <summary>Stores the key that writes the <see cref="IsDropDownPositionedLeft"/> property.</summary>
    private static readonly DependencyPropertyKey IsDropDownPositionedLeftPropertyKey =
        DependencyProperty.RegisterReadOnly(nameof(IsDropDownPositionedLeft), typeof(bool), typeof(RibbonMenuItem), new FrameworkPropertyMetadata(false));

    /// <summary>The item the container being generated is for, which a template of containers may need.</summary>
    private object _currentItem;

    /// <summary>The number of galleries among the containers.</summary>
    private int _galleryCount;

    /// <summary>The flags of the item.</summary>
    private BitVector32 _bits = new(0);

    /// <summary>Initializes static members of the <see cref="RibbonMenuItem"/> class.</summary>
    static RibbonMenuItem()
    {
        IsDropDownPositionedLeftProperty = IsDropDownPositionedLeftPropertyKey.DependencyProperty;
        var ownerType = typeof(RibbonMenuItem);
        var template = new ItemsPanelTemplate { StandaloneFactory = static () => new RibbonMenuItemsPanel() };
        template.Seal();
        ItemsPanelProperty.OverrideMetadata(ownerType, new FrameworkPropertyMetadata(template));
        DefaultStyleKeyProperty.OverrideMetadata(ownerType, new FrameworkPropertyMetadata(ownerType));
        ToolTipProperty.OverrideMetadata(ownerType, new FrameworkPropertyMetadata(null, RibbonHelper.CoerceRibbonToolTip));
        ToolTipService.ShowOnDisabledProperty.OverrideMetadata(ownerType, new FrameworkPropertyMetadata(true));
        CommandProperty.OverrideMetadata(ownerType, new FrameworkPropertyMetadata(RibbonHelper.OnCommandChanged));
        ContextMenuProperty.OverrideMetadata(ownerType, new FrameworkPropertyMetadata(RibbonHelper.OnContextMenuChanged, RibbonHelper.OnCoerceContextMenu));
        ContextMenuService.ShowOnDisabledProperty.OverrideMetadata(ownerType, new FrameworkPropertyMetadata(true));
        IsSubmenuOpenProperty.OverrideMetadata(ownerType, new FrameworkPropertyMetadata(false, OnIsSubmenuOpenChanged));
        IsCheckedProperty.OverrideMetadata(ownerType, new FrameworkPropertyMetadata(false, OnIsCheckedChanged));
        HasGalleryProperty.OverrideMetadata(ownerType, new FrameworkPropertyMetadata(false, OnHasGalleryChanged), RibbonMenuButton.HasGalleryPropertyKey);
        HeaderProperty.OverrideMetadata(ownerType, new FrameworkPropertyMetadata(null, OnHeaderChanged, CoerceHeader));
        EventManager.RegisterClassHandler(ownerType, Mouse.PreviewMouseDownOutsideCapturedElementEvent, new MouseButtonEventHandler(OnClickThroughThunk));
        EventManager.RegisterClassHandler(ownerType, RibbonMenuButton.RibbonIsSelectedChangedEvent, new RoutedPropertyChangedEventHandler<bool>(OnRibbonIsSelectedChanged));
        EventManager.RegisterClassHandler(ownerType, RibbonControlService.DismissPopupEvent, new RibbonDismissPopupEventHandler(OnDismissPopupThunk));
        EventManager.RegisterClassHandler(ownerType, KeyTipService.ActivatingKeyTipEvent, new ActivatingKeyTipEventHandler(OnActivatingKeyTipThunk));
        EventManager.RegisterClassHandler(ownerType, KeyTipService.KeyTipAccessedEvent, new KeyTipAccessedEventHandler(OnKeyTipAccessedThunk));
        EventManager.RegisterClassHandler(ownerType, FrameworkElement.ContextMenuOpeningEvent, new ContextMenuEventHandler(OnContextMenuOpeningThunk), true);
        EventManager.RegisterClassHandler(ownerType, FrameworkElement.ContextMenuClosingEvent, new ContextMenuEventHandler(OnContextMenuClosingThunk), true);
        DefaultControlStyle.RegisterStyle(ownerType, CreateDefaultStyle());
    }

    /// <summary>The flags of the item.</summary>
    private enum Bits
    {
        /// <summary>The key tip and the header are kept in sync.</summary>
        AreKeyTipAndContentInSync = 0x01,

        /// <summary>The key tip is the source of the synchronization.</summary>
        IsKeyTipSyncSource = 0x02,

        /// <summary>The key tip and the header are being synchronized.</summary>
        SyncingKeyTipAndContent = 0x04,

        /// <summary>The next time the mouse leaves is ignored, to keep the highlight.</summary>
        IgnoreNextMouseLeave = 0x08,

        /// <summary>The context menu of the item is open.</summary>
        InContextMenu = 0x10,
    }

    /// <summary>Gets or sets the title of the tooltip.</summary>
    public string ToolTipTitle
    {
        get => RibbonControlService.GetToolTipTitle(this);
        set => RibbonControlService.SetToolTipTitle(this, value);
    }

    /// <summary>Gets or sets the description of the tooltip.</summary>
    public string ToolTipDescription
    {
        get => RibbonControlService.GetToolTipDescription(this);
        set => RibbonControlService.SetToolTipDescription(this, value);
    }

    /// <summary>Gets or sets the image of the tooltip.</summary>
    public ImageSource ToolTipImageSource
    {
        get => RibbonControlService.GetToolTipImageSource(this);
        set => RibbonControlService.SetToolTipImageSource(this, value);
    }

    /// <summary>Gets or sets the title of the footer of the tooltip.</summary>
    public string ToolTipFooterTitle
    {
        get => RibbonControlService.GetToolTipFooterTitle(this);
        set => RibbonControlService.SetToolTipFooterTitle(this, value);
    }

    /// <summary>Gets or sets the description of the footer of the tooltip.</summary>
    public string ToolTipFooterDescription
    {
        get => RibbonControlService.GetToolTipFooterDescription(this);
        set => RibbonControlService.SetToolTipFooterDescription(this, value);
    }

    /// <summary>Gets or sets the image of the footer of the tooltip.</summary>
    public ImageSource ToolTipFooterImageSource
    {
        get => RibbonControlService.GetToolTipFooterImageSource(this);
        set => RibbonControlService.SetToolTipFooterImageSource(this, value);
    }

    /// <summary>Gets or sets the image of the item.</summary>
    public ImageSource ImageSource
    {
        get => (ImageSource)GetValue(ImageSourceProperty);
        set => SetValue(ImageSourceProperty, value);
    }

    /// <summary>Gets or sets the image of the item when it is added to the quick access tool bar; by default the image of the item.</summary>
    public ImageSource QuickAccessToolBarImageSource
    {
        get => (ImageSource)GetValue(QuickAccessToolBarImageSourceProperty);
        set => SetValue(QuickAccessToolBarImageSourceProperty, value);
    }

    /// <summary>Gets a value indicating whether the drop down was moved to the left of the item, because it was near an edge of the screen.</summary>
    public bool IsDropDownPositionedLeft
    {
        get => (bool)GetValue(IsDropDownPositionedLeftProperty);
        private set => SetValue(IsDropDownPositionedLeftPropertyKey, value);
    }

    /// <summary>Gets or sets a value indicating whether the user may resize the drop down vertically; it applies when the items include a gallery.</summary>
    public bool CanUserResizeVertically
    {
        get => (bool)GetValue(CanUserResizeVerticallyProperty);
        set => SetValue(CanUserResizeVerticallyProperty, value);
    }

    /// <summary>
    /// Gets or sets a value indicating whether the user may resize the drop down horizontally; it applies when the items include a gallery
    /// and the drop down can be resized vertically.
    /// </summary>
    public bool CanUserResizeHorizontally
    {
        get => (bool)GetValue(CanUserResizeHorizontallyProperty);
        set => SetValue(CanUserResizeHorizontallyProperty, value);
    }

    /// <summary>Gets or sets the height the drop down opens with; it applies when the items include a gallery.</summary>
    public double DropDownHeight
    {
        get => (double)GetValue(DropDownHeightProperty);
        set => SetValue(DropDownHeightProperty, value);
    }

    /// <summary>Gets a value indicating whether the items include a gallery.</summary>
    public bool HasGallery
    {
        get => (bool)GetValue(HasGalleryProperty);
        private set => SetValue(RibbonMenuButton.HasGalleryPropertyKey, value);
    }

    /// <summary>Gets the ribbon the item is in, which holds the brushes of the item.</summary>
    public Ribbon Ribbon => RibbonControlService.GetRibbon(this);

    /// <summary>Gets or sets the border brush used while the mouse is over the item.</summary>
    public Brush MouseOverBorderBrush
    {
        get => RibbonControlService.GetMouseOverBorderBrush(this);
        set => RibbonControlService.SetMouseOverBorderBrush(this, value);
    }

    /// <summary>Gets or sets the background used while the mouse is over the item.</summary>
    public Brush MouseOverBackground
    {
        get => RibbonControlService.GetMouseOverBackground(this);
        set => RibbonControlService.SetMouseOverBackground(this, value);
    }

    /// <summary>Gets or sets the border brush used while the item is pressed.</summary>
    public Brush PressedBorderBrush
    {
        get => RibbonControlService.GetPressedBorderBrush(this);
        set => RibbonControlService.SetPressedBorderBrush(this, value);
    }

    /// <summary>Gets or sets the background used while the item is pressed.</summary>
    public Brush PressedBackground
    {
        get => RibbonControlService.GetPressedBackground(this);
        set => RibbonControlService.SetPressedBackground(this, value);
    }

    /// <summary>Gets or sets the background used while the item is checked.</summary>
    public Brush CheckedBackground
    {
        get => RibbonControlService.GetCheckedBackground(this);
        set => RibbonControlService.SetCheckedBackground(this, value);
    }

    /// <summary>Gets or sets the border brush used while the item is checked.</summary>
    public Brush CheckedBorderBrush
    {
        get => RibbonControlService.GetCheckedBorderBrush(this);
        set => RibbonControlService.SetCheckedBorderBrush(this, value);
    }

    /// <summary>Gets or sets the identifier that links the item with its counterpart in the quick access tool bar.</summary>
    public object QuickAccessToolBarId
    {
        get => RibbonControlService.GetQuickAccessToolBarId(this);
        set => RibbonControlService.SetQuickAccessToolBarId(this, value);
    }

    /// <summary>Gets or sets a value indicating whether the item can be added to the quick access tool bar directly.</summary>
    public bool CanAddToQuickAccessToolBarDirectly
    {
        get => RibbonControlService.GetCanAddToQuickAccessToolBarDirectly(this);
        set => RibbonControlService.SetCanAddToQuickAccessToolBarDirectly(this, value);
    }

    /// <summary>Gets or sets the key tip of the item.</summary>
    public string KeyTip
    {
        get => KeyTipService.GetKeyTip(this);
        set => KeyTipService.SetKeyTip(this, value);
    }

    /// <summary>Gets the border behind the images of the items, which the key tip is placed at.</summary>
    internal UIElement SideBarBorder => _sideBarBorder;

    /// <summary>Gets the popup of the template, which derived classes place.</summary>
    internal Popup Popup => _popup;

    /// <summary>Gets or sets the panel that hosts the items, recorded by the panel itself.</summary>
    internal RibbonMenuItemsPanel InternalItemsHost { get; set; }

    /// <summary>Gets the timer that closes the submenu.</summary>
    internal DispatcherTimer CloseSubmenuTimer => _closeSubmenuTimer;

    /// <summary>Gets the milliseconds the timer that closes the submenu waits in addition to the delay of the menus; the application menu item gives it a buffer.</summary>
    internal virtual int CloseSubmenuTimerDelayBuffer => 0;

    /// <summary>Gets a value indicating whether the item opens a submenu: it has items and is not checkable.</summary>
    internal virtual bool CanOpenSubMenu => HasItems && !IsCheckable;

    /// <summary>
    /// Gets the role of the item in its menu. The role of the menu item of RPF is not kept up to date, so the role is derived from the parent
    /// of the item as WPF does: a top level item is in a menu, a submenu item is in a menu item or a context menu.
    /// </summary>
    internal MenuItemRole MenuRole
    {
        get
        {
            var isSubmenu = ItemsControlFromItemContainer(this) is MenuItem or ContextMenuControl;
            return (isSubmenu, HasItems) switch
            {
                (true, true) => MenuItemRole.SubmenuHeader,
                (true, false) => MenuItemRole.SubmenuItem,
                (false, true) => MenuItemRole.TopLevelHeader,
                _ => MenuItemRole.TopLevelItem,
            };
        }
    }

    /// <summary>Gets a value indicating whether the role of the item is a header: it has items that open in a submenu.</summary>
    internal bool HasHeaderRole => MenuRole is MenuItemRole.TopLevelHeader or MenuItemRole.SubmenuHeader;

    /// <summary>Gets a value indicating whether the role of the item is an item without a submenu.</summary>
    internal bool HasLeafRole => MenuRole is MenuItemRole.TopLevelItem or MenuItemRole.SubmenuItem;

    /// <summary>Gets or sets a value indicating whether the next time the mouse leaves is ignored, to keep the highlight of an item whose submenu closed.</summary>
    private bool IgnoreNextMouseLeave
    {
        get => _bits[(int)Bits.IgnoreNextMouseLeave];
        set => _bits[(int)Bits.IgnoreNextMouseLeave] = value;
    }

    /// <summary>Gets or sets a value indicating whether the context menu of the item is open.</summary>
    private bool InContextMenu
    {
        get => _bits[(int)Bits.InContextMenu];
        set => _bits[(int)Bits.InContextMenu] = value;
    }

    /// <inheritdoc/>
    bool ISyncKeyTipAndContent.KeepKeyTipAndContentInSync
    {
        get => _bits[(int)Bits.AreKeyTipAndContentInSync];
        set => _bits[(int)Bits.AreKeyTipAndContentInSync] = value;
    }

    /// <inheritdoc/>
    bool ISyncKeyTipAndContent.IsKeyTipSyncSource
    {
        get => _bits[(int)Bits.IsKeyTipSyncSource];
        set => _bits[(int)Bits.IsKeyTipSyncSource] = value;
    }

    /// <inheritdoc/>
    bool ISyncKeyTipAndContent.SyncingKeyTipAndContent
    {
        get => _bits[(int)Bits.SyncingKeyTipAndContent];
        set => _bits[(int)Bits.SyncingKeyTipAndContent] = value;
    }

    /// <summary>Keeps the key tip and the header in sync.</summary>
    internal void SyncKeyTipAndContent() => KeyTipAndContentSyncHelper.Sync(this, HeaderProperty);

    /// <summary>Clicks the item, on behalf of an automation client.</summary>
    internal void ClickItemInternal() => OnClick();

    /// <inheritdoc/>
    protected override AutomationPeer OnCreateAutomationPeer() => new RibbonMenuItemAutomationPeer(this);

    /// <inheritdoc/>
    protected override bool IsItemItsOwnContainerOverride(object item)
    {
        var isContainer = item is RibbonMenuItem or RibbonSeparator or RibbonGallery;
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
            return new RibbonMenuItem();
        }

        var itemContainer = itemContainerTemplate.LoadContent();
        return itemContainer is RibbonMenuItem or RibbonGallery or RibbonSeparator
            ? itemContainer
            : throw new InvalidOperationException(string.Format(CultureInfo.CurrentCulture, InvalidContainerFormat, GetType().Name, itemContainer));
    }

    /// <inheritdoc/>
    protected override bool ShouldApplyItemContainerStyle(DependencyObject container, object item) =>
        container is not (RibbonSeparator or RibbonGallery) && base.ShouldApplyItemContainerStyle(container, item);

    /// <inheritdoc/>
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
            separator.SetResourceReference(StyleProperty, SeparatorStyleKey);
        }

        separator.DefaultStyleKeyInternal = SeparatorStyleKey;
    }

    /// <inheritdoc/>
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

    /// <summary>Coerces the image of the item in the quick access tool bar to the image of the item when it has none.</summary>
    /// <param name="d">The item.</param>
    /// <param name="baseValue">The value to coerce.</param>
    /// <returns>The value.</returns>
    private static object CoerceQuickAccessToolBarImageSource(DependencyObject d, object baseValue) => baseValue ?? ((RibbonMenuItem)d).ImageSource;

    /// <summary>Coerces the image of the item in the quick access tool bar when the image of the item changes.</summary>
    /// <param name="d">The item.</param>
    /// <param name="e">The event data.</param>
    private static void OnImageSourceChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) => d.CoerceValue(QuickAccessToolBarImageSourceProperty);

    /// <summary>Updates what depends on the existence of a gallery.</summary>
    /// <param name="d">The item.</param>
    /// <param name="e">The event data.</param>
    private static void OnHasGalleryChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        d.CoerceValue(CanUserResizeHorizontallyProperty);
        d.CoerceValue(CanUserResizeVerticallyProperty);
        d.CoerceValue(DropDownHeightProperty);
        var menuItem = (RibbonMenuItem)d;
        if (menuItem.IsSubmenuOpen)
        {
            // The first time the drop down opens it has no gallery, since its containers are not generated, and it ignores its height.
            RibbonHelper.SetDropDownHeight(menuItem._itemsPresenter, (bool)e.NewValue, menuItem.DropDownHeight);
        }

        // The scroll viewer must evaluate its scroll bars again after the pass that changed the property.
        RibbonHelper.InvalidateScrollBarVisibility(menuItem._submenuScrollViewer);
    }

    /// <summary>Coerces the height of the drop down to automatic when the items include no gallery.</summary>
    /// <param name="d">The item.</param>
    /// <param name="baseValue">The value to coerce.</param>
    /// <returns>The value.</returns>
    private static object CoerceDropDownHeightProperty(DependencyObject d, object baseValue)
    {
        var menuItem = (RibbonMenuItem)d;
        return menuItem.ItemContainerGenerator.Status == GeneratorStatus.ContainersGenerated && !menuItem.HasGallery ? double.NaN : baseValue;
    }

    /// <summary>Coerces the resizing of the drop down to off when the items include no gallery.</summary>
    /// <param name="d">The item.</param>
    /// <param name="baseValue">The value to coerce.</param>
    /// <returns>The value.</returns>
    private static object CoerceCanUserResizeProperty(DependencyObject d, object baseValue)
    {
        var menuItem = (RibbonMenuItem)d;
        return menuItem.ItemContainerGenerator.Status == GeneratorStatus.ContainersGenerated && !menuItem.HasGallery ? false : baseValue;
    }

    /// <summary>Raises the automation event for a change of the checked state.</summary>
    /// <param name="d">The item.</param>
    /// <param name="e">The event data.</param>
    private static void OnIsCheckedChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        (UIElementAutomationPeer.FromElement((RibbonMenuItem)d) as RibbonMenuItemAutomationPeer)?.RaiseToggleStatePropertyChangedEvent((bool)e.OldValue, (bool)e.NewValue);

    /// <summary>Keeps the key tip in sync when the key tip changes.</summary>
    /// <param name="d">The item.</param>
    /// <param name="e">The event data.</param>
    private static void OnKeyTipChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) => KeyTipAndContentSyncHelper.OnKeyTipChanged((ISyncKeyTipAndContent)d, HeaderProperty);

    /// <summary>Coerces the key tip.</summary>
    /// <param name="d">The item.</param>
    /// <param name="baseValue">The value to coerce.</param>
    /// <returns>The value.</returns>
    private static object CoerceKeyTip(DependencyObject d, object baseValue) => KeyTipAndContentSyncHelper.CoerceKeyTip((ISyncKeyTipAndContent)d, baseValue, HeaderProperty);

    /// <summary>Keeps the key tip in sync when the header changes.</summary>
    /// <param name="d">The item.</param>
    /// <param name="e">The event data.</param>
    private static void OnHeaderChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) => KeyTipAndContentSyncHelper.OnContentPropertyChanged((ISyncKeyTipAndContent)d, HeaderProperty);

    /// <summary>Coerces the header.</summary>
    /// <param name="d">The item.</param>
    /// <param name="baseValue">The value to coerce.</param>
    /// <returns>The value.</returns>
    private static object CoerceHeader(DependencyObject d, object baseValue) => KeyTipAndContentSyncHelper.CoerceContentProperty((ISyncKeyTipAndContent)d, baseValue);

    /// <summary>Coerces the properties that depend on the galleries once the containers are generated.</summary>
    /// <param name="sender">The generator.</param>
    /// <param name="e">The event data.</param>
    private void OnItemContainerGeneratorStatusChanged(object sender, EventArgs e)
    {
        if (ItemContainerGenerator.Status != GeneratorStatus.ContainersGenerated)
        {
            return;
        }

        ItemContainerGenerator.StatusChanged -= OnItemContainerGeneratorStatusChanged;
        CoerceValue(CanUserResizeHorizontallyProperty);
        CoerceValue(CanUserResizeVerticallyProperty);
        CoerceValue(DropDownHeightProperty);
    }
}

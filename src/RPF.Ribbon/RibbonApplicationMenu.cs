// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Windows.Controls.Ribbon/Microsoft/Windows/Controls/Ribbon/RibbonApplicationMenu.cs.
using System.Globalization;
using System.Text;
using System.Windows.Automation.Peers;
using System.Windows.Controls.Primitives;

namespace System.Windows.Controls.Ribbon;

#nullable disable annotations

/// <summary>
/// The menu of the application button of the ribbon: its items are in a column, the content of the auxiliary pane and the submenus of the
/// items are beside it, and the content of the footer pane is below.
/// </summary>
[TemplatePart(Name = PopupToggleButtonTemplateName, Type = typeof(RibbonToggleButton))]
[TemplatePart(Name = PopupTemplateName, Type = typeof(Popup))]
[TemplatePart(Name = SubmenuTemplateName, Type = typeof(FrameworkElement))]
[TemplatePart(Name = FooterPaneTemplateName, Type = typeof(ContentPresenter))]
[TemplatePart(Name = AuxiliaryPaneTemplateName, Type = typeof(ContentPresenter))]
[StyleTypedProperty(Property = nameof(ItemContainerStyle), StyleTargetType = typeof(RibbonApplicationMenuItem))]
public partial class RibbonApplicationMenu : RibbonMenuButton
{
    /// <summary>Identifies the <see cref="AuxiliaryPaneContent"/> dependency property.</summary>
    public static readonly DependencyProperty AuxiliaryPaneContentProperty =
        DependencyProperty.Register(nameof(AuxiliaryPaneContent), typeof(object), typeof(RibbonApplicationMenu), new FrameworkPropertyMetadata(null));

    /// <summary>Identifies the <see cref="AuxiliaryPaneContentTemplate"/> dependency property.</summary>
    public static readonly DependencyProperty AuxiliaryPaneContentTemplateProperty =
        DependencyProperty.Register(nameof(AuxiliaryPaneContentTemplate), typeof(DataTemplate), typeof(RibbonApplicationMenu), new FrameworkPropertyMetadata(null));

    /// <summary>Identifies the <see cref="AuxiliaryPaneContentTemplateSelector"/> dependency property.</summary>
    public static readonly DependencyProperty AuxiliaryPaneContentTemplateSelectorProperty =
        DependencyProperty.Register(nameof(AuxiliaryPaneContentTemplateSelector), typeof(DataTemplateSelector), typeof(RibbonApplicationMenu), new FrameworkPropertyMetadata(null));

    /// <summary>Identifies the <see cref="FooterPaneContent"/> dependency property.</summary>
    public static readonly DependencyProperty FooterPaneContentProperty =
        DependencyProperty.Register(nameof(FooterPaneContent), typeof(object), typeof(RibbonApplicationMenu), new FrameworkPropertyMetadata(null));

    /// <summary>Identifies the <see cref="FooterPaneContentTemplate"/> dependency property.</summary>
    public static readonly DependencyProperty FooterPaneContentTemplateProperty =
        DependencyProperty.Register(nameof(FooterPaneContentTemplate), typeof(DataTemplate), typeof(RibbonApplicationMenu), new FrameworkPropertyMetadata(null));

    /// <summary>Identifies the <see cref="FooterPaneContentTemplateSelector"/> dependency property.</summary>
    public static readonly DependencyProperty FooterPaneContentTemplateSelectorProperty =
        DependencyProperty.Register(nameof(FooterPaneContentTemplateSelector), typeof(DataTemplateSelector), typeof(RibbonApplicationMenu), new FrameworkPropertyMetadata(null));

    /// <summary>
    /// Identifies the submenu placeholder dependency property, which the top level items bind the placement, the width and the height of their
    /// popups to.
    /// </summary>
    internal static readonly DependencyProperty SubmenuPlaceholderProperty =
        DependencyProperty.Register(nameof(SubmenuPlaceholder), typeof(FrameworkElement), typeof(RibbonApplicationMenu));

    /// <summary>The name of the template part that is the popup.</summary>
    private const string PopupTemplateName = "PART_Popup";

    /// <summary>The name of the template part that is the toggle button in the popup, which overlays the toggle button of the menu.</summary>
    private const string PopupToggleButtonTemplateName = "PART_PopupToggleButton";

    /// <summary>The name of the template part that is the placeholder of the submenus and the auxiliary pane.</summary>
    private const string SubmenuTemplateName = "PART_SubmenuPlaceholder";

    /// <summary>The name of the template part that is the presenter of the footer pane.</summary>
    private const string FooterPaneTemplateName = "PART_FooterPaneContentPresenter";

    /// <summary>The name of the template part that is the presenter of the auxiliary pane.</summary>
    private const string AuxiliaryPaneTemplateName = "PART_AuxiliaryPaneContentPresenter";

    /// <summary>The format of the message of the exception for a container of a type the menu cannot host.</summary>
    private static readonly CompositeFormat InvalidApplicationContainerFormat = CompositeFormat.Parse(RibbonStrings.InvalidApplicationMenuOrItemContainer);

    /// <summary>Coerces a property to false, which the application menu does not support.</summary>
    private static readonly CoerceValueCallback CoerceToFalse = static (_, _) => false;

    /// <summary>The popup of the menu.</summary>
    private Popup _applicationPopup;

    /// <summary>The toggle button in the popup that overlays the toggle button of the menu, so the popup looks as if it was behind its placement target.</summary>
    private RibbonToggleButton _popupToggleButton;

    /// <summary>The presenter of the content of the footer pane.</summary>
    private ContentPresenter _footerPaneHost;

    /// <summary>The presenter of the content of the auxiliary pane.</summary>
    private ContentPresenter _auxiliaryPaneHost;

    /// <summary>The item the container being generated is for, which a template of containers may need.</summary>
    private object _applicationCurrentItem;

    /// <summary>Initializes static members of the <see cref="RibbonApplicationMenu"/> class.</summary>
    static RibbonApplicationMenu()
    {
        var ownerType = typeof(RibbonApplicationMenu);
        DefaultStyleKeyProperty.OverrideMetadata(ownerType, new FrameworkPropertyMetadata(ownerType));
        RibbonControlService.IsInControlGroupPropertyKey.OverrideMetadata(ownerType, new FrameworkPropertyMetadata(false, null, CoerceToFalse));
        RibbonControlService.IsInQuickAccessToolBarPropertyKey.OverrideMetadata(ownerType, new FrameworkPropertyMetadata(false, null, CoerceToFalse));
        RibbonControlService.CanAddToQuickAccessToolBarDirectlyProperty.OverrideMetadata(ownerType, new FrameworkPropertyMetadata(false, null, CoerceToFalse));
        CanUserResizeVerticallyProperty.OverrideMetadata(ownerType, new FrameworkPropertyMetadata(false, null, CoerceToFalse));
        CanUserResizeHorizontallyProperty.OverrideMetadata(ownerType, new FrameworkPropertyMetadata(false, null, CoerceToFalse));
        DefaultControlStyle.RegisterStyle(ownerType, CreateDefaultStyle());
    }

    /// <summary>Gets or sets the content of the auxiliary pane, which is beside the items.</summary>
    public object AuxiliaryPaneContent
    {
        get => GetValue(AuxiliaryPaneContentProperty);
        set => SetValue(AuxiliaryPaneContentProperty, value);
    }

    /// <summary>Gets or sets the template of the content of the auxiliary pane.</summary>
    public DataTemplate AuxiliaryPaneContentTemplate
    {
        get => (DataTemplate)GetValue(AuxiliaryPaneContentTemplateProperty);
        set => SetValue(AuxiliaryPaneContentTemplateProperty, value);
    }

    /// <summary>Gets or sets the selector of the template of the content of the auxiliary pane.</summary>
    public DataTemplateSelector AuxiliaryPaneContentTemplateSelector
    {
        get => (DataTemplateSelector)GetValue(AuxiliaryPaneContentTemplateSelectorProperty);
        set => SetValue(AuxiliaryPaneContentTemplateSelectorProperty, value);
    }

    /// <summary>Gets or sets the content of the footer pane, which is below the items.</summary>
    public object FooterPaneContent
    {
        get => GetValue(FooterPaneContentProperty);
        set => SetValue(FooterPaneContentProperty, value);
    }

    /// <summary>Gets or sets the template of the content of the footer pane.</summary>
    public DataTemplate FooterPaneContentTemplate
    {
        get => (DataTemplate)GetValue(FooterPaneContentTemplateProperty);
        set => SetValue(FooterPaneContentTemplateProperty, value);
    }

    /// <summary>Gets or sets the selector of the template of the content of the footer pane.</summary>
    public DataTemplateSelector FooterPaneContentTemplateSelector
    {
        get => (DataTemplateSelector)GetValue(FooterPaneContentTemplateSelectorProperty);
        set => SetValue(FooterPaneContentTemplateSelectorProperty, value);
    }

    /// <summary>Gets the presenter of the footer pane, which an automation client finds the content of the pane through.</summary>
    internal UIElement FooterPaneHost => _footerPaneHost;

    /// <summary>Gets the presenter of the auxiliary pane, which an automation client finds the content of the pane through.</summary>
    internal UIElement AuxiliaryPaneHost => _auxiliaryPaneHost;

    /// <summary>Gets or sets the placeholder of the submenus and the auxiliary pane, which all the top level items use as the target of their popups.</summary>
    internal FrameworkElement SubmenuPlaceholder
    {
        get => (FrameworkElement)GetValue(SubmenuPlaceholderProperty);
        set => SetValue(SubmenuPlaceholderProperty, value);
    }

    /// <summary>Takes the parts of the template over: the popup, the placeholder of the submenus, the toggle button in the popup and the two panes.</summary>
    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        _applicationPopup?.Opened -= OnApplicationPopupOpened;
        _applicationPopup = GetTemplateChild(PopupTemplateName) as Popup;
        SubmenuPlaceholder = GetTemplateChild(SubmenuTemplateName) as FrameworkElement;
        _popupToggleButton = GetTemplateChild(PopupToggleButtonTemplateName) as RibbonToggleButton;
        _footerPaneHost = GetTemplateChild(FooterPaneTemplateName) as ContentPresenter;
        _auxiliaryPaneHost = GetTemplateChild(AuxiliaryPaneTemplateName) as ContentPresenter;
        _applicationPopup?.Opened += OnApplicationPopupOpened;
    }

    /// <summary>Places the key tip of the menu at the center of its button.</summary>
    /// <param name="e">The event data.</param>
    protected override void OnActivatingKeyTip(ActivatingKeyTipEventArgs e)
    {
        if (!ReferenceEquals(e.OriginalSource, this))
        {
            return;
        }

        e.KeyTipHorizontalPlacement = KeyTipHorizontalPlacement.KeyTipLeftAtTargetCenter;
        e.KeyTipVerticalPlacement = KeyTipVerticalPlacement.KeyTipTopAtTargetCenter;
        e.KeyTipHorizontalOffset = 0;
        e.KeyTipVerticalOffset = 0;
    }

    /// <inheritdoc/>
    protected override AutomationPeer OnCreateAutomationPeer() => new RibbonApplicationMenuAutomationPeer(this);

    /// <inheritdoc/>
    protected override bool IsItemItsOwnContainerOverride(object item)
    {
        var isContainer = item is RibbonApplicationMenuItem or RibbonApplicationSplitMenuItem or RibbonSeparator or RibbonGallery;
        if (!isContainer)
        {
            _applicationCurrentItem = item;
        }

        return isContainer;
    }

    /// <inheritdoc/>
    protected override DependencyObject GetContainerForItemOverride()
    {
        var currentItem = _applicationCurrentItem;
        _applicationCurrentItem = null;
        if (!UsesItemContainerTemplate || ItemContainerTemplateSelector?.SelectTemplate(currentItem, this) is not { } itemContainerTemplate)
        {
            return new RibbonApplicationMenuItem();
        }

        var itemContainer = itemContainerTemplate.LoadContent();
        return itemContainer is RibbonApplicationMenuItem or RibbonApplicationSplitMenuItem or RibbonSeparator or RibbonGallery
            ? itemContainer
            : throw new InvalidOperationException(string.Format(CultureInfo.CurrentCulture, InvalidApplicationContainerFormat, GetType().Name, itemContainer));
    }

    /// <inheritdoc/>
    protected override bool ShouldApplyItemContainerStyle(DependencyObject container, object item) =>
        container is not (RibbonApplicationSplitMenuItem or RibbonSeparator or RibbonGallery) && base.ShouldApplyItemContainerStyle(container, item);

    /// <summary>
    /// Places the toggle button in the popup over the toggle button of the menu when the popup opens, so the popup looks as if it was behind its
    /// placement target.
    /// </summary>
    /// <param name="sender">The popup.</param>
    /// <param name="e">The event data.</param>
    private void OnApplicationPopupOpened(object sender, EventArgs e)
    {
        if (_popupToggleButton is null || PartToggleButton is null)
        {
            return;
        }

        var currentX = Canvas.GetLeft(_popupToggleButton);
        var currentY = Canvas.GetTop(_popupToggleButton);
        currentX = double.IsNaN(currentX) ? 0 : currentX;
        currentY = double.IsNaN(currentY) ? 0 : currentY;

        // The offset is the distance on the desktop from the toggle button in the popup to the toggle button of the menu.
        var menuPosition = RibbonDropDownHelper.PointToDesktop(PartToggleButton, default);
        var popupPosition = RibbonDropDownHelper.PointToDesktop(_popupToggleButton, default);
        Canvas.SetLeft(_popupToggleButton, currentX + menuPosition.X - popupPosition.X);
        Canvas.SetTop(_popupToggleButton, currentY + menuPosition.Y - popupPosition.Y);
    }
}

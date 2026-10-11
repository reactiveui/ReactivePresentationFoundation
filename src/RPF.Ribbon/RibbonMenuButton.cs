// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Windows.Controls.Ribbon/Microsoft/Windows/Controls/Ribbon/RibbonMenuButton.cs.
using System.Collections.Specialized;
using System.Globalization;
using System.Text;
using System.Windows.Automation.Peers;
using System.Windows.Controls.Primitives;
using System.Windows.Controls.Ribbon.Primitives;
using System.Windows.Input;
using System.Windows.Media;

namespace System.Windows.Controls.Ribbon;

#nullable disable annotations

/// <summary>A button of the ribbon that shows a menu when it is clicked; its items are menu items, galleries or separators.</summary>
[TemplatePart(Name = ResizeThumbTemplatePartName, Type = typeof(Thumb))]
[TemplatePart(Name = ToggleButtonTemplatePartName, Type = typeof(RibbonToggleButton))]
[TemplatePart(Name = PopupTemplatePartName, Type = typeof(Popup))]
[TemplatePart(Name = SubMenuScrollViewerTemplatePartName, Type = typeof(ScrollViewer))]
[StyleTypedProperty(Property = nameof(ItemContainerStyle), StyleTargetType = typeof(RibbonMenuItem))]
public partial class RibbonMenuButton : Menu
{
    /// <summary>Identifies the <see cref="LargeImageSource"/> dependency property.</summary>
    public static readonly DependencyProperty LargeImageSourceProperty = RibbonControlService.LargeImageSourceProperty.AddOwner(typeof(RibbonMenuButton));

    /// <summary>Identifies the <see cref="SmallImageSource"/> dependency property.</summary>
    public static readonly DependencyProperty SmallImageSourceProperty = RibbonControlService.SmallImageSourceProperty.AddOwner(typeof(RibbonMenuButton));

    /// <summary>Identifies the <see cref="Label"/> dependency property.</summary>
    public static readonly DependencyProperty LabelProperty = RibbonControlService.LabelProperty.AddOwner(typeof(RibbonMenuButton));

    /// <summary>Identifies the <see cref="ToolTipTitle"/> dependency property.</summary>
    public static readonly DependencyProperty ToolTipTitleProperty =
        RibbonControlService.ToolTipTitleProperty.AddOwner(typeof(RibbonMenuButton), new FrameworkPropertyMetadata(RibbonHelper.OnRibbonToolTipPropertyChanged));

    /// <summary>Identifies the <see cref="ToolTipDescription"/> dependency property.</summary>
    public static readonly DependencyProperty ToolTipDescriptionProperty =
        RibbonControlService.ToolTipDescriptionProperty.AddOwner(typeof(RibbonMenuButton), new FrameworkPropertyMetadata(RibbonHelper.OnRibbonToolTipPropertyChanged));

    /// <summary>Identifies the <see cref="ToolTipImageSource"/> dependency property.</summary>
    public static readonly DependencyProperty ToolTipImageSourceProperty =
        RibbonControlService.ToolTipImageSourceProperty.AddOwner(typeof(RibbonMenuButton), new FrameworkPropertyMetadata(RibbonHelper.OnRibbonToolTipPropertyChanged));

    /// <summary>Identifies the <see cref="ToolTipFooterTitle"/> dependency property.</summary>
    public static readonly DependencyProperty ToolTipFooterTitleProperty =
        RibbonControlService.ToolTipFooterTitleProperty.AddOwner(typeof(RibbonMenuButton), new FrameworkPropertyMetadata(RibbonHelper.OnRibbonToolTipPropertyChanged));

    /// <summary>Identifies the <see cref="ToolTipFooterDescription"/> dependency property.</summary>
    public static readonly DependencyProperty ToolTipFooterDescriptionProperty =
        RibbonControlService.ToolTipFooterDescriptionProperty.AddOwner(typeof(RibbonMenuButton), new FrameworkPropertyMetadata(RibbonHelper.OnRibbonToolTipPropertyChanged));

    /// <summary>Identifies the <see cref="ToolTipFooterImageSource"/> dependency property.</summary>
    public static readonly DependencyProperty ToolTipFooterImageSourceProperty =
        RibbonControlService.ToolTipFooterImageSourceProperty.AddOwner(typeof(RibbonMenuButton), new FrameworkPropertyMetadata(RibbonHelper.OnRibbonToolTipPropertyChanged));

    /// <summary>Identifies the <see cref="ControlSizeDefinition"/> dependency property.</summary>
    public static readonly DependencyProperty ControlSizeDefinitionProperty = RibbonControlService.ControlSizeDefinitionProperty.AddOwner(typeof(RibbonMenuButton));

    /// <summary>Identifies the <see cref="IsInControlGroup"/> dependency property.</summary>
    public static readonly DependencyProperty IsInControlGroupProperty = RibbonControlService.IsInControlGroupProperty.AddOwner(typeof(RibbonMenuButton));

    /// <summary>Identifies the <see cref="QuickAccessToolBarControlSizeDefinition"/> dependency property.</summary>
    public static readonly DependencyProperty QuickAccessToolBarControlSizeDefinitionProperty =
        RibbonControlService.QuickAccessToolBarControlSizeDefinitionProperty.AddOwner(typeof(RibbonMenuButton));

    /// <summary>Identifies the <see cref="IsInQuickAccessToolBar"/> dependency property.</summary>
    public static readonly DependencyProperty IsInQuickAccessToolBarProperty = RibbonControlService.IsInQuickAccessToolBarProperty.AddOwner(typeof(RibbonMenuButton));

    /// <summary>Identifies the <see cref="Ribbon"/> dependency property.</summary>
    public static readonly DependencyProperty RibbonProperty = RibbonControlService.RibbonProperty.AddOwner(typeof(RibbonMenuButton));

    /// <summary>Identifies the <see cref="MouseOverBorderBrush"/> dependency property.</summary>
    public static readonly DependencyProperty MouseOverBorderBrushProperty = RibbonControlService.MouseOverBorderBrushProperty.AddOwner(typeof(RibbonMenuButton));

    /// <summary>Identifies the <see cref="MouseOverBackground"/> dependency property.</summary>
    public static readonly DependencyProperty MouseOverBackgroundProperty = RibbonControlService.MouseOverBackgroundProperty.AddOwner(typeof(RibbonMenuButton));

    /// <summary>Identifies the <see cref="PressedBorderBrush"/> dependency property.</summary>
    public static readonly DependencyProperty PressedBorderBrushProperty = RibbonControlService.PressedBorderBrushProperty.AddOwner(typeof(RibbonMenuButton));

    /// <summary>Identifies the <see cref="PressedBackground"/> dependency property.</summary>
    public static readonly DependencyProperty PressedBackgroundProperty = RibbonControlService.PressedBackgroundProperty.AddOwner(typeof(RibbonMenuButton));

    /// <summary>Identifies the <see cref="FocusedBackground"/> dependency property.</summary>
    public static readonly DependencyProperty FocusedBackgroundProperty = RibbonControlService.FocusedBackgroundProperty.AddOwner(typeof(RibbonMenuButton));

    /// <summary>Identifies the <see cref="FocusedBorderBrush"/> dependency property.</summary>
    public static readonly DependencyProperty FocusedBorderBrushProperty = RibbonControlService.FocusedBorderBrushProperty.AddOwner(typeof(RibbonMenuButton));

    /// <summary>Identifies the <see cref="IsDropDownOpen"/> dependency property.</summary>
    public static readonly DependencyProperty IsDropDownOpenProperty =
        ComboBox.IsDropDownOpenProperty.AddOwner(typeof(RibbonMenuButton), new FrameworkPropertyMetadata(false, OnIsDropDownOpenChanged, CoerceIsDropDownOpen));

    /// <summary>Identifies the <see cref="DropDownHeight"/> dependency property.</summary>
    public static readonly DependencyProperty DropDownHeightProperty = DependencyProperty.Register(
        nameof(DropDownHeight),
        typeof(double),
        typeof(RibbonMenuButton),
        new FrameworkPropertyMetadata(double.NaN, null, CoerceDropDownHeightProperty),
        IsHeightValid);

    /// <summary>Identifies the <see cref="CanUserResizeVertically"/> dependency property.</summary>
    public static readonly DependencyProperty CanUserResizeVerticallyProperty =
        DependencyProperty.Register(nameof(CanUserResizeVertically), typeof(bool), typeof(RibbonMenuButton), new FrameworkPropertyMetadata(false, null, CoerceCanUserResizeProperty));

    /// <summary>Identifies the <see cref="CanUserResizeHorizontally"/> dependency property.</summary>
    public static readonly DependencyProperty CanUserResizeHorizontallyProperty =
        DependencyProperty.Register(nameof(CanUserResizeHorizontally), typeof(bool), typeof(RibbonMenuButton), new FrameworkPropertyMetadata(false, null, CoerceCanUserResizeProperty));

    /// <summary>Identifies the <see cref="HasGallery"/> dependency property.</summary>
    public static readonly DependencyProperty HasGalleryProperty;

    /// <summary>Identifies the <see cref="IsDropDownPositionedAbove"/> dependency property.</summary>
    public static readonly DependencyProperty IsDropDownPositionedAboveProperty;

    /// <summary>Identifies the <see cref="QuickAccessToolBarId"/> dependency property.</summary>
    public static readonly DependencyProperty QuickAccessToolBarIdProperty = RibbonControlService.QuickAccessToolBarIdProperty.AddOwner(typeof(RibbonMenuButton));

    /// <summary>Identifies the <see cref="CanAddToQuickAccessToolBarDirectly"/> dependency property.</summary>
    public static readonly DependencyProperty CanAddToQuickAccessToolBarDirectlyProperty =
        RibbonControlService.CanAddToQuickAccessToolBarDirectlyProperty.AddOwner(typeof(RibbonMenuButton), new FrameworkPropertyMetadata(true));

    /// <summary>Identifies the <see cref="KeyTip"/> dependency property.</summary>
    public static readonly DependencyProperty KeyTipProperty = KeyTipService.KeyTipProperty.AddOwner(typeof(RibbonMenuButton));

    /// <summary>The name of the template part that is the toggle button; the filter of a gallery refers to it as well.</summary>
    internal const string ToggleButtonTemplatePartName = "PART_ToggleButton";

    /// <summary>Identifies the key that writes the property that tells whether the drop down has a gallery.</summary>
    internal static readonly DependencyPropertyKey HasGalleryPropertyKey =
        DependencyProperty.RegisterReadOnly(nameof(HasGallery), typeof(bool), typeof(RibbonMenuButton), new FrameworkPropertyMetadata(false, OnHasGalleryChanged));

    /// <summary>
    /// Identifies the event that a menu item or a gallery raises to tell its parent that it is the current selection. The ribbon prefix tells it from the
    /// event of the menu base of WPF.
    /// </summary>
    internal static readonly RoutedEvent RibbonIsSelectedChangedEvent =
        EventManager.RegisterRoutedEvent("RibbonIsSelectedChanged", RoutingStrategy.Bubble, typeof(RoutedPropertyChangedEventHandler<bool>), typeof(RibbonMenuButton));

    /// <summary>The name of the template part that is the thumb that resizes the drop down.</summary>
    private const string ResizeThumbTemplatePartName = "PART_ResizeThumb";

    /// <summary>The name of the template part that is the presenter of the items.</summary>
    private const string ItemsPresenterTemplatePartName = "ItemsPresenter";

    /// <summary>The name of the template part that is the popup of the drop down.</summary>
    private const string PopupTemplatePartName = "PART_Popup";

    /// <summary>The name of the template part that is the scroll viewer around the items.</summary>
    private const string SubMenuScrollViewerTemplatePartName = "PART_SubMenuScrollViewer";

    /// <summary>The format of the message of the exception for a container that a menu cannot host.</summary>
    private static readonly CompositeFormat InvalidContainerFormat = CompositeFormat.Parse(RibbonStrings.InvalidMenuButtonOrItemContainer);

    /// <summary>Stores the key that writes the <see cref="IsDropDownPositionedAbove"/> property.</summary>
    private static readonly DependencyPropertyKey IsDropDownPositionedAbovePropertyKey =
        DependencyProperty.RegisterReadOnly(nameof(IsDropDownPositionedAbove), typeof(bool), typeof(RibbonMenuButton), new FrameworkPropertyMetadata(false));

    /// <summary>The item the container being generated is for, which a template of containers may need.</summary>
    private object _currentItem;

    /// <summary>The number of galleries among the containers.</summary>
    private int _galleryCount;

    /// <summary>The element that had the keyboard focus before the focus came to the button, which menu mode gives the focus back to.</summary>
    private IInputElement _focusBeforeButton;

    /// <summary>The flags of the button.</summary>
    private BitVector32 _bits = new(0);

    /// <summary>Initializes static members of the <see cref="RibbonMenuButton"/> class.</summary>
    static RibbonMenuButton()
    {
        HasGalleryProperty = HasGalleryPropertyKey.DependencyProperty;
        IsDropDownPositionedAboveProperty = IsDropDownPositionedAbovePropertyKey.DependencyProperty;
        var ownerType = typeof(RibbonMenuButton);
        DefaultStyleKeyProperty.OverrideMetadata(ownerType, new FrameworkPropertyMetadata(ownerType));
        var template = new ItemsPanelTemplate { StandaloneFactory = static () => new RibbonMenuItemsPanel() };
        template.Seal();
        ItemsPanelProperty.OverrideMetadata(ownerType, new FrameworkPropertyMetadata(template));
        ToolTipProperty.OverrideMetadata(ownerType, new FrameworkPropertyMetadata(null, RibbonHelper.CoerceRibbonToolTip));
        ToolTipService.ShowOnDisabledProperty.OverrideMetadata(ownerType, new FrameworkPropertyMetadata(true));
        ContextMenuProperty.OverrideMetadata(ownerType, new FrameworkPropertyMetadata(RibbonHelper.OnContextMenuChanged, RibbonHelper.OnCoerceContextMenu));
        ContextMenuService.ShowOnDisabledProperty.OverrideMetadata(ownerType, new FrameworkPropertyMetadata(true));
        IsMainMenuProperty.OverrideMetadata(ownerType, new FrameworkPropertyMetadata(false));
        EventManager.RegisterClassHandler(ownerType, LostMouseCaptureEvent, new MouseEventHandler(OnLostMouseCaptureThunk));
        EventManager.RegisterClassHandler(ownerType, RibbonControlService.DismissPopupEvent, new RibbonDismissPopupEventHandler(OnDismissPopupThunk));
        EventManager.RegisterClassHandler(ownerType, GotKeyboardFocusEvent, new KeyboardFocusChangedEventHandler(OnGotKeyboardFocusThunk), true);
        EventManager.RegisterClassHandler(ownerType, Mouse.PreviewMouseDownOutsideCapturedElementEvent, new MouseButtonEventHandler(OnClickThroughThunk));
        EventManager.RegisterClassHandler(ownerType, Mouse.MouseDownEvent, new MouseButtonEventHandler(OnMouseDownThunk), true);

        // The property is pseudo-inherited: the toggle button of the template takes it over.
        IsInControlGroupProperty.OverrideMetadata(ownerType, new FrameworkPropertyMetadata(OnPseudoInheritedPropertyChanged), RibbonControlService.IsInControlGroupPropertyKey);

        // The ribbon is the focus scope, not the button.
        FocusManager.IsFocusScopeProperty.OverrideMetadata(ownerType, new FrameworkPropertyMetadata(false));
        EventManager.RegisterClassHandler(ownerType, RibbonIsSelectedChangedEvent, new RoutedPropertyChangedEventHandler<bool>(OnRibbonIsSelectedChanged));
        KeyboardNavigation.DirectionalNavigationProperty.OverrideMetadata(ownerType, new FrameworkPropertyMetadata(KeyboardNavigationMode.Local));
        EventManager.RegisterClassHandler(ownerType, FrameworkElement.ContextMenuOpeningEvent, new ContextMenuEventHandler(OnContextMenuOpeningThunk), true);
        EventManager.RegisterClassHandler(ownerType, FrameworkElement.ContextMenuClosingEvent, new ContextMenuEventHandler(OnContextMenuClosingThunk), true);
        EventManager.RegisterClassHandler(ownerType, KeyTipService.ActivatingKeyTipEvent, new ActivatingKeyTipEventHandler(OnActivatingKeyTipThunk));
        EventManager.RegisterClassHandler(ownerType, KeyTipService.KeyTipAccessedEvent, new KeyTipAccessedEventHandler(OnKeyTipAccessedThunk));
        DefaultControlStyle.RegisterStyle(ownerType, CreateDefaultStyle());
    }

    /// <summary>Occurs when the drop down opens.</summary>
    public event EventHandler DropDownOpened;

    /// <summary>Occurs when the drop down closes.</summary>
    public event EventHandler DropDownClosed;

    /// <summary>The flags of the button.</summary>
    private enum Bits
    {
        /// <summary>The menu base was told that the keyboard focus is within the button.</summary>
        PseudoIsKeyboardFocusWithin = 0x01,

        /// <summary>The focus returns to the toggle button when the drop down closes, because it opened with the keyboard.</summary>
        RetainFocusOnEscape = 0x02,

        /// <summary>The context menu of the button is open.</summary>
        InContextMenu = 0x04,

        /// <summary>The template of the button is applied.</summary>
        TemplateApplied = 0x08,

        /// <summary>The release of the space or enter key opens the drop down.</summary>
        HandleSpaceEnterUp = 0x10,
    }

    /// <summary>Gets or sets the image of the button, which is normally 32 by 32.</summary>
    public ImageSource LargeImageSource
    {
        get => RibbonControlService.GetLargeImageSource(this);
        set => RibbonControlService.SetLargeImageSource(this, value);
    }

    /// <summary>Gets or sets the image of the button, which is normally 16 by 16.</summary>
    public ImageSource SmallImageSource
    {
        get => RibbonControlService.GetSmallImageSource(this);
        set => RibbonControlService.SetSmallImageSource(this, value);
    }

    /// <summary>Gets or sets the label of the button.</summary>
    public string Label
    {
        get => RibbonControlService.GetLabel(this);
        set => RibbonControlService.SetLabel(this, value);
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

    /// <summary>Gets or sets the size definition of the button, which holds the size of the image and whether the label and the image show.</summary>
    public RibbonControlSizeDefinition ControlSizeDefinition
    {
        get => RibbonControlService.GetControlSizeDefinition(this);
        set => RibbonControlService.SetControlSizeDefinition(this, value);
    }

    /// <summary>Gets a value indicating whether the button is part of a control group.</summary>
    public bool IsInControlGroup
    {
        get => RibbonControlService.GetIsInControlGroup(this);
        internal set => RibbonControlService.SetIsInControlGroup(this, value);
    }

    /// <summary>Gets or sets the size definition that applies when the button is in the quick access tool bar.</summary>
    public RibbonControlSizeDefinition QuickAccessToolBarControlSizeDefinition
    {
        get => RibbonControlService.GetQuickAccessToolBarControlSizeDefinition(this);
        set => RibbonControlService.SetQuickAccessToolBarControlSizeDefinition(this, value);
    }

    /// <summary>Gets a value indicating whether the button is in the quick access tool bar.</summary>
    public bool IsInQuickAccessToolBar
    {
        get => RibbonControlService.GetIsInQuickAccessToolBar(this);
        internal set => RibbonControlService.SetIsInQuickAccessToolBar(this, value);
    }

    /// <summary>Gets the ribbon the button is in, which holds the brushes of the button.</summary>
    public Ribbon Ribbon => RibbonControlService.GetRibbon(this);

    /// <summary>Gets or sets the border brush used while the mouse is over the button.</summary>
    public Brush MouseOverBorderBrush
    {
        get => RibbonControlService.GetMouseOverBorderBrush(this);
        set => RibbonControlService.SetMouseOverBorderBrush(this, value);
    }

    /// <summary>Gets or sets the background used while the mouse is over the button.</summary>
    public Brush MouseOverBackground
    {
        get => RibbonControlService.GetMouseOverBackground(this);
        set => RibbonControlService.SetMouseOverBackground(this, value);
    }

    /// <summary>Gets or sets the border brush used while the button is pressed.</summary>
    public Brush PressedBorderBrush
    {
        get => RibbonControlService.GetPressedBorderBrush(this);
        set => RibbonControlService.SetPressedBorderBrush(this, value);
    }

    /// <summary>Gets or sets the background used while the button is pressed.</summary>
    public Brush PressedBackground
    {
        get => RibbonControlService.GetPressedBackground(this);
        set => RibbonControlService.SetPressedBackground(this, value);
    }

    /// <summary>Gets or sets the background used while the button is focused.</summary>
    public Brush FocusedBackground
    {
        get => RibbonControlService.GetFocusedBackground(this);
        set => RibbonControlService.SetFocusedBackground(this, value);
    }

    /// <summary>Gets or sets the border brush used while the button is focused.</summary>
    public Brush FocusedBorderBrush
    {
        get => RibbonControlService.GetFocusedBorderBrush(this);
        set => RibbonControlService.SetFocusedBorderBrush(this, value);
    }

    /// <summary>Gets or sets a value indicating whether the drop down is open.</summary>
    public bool IsDropDownOpen
    {
        get => (bool)GetValue(IsDropDownOpenProperty);
        set => SetValue(IsDropDownOpenProperty, value);
    }

    /// <summary>Gets or sets the height the drop down opens with; it applies when the items include a gallery.</summary>
    public double DropDownHeight
    {
        get => (double)GetValue(DropDownHeightProperty);
        set => SetValue(DropDownHeightProperty, value);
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

    /// <summary>Gets a value indicating whether the items include a gallery.</summary>
    public bool HasGallery
    {
        get => (bool)GetValue(HasGalleryProperty);
        private set => SetValue(HasGalleryPropertyKey, value);
    }

    /// <summary>Gets a value indicating whether the drop down was moved above the button, because it was near the bottom edge of the screen.</summary>
    public bool IsDropDownPositionedAbove
    {
        get => (bool)GetValue(IsDropDownPositionedAboveProperty);
        private set => SetValue(IsDropDownPositionedAbovePropertyKey, value);
    }

    /// <summary>Gets or sets the identifier that links the button with its counterpart in the quick access tool bar.</summary>
    public object QuickAccessToolBarId
    {
        get => RibbonControlService.GetQuickAccessToolBarId(this);
        set => RibbonControlService.SetQuickAccessToolBarId(this, value);
    }

    /// <summary>Gets or sets a value indicating whether the button can be added to the quick access tool bar directly.</summary>
    public bool CanAddToQuickAccessToolBarDirectly
    {
        get => RibbonControlService.GetCanAddToQuickAccessToolBarDirectly(this);
        set => RibbonControlService.SetCanAddToQuickAccessToolBarDirectly(this, value);
    }

    /// <summary>Gets or sets the key tip of the button.</summary>
    public string KeyTip
    {
        get => KeyTipService.GetKeyTip(this);
        set => KeyTipService.SetKeyTip(this, value);
    }

    /// <summary>Gets or sets a value indicating whether the focus returns to the toggle button when the drop down closes, because it opened with the keyboard.</summary>
    internal bool RetainFocusOnEscape
    {
        get => _bits[(int)Bits.RetainFocusOnEscape];
        set => _bits[(int)Bits.RetainFocusOnEscape] = value;
    }

    /// <summary>Gets or sets a value indicating whether the template of the button is applied.</summary>
    internal bool TemplateApplied
    {
        get => _bits[(int)Bits.TemplateApplied];
        set => _bits[(int)Bits.TemplateApplied] = value;
    }

    /// <summary>Gets or sets the panel that hosts the items, recorded by the panel itself.</summary>
    internal RibbonMenuItemsPanel InternalItemsHost { get; set; }

    /// <summary>Gets the popup of the template.</summary>
    internal Popup Popup => _popup;

    /// <summary>Gets the scroll viewer around the items.</summary>
    internal ScrollViewer SubMenuScrollViewer => _submenuScrollViewer;

    /// <summary>Gets the toggle button of the template, which derived classes use.</summary>
    internal RibbonToggleButton PartToggleButton => _partToggleButton;

    /// <summary>Gets or sets the item or gallery of the items that is the current selection.</summary>
    internal FrameworkElement RibbonCurrentSelection
    {
        get => _ribbonCurrentSelection;
        set
        {
            if (ReferenceEquals(_ribbonCurrentSelection, value))
            {
                return;
            }

            SetRibbonIsSelected(_ribbonCurrentSelection, false);
            _ribbonCurrentSelection = value;
            SetRibbonIsSelected(_ribbonCurrentSelection, true);
        }
    }

    /// <summary>Gets a value indicating whether the button scrolls its items itself, so that a scroll viewer around the button does not.</summary>
    protected internal override bool HandlesScrolling => true;

    /// <summary>Gets or sets a value indicating whether the menu base was told that the keyboard focus is within the button.</summary>
    private bool PseudoIsKeyboardFocusWithin
    {
        get => _bits[(int)Bits.PseudoIsKeyboardFocusWithin];
        set => _bits[(int)Bits.PseudoIsKeyboardFocusWithin] = value;
    }

    /// <summary>Gets or sets a value indicating whether the context menu of the button is open.</summary>
    private bool InContextMenu
    {
        get => _bits[(int)Bits.InContextMenu];
        set => _bits[(int)Bits.InContextMenu] = value;
    }

    /// <summary>Gets or sets a value indicating whether the release of the space or enter key opens the drop down.</summary>
    private bool HandleSpaceEnterUp
    {
        get => _bits[(int)Bits.HandleSpaceEnterUp];
        set => _bits[(int)Bits.HandleSpaceEnterUp] = value;
    }

    /// <summary>Gives the toggle button the properties of the button that it takes over.</summary>
    internal virtual void TransferPseudoInheritedProperties()
    {
        if (_partToggleButton is null || !RibbonControlService.GetIsInControlGroup(this))
        {
            return;
        }

        RibbonControlService.SetIsInControlGroup(_partToggleButton, true);
    }

    /// <summary>Responds to a change of the state of the drop down: moves the focus and the capture, raises the events and updates the automation.</summary>
    /// <param name="e">The event data.</param>
    internal virtual void OnIsDropDownOpenChanged(DependencyPropertyChangedEventArgs e)
    {
        // The closing event of the context menu is not raised when the drop down is closed by an action of the context menu, or when the context menu
        // of a parent was opened on the button, so the flag is reset here.
        InContextMenu = false;
        RibbonHelper.HandleIsDropDownChanged(this, () => IsDropDownOpen, this, this);
        if ((bool)e.NewValue)
        {
            OnDropDownOpening();
        }
        else
        {
            OnDropDownClosing();
        }

        (UIElementAutomationPeer.FromElement(this) as RibbonMenuButtonAutomationPeer)?.RaiseExpandCollapseAutomationEvent(!(bool)e.OldValue, !(bool)e.NewValue);
    }

    /// <summary>Responds to a mouse press anywhere in the button: the focus no longer returns to the toggle button when the drop down closes.</summary>
    /// <param name="e">The event data.</param>
    internal virtual void OnAnyMouseDown(MouseButtonEventArgs e) => RetainFocusOnEscape = false;

    /// <summary>Scrolls the item at an index into view.</summary>
    /// <param name="index">The index.</param>
    internal void BringIndexIntoView(int index) => InternalItemsHost?.BringIndexIntoViewInternal(index);

    /// <inheritdoc/>
    protected override AutomationPeer OnCreateAutomationPeer() => new RibbonMenuButtonAutomationPeer(this);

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

    /// <inheritdoc/>
    protected override void ClearContainerForItemOverride(DependencyObject element, object item)
    {
        base.ClearContainerForItemOverride(element, item);

        // The containers of a combo box are generated in advance, and are cleared when the drop down opens for the first time and its panel hosts them.
        // The count would become negative then.
        if (element is not RibbonGallery || _galleryCount <= 0)
        {
            return;
        }

        _galleryCount--;
        HasGallery = _galleryCount > 0;
    }

    /// <inheritdoc/>
    protected override bool ShouldApplyItemContainerStyle(DependencyObject container, object item) =>
        container is not (RibbonSeparator or RibbonGallery) && base.ShouldApplyItemContainerStyle(container, item);

    /// <summary>Sets whether an item or a gallery of the items is the selection.</summary>
    /// <param name="element">The item or the gallery.</param>
    /// <param name="value">Whether it is selected.</param>
    private static void SetRibbonIsSelected(FrameworkElement element, bool value)
    {
        if (element is RibbonMenuItem menuItem)
        {
            menuItem.RibbonIsSelected = value;
            return;
        }

        (element as RibbonGallery)?.RibbonIsSelected = value;
    }

    /// <summary>Takes over the properties of the button that the toggle button follows when they change.</summary>
    /// <param name="d">The button.</param>
    /// <param name="e">The event data.</param>
    private static void OnPseudoInheritedPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) => ((RibbonMenuButton)d).TransferPseudoInheritedProperties();

    /// <summary>Determines whether a value is valid as a height: NaN, or finite and not negative.</summary>
    /// <param name="value">The value.</param>
    /// <returns>True when the value is valid.</returns>
    private static bool IsHeightValid(object value)
    {
        var height = (double)value;
        return double.IsNaN(height) || (height >= 0.0 && !double.IsPositiveInfinity(height));
    }

    /// <summary>Updates what depends on the existence of a gallery.</summary>
    /// <param name="d">The button.</param>
    /// <param name="e">The event data.</param>
    private static void OnHasGalleryChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        d.CoerceValue(CanUserResizeHorizontallyProperty);
        d.CoerceValue(CanUserResizeVerticallyProperty);
        d.CoerceValue(DropDownHeightProperty);
        var menuButton = (RibbonMenuButton)d;
        if (menuButton.IsDropDownOpen)
        {
            // The first time the drop down opens it has no gallery, since its containers are not generated, and it ignores its height.
            RibbonHelper.SetDropDownHeight(menuButton._itemsPresenter, (bool)e.NewValue, menuButton.DropDownHeight);
        }

        // The scroll viewer must evaluate its scroll bars again after the pass that changed the property.
        RibbonHelper.InvalidateScrollBarVisibility(menuButton._submenuScrollViewer);
    }

    /// <summary>Coerces the height of the drop down to automatic when the items include no gallery.</summary>
    /// <param name="d">The button.</param>
    /// <param name="baseValue">The value to coerce.</param>
    /// <returns>The value.</returns>
    private static object CoerceDropDownHeightProperty(DependencyObject d, object baseValue)
    {
        var menuButton = (RibbonMenuButton)d;
        return menuButton.ItemContainerGenerator.Status == GeneratorStatus.ContainersGenerated && !menuButton.HasGallery ? double.NaN : baseValue;
    }

    /// <summary>Coerces the resizing of the drop down to off when the items include no gallery.</summary>
    /// <param name="d">The button.</param>
    /// <param name="baseValue">The value to coerce.</param>
    /// <returns>The value.</returns>
    private static object CoerceCanUserResizeProperty(DependencyObject d, object baseValue)
    {
        var menuButton = (RibbonMenuButton)d;
        return menuButton.ItemContainerGenerator.Status == GeneratorStatus.ContainersGenerated && !menuButton.HasGallery ? false : baseValue;
    }

    /// <summary>Raises the event for the opening of the drop down.</summary>
    /// <param name="e">The event data.</param>
    private void OnDropDownOpened(EventArgs e) => DropDownOpened?.Invoke(this, e);

    /// <summary>Raises the event for the closing of the drop down.</summary>
    /// <param name="e">The event data.</param>
    private void OnDropDownClosed(EventArgs e) => DropDownClosed?.Invoke(this, e);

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

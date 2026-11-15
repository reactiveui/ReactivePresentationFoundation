// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;
using System.Windows.Automation.Peers;
using System.Windows.Media;

namespace System.Windows.Controls.Ribbon;

#nullable disable annotations

/// <summary>Represents the ribbon menu button.</summary>
[SuppressMessage("Design", "SST2318", Justification = "Each method raises the routed event carried by its own event data.")]
public class RibbonMenuButton : Menu
{
    /// <summary>Identifies the can add to quick access tool bar directly dependency property.</summary>
    public static readonly DependencyProperty CanAddToQuickAccessToolBarDirectlyProperty =
        DependencyProperty.Register(nameof(CanAddToQuickAccessToolBarDirectly), typeof(bool), typeof(RibbonMenuButton));

    /// <summary>Identifies the can user resize horizontally dependency property.</summary>
    public static readonly DependencyProperty CanUserResizeHorizontallyProperty =
        DependencyProperty.Register(nameof(CanUserResizeHorizontally), typeof(bool), typeof(RibbonMenuButton));

    /// <summary>Identifies the can user resize vertically dependency property.</summary>
    public static readonly DependencyProperty CanUserResizeVerticallyProperty =
        DependencyProperty.Register(nameof(CanUserResizeVertically), typeof(bool), typeof(RibbonMenuButton));

    /// <summary>Identifies the control size definition dependency property.</summary>
    public static readonly DependencyProperty ControlSizeDefinitionProperty =
        DependencyProperty.Register(nameof(ControlSizeDefinition), typeof(RibbonControlSizeDefinition), typeof(RibbonMenuButton));

    /// <summary>Identifies the drop down height dependency property.</summary>
    public static readonly DependencyProperty DropDownHeightProperty = DependencyProperty.Register(nameof(DropDownHeight), typeof(double), typeof(RibbonMenuButton));

    /// <summary>Identifies the focused background dependency property.</summary>
    public static readonly DependencyProperty FocusedBackgroundProperty = DependencyProperty.Register(nameof(FocusedBackground), typeof(Brush), typeof(RibbonMenuButton));

    /// <summary>Identifies the focused border brush dependency property.</summary>
    public static readonly DependencyProperty FocusedBorderBrushProperty = DependencyProperty.Register(nameof(FocusedBorderBrush), typeof(Brush), typeof(RibbonMenuButton));

    /// <summary>Identifies the has gallery dependency property.</summary>
    public static readonly DependencyProperty HasGalleryProperty;

    /// <summary>Identifies the is drop down open dependency property.</summary>
    public static readonly DependencyProperty IsDropDownOpenProperty = DependencyProperty.Register(nameof(IsDropDownOpen), typeof(bool), typeof(RibbonMenuButton));

    /// <summary>Identifies the is drop down positioned above dependency property.</summary>
    public static readonly DependencyProperty IsDropDownPositionedAboveProperty;

    /// <summary>Identifies the is in control group dependency property.</summary>
    public static readonly DependencyProperty IsInControlGroupProperty;

    /// <summary>Identifies the is in quick access tool bar dependency property.</summary>
    public static readonly DependencyProperty IsInQuickAccessToolBarProperty;

    /// <summary>Identifies the key tip dependency property.</summary>
    public static readonly DependencyProperty KeyTipProperty = DependencyProperty.Register(nameof(KeyTip), typeof(string), typeof(RibbonMenuButton));

    /// <summary>Identifies the label dependency property.</summary>
    public static readonly DependencyProperty LabelProperty = DependencyProperty.Register(nameof(Label), typeof(string), typeof(RibbonMenuButton));

    /// <summary>Identifies the large image source dependency property.</summary>
    public static readonly DependencyProperty LargeImageSourceProperty = DependencyProperty.Register(nameof(LargeImageSource), typeof(ImageSource), typeof(RibbonMenuButton));

    /// <summary>Identifies the mouse over background dependency property.</summary>
    public static readonly DependencyProperty MouseOverBackgroundProperty = DependencyProperty.Register(nameof(MouseOverBackground), typeof(Brush), typeof(RibbonMenuButton));

    /// <summary>Identifies the mouse over border brush dependency property.</summary>
    public static readonly DependencyProperty MouseOverBorderBrushProperty = DependencyProperty.Register(nameof(MouseOverBorderBrush), typeof(Brush), typeof(RibbonMenuButton));

    /// <summary>Identifies the pressed background dependency property.</summary>
    public static readonly DependencyProperty PressedBackgroundProperty = DependencyProperty.Register(nameof(PressedBackground), typeof(Brush), typeof(RibbonMenuButton));

    /// <summary>Identifies the pressed border brush dependency property.</summary>
    public static readonly DependencyProperty PressedBorderBrushProperty = DependencyProperty.Register(nameof(PressedBorderBrush), typeof(Brush), typeof(RibbonMenuButton));

    /// <summary>Identifies the quick access tool bar control size definition dependency property.</summary>
    public static readonly DependencyProperty QuickAccessToolBarControlSizeDefinitionProperty =
        DependencyProperty.Register(nameof(QuickAccessToolBarControlSizeDefinition), typeof(RibbonControlSizeDefinition), typeof(RibbonMenuButton));

    /// <summary>Identifies the quick access tool bar id dependency property.</summary>
    public static readonly DependencyProperty QuickAccessToolBarIdProperty = DependencyProperty.Register(nameof(QuickAccessToolBarId), typeof(object), typeof(RibbonMenuButton));

    /// <summary>Identifies the ribbon dependency property.</summary>
    public static readonly DependencyProperty RibbonProperty;

    /// <summary>Identifies the small image source dependency property.</summary>
    public static readonly DependencyProperty SmallImageSourceProperty = DependencyProperty.Register(nameof(SmallImageSource), typeof(ImageSource), typeof(RibbonMenuButton));

    /// <summary>Identifies the tool tip description dependency property.</summary>
    public static readonly DependencyProperty ToolTipDescriptionProperty = DependencyProperty.Register(nameof(ToolTipDescription), typeof(string), typeof(RibbonMenuButton));

    /// <summary>Identifies the tool tip footer description dependency property.</summary>
    public static readonly DependencyProperty ToolTipFooterDescriptionProperty =
        DependencyProperty.Register(nameof(ToolTipFooterDescription), typeof(string), typeof(RibbonMenuButton));

    /// <summary>Identifies the tool tip footer image source dependency property.</summary>
    public static readonly DependencyProperty ToolTipFooterImageSourceProperty =
        DependencyProperty.Register(nameof(ToolTipFooterImageSource), typeof(ImageSource), typeof(RibbonMenuButton));

    /// <summary>Identifies the tool tip footer title dependency property.</summary>
    public static readonly DependencyProperty ToolTipFooterTitleProperty = DependencyProperty.Register(nameof(ToolTipFooterTitle), typeof(string), typeof(RibbonMenuButton));

    /// <summary>Identifies the tool tip image source dependency property.</summary>
    public static readonly DependencyProperty ToolTipImageSourceProperty = DependencyProperty.Register(nameof(ToolTipImageSource), typeof(ImageSource), typeof(RibbonMenuButton));

    /// <summary>Identifies the tool tip title dependency property.</summary>
    public static readonly DependencyProperty ToolTipTitleProperty = DependencyProperty.Register(nameof(ToolTipTitle), typeof(string), typeof(RibbonMenuButton));

    /// <summary>
    /// Identifies the event that is raised when the ribbon selection of a ribbon menu or one of its items changes. The handler of the event is
    /// part of the port of the menu, which is not ported yet.
    /// </summary>
    internal static readonly RoutedEvent RibbonIsSelectedChangedEvent =
        EventManager.RegisterRoutedEvent("RibbonIsSelectedChanged", RoutingStrategy.Bubble, typeof(RoutedPropertyChangedEventHandler<bool>), typeof(RibbonMenuButton));

    /// <summary>The key that writes the has gallery dependency property, shared by the ribbon menus.</summary>
    internal static readonly DependencyPropertyKey HasGalleryPropertyKey =
        DependencyProperty.RegisterReadOnly(nameof(HasGallery), typeof(bool), typeof(RibbonMenuButton), new FrameworkPropertyMetadata(false));

    /// <summary>Stores the key that writes the is drop down positioned above dependency property.</summary>
    private static readonly DependencyPropertyKey IsDropDownPositionedAbovePropertyKey =
        DependencyProperty.RegisterReadOnly(nameof(IsDropDownPositionedAbove), typeof(bool), typeof(RibbonMenuButton), new(default(bool)));

    /// <summary>Stores the key that writes the is in control group dependency property.</summary>
    private static readonly DependencyPropertyKey IsInControlGroupPropertyKey =
        DependencyProperty.RegisterReadOnly(nameof(IsInControlGroup), typeof(bool), typeof(RibbonMenuButton), new(default(bool)));

    /// <summary>Stores the key that writes the is in quick access tool bar dependency property.</summary>
    private static readonly DependencyPropertyKey IsInQuickAccessToolBarPropertyKey =
        DependencyProperty.RegisterReadOnly(nameof(IsInQuickAccessToolBar), typeof(bool), typeof(RibbonMenuButton), new(default(bool)));

    /// <summary>Stores the key that writes the ribbon dependency property.</summary>
    private static readonly DependencyPropertyKey RibbonPropertyKey =
        DependencyProperty.RegisterReadOnly(nameof(Ribbon), typeof(Ribbon), typeof(RibbonMenuButton), new(default(Ribbon)));

    /// <summary>Stores the subscribers of the drop down closed event.</summary>
    private EventHandler _dropDownClosed;

    /// <summary>Stores the subscribers of the drop down opened event.</summary>
    private EventHandler _dropDownOpened;

    /// <summary>Initializes static members of the <see cref="RibbonMenuButton"/> class.</summary>
    static RibbonMenuButton()
    {
        HasGalleryProperty = HasGalleryPropertyKey.DependencyProperty;
        IsDropDownPositionedAboveProperty = IsDropDownPositionedAbovePropertyKey.DependencyProperty;
        IsInControlGroupProperty = IsInControlGroupPropertyKey.DependencyProperty;
        IsInQuickAccessToolBarProperty = IsInQuickAccessToolBarPropertyKey.DependencyProperty;
        RibbonProperty = RibbonPropertyKey.DependencyProperty;
    }

    /// <summary>Occurs when the drop down closed event is raised.</summary>
    public event EventHandler DropDownClosed
    {
        add => _dropDownClosed += value;
        remove => _dropDownClosed -= value;
    }

    /// <summary>Occurs when the drop down opened event is raised.</summary>
    public event EventHandler DropDownOpened
    {
        add => _dropDownOpened += value;
        remove => _dropDownOpened -= value;
    }

    /// <summary>Gets or sets a value indicating whether can add to quick access tool bar directly applies.</summary>
    public bool CanAddToQuickAccessToolBarDirectly
    {
        get => (bool)GetValue(CanAddToQuickAccessToolBarDirectlyProperty);
        set => SetValue(CanAddToQuickAccessToolBarDirectlyProperty, value);
    }

    /// <summary>Gets or sets a value indicating whether can user resize horizontally applies.</summary>
    public bool CanUserResizeHorizontally
    {
        get => (bool)GetValue(CanUserResizeHorizontallyProperty);
        set => SetValue(CanUserResizeHorizontallyProperty, value);
    }

    /// <summary>Gets or sets a value indicating whether can user resize vertically applies.</summary>
    public bool CanUserResizeVertically
    {
        get => (bool)GetValue(CanUserResizeVerticallyProperty);
        set => SetValue(CanUserResizeVerticallyProperty, value);
    }

    /// <summary>Gets or sets the control size definition.</summary>
    public RibbonControlSizeDefinition ControlSizeDefinition
    {
        get => (RibbonControlSizeDefinition)GetValue(ControlSizeDefinitionProperty);
        set => SetValue(ControlSizeDefinitionProperty, value);
    }

    /// <summary>Gets or sets the drop down height.</summary>
    public double DropDownHeight
    {
        get => (double)GetValue(DropDownHeightProperty);
        set => SetValue(DropDownHeightProperty, value);
    }

    /// <summary>Gets or sets the focused background.</summary>
    public Brush FocusedBackground
    {
        get => (Brush)GetValue(FocusedBackgroundProperty);
        set => SetValue(FocusedBackgroundProperty, value);
    }

    /// <summary>Gets or sets the focused border brush.</summary>
    public Brush FocusedBorderBrush
    {
        get => (Brush)GetValue(FocusedBorderBrushProperty);
        set => SetValue(FocusedBorderBrushProperty, value);
    }

    /// <summary>Gets a value indicating whether has gallery applies.</summary>
    public bool HasGallery
    {
        get => (bool)GetValue(HasGalleryProperty);
    }

    /// <summary>Gets or sets a value indicating whether is drop down open applies.</summary>
    public bool IsDropDownOpen
    {
        get => (bool)GetValue(IsDropDownOpenProperty);
        set => SetValue(IsDropDownOpenProperty, value);
    }

    /// <summary>Gets a value indicating whether is drop down positioned above applies.</summary>
    public bool IsDropDownPositionedAbove
    {
        get => (bool)GetValue(IsDropDownPositionedAboveProperty);
    }

    /// <summary>Gets a value indicating whether is in control group applies.</summary>
    public bool IsInControlGroup
    {
        get => (bool)GetValue(IsInControlGroupProperty);
    }

    /// <summary>Gets a value indicating whether is in quick access tool bar applies.</summary>
    public bool IsInQuickAccessToolBar
    {
        get => (bool)GetValue(IsInQuickAccessToolBarProperty);
    }

    /// <summary>Gets or sets the key tip.</summary>
    public string KeyTip
    {
        get => (string)GetValue(KeyTipProperty);
        set => SetValue(KeyTipProperty, value);
    }

    /// <summary>Gets or sets the label.</summary>
    public string Label
    {
        get => (string)GetValue(LabelProperty);
        set => SetValue(LabelProperty, value);
    }

    /// <summary>Gets or sets the large image source.</summary>
    public ImageSource LargeImageSource
    {
        get => (ImageSource)GetValue(LargeImageSourceProperty);
        set => SetValue(LargeImageSourceProperty, value);
    }

    /// <summary>Gets or sets the mouse over background.</summary>
    public Brush MouseOverBackground
    {
        get => (Brush)GetValue(MouseOverBackgroundProperty);
        set => SetValue(MouseOverBackgroundProperty, value);
    }

    /// <summary>Gets or sets the mouse over border brush.</summary>
    public Brush MouseOverBorderBrush
    {
        get => (Brush)GetValue(MouseOverBorderBrushProperty);
        set => SetValue(MouseOverBorderBrushProperty, value);
    }

    /// <summary>Gets or sets the pressed background.</summary>
    public Brush PressedBackground
    {
        get => (Brush)GetValue(PressedBackgroundProperty);
        set => SetValue(PressedBackgroundProperty, value);
    }

    /// <summary>Gets or sets the pressed border brush.</summary>
    public Brush PressedBorderBrush
    {
        get => (Brush)GetValue(PressedBorderBrushProperty);
        set => SetValue(PressedBorderBrushProperty, value);
    }

    /// <summary>Gets or sets the quick access tool bar control size definition.</summary>
    public RibbonControlSizeDefinition QuickAccessToolBarControlSizeDefinition
    {
        get => (RibbonControlSizeDefinition)GetValue(QuickAccessToolBarControlSizeDefinitionProperty);
        set => SetValue(QuickAccessToolBarControlSizeDefinitionProperty, value);
    }

    /// <summary>Gets or sets the quick access tool bar id.</summary>
    public object QuickAccessToolBarId
    {
        get => GetValue(QuickAccessToolBarIdProperty);
        set => SetValue(QuickAccessToolBarIdProperty, value);
    }

    /// <summary>Gets the ribbon.</summary>
    public Ribbon Ribbon
    {
        get => (Ribbon)GetValue(RibbonProperty);
    }

    /// <summary>Gets or sets the small image source.</summary>
    public ImageSource SmallImageSource
    {
        get => (ImageSource)GetValue(SmallImageSourceProperty);
        set => SetValue(SmallImageSourceProperty, value);
    }

    /// <summary>Gets or sets the tool tip description.</summary>
    public string ToolTipDescription
    {
        get => (string)GetValue(ToolTipDescriptionProperty);
        set => SetValue(ToolTipDescriptionProperty, value);
    }

    /// <summary>Gets or sets the tool tip footer description.</summary>
    public string ToolTipFooterDescription
    {
        get => (string)GetValue(ToolTipFooterDescriptionProperty);
        set => SetValue(ToolTipFooterDescriptionProperty, value);
    }

    /// <summary>Gets or sets the tool tip footer image source.</summary>
    public ImageSource ToolTipFooterImageSource
    {
        get => (ImageSource)GetValue(ToolTipFooterImageSourceProperty);
        set => SetValue(ToolTipFooterImageSourceProperty, value);
    }

    /// <summary>Gets or sets the tool tip footer title.</summary>
    public string ToolTipFooterTitle
    {
        get => (string)GetValue(ToolTipFooterTitleProperty);
        set => SetValue(ToolTipFooterTitleProperty, value);
    }

    /// <summary>Gets or sets the tool tip image source.</summary>
    public ImageSource ToolTipImageSource
    {
        get => (ImageSource)GetValue(ToolTipImageSourceProperty);
        set => SetValue(ToolTipImageSourceProperty, value);
    }

    /// <summary>Gets or sets the tool tip title.</summary>
    public string ToolTipTitle
    {
        get => (string)GetValue(ToolTipTitleProperty);
        set => SetValue(ToolTipTitleProperty, value);
    }

    /// <summary>Gets or sets the panel that hosts the items, recorded by the panel itself.</summary>
    internal Primitives.RibbonMenuItemsPanel InternalItemsHost { get; set; }

    /// <summary>Responds to the activating key tip notification.</summary>
    /// <param name="e">The e.</param>
    protected virtual void OnActivatingKeyTip(ActivatingKeyTipEventArgs e) => throw new NotSupportedException("RibbonMenuButton.OnActivatingKeyTip is not implemented by RPF yet.");

    /// <summary>Responds to the create automation peer notification.</summary>
    /// <returns>The automation peer.</returns>
    protected override AutomationPeer OnCreateAutomationPeer() => new RibbonMenuButtonAutomationPeer(this);

    /// <summary>Responds to the dismiss popup notification.</summary>
    /// <param name="e">The e.</param>
    protected virtual void OnDismissPopup(RibbonDismissPopupEventArgs e) => throw new NotSupportedException("RibbonMenuButton.OnDismissPopup is not implemented by RPF yet.");

    /// <summary>Responds to the key tip accessed notification.</summary>
    /// <param name="e">The e.</param>
    protected virtual void OnKeyTipAccessed(KeyTipAccessedEventArgs e) => throw new NotSupportedException("RibbonMenuButton.OnKeyTipAccessed is not implemented by RPF yet.");
}

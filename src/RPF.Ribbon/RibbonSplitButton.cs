// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Windows.Controls.Ribbon/Microsoft/Windows/Controls/Ribbon/RibbonSplitButton.cs.
using System.Diagnostics.CodeAnalysis;
using System.Windows.Automation.Peers;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using Microsoft.Windows.Controls;

namespace System.Windows.Controls.Ribbon;

#nullable disable annotations

/// <summary>A button of the ribbon with two parts: a header button that clicks, and a toggle button that opens the drop down.</summary>
[TemplatePart(Name = HeaderButtonTemplatePartName, Type = typeof(ButtonBase))]
[TemplatePart(Name = ToggleButtonTemplatePartName, Type = typeof(RibbonToggleButton))]
public partial class RibbonSplitButton : RibbonMenuButton, ICommandSource
{
    /// <summary>Identifies the <see cref="CheckedBackground"/> dependency property.</summary>
    public static readonly DependencyProperty CheckedBackgroundProperty = RibbonControlService.CheckedBackgroundProperty.AddOwner(typeof(RibbonSplitButton));

    /// <summary>Identifies the <see cref="CheckedBorderBrush"/> dependency property.</summary>
    public static readonly DependencyProperty CheckedBorderBrushProperty = RibbonControlService.CheckedBorderBrushProperty.AddOwner(typeof(RibbonSplitButton));

    /// <summary>Identifies the <see cref="DropDownToolTipTitle"/> dependency property.</summary>
    public static readonly DependencyProperty DropDownToolTipTitleProperty =
        DependencyProperty.Register(nameof(DropDownToolTipTitle), typeof(string), typeof(RibbonSplitButton), new FrameworkPropertyMetadata(OnDropDownToolTipPropertyChanged));

    /// <summary>Identifies the <see cref="DropDownToolTipDescription"/> dependency property.</summary>
    public static readonly DependencyProperty DropDownToolTipDescriptionProperty =
        DependencyProperty.Register(nameof(DropDownToolTipDescription), typeof(string), typeof(RibbonSplitButton), new FrameworkPropertyMetadata(OnDropDownToolTipPropertyChanged));

    /// <summary>Identifies the <see cref="DropDownToolTipImageSource"/> dependency property.</summary>
    public static readonly DependencyProperty DropDownToolTipImageSourceProperty =
        DependencyProperty.Register(nameof(DropDownToolTipImageSource), typeof(ImageSource), typeof(RibbonSplitButton), new FrameworkPropertyMetadata(OnDropDownToolTipPropertyChanged));

    /// <summary>Identifies the <see cref="DropDownToolTipFooterTitle"/> dependency property.</summary>
    public static readonly DependencyProperty DropDownToolTipFooterTitleProperty =
        DependencyProperty.Register(nameof(DropDownToolTipFooterTitle), typeof(string), typeof(RibbonSplitButton), new FrameworkPropertyMetadata(OnDropDownToolTipPropertyChanged));

    /// <summary>Identifies the <see cref="DropDownToolTipFooterDescription"/> dependency property.</summary>
    public static readonly DependencyProperty DropDownToolTipFooterDescriptionProperty =
        DependencyProperty.Register(nameof(DropDownToolTipFooterDescription), typeof(string), typeof(RibbonSplitButton), new FrameworkPropertyMetadata(OnDropDownToolTipPropertyChanged));

    /// <summary>Identifies the <see cref="DropDownToolTipFooterImageSource"/> dependency property.</summary>
    public static readonly DependencyProperty DropDownToolTipFooterImageSourceProperty =
        DependencyProperty.Register(nameof(DropDownToolTipFooterImageSource), typeof(ImageSource), typeof(RibbonSplitButton), new FrameworkPropertyMetadata(OnDropDownToolTipPropertyChanged));

    /// <summary>Identifies the <see cref="Click"/> routed event.</summary>
    /// <remarks>WPF shares the identifier of the click event of the menu item, which RPF cannot give another owner: it does not register that event. The event has an identifier of its own.</remarks>
    public static readonly RoutedEvent ClickEvent = EventManager.RegisterRoutedEvent(nameof(Click), RoutingStrategy.Bubble, typeof(RoutedEventHandler), typeof(RibbonSplitButton));

    /// <summary>Identifies the <see cref="LabelPosition"/> dependency property.</summary>
    public static readonly DependencyProperty LabelPositionProperty =
        DependencyProperty.Register(nameof(LabelPosition), typeof(RibbonSplitButtonLabelPosition), typeof(RibbonSplitButton), new FrameworkPropertyMetadata(RibbonSplitButtonLabelPosition.Header));

    /// <summary>Identifies the <see cref="IsCheckable"/> dependency property.</summary>
    public static readonly DependencyProperty IsCheckableProperty =
        DependencyProperty.Register(nameof(IsCheckable), typeof(bool), typeof(RibbonSplitButton), new FrameworkPropertyMetadata(false));

    /// <summary>Identifies the <see cref="IsChecked"/> dependency property.</summary>
    public static readonly DependencyProperty IsCheckedProperty = DependencyProperty.Register(
        nameof(IsChecked),
        typeof(bool),
        typeof(RibbonSplitButton),
        new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnIsCheckedChanged));

    /// <summary>Identifies the <see cref="Command"/> dependency property.</summary>
    public static readonly DependencyProperty CommandProperty =
        DependencyProperty.Register(nameof(Command), typeof(ICommand), typeof(RibbonSplitButton), new FrameworkPropertyMetadata(null, RibbonHelper.OnCommandChanged));

    /// <summary>Identifies the <see cref="CommandParameter"/> dependency property.</summary>
    public static readonly DependencyProperty CommandParameterProperty =
        DependencyProperty.Register(nameof(CommandParameter), typeof(object), typeof(RibbonSplitButton), new FrameworkPropertyMetadata(null));

    /// <summary>Identifies the <see cref="CommandTarget"/> dependency property.</summary>
    public static readonly DependencyProperty CommandTargetProperty =
        DependencyProperty.Register(nameof(CommandTarget), typeof(IInputElement), typeof(RibbonSplitButton), new FrameworkPropertyMetadata(null));

    /// <summary>Identifies the <see cref="HeaderQuickAccessToolBarId"/> dependency property.</summary>
    public static readonly DependencyProperty HeaderQuickAccessToolBarIdProperty =
        DependencyProperty.Register(nameof(HeaderQuickAccessToolBarId), typeof(object), typeof(RibbonSplitButton), new FrameworkPropertyMetadata(null));

    /// <summary>Identifies the <see cref="HeaderKeyTip"/> dependency property.</summary>
    public static readonly DependencyProperty HeaderKeyTipProperty =
        DependencyProperty.Register(nameof(HeaderKeyTip), typeof(string), typeof(RibbonSplitButton), new FrameworkPropertyMetadata(null));

    /// <summary>The name of the template part that is the button of the header.</summary>
    private const string HeaderButtonTemplatePartName = "PART_HeaderButton";

    /// <summary>The name of the template part that is the popup of the drop down.</summary>
    private const string PopupTemplatePartName = "PART_Popup";

    /// <summary>The name of the template part that is the scroll viewer around the items.</summary>
    private const string SubMenuScrollViewerTemplatePartName = "PART_SubMenuScrollViewer";

    /// <summary>The name of the template part that is the thumb that resizes the drop down.</summary>
    private const string ResizeThumbTemplatePartName = "PART_ResizeThumb";

    /// <summary>The name of the template part that is the presenter of the items.</summary>
    private const string ItemsPresenterTemplatePartName = "ItemsPresenter";

    /// <summary>The button of the header whose click clicks the split button.</summary>
    private ButtonBase _headerButton;

    /// <summary>Initializes static members of the <see cref="RibbonSplitButton"/> class.</summary>
    static RibbonSplitButton()
    {
        var ownerType = typeof(RibbonSplitButton);
        DefaultStyleKeyProperty.OverrideMetadata(ownerType, new FrameworkPropertyMetadata(ownerType));
        BorderThicknessProperty.OverrideMetadata(ownerType, new FrameworkPropertyMetadata(default(Thickness), OnBorderThicknessChanged));
        ControlSizeDefinitionProperty.OverrideMetadata(ownerType, new FrameworkPropertyMetadata(null, OnBorderThicknessChanged));
        IsInControlGroupProperty.OverrideMetadata(ownerType, new FrameworkPropertyMetadata(false, OnBorderThicknessChanged), RibbonControlService.IsInControlGroupPropertyKey);
        DefaultControlStyle.RegisterStyle(ownerType, CreateDefaultStyle());
    }

    /// <summary>Occurs when the header button is clicked.</summary>
    [SuppressMessage("Design", "SST2304", Justification = "WPF declares the event with the RoutedEventHandler delegate.")]
    public event RoutedEventHandler Click
    {
        add => AddHandler(ClickEvent, value);
        remove => RemoveHandler(ClickEvent, value);
    }

    /// <summary>Gets or sets the background used while the button is checked.</summary>
    public Brush CheckedBackground
    {
        get => RibbonControlService.GetCheckedBackground(this);
        set => RibbonControlService.SetCheckedBackground(this, value);
    }

    /// <summary>Gets or sets the border brush used while the button is checked.</summary>
    public Brush CheckedBorderBrush
    {
        get => RibbonControlService.GetCheckedBorderBrush(this);
        set => RibbonControlService.SetCheckedBorderBrush(this, value);
    }

    /// <summary>Gets or sets the title of the tooltip of the drop down part.</summary>
    public string DropDownToolTipTitle
    {
        get => (string)GetValue(DropDownToolTipTitleProperty);
        set => SetValue(DropDownToolTipTitleProperty, value);
    }

    /// <summary>Gets or sets the description of the tooltip of the drop down part.</summary>
    public string DropDownToolTipDescription
    {
        get => (string)GetValue(DropDownToolTipDescriptionProperty);
        set => SetValue(DropDownToolTipDescriptionProperty, value);
    }

    /// <summary>Gets or sets the image of the tooltip of the drop down part.</summary>
    public ImageSource DropDownToolTipImageSource
    {
        get => (ImageSource)GetValue(DropDownToolTipImageSourceProperty);
        set => SetValue(DropDownToolTipImageSourceProperty, value);
    }

    /// <summary>Gets or sets the title of the footer of the tooltip of the drop down part.</summary>
    public string DropDownToolTipFooterTitle
    {
        get => (string)GetValue(DropDownToolTipFooterTitleProperty);
        set => SetValue(DropDownToolTipFooterTitleProperty, value);
    }

    /// <summary>Gets or sets the description of the footer of the tooltip of the drop down part.</summary>
    public string DropDownToolTipFooterDescription
    {
        get => (string)GetValue(DropDownToolTipFooterDescriptionProperty);
        set => SetValue(DropDownToolTipFooterDescriptionProperty, value);
    }

    /// <summary>Gets or sets the image of the footer of the tooltip of the drop down part.</summary>
    public ImageSource DropDownToolTipFooterImageSource
    {
        get => (ImageSource)GetValue(DropDownToolTipFooterImageSourceProperty);
        set => SetValue(DropDownToolTipFooterImageSourceProperty, value);
    }

    /// <summary>Gets or sets whether the label is at the header part or at the drop down part when the button is small.</summary>
    public RibbonSplitButtonLabelPosition LabelPosition
    {
        get => (RibbonSplitButtonLabelPosition)GetValue(LabelPositionProperty);
        set => SetValue(LabelPositionProperty, value);
    }

    /// <summary>Gets or sets a value indicating whether the header part is a toggle button that checks the button.</summary>
    public bool IsCheckable
    {
        get => (bool)GetValue(IsCheckableProperty);
        set => SetValue(IsCheckableProperty, value);
    }

    /// <summary>Gets or sets a value indicating whether the button is checked; it applies when the button is checkable.</summary>
    public bool IsChecked
    {
        get => (bool)GetValue(IsCheckedProperty);
        set => SetValue(IsCheckedProperty, value);
    }

    /// <summary>Gets or sets the command the header button runs.</summary>
    public ICommand Command
    {
        get => (ICommand)GetValue(CommandProperty);
        set => SetValue(CommandProperty, value);
    }

    /// <summary>Gets or sets the parameter of the command.</summary>
    public object CommandParameter
    {
        get => GetValue(CommandParameterProperty);
        set => SetValue(CommandParameterProperty, value);
    }

    /// <summary>Gets or sets the element the command runs on.</summary>
    public IInputElement CommandTarget
    {
        get => (IInputElement)GetValue(CommandTargetProperty);
        set => SetValue(CommandTargetProperty, value);
    }

    /// <summary>Gets or sets the identifier that links the header with its counterpart in the quick access tool bar, which lets the header be added by itself.</summary>
    public object HeaderQuickAccessToolBarId
    {
        get => GetValue(HeaderQuickAccessToolBarIdProperty);
        set => SetValue(HeaderQuickAccessToolBarIdProperty, value);
    }

    /// <summary>Gets or sets the key tip of the header part.</summary>
    public string HeaderKeyTip
    {
        get => (string)GetValue(HeaderKeyTipProperty);
        set => SetValue(HeaderKeyTipProperty, value);
    }

    /// <summary>Gets the button of the header.</summary>
    internal ButtonBase HeaderButton => _headerButton;

    /// <summary>Finds the parts of the template and gives them what depends on the button.</summary>
    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        _headerButton?.Click -= OnHeaderClicked;
        _headerButton = GetTemplateChild(HeaderButtonTemplatePartName) as ButtonBase;
        _headerButton?.Click += OnHeaderClicked;
        SetBorderThickness();

        // Coercing gives the button its default context menu when none was set.
        PropertyHelper.TransferProperty(this, ContextMenuProperty);
        PropertyHelper.TransferProperty(this, RibbonControlService.CanAddToQuickAccessToolBarDirectlyProperty);
    }

    /// <summary>Does nothing: the header button is not given the properties of the button that the toggle button takes over.</summary>
    internal override void TransferPseudoInheritedProperties()
    {
    }

    /// <summary>Gives the button its automation peer.</summary>
    /// <returns>The automation peer.</returns>
    protected override AutomationPeer OnCreateAutomationPeer() => new RibbonSplitButtonAutomationPeer(this);

    /// <summary>Places the key tip of the button at its drop down part, and the key tip of the header at its header part.</summary>
    /// <param name="e">The event data.</param>
    protected override void OnActivatingKeyTip(ActivatingKeyTipEventArgs e)
    {
        if (ReferenceEquals(e.OriginalSource, this))
        {
            RibbonHelper.SetKeyTipPlacementForSplitButtonDropDown(this, e, PartToggleButton);
            return;
        }

        if (!ReferenceEquals(e.OriginalSource, _headerButton))
        {
            return;
        }

        RibbonHelper.SetKeyTipPlacementForSplitButtonHeader(this, e, GetHeaderImage());
    }

    /// <summary>Coerces the tooltip of the toggle button when a property of its tooltip changes.</summary>
    /// <param name="d">The button.</param>
    /// <param name="e">The event data.</param>
    private static void OnDropDownToolTipPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ((RibbonSplitButton)d).PartToggleButton?.CoerceValue(ToolTipProperty);

    /// <summary>Raises the automation event for a change of the checked state.</summary>
    /// <param name="d">The button.</param>
    /// <param name="e">The event data.</param>
    private static void OnIsCheckedChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var splitButton = (RibbonSplitButton)d;
        if (!splitButton.IsCheckable)
        {
            return;
        }

        (UIElementAutomationPeer.FromElement(splitButton) as RibbonSplitButtonAutomationPeer)?.RaiseToggleStatePropertyChangedEvent((bool)e.OldValue, (bool)e.NewValue);
    }

    /// <summary>Gives the two parts the border thickness of the button when it changes.</summary>
    /// <param name="d">The button.</param>
    /// <param name="e">The event data.</param>
    private static void OnBorderThicknessChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) => ((RibbonSplitButton)d).SetBorderThickness();

    /// <summary>Raises the click event and the automation event for a click of the header button.</summary>
    /// <param name="sender">The header button.</param>
    /// <param name="e">The event data.</param>
    private void OnHeaderClicked(object sender, RoutedEventArgs e)
    {
        RaiseEvent(new(ClickEvent, this));
        if (IsCheckable || !AutomationPeer.ListenerExists(AutomationEvents.InvokePatternOnInvoked))
        {
            return;
        }

        (UIElementAutomationPeer.FromElement(this) as RibbonSplitButtonAutomationPeer)?.RaiseInvokeAutomationEvent();
    }

    /// <summary>Gives the toggle button the border of the button without the edge it shares with the header button.</summary>
    private void SetBorderThickness()
    {
        if (PartToggleButton is not { } toggleButton || _headerButton is null || ControlSizeDefinition is not { } size)
        {
            return;
        }

        var isLarge = size.ImageSize == RibbonImageSize.Large;
        if (!IsInControlGroup)
        {
            // A large button has the header button above the toggle button, any other has it to the left.
            toggleButton.BorderThickness = isLarge
                ? new(BorderThickness.Left, 0, BorderThickness.Right, BorderThickness.Bottom)
                : new(0, BorderThickness.Top, BorderThickness.Right, BorderThickness.Bottom);
            return;
        }

        toggleButton.BorderThickness = default;
        _headerButton.BorderThickness = isLarge ? new(0, 0, 0, 1) : new(0, 0, 1, 0);
    }

    /// <summary>Finds the image of the header button.</summary>
    /// <returns>The image, or null when the header button has none.</returns>
    private Image GetHeaderImage() =>
        _headerButton switch
        {
            RibbonButton button => button.Image,
            RibbonToggleButton toggleButton => toggleButton.Image,
            _ => null,
        };
}

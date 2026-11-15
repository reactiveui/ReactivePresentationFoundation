// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Windows.Controls.Ribbon/Microsoft/Windows/Controls/Ribbon/RibbonToggleButton.cs.
using System.Windows.Automation.Peers;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using Microsoft.Windows.Controls;

namespace System.Windows.Controls.Ribbon;

#nullable disable annotations

/// <summary>A toggle button of the ribbon: an image and a label whose arrangement follows the size the ribbon gives the control, with a checked state.</summary>
[TemplatePart(Name = ImageTemplatePart, Type = typeof(Image))]
public partial class RibbonToggleButton : ToggleButton
{
    /// <summary>Identifies the <see cref="LargeImageSource"/> dependency property.</summary>
    public static readonly DependencyProperty LargeImageSourceProperty = RibbonControlService.LargeImageSourceProperty.AddOwner(typeof(RibbonToggleButton));

    /// <summary>Identifies the <see cref="SmallImageSource"/> dependency property.</summary>
    public static readonly DependencyProperty SmallImageSourceProperty = RibbonControlService.SmallImageSourceProperty.AddOwner(typeof(RibbonToggleButton));

    /// <summary>Identifies the <see cref="Label"/> dependency property.</summary>
    public static readonly DependencyProperty LabelProperty = RibbonControlService.LabelProperty.AddOwner(typeof(RibbonToggleButton));

    /// <summary>Identifies the <see cref="ToolTipTitle"/> dependency property.</summary>
    public static readonly DependencyProperty ToolTipTitleProperty =
        RibbonControlService.ToolTipTitleProperty.AddOwner(typeof(RibbonToggleButton), new FrameworkPropertyMetadata(RibbonHelper.OnRibbonToolTipPropertyChanged));

    /// <summary>Identifies the <see cref="ToolTipDescription"/> dependency property.</summary>
    public static readonly DependencyProperty ToolTipDescriptionProperty =
        RibbonControlService.ToolTipDescriptionProperty.AddOwner(typeof(RibbonToggleButton), new FrameworkPropertyMetadata(RibbonHelper.OnRibbonToolTipPropertyChanged));

    /// <summary>Identifies the <see cref="ToolTipImageSource"/> dependency property.</summary>
    public static readonly DependencyProperty ToolTipImageSourceProperty =
        RibbonControlService.ToolTipImageSourceProperty.AddOwner(typeof(RibbonToggleButton), new FrameworkPropertyMetadata(RibbonHelper.OnRibbonToolTipPropertyChanged));

    /// <summary>Identifies the <see cref="ToolTipFooterTitle"/> dependency property.</summary>
    public static readonly DependencyProperty ToolTipFooterTitleProperty =
        RibbonControlService.ToolTipFooterTitleProperty.AddOwner(typeof(RibbonToggleButton), new FrameworkPropertyMetadata(RibbonHelper.OnRibbonToolTipPropertyChanged));

    /// <summary>Identifies the <see cref="ToolTipFooterDescription"/> dependency property.</summary>
    public static readonly DependencyProperty ToolTipFooterDescriptionProperty =
        RibbonControlService.ToolTipFooterDescriptionProperty.AddOwner(typeof(RibbonToggleButton), new FrameworkPropertyMetadata(RibbonHelper.OnRibbonToolTipPropertyChanged));

    /// <summary>Identifies the <see cref="ToolTipFooterImageSource"/> dependency property.</summary>
    public static readonly DependencyProperty ToolTipFooterImageSourceProperty =
        RibbonControlService.ToolTipFooterImageSourceProperty.AddOwner(typeof(RibbonToggleButton), new FrameworkPropertyMetadata(RibbonHelper.OnRibbonToolTipPropertyChanged));

    /// <summary>Identifies the <see cref="CornerRadius"/> dependency property.</summary>
    public static readonly DependencyProperty CornerRadiusProperty = RibbonControlService.CornerRadiusProperty.AddOwner(typeof(RibbonToggleButton));

    /// <summary>Identifies the <see cref="ControlSizeDefinition"/> dependency property.</summary>
    public static readonly DependencyProperty ControlSizeDefinitionProperty = RibbonControlService.ControlSizeDefinitionProperty.AddOwner(typeof(RibbonToggleButton));

    /// <summary>Identifies the <see cref="IsInControlGroup"/> dependency property.</summary>
    public static readonly DependencyProperty IsInControlGroupProperty = RibbonControlService.IsInControlGroupProperty.AddOwner(typeof(RibbonToggleButton));

    /// <summary>Identifies the <see cref="QuickAccessToolBarControlSizeDefinition"/> dependency property.</summary>
    public static readonly DependencyProperty QuickAccessToolBarControlSizeDefinitionProperty =
        RibbonControlService.QuickAccessToolBarControlSizeDefinitionProperty.AddOwner(typeof(RibbonToggleButton));

    /// <summary>Identifies the <see cref="IsInQuickAccessToolBar"/> dependency property.</summary>
    public static readonly DependencyProperty IsInQuickAccessToolBarProperty = RibbonControlService.IsInQuickAccessToolBarProperty.AddOwner(typeof(RibbonToggleButton));

    /// <summary>Identifies the <see cref="Ribbon"/> dependency property.</summary>
    public static readonly DependencyProperty RibbonProperty = RibbonControlService.RibbonProperty.AddOwner(typeof(RibbonToggleButton));

    /// <summary>Identifies the <see cref="MouseOverBorderBrush"/> dependency property.</summary>
    public static readonly DependencyProperty MouseOverBorderBrushProperty = RibbonControlService.MouseOverBorderBrushProperty.AddOwner(typeof(RibbonToggleButton));

    /// <summary>Identifies the <see cref="MouseOverBackground"/> dependency property.</summary>
    public static readonly DependencyProperty MouseOverBackgroundProperty = RibbonControlService.MouseOverBackgroundProperty.AddOwner(typeof(RibbonToggleButton));

    /// <summary>Identifies the <see cref="PressedBorderBrush"/> dependency property.</summary>
    public static readonly DependencyProperty PressedBorderBrushProperty = RibbonControlService.PressedBorderBrushProperty.AddOwner(typeof(RibbonToggleButton));

    /// <summary>Identifies the <see cref="PressedBackground"/> dependency property.</summary>
    public static readonly DependencyProperty PressedBackgroundProperty = RibbonControlService.PressedBackgroundProperty.AddOwner(typeof(RibbonToggleButton));

    /// <summary>Identifies the <see cref="CheckedBackground"/> dependency property.</summary>
    public static readonly DependencyProperty CheckedBackgroundProperty = RibbonControlService.CheckedBackgroundProperty.AddOwner(typeof(RibbonToggleButton));

    /// <summary>Identifies the <see cref="CheckedBorderBrush"/> dependency property.</summary>
    public static readonly DependencyProperty CheckedBorderBrushProperty = RibbonControlService.CheckedBorderBrushProperty.AddOwner(typeof(RibbonToggleButton));

    /// <summary>Identifies the <see cref="FocusedBackground"/> dependency property.</summary>
    public static readonly DependencyProperty FocusedBackgroundProperty = RibbonControlService.FocusedBackgroundProperty.AddOwner(typeof(RibbonToggleButton));

    /// <summary>Identifies the <see cref="FocusedBorderBrush"/> dependency property.</summary>
    public static readonly DependencyProperty FocusedBorderBrushProperty = RibbonControlService.FocusedBorderBrushProperty.AddOwner(typeof(RibbonToggleButton));

    /// <summary>Identifies the <see cref="ShowKeyboardCues"/> dependency property.</summary>
    public static readonly DependencyProperty ShowKeyboardCuesProperty = RibbonControlService.ShowKeyboardCuesProperty.AddOwner(typeof(RibbonToggleButton));

    /// <summary>Identifies the <see cref="QuickAccessToolBarId"/> dependency property.</summary>
    public static readonly DependencyProperty QuickAccessToolBarIdProperty = RibbonControlService.QuickAccessToolBarIdProperty.AddOwner(typeof(RibbonToggleButton));

    /// <summary>Identifies the <see cref="CanAddToQuickAccessToolBarDirectly"/> dependency property.</summary>
    public static readonly DependencyProperty CanAddToQuickAccessToolBarDirectlyProperty =
        RibbonControlService.CanAddToQuickAccessToolBarDirectlyProperty.AddOwner(typeof(RibbonToggleButton), new FrameworkPropertyMetadata(true));

    /// <summary>Identifies the <see cref="KeyTip"/> dependency property.</summary>
    public static readonly DependencyProperty KeyTipProperty = KeyTipService.KeyTipProperty.AddOwner(typeof(RibbonToggleButton));

    /// <summary>The name of the template part that shows the image.</summary>
    private const string ImageTemplatePart = "PART_Image";

    /// <summary>The template part that shows the image.</summary>
    private Image _image;

    /// <summary>Whether focus is withheld for the duration of a mouse press, so that pressing the button does not take focus from the document.</summary>
    private bool _coerceFocusable;

    /// <summary>Initializes static members of the <see cref="RibbonToggleButton"/> class.</summary>
    static RibbonToggleButton()
    {
        var ownerType = typeof(RibbonToggleButton);
        DefaultStyleKeyProperty.OverrideMetadata(ownerType, new FrameworkPropertyMetadata(ownerType));
        FocusableProperty.OverrideMetadata(ownerType, new FrameworkPropertyMetadata(null, OnCoerceFocusable));
        ToolTipProperty.OverrideMetadata(ownerType, new FrameworkPropertyMetadata(null, RibbonHelper.CoerceRibbonToolTip));
        ToolTipService.ShowOnDisabledProperty.OverrideMetadata(ownerType, new FrameworkPropertyMetadata(true));
        CommandProperty.OverrideMetadata(ownerType, new FrameworkPropertyMetadata(RibbonHelper.OnCommandChanged));
        ContextMenuProperty.OverrideMetadata(ownerType, new FrameworkPropertyMetadata(RibbonHelper.OnContextMenuChanged, RibbonHelper.OnCoerceContextMenu));
        ContextMenuService.ShowOnDisabledProperty.OverrideMetadata(ownerType, new FrameworkPropertyMetadata(true));
        EventManager.RegisterClassHandler(ownerType, KeyTipService.ActivatingKeyTipEvent, new ActivatingKeyTipEventHandler(OnActivatingKeyTipThunk));
        EventManager.RegisterClassHandler(ownerType, KeyTipService.KeyTipAccessedEvent, new KeyTipAccessedEventHandler(OnKeyTipAccessedThunk));
        DefaultControlStyle.RegisterStyle(ownerType, CreateDefaultStyle());
    }

    /// <summary>Gets or sets the image of the button in its large size, normally 32 by 32.</summary>
    public ImageSource LargeImageSource
    {
        get => RibbonControlService.GetLargeImageSource(this);
        set => RibbonControlService.SetLargeImageSource(this, value);
    }

    /// <summary>Gets or sets the image of the button in its small size, normally 16 by 16.</summary>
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

    /// <summary>Gets or sets the description in the tooltip.</summary>
    public string ToolTipDescription
    {
        get => RibbonControlService.GetToolTipDescription(this);
        set => RibbonControlService.SetToolTipDescription(this, value);
    }

    /// <summary>Gets or sets the image in the tooltip.</summary>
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

    /// <summary>Gets or sets the description in the footer of the tooltip.</summary>
    public string ToolTipFooterDescription
    {
        get => RibbonControlService.GetToolTipFooterDescription(this);
        set => RibbonControlService.SetToolTipFooterDescription(this, value);
    }

    /// <summary>Gets or sets the image in the footer of the tooltip.</summary>
    public ImageSource ToolTipFooterImageSource
    {
        get => RibbonControlService.GetToolTipFooterImageSource(this);
        set => RibbonControlService.SetToolTipFooterImageSource(this, value);
    }

    /// <summary>Gets or sets the radius of the corners of the button.</summary>
    public CornerRadius CornerRadius
    {
        get => RibbonControlService.GetCornerRadius(this);
        set => RibbonControlService.SetCornerRadius(this, value);
    }

    /// <summary>Gets or sets the size the button is shown in.</summary>
    public RibbonControlSizeDefinition ControlSizeDefinition
    {
        get => RibbonControlService.GetControlSizeDefinition(this);
        set => RibbonControlService.SetControlSizeDefinition(this, value);
    }

    /// <summary>Gets a value indicating whether the button is in a control group.</summary>
    public bool IsInControlGroup
    {
        get => RibbonControlService.GetIsInControlGroup(this);
        internal set => RibbonControlService.SetIsInControlGroup(this, value);
    }

    /// <summary>Gets or sets the size the button is shown in while it is in the quick access toolbar.</summary>
    public RibbonControlSizeDefinition QuickAccessToolBarControlSizeDefinition
    {
        get => RibbonControlService.GetQuickAccessToolBarControlSizeDefinition(this);
        set => RibbonControlService.SetQuickAccessToolBarControlSizeDefinition(this, value);
    }

    /// <summary>Gets a value indicating whether the button is in the quick access toolbar.</summary>
    public bool IsInQuickAccessToolBar
    {
        get => RibbonControlService.GetIsInQuickAccessToolBar(this);
        internal set => RibbonControlService.SetIsInQuickAccessToolBar(this, value);
    }

    /// <summary>Gets the ribbon the button belongs to.</summary>
    public Ribbon Ribbon => RibbonControlService.GetRibbon(this);

    /// <summary>Gets or sets the brush of the border while the mouse is over the button.</summary>
    public Brush MouseOverBorderBrush
    {
        get => RibbonControlService.GetMouseOverBorderBrush(this);
        set => RibbonControlService.SetMouseOverBorderBrush(this, value);
    }

    /// <summary>Gets or sets the background while the mouse is over the button.</summary>
    public Brush MouseOverBackground
    {
        get => RibbonControlService.GetMouseOverBackground(this);
        set => RibbonControlService.SetMouseOverBackground(this, value);
    }

    /// <summary>Gets or sets the brush of the border while the button is pressed.</summary>
    public Brush PressedBorderBrush
    {
        get => RibbonControlService.GetPressedBorderBrush(this);
        set => RibbonControlService.SetPressedBorderBrush(this, value);
    }

    /// <summary>Gets or sets the background while the button is pressed.</summary>
    public Brush PressedBackground
    {
        get => RibbonControlService.GetPressedBackground(this);
        set => RibbonControlService.SetPressedBackground(this, value);
    }

    /// <summary>Gets or sets the background while the button is checked.</summary>
    public Brush CheckedBackground
    {
        get => RibbonControlService.GetCheckedBackground(this);
        set => RibbonControlService.SetCheckedBackground(this, value);
    }

    /// <summary>Gets or sets the brush of the border while the button is checked.</summary>
    public Brush CheckedBorderBrush
    {
        get => RibbonControlService.GetCheckedBorderBrush(this);
        set => RibbonControlService.SetCheckedBorderBrush(this, value);
    }

    /// <summary>Gets or sets the background while the button has the keyboard focus.</summary>
    public Brush FocusedBackground
    {
        get => RibbonControlService.GetFocusedBackground(this);
        set => RibbonControlService.SetFocusedBackground(this, value);
    }

    /// <summary>Gets or sets the brush of the border while the button has the keyboard focus.</summary>
    public Brush FocusedBorderBrush
    {
        get => RibbonControlService.GetFocusedBorderBrush(this);
        set => RibbonControlService.SetFocusedBorderBrush(this, value);
    }

    /// <summary>Gets a value indicating whether the button shows that it has the keyboard focus.</summary>
    public bool ShowKeyboardCues => RibbonControlService.GetShowKeyboardCues(this);

    /// <summary>Gets or sets what identifies the button in the quick access toolbar.</summary>
    public object QuickAccessToolBarId
    {
        get => RibbonControlService.GetQuickAccessToolBarId(this);
        set => RibbonControlService.SetQuickAccessToolBarId(this, value);
    }

    /// <summary>Gets or sets a value indicating whether the user can add the button to the quick access toolbar from its context menu.</summary>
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

    /// <summary>Gets the template part that shows the image; null before the template is applied.</summary>
    internal Image Image => _image;

    /// <inheritdoc/>
    public override void OnApplyTemplate()
    {
        CoerceValue(ControlSizeDefinitionProperty);
        base.OnApplyTemplate();

        // Coercing gives the button its default context menu when none was set.
        PropertyHelper.TransferProperty(this, ContextMenuProperty);
        PropertyHelper.TransferProperty(this, RibbonControlService.CanAddToQuickAccessToolBarDirectlyProperty);
        _image = GetTemplateChild(ImageTemplatePart) as Image;
    }

    /// <inheritdoc/>
    protected override AutomationPeer OnCreateAutomationPeer() => new RibbonToggleButtonAutomationPeer(this);

    /// <inheritdoc/>
    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        try
        {
            try
            {
                _coerceFocusable = true;
                CoerceValue(FocusableProperty);
            }
            finally
            {
                _coerceFocusable = false;
            }

            base.OnMouseLeftButtonDown(e);
        }
        finally
        {
            CoerceValue(FocusableProperty);
        }
    }

    /// <inheritdoc/>
    protected override void OnGotKeyboardFocus(KeyboardFocusChangedEventArgs e)
    {
        base.OnGotKeyboardFocus(e);
        RibbonHelper.EnableFocusVisual(this);
    }

    /// <inheritdoc/>
    protected override void OnLostKeyboardFocus(KeyboardFocusChangedEventArgs e)
    {
        base.OnLostKeyboardFocus(e);
        RibbonHelper.DisableFocusVisual(this);
    }

    /// <inheritdoc/>
    protected override void OnClick()
    {
        base.OnClick();

        // A click closes the popups the button is in.
        RaiseEvent(new RibbonDismissPopupEventArgs());
    }

    /// <summary>Places the key tip of the button when key tips are about to be shown.</summary>
    /// <param name="e">The placement of the key tip.</param>
    protected virtual void OnActivatingKeyTip(ActivatingKeyTipEventArgs e)
    {
        if (!ReferenceEquals(e.OriginalSource, this))
        {
            return;
        }

        RibbonHelper.SetKeyTipPlacementForButton(this, e, _image);
    }

    /// <summary>Clicks the button when its key tip is typed.</summary>
    /// <param name="e">The event data.</param>
    protected virtual void OnKeyTipAccessed(KeyTipAccessedEventArgs e)
    {
        if (!ReferenceEquals(e.OriginalSource, this))
        {
            return;
        }

        OnClick();
        e.Handled = true;
    }

    /// <summary>Withholds focus while a mouse press is handled.</summary>
    /// <param name="d">The button.</param>
    /// <param name="baseValue">Whether the button can take focus.</param>
    /// <returns>False during a mouse press, else the value itself.</returns>
    private static object OnCoerceFocusable(DependencyObject d, object baseValue) => ((RibbonToggleButton)d)._coerceFocusable ? false : baseValue;

    /// <summary>Forwards the activating key tip event to the button it is for.</summary>
    /// <param name="sender">The button.</param>
    /// <param name="e">The event data.</param>
    private static void OnActivatingKeyTipThunk(object sender, ActivatingKeyTipEventArgs e) => ((RibbonToggleButton)sender).OnActivatingKeyTip(e);

    /// <summary>Forwards the key tip accessed event to the button it is for.</summary>
    /// <param name="sender">The button.</param>
    /// <param name="e">The event data.</param>
    private static void OnKeyTipAccessedThunk(object sender, KeyTipAccessedEventArgs e) => ((RibbonToggleButton)sender).OnKeyTipAccessed(e);
}

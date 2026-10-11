// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Windows.Controls.Ribbon/Microsoft/Windows/Controls/Ribbon/RibbonTextBox.cs.
using System.Windows.Automation.Peers;
using System.Windows.Input;
using System.Windows.Media;
using Microsoft.Windows.Controls;

namespace System.Windows.Controls.Ribbon;

#nullable disable annotations

/// <summary>A text box of the ribbon: an optional image and label beside an editable box, whose arrangement follows the size the ribbon gives the control.</summary>
[TemplatePart(Name = ContentHostTemplatePartName, Type = typeof(ScrollViewer))]
public partial class RibbonTextBox : TextBox, ICommandSource
{
    /// <summary>Identifies the <see cref="Command"/> dependency property.</summary>
    public static readonly DependencyProperty CommandProperty =
        DependencyProperty.Register(nameof(Command), typeof(ICommand), typeof(RibbonTextBox), new FrameworkPropertyMetadata(OnCommandChanged));

    /// <summary>Identifies the <see cref="CommandParameter"/> dependency property.</summary>
    public static readonly DependencyProperty CommandParameterProperty =
        DependencyProperty.Register(nameof(CommandParameter), typeof(object), typeof(RibbonTextBox), new FrameworkPropertyMetadata(OnCommandParameterChanged));

    /// <summary>Identifies the <see cref="CommandTarget"/> dependency property.</summary>
    public static readonly DependencyProperty CommandTargetProperty =
        DependencyProperty.Register(nameof(CommandTarget), typeof(IInputElement), typeof(RibbonTextBox), new FrameworkPropertyMetadata(null));

    /// <summary>Identifies the <see cref="LargeImageSource"/> dependency property.</summary>
    public static readonly DependencyProperty LargeImageSourceProperty = RibbonControlService.LargeImageSourceProperty.AddOwner(typeof(RibbonTextBox));

    /// <summary>Identifies the <see cref="SmallImageSource"/> dependency property.</summary>
    public static readonly DependencyProperty SmallImageSourceProperty = RibbonControlService.SmallImageSourceProperty.AddOwner(typeof(RibbonTextBox));

    /// <summary>Identifies the <see cref="Label"/> dependency property.</summary>
    public static readonly DependencyProperty LabelProperty = RibbonControlService.LabelProperty.AddOwner(typeof(RibbonTextBox));

    /// <summary>Identifies the <see cref="ToolTipTitle"/> dependency property.</summary>
    public static readonly DependencyProperty ToolTipTitleProperty =
        RibbonControlService.ToolTipTitleProperty.AddOwner(typeof(RibbonTextBox), new FrameworkPropertyMetadata(RibbonHelper.OnRibbonToolTipPropertyChanged));

    /// <summary>Identifies the <see cref="ToolTipDescription"/> dependency property.</summary>
    public static readonly DependencyProperty ToolTipDescriptionProperty =
        RibbonControlService.ToolTipDescriptionProperty.AddOwner(typeof(RibbonTextBox), new FrameworkPropertyMetadata(RibbonHelper.OnRibbonToolTipPropertyChanged));

    /// <summary>Identifies the <see cref="ToolTipImageSource"/> dependency property.</summary>
    public static readonly DependencyProperty ToolTipImageSourceProperty =
        RibbonControlService.ToolTipImageSourceProperty.AddOwner(typeof(RibbonTextBox), new FrameworkPropertyMetadata(RibbonHelper.OnRibbonToolTipPropertyChanged));

    /// <summary>Identifies the <see cref="ToolTipFooterTitle"/> dependency property.</summary>
    public static readonly DependencyProperty ToolTipFooterTitleProperty =
        RibbonControlService.ToolTipFooterTitleProperty.AddOwner(typeof(RibbonTextBox), new FrameworkPropertyMetadata(RibbonHelper.OnRibbonToolTipPropertyChanged));

    /// <summary>Identifies the <see cref="ToolTipFooterDescription"/> dependency property.</summary>
    public static readonly DependencyProperty ToolTipFooterDescriptionProperty =
        RibbonControlService.ToolTipFooterDescriptionProperty.AddOwner(typeof(RibbonTextBox), new FrameworkPropertyMetadata(RibbonHelper.OnRibbonToolTipPropertyChanged));

    /// <summary>Identifies the <see cref="ToolTipFooterImageSource"/> dependency property.</summary>
    public static readonly DependencyProperty ToolTipFooterImageSourceProperty =
        RibbonControlService.ToolTipFooterImageSourceProperty.AddOwner(typeof(RibbonTextBox), new FrameworkPropertyMetadata(RibbonHelper.OnRibbonToolTipPropertyChanged));

    /// <summary>Identifies the <see cref="ControlSizeDefinition"/> dependency property.</summary>
    public static readonly DependencyProperty ControlSizeDefinitionProperty = RibbonControlService.ControlSizeDefinitionProperty.AddOwner(typeof(RibbonTextBox));

    /// <summary>Identifies the <see cref="IsInControlGroup"/> dependency property.</summary>
    public static readonly DependencyProperty IsInControlGroupProperty = RibbonControlService.IsInControlGroupProperty.AddOwner(typeof(RibbonTextBox));

    /// <summary>Identifies the <see cref="QuickAccessToolBarControlSizeDefinition"/> dependency property.</summary>
    public static readonly DependencyProperty QuickAccessToolBarControlSizeDefinitionProperty =
        RibbonControlService.QuickAccessToolBarControlSizeDefinitionProperty.AddOwner(typeof(RibbonTextBox));

    /// <summary>Identifies the <see cref="IsInQuickAccessToolBar"/> dependency property.</summary>
    public static readonly DependencyProperty IsInQuickAccessToolBarProperty = RibbonControlService.IsInQuickAccessToolBarProperty.AddOwner(typeof(RibbonTextBox));

    /// <summary>Identifies the <see cref="Ribbon"/> dependency property.</summary>
    public static readonly DependencyProperty RibbonProperty = RibbonControlService.RibbonProperty.AddOwner(typeof(RibbonTextBox));

    /// <summary>Identifies the <see cref="MouseOverBorderBrush"/> dependency property.</summary>
    public static readonly DependencyProperty MouseOverBorderBrushProperty = RibbonControlService.MouseOverBorderBrushProperty.AddOwner(typeof(RibbonTextBox));

    /// <summary>Identifies the <see cref="MouseOverBackground"/> dependency property.</summary>
    public static readonly DependencyProperty MouseOverBackgroundProperty = RibbonControlService.MouseOverBackgroundProperty.AddOwner(typeof(RibbonTextBox));

    /// <summary>Identifies the <see cref="FocusedBackground"/> dependency property.</summary>
    public static readonly DependencyProperty FocusedBackgroundProperty = RibbonControlService.FocusedBackgroundProperty.AddOwner(typeof(RibbonTextBox));

    /// <summary>Identifies the <see cref="FocusedBorderBrush"/> dependency property.</summary>
    public static readonly DependencyProperty FocusedBorderBrushProperty = RibbonControlService.FocusedBorderBrushProperty.AddOwner(typeof(RibbonTextBox));

    /// <summary>Identifies the <see cref="ShowKeyboardCues"/> dependency property.</summary>
    public static readonly DependencyProperty ShowKeyboardCuesProperty = RibbonControlService.ShowKeyboardCuesProperty.AddOwner(typeof(RibbonTextBox));

    /// <summary>Identifies the <see cref="TextBoxWidth"/> dependency property.</summary>
    public static readonly DependencyProperty TextBoxWidthProperty =
        DependencyProperty.Register(nameof(TextBoxWidth), typeof(double), typeof(RibbonTextBox), new FrameworkPropertyMetadata(0.0));

    /// <summary>Identifies the <see cref="QuickAccessToolBarId"/> dependency property.</summary>
    public static readonly DependencyProperty QuickAccessToolBarIdProperty = RibbonControlService.QuickAccessToolBarIdProperty.AddOwner(typeof(RibbonTextBox));

    /// <summary>Identifies the <see cref="CanAddToQuickAccessToolBarDirectly"/> dependency property.</summary>
    public static readonly DependencyProperty CanAddToQuickAccessToolBarDirectlyProperty =
        RibbonControlService.CanAddToQuickAccessToolBarDirectlyProperty.AddOwner(typeof(RibbonTextBox), new FrameworkPropertyMetadata(true));

    /// <summary>Identifies the <see cref="KeyTip"/> dependency property.</summary>
    public static readonly DependencyProperty KeyTipProperty = KeyTipService.KeyTipProperty.AddOwner(typeof(RibbonTextBox));

    /// <summary>The name of the template part that hosts the text.</summary>
    private const string ContentHostTemplatePartName = "PART_ContentHost";

    /// <summary>The template part that hosts the text.</summary>
    private ScrollViewer _contentHost;

    /// <summary>Whether the template of the text box was applied.</summary>
    private bool _templateApplied;

    /// <summary>Initializes static members of the <see cref="RibbonTextBox"/> class.</summary>
    static RibbonTextBox()
    {
        var ownerType = typeof(RibbonTextBox);
        DefaultStyleKeyProperty.OverrideMetadata(ownerType, new FrameworkPropertyMetadata(ownerType));
        ToolTipProperty.OverrideMetadata(ownerType, new FrameworkPropertyMetadata(null, RibbonHelper.CoerceRibbonToolTip));
        ToolTipService.ShowOnDisabledProperty.OverrideMetadata(ownerType, new FrameworkPropertyMetadata(true));
        ContextMenuProperty.OverrideMetadata(ownerType, new FrameworkPropertyMetadata(RibbonHelper.OnContextMenuChanged, RibbonHelper.OnCoerceContextMenu));
        ContextMenuService.ShowOnDisabledProperty.OverrideMetadata(ownerType, new FrameworkPropertyMetadata(true));
        EventManager.RegisterClassHandler(ownerType, KeyTipService.ActivatingKeyTipEvent, new ActivatingKeyTipEventHandler(OnActivatingKeyTipThunk));
        EventManager.RegisterClassHandler(ownerType, KeyTipService.KeyTipAccessedEvent, new KeyTipAccessedEventHandler(OnKeyTipAccessedThunk));
        DefaultControlStyle.RegisterStyle(ownerType, CreateDefaultStyle());
    }

    /// <summary>Gets or sets the command the text box runs when the Enter key is pressed.</summary>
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

    /// <summary>Gets or sets the element a routed command is run on.</summary>
    public IInputElement CommandTarget
    {
        get => (IInputElement)GetValue(CommandTargetProperty);
        set => SetValue(CommandTargetProperty, value);
    }

    /// <summary>Gets or sets the image of the text box in its large size, normally 32 by 32.</summary>
    public ImageSource LargeImageSource
    {
        get => RibbonControlService.GetLargeImageSource(this);
        set => RibbonControlService.SetLargeImageSource(this, value);
    }

    /// <summary>Gets or sets the image of the text box in its small size, normally 16 by 16.</summary>
    public ImageSource SmallImageSource
    {
        get => RibbonControlService.GetSmallImageSource(this);
        set => RibbonControlService.SetSmallImageSource(this, value);
    }

    /// <summary>Gets or sets the label of the text box.</summary>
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

    /// <summary>Gets or sets the size the text box is shown in.</summary>
    public RibbonControlSizeDefinition ControlSizeDefinition
    {
        get => RibbonControlService.GetControlSizeDefinition(this);
        set => RibbonControlService.SetControlSizeDefinition(this, value);
    }

    /// <summary>Gets a value indicating whether the text box is in a control group.</summary>
    public bool IsInControlGroup
    {
        get => RibbonControlService.GetIsInControlGroup(this);
        internal set => RibbonControlService.SetIsInControlGroup(this, value);
    }

    /// <summary>Gets or sets the size the text box is shown in while it is in the quick access toolbar.</summary>
    public RibbonControlSizeDefinition QuickAccessToolBarControlSizeDefinition
    {
        get => RibbonControlService.GetQuickAccessToolBarControlSizeDefinition(this);
        set => RibbonControlService.SetQuickAccessToolBarControlSizeDefinition(this, value);
    }

    /// <summary>Gets a value indicating whether the text box is in the quick access toolbar.</summary>
    public bool IsInQuickAccessToolBar
    {
        get => RibbonControlService.GetIsInQuickAccessToolBar(this);
        internal set => RibbonControlService.SetIsInQuickAccessToolBar(this, value);
    }

    /// <summary>Gets the ribbon the text box belongs to.</summary>
    public Ribbon Ribbon => RibbonControlService.GetRibbon(this);

    /// <summary>Gets or sets the brush of the border while the mouse is over the text box.</summary>
    public Brush MouseOverBorderBrush
    {
        get => RibbonControlService.GetMouseOverBorderBrush(this);
        set => RibbonControlService.SetMouseOverBorderBrush(this, value);
    }

    /// <summary>Gets or sets the background while the mouse is over the text box.</summary>
    public Brush MouseOverBackground
    {
        get => RibbonControlService.GetMouseOverBackground(this);
        set => RibbonControlService.SetMouseOverBackground(this, value);
    }

    /// <summary>Gets or sets the background while the text box has the keyboard focus.</summary>
    public Brush FocusedBackground
    {
        get => RibbonControlService.GetFocusedBackground(this);
        set => RibbonControlService.SetFocusedBackground(this, value);
    }

    /// <summary>Gets or sets the brush of the border while the text box has the keyboard focus.</summary>
    public Brush FocusedBorderBrush
    {
        get => RibbonControlService.GetFocusedBorderBrush(this);
        set => RibbonControlService.SetFocusedBorderBrush(this, value);
    }

    /// <summary>Gets a value indicating whether the text box shows that it has the keyboard focus.</summary>
    public bool ShowKeyboardCues => RibbonControlService.GetShowKeyboardCues(this);

    /// <summary>Gets or sets the width of the box that holds the text.</summary>
    public double TextBoxWidth
    {
        get => (double)GetValue(TextBoxWidthProperty);
        set => SetValue(TextBoxWidthProperty, value);
    }

    /// <summary>Gets or sets what identifies the text box in the quick access toolbar.</summary>
    public object QuickAccessToolBarId
    {
        get => RibbonControlService.GetQuickAccessToolBarId(this);
        set => RibbonControlService.SetQuickAccessToolBarId(this, value);
    }

    /// <summary>Gets or sets a value indicating whether the user can add the text box to the quick access toolbar from its context menu.</summary>
    public bool CanAddToQuickAccessToolBarDirectly
    {
        get => RibbonControlService.GetCanAddToQuickAccessToolBarDirectly(this);
        set => RibbonControlService.SetCanAddToQuickAccessToolBarDirectly(this, value);
    }

    /// <summary>Gets or sets the key tip of the text box.</summary>
    public string KeyTip
    {
        get => KeyTipService.GetKeyTip(this);
        set => KeyTipService.SetKeyTip(this, value);
    }

    /// <inheritdoc/>
    public override void OnApplyTemplate()
    {
        CoerceValue(ControlSizeDefinitionProperty);
        base.OnApplyTemplate();

        // Coercing gives the text box its default context menu when none was set.
        PropertyHelper.TransferProperty(this, ContextMenuProperty);
        PropertyHelper.TransferProperty(this, RibbonControlService.CanAddToQuickAccessToolBarDirectlyProperty);
        _contentHost = GetTemplateChild(ContentHostTemplatePartName) as ScrollViewer;
        _templateApplied = true;
    }

    /// <inheritdoc/>
    protected override AutomationPeer OnCreateAutomationPeer() => new RibbonTextBoxAutomationPeer(this);

    /// <inheritdoc/>
    protected override void OnTemplateChanged(ControlTemplate oldTemplate, ControlTemplate newTemplate)
    {
        _templateApplied = false;
        base.OnTemplateChanged(oldTemplate, newTemplate);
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

    /// <summary>Places the key tip of the text box when key tips are about to be shown.</summary>
    /// <param name="e">The placement of the key tip.</param>
    protected virtual void OnActivatingKeyTip(ActivatingKeyTipEventArgs e)
    {
        if (!ReferenceEquals(e.OriginalSource, this))
        {
            return;
        }

        RibbonHelper.SetKeyTipPlacementForTextBox(this, e, _contentHost);
    }

    /// <summary>Opens the group the text box is in, if it is collapsed, and gives the text box the focus when its key tip is typed.</summary>
    /// <param name="e">The event data.</param>
    protected virtual void OnKeyTipAccessed(KeyTipAccessedEventArgs e)
    {
        if (!ReferenceEquals(e.OriginalSource, this))
        {
            return;
        }

        RibbonHelper.OpenParentRibbonGroupDropDownSync(this, _templateApplied);
        _ = Focus();
        e.Handled = true;
    }

    /// <summary>Forwards the activating key tip event to the text box it is for.</summary>
    /// <param name="sender">The text box.</param>
    /// <param name="e">The event data.</param>
    private static void OnActivatingKeyTipThunk(object sender, ActivatingKeyTipEventArgs e) => ((RibbonTextBox)sender).OnActivatingKeyTip(e);

    /// <summary>Forwards the key tip accessed event to the text box it is for.</summary>
    /// <param name="sender">The text box.</param>
    /// <param name="e">The event data.</param>
    private static void OnKeyTipAccessedThunk(object sender, KeyTipAccessedEventArgs e) => ((RibbonTextBox)sender).OnKeyTipAccessed(e);
}

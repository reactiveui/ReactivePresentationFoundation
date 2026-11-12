// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;
using System.Windows.Automation.Peers;
using System.Windows.Controls.Primitives;
using System.Windows.Media;

namespace System.Windows.Controls.Ribbon;

#nullable disable annotations

/// <summary>Represents the ribbon toggle button.</summary>
[SuppressMessage("Design", "SST2318", Justification = "Each method raises the routed event carried by its own event data.")]
public class RibbonToggleButton : ToggleButton
{
    /// <summary>Identifies the can add to quick access tool bar directly dependency property.</summary>
    public static readonly DependencyProperty CanAddToQuickAccessToolBarDirectlyProperty =
        DependencyProperty.Register(nameof(CanAddToQuickAccessToolBarDirectly), typeof(bool), typeof(RibbonToggleButton));

    /// <summary>Identifies the checked background dependency property.</summary>
    public static readonly DependencyProperty CheckedBackgroundProperty = DependencyProperty.Register(nameof(CheckedBackground), typeof(Brush), typeof(RibbonToggleButton));

    /// <summary>Identifies the checked border brush dependency property.</summary>
    public static readonly DependencyProperty CheckedBorderBrushProperty = DependencyProperty.Register(nameof(CheckedBorderBrush), typeof(Brush), typeof(RibbonToggleButton));

    /// <summary>Identifies the control size definition dependency property.</summary>
    public static readonly DependencyProperty ControlSizeDefinitionProperty =
        DependencyProperty.Register(nameof(ControlSizeDefinition), typeof(RibbonControlSizeDefinition), typeof(RibbonToggleButton));

    /// <summary>Identifies the corner radius dependency property.</summary>
    public static readonly DependencyProperty CornerRadiusProperty = DependencyProperty.Register(nameof(CornerRadius), typeof(CornerRadius), typeof(RibbonToggleButton));

    /// <summary>Identifies the focused background dependency property.</summary>
    public static readonly DependencyProperty FocusedBackgroundProperty = DependencyProperty.Register(nameof(FocusedBackground), typeof(Brush), typeof(RibbonToggleButton));

    /// <summary>Identifies the focused border brush dependency property.</summary>
    public static readonly DependencyProperty FocusedBorderBrushProperty = DependencyProperty.Register(nameof(FocusedBorderBrush), typeof(Brush), typeof(RibbonToggleButton));

    /// <summary>Identifies the is in control group dependency property.</summary>
    public static readonly DependencyProperty IsInControlGroupProperty;

    /// <summary>Identifies the is in quick access tool bar dependency property.</summary>
    public static readonly DependencyProperty IsInQuickAccessToolBarProperty;

    /// <summary>Identifies the key tip dependency property.</summary>
    public static readonly DependencyProperty KeyTipProperty = DependencyProperty.Register(nameof(KeyTip), typeof(string), typeof(RibbonToggleButton));

    /// <summary>Identifies the label dependency property.</summary>
    public static readonly DependencyProperty LabelProperty = DependencyProperty.Register(nameof(Label), typeof(string), typeof(RibbonToggleButton));

    /// <summary>Identifies the large image source dependency property.</summary>
    public static readonly DependencyProperty LargeImageSourceProperty = DependencyProperty.Register(nameof(LargeImageSource), typeof(ImageSource), typeof(RibbonToggleButton));

    /// <summary>Identifies the mouse over background dependency property.</summary>
    public static readonly DependencyProperty MouseOverBackgroundProperty = DependencyProperty.Register(nameof(MouseOverBackground), typeof(Brush), typeof(RibbonToggleButton));

    /// <summary>Identifies the mouse over border brush dependency property.</summary>
    public static readonly DependencyProperty MouseOverBorderBrushProperty = DependencyProperty.Register(nameof(MouseOverBorderBrush), typeof(Brush), typeof(RibbonToggleButton));

    /// <summary>Identifies the pressed background dependency property.</summary>
    public static readonly DependencyProperty PressedBackgroundProperty = DependencyProperty.Register(nameof(PressedBackground), typeof(Brush), typeof(RibbonToggleButton));

    /// <summary>Identifies the pressed border brush dependency property.</summary>
    public static readonly DependencyProperty PressedBorderBrushProperty = DependencyProperty.Register(nameof(PressedBorderBrush), typeof(Brush), typeof(RibbonToggleButton));

    /// <summary>Identifies the quick access tool bar control size definition dependency property.</summary>
    public static readonly DependencyProperty QuickAccessToolBarControlSizeDefinitionProperty =
        DependencyProperty.Register(nameof(QuickAccessToolBarControlSizeDefinition), typeof(RibbonControlSizeDefinition), typeof(RibbonToggleButton));

    /// <summary>Identifies the quick access tool bar id dependency property.</summary>
    public static readonly DependencyProperty QuickAccessToolBarIdProperty = DependencyProperty.Register(nameof(QuickAccessToolBarId), typeof(object), typeof(RibbonToggleButton));

    /// <summary>Identifies the ribbon dependency property.</summary>
    public static readonly DependencyProperty RibbonProperty;

    /// <summary>Identifies the show keyboard cues dependency property.</summary>
    public static readonly DependencyProperty ShowKeyboardCuesProperty;

    /// <summary>Identifies the small image source dependency property.</summary>
    public static readonly DependencyProperty SmallImageSourceProperty = DependencyProperty.Register(nameof(SmallImageSource), typeof(ImageSource), typeof(RibbonToggleButton));

    /// <summary>Identifies the tool tip description dependency property.</summary>
    public static readonly DependencyProperty ToolTipDescriptionProperty = DependencyProperty.Register(nameof(ToolTipDescription), typeof(string), typeof(RibbonToggleButton));

    /// <summary>Identifies the tool tip footer description dependency property.</summary>
    public static readonly DependencyProperty ToolTipFooterDescriptionProperty =
        DependencyProperty.Register(nameof(ToolTipFooterDescription), typeof(string), typeof(RibbonToggleButton));

    /// <summary>Identifies the tool tip footer image source dependency property.</summary>
    public static readonly DependencyProperty ToolTipFooterImageSourceProperty =
        DependencyProperty.Register(nameof(ToolTipFooterImageSource), typeof(ImageSource), typeof(RibbonToggleButton));

    /// <summary>Identifies the tool tip footer title dependency property.</summary>
    public static readonly DependencyProperty ToolTipFooterTitleProperty = DependencyProperty.Register(nameof(ToolTipFooterTitle), typeof(string), typeof(RibbonToggleButton));

    /// <summary>Identifies the tool tip image source dependency property.</summary>
    public static readonly DependencyProperty ToolTipImageSourceProperty = DependencyProperty.Register(nameof(ToolTipImageSource), typeof(ImageSource), typeof(RibbonToggleButton));

    /// <summary>Identifies the tool tip title dependency property.</summary>
    public static readonly DependencyProperty ToolTipTitleProperty = DependencyProperty.Register(nameof(ToolTipTitle), typeof(string), typeof(RibbonToggleButton));

    /// <summary>Stores the key that writes the is in control group dependency property.</summary>
    private static readonly DependencyPropertyKey IsInControlGroupPropertyKey =
        DependencyProperty.RegisterReadOnly(nameof(IsInControlGroup), typeof(bool), typeof(RibbonToggleButton), new(default(bool)));

    /// <summary>Stores the key that writes the is in quick access tool bar dependency property.</summary>
    private static readonly DependencyPropertyKey IsInQuickAccessToolBarPropertyKey =
        DependencyProperty.RegisterReadOnly(nameof(IsInQuickAccessToolBar), typeof(bool), typeof(RibbonToggleButton), new(default(bool)));

    /// <summary>Stores the key that writes the ribbon dependency property.</summary>
    private static readonly DependencyPropertyKey RibbonPropertyKey =
        DependencyProperty.RegisterReadOnly(nameof(Ribbon), typeof(Ribbon), typeof(RibbonToggleButton), new(default(Ribbon)));

    /// <summary>Stores the key that writes the show keyboard cues dependency property.</summary>
    private static readonly DependencyPropertyKey ShowKeyboardCuesPropertyKey =
        DependencyProperty.RegisterReadOnly(nameof(ShowKeyboardCues), typeof(bool), typeof(RibbonToggleButton), new(default(bool)));

    /// <summary>Initializes static members of the <see cref="RibbonToggleButton"/> class.</summary>
    static RibbonToggleButton()
    {
        IsInControlGroupProperty = IsInControlGroupPropertyKey.DependencyProperty;
        IsInQuickAccessToolBarProperty = IsInQuickAccessToolBarPropertyKey.DependencyProperty;
        RibbonProperty = RibbonPropertyKey.DependencyProperty;
        ShowKeyboardCuesProperty = ShowKeyboardCuesPropertyKey.DependencyProperty;
    }

    /// <summary>Gets or sets a value indicating whether can add to quick access tool bar directly applies.</summary>
    public bool CanAddToQuickAccessToolBarDirectly
    {
        get => (bool)GetValue(CanAddToQuickAccessToolBarDirectlyProperty);
        set => SetValue(CanAddToQuickAccessToolBarDirectlyProperty, value);
    }

    /// <summary>Gets or sets the checked background.</summary>
    public Brush CheckedBackground
    {
        get => (Brush)GetValue(CheckedBackgroundProperty);
        set => SetValue(CheckedBackgroundProperty, value);
    }

    /// <summary>Gets or sets the checked border brush.</summary>
    public Brush CheckedBorderBrush
    {
        get => (Brush)GetValue(CheckedBorderBrushProperty);
        set => SetValue(CheckedBorderBrushProperty, value);
    }

    /// <summary>Gets or sets the control size definition.</summary>
    public RibbonControlSizeDefinition ControlSizeDefinition
    {
        get => (RibbonControlSizeDefinition)GetValue(ControlSizeDefinitionProperty);
        set => SetValue(ControlSizeDefinitionProperty, value);
    }

    /// <summary>Gets or sets the corner radius.</summary>
    public CornerRadius CornerRadius
    {
        get => (CornerRadius)GetValue(CornerRadiusProperty);
        set => SetValue(CornerRadiusProperty, value);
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

    /// <summary>Gets a value indicating whether show keyboard cues applies.</summary>
    public bool ShowKeyboardCues
    {
        get => (bool)GetValue(ShowKeyboardCuesProperty);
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

    /// <summary>Responds to the activating key tip notification.</summary>
    /// <param name="e">The e.</param>
    protected virtual void OnActivatingKeyTip(ActivatingKeyTipEventArgs e) =>
        throw new NotSupportedException("RibbonToggleButton.OnActivatingKeyTip is not implemented by RPF yet.");

    /// <summary>Responds to the create automation peer notification.</summary>
    /// <returns>The automation peer.</returns>
    protected override AutomationPeer OnCreateAutomationPeer() => new RibbonToggleButtonAutomationPeer(this);

    /// <summary>Responds to the key tip accessed notification.</summary>
    /// <param name="e">The e.</param>
    protected virtual void OnKeyTipAccessed(KeyTipAccessedEventArgs e) => throw new NotSupportedException("RibbonToggleButton.OnKeyTipAccessed is not implemented by RPF yet.");
}

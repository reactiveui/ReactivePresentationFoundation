// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;
using System.Windows.Automation.Peers;
using System.Windows.Input;
using System.Windows.Media;

namespace System.Windows.Controls.Ribbon;

#nullable disable annotations

/// <summary>Represents the ribbon split button.</summary>
[SuppressMessage("Design", "SST2304", Justification = "WPF declares these events with their own delegate types.")]
[SuppressMessage("Design", "RCS1159", Justification = "WPF declares these events with their own delegate types.")]
public class RibbonSplitButton : RibbonMenuButton, ICommandSource
{
    /// <summary>Identifies the checked background dependency property.</summary>
    public static readonly DependencyProperty CheckedBackgroundProperty = DependencyProperty.Register(nameof(CheckedBackground), typeof(Brush), typeof(RibbonSplitButton));

    /// <summary>Identifies the checked border brush dependency property.</summary>
    public static readonly DependencyProperty CheckedBorderBrushProperty = DependencyProperty.Register(nameof(CheckedBorderBrush), typeof(Brush), typeof(RibbonSplitButton));

    /// <summary>Identifies the click routed event.</summary>
    public static readonly RoutedEvent ClickEvent = EventManager.RegisterRoutedEvent(nameof(Click), RoutingStrategy.Bubble, typeof(RoutedEventHandler), typeof(RibbonSplitButton));

    /// <summary>Identifies the command parameter dependency property.</summary>
    public static readonly DependencyProperty CommandParameterProperty = DependencyProperty.Register(nameof(CommandParameter), typeof(object), typeof(RibbonSplitButton));

    /// <summary>Identifies the command dependency property.</summary>
    public static readonly DependencyProperty CommandProperty = DependencyProperty.Register(nameof(Command), typeof(ICommand), typeof(RibbonSplitButton));

    /// <summary>Identifies the command target dependency property.</summary>
    public static readonly DependencyProperty CommandTargetProperty = DependencyProperty.Register(nameof(CommandTarget), typeof(IInputElement), typeof(RibbonSplitButton));

    /// <summary>Identifies the drop down tool tip description dependency property.</summary>
    public static readonly DependencyProperty DropDownToolTipDescriptionProperty =
        DependencyProperty.Register(nameof(DropDownToolTipDescription), typeof(string), typeof(RibbonSplitButton));

    /// <summary>Identifies the drop down tool tip footer description dependency property.</summary>
    public static readonly DependencyProperty DropDownToolTipFooterDescriptionProperty =
        DependencyProperty.Register(nameof(DropDownToolTipFooterDescription), typeof(string), typeof(RibbonSplitButton));

    /// <summary>Identifies the drop down tool tip footer image source dependency property.</summary>
    public static readonly DependencyProperty DropDownToolTipFooterImageSourceProperty =
        DependencyProperty.Register(nameof(DropDownToolTipFooterImageSource), typeof(ImageSource), typeof(RibbonSplitButton));

    /// <summary>Identifies the drop down tool tip footer title dependency property.</summary>
    public static readonly DependencyProperty DropDownToolTipFooterTitleProperty =
        DependencyProperty.Register(nameof(DropDownToolTipFooterTitle), typeof(string), typeof(RibbonSplitButton));

    /// <summary>Identifies the drop down tool tip image source dependency property.</summary>
    public static readonly DependencyProperty DropDownToolTipImageSourceProperty =
        DependencyProperty.Register(nameof(DropDownToolTipImageSource), typeof(ImageSource), typeof(RibbonSplitButton));

    /// <summary>Identifies the drop down tool tip title dependency property.</summary>
    public static readonly DependencyProperty DropDownToolTipTitleProperty = DependencyProperty.Register(nameof(DropDownToolTipTitle), typeof(string), typeof(RibbonSplitButton));

    /// <summary>Identifies the header key tip dependency property.</summary>
    public static readonly DependencyProperty HeaderKeyTipProperty = DependencyProperty.Register(nameof(HeaderKeyTip), typeof(string), typeof(RibbonSplitButton));

    /// <summary>Identifies the header quick access tool bar id dependency property.</summary>
    public static readonly DependencyProperty HeaderQuickAccessToolBarIdProperty =
        DependencyProperty.Register(nameof(HeaderQuickAccessToolBarId), typeof(object), typeof(RibbonSplitButton));

    /// <summary>Identifies the is checkable dependency property.</summary>
    public static readonly DependencyProperty IsCheckableProperty = DependencyProperty.Register(nameof(IsCheckable), typeof(bool), typeof(RibbonSplitButton));

    /// <summary>Identifies the is checked dependency property.</summary>
    public static readonly DependencyProperty IsCheckedProperty = DependencyProperty.Register(nameof(IsChecked), typeof(bool), typeof(RibbonSplitButton));

    /// <summary>Identifies the label position dependency property.</summary>
    public static readonly DependencyProperty LabelPositionProperty =
        DependencyProperty.Register(nameof(LabelPosition), typeof(RibbonSplitButtonLabelPosition), typeof(RibbonSplitButton));

    /// <summary>Occurs when the click event is raised.</summary>
    public event RoutedEventHandler Click
    {
        add => AddHandler(ClickEvent, value);
        remove => RemoveHandler(ClickEvent, value);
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

    /// <summary>Gets or sets the command.</summary>
    public ICommand Command
    {
        get => (ICommand)GetValue(CommandProperty);
        set => SetValue(CommandProperty, value);
    }

    /// <summary>Gets or sets the command parameter.</summary>
    public object CommandParameter
    {
        get => GetValue(CommandParameterProperty);
        set => SetValue(CommandParameterProperty, value);
    }

    /// <summary>Gets or sets the command target.</summary>
    public IInputElement CommandTarget
    {
        get => (IInputElement)GetValue(CommandTargetProperty);
        set => SetValue(CommandTargetProperty, value);
    }

    /// <summary>Gets or sets the drop down tool tip description.</summary>
    public string DropDownToolTipDescription
    {
        get => (string)GetValue(DropDownToolTipDescriptionProperty);
        set => SetValue(DropDownToolTipDescriptionProperty, value);
    }

    /// <summary>Gets or sets the drop down tool tip footer description.</summary>
    public string DropDownToolTipFooterDescription
    {
        get => (string)GetValue(DropDownToolTipFooterDescriptionProperty);
        set => SetValue(DropDownToolTipFooterDescriptionProperty, value);
    }

    /// <summary>Gets or sets the drop down tool tip footer image source.</summary>
    public ImageSource DropDownToolTipFooterImageSource
    {
        get => (ImageSource)GetValue(DropDownToolTipFooterImageSourceProperty);
        set => SetValue(DropDownToolTipFooterImageSourceProperty, value);
    }

    /// <summary>Gets or sets the drop down tool tip footer title.</summary>
    public string DropDownToolTipFooterTitle
    {
        get => (string)GetValue(DropDownToolTipFooterTitleProperty);
        set => SetValue(DropDownToolTipFooterTitleProperty, value);
    }

    /// <summary>Gets or sets the drop down tool tip image source.</summary>
    public ImageSource DropDownToolTipImageSource
    {
        get => (ImageSource)GetValue(DropDownToolTipImageSourceProperty);
        set => SetValue(DropDownToolTipImageSourceProperty, value);
    }

    /// <summary>Gets or sets the drop down tool tip title.</summary>
    public string DropDownToolTipTitle
    {
        get => (string)GetValue(DropDownToolTipTitleProperty);
        set => SetValue(DropDownToolTipTitleProperty, value);
    }

    /// <summary>Gets or sets the header key tip.</summary>
    public string HeaderKeyTip
    {
        get => (string)GetValue(HeaderKeyTipProperty);
        set => SetValue(HeaderKeyTipProperty, value);
    }

    /// <summary>Gets or sets the header quick access tool bar id.</summary>
    public object HeaderQuickAccessToolBarId
    {
        get => GetValue(HeaderQuickAccessToolBarIdProperty);
        set => SetValue(HeaderQuickAccessToolBarIdProperty, value);
    }

    /// <summary>Gets or sets a value indicating whether is checkable applies.</summary>
    public bool IsCheckable
    {
        get => (bool)GetValue(IsCheckableProperty);
        set => SetValue(IsCheckableProperty, value);
    }

    /// <summary>Gets or sets a value indicating whether is checked applies.</summary>
    public bool IsChecked
    {
        get => (bool)GetValue(IsCheckedProperty);
        set => SetValue(IsCheckedProperty, value);
    }

    /// <summary>Gets or sets the label position.</summary>
    public RibbonSplitButtonLabelPosition LabelPosition
    {
        get => (RibbonSplitButtonLabelPosition)GetValue(LabelPositionProperty);
        set => SetValue(LabelPositionProperty, value);
    }

    /// <summary>Responds to the create automation peer notification.</summary>
    /// <returns>The automation peer.</returns>
    protected override AutomationPeer OnCreateAutomationPeer() => new RibbonSplitButtonAutomationPeer(this);
}

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;
using System.Windows.Automation.Peers;
using System.Windows.Media;

namespace System.Windows.Controls.Ribbon;

#nullable disable annotations

/// <summary>Represents the ribbon gallery item.</summary>
[SuppressMessage("Design", "SST2304", Justification = "WPF declares these events with their own delegate types.")]
[SuppressMessage("Design", "RCS1159", Justification = "WPF declares these events with their own delegate types.")]
[SuppressMessage("Design", "SST2318", Justification = "Each method raises the routed event carried by its own event data.")]
public class RibbonGalleryItem : ContentControl
{
    /// <summary>Identifies the checked background dependency property.</summary>
    public static readonly DependencyProperty CheckedBackgroundProperty = DependencyProperty.Register(nameof(CheckedBackground), typeof(Brush), typeof(RibbonGalleryItem));

    /// <summary>Identifies the checked border brush dependency property.</summary>
    public static readonly DependencyProperty CheckedBorderBrushProperty = DependencyProperty.Register(nameof(CheckedBorderBrush), typeof(Brush), typeof(RibbonGalleryItem));

    /// <summary>Identifies the is highlighted dependency property.</summary>
    public static readonly DependencyProperty IsHighlightedProperty;

    /// <summary>Identifies the is pressed dependency property.</summary>
    public static readonly DependencyProperty IsPressedProperty;

    /// <summary>Identifies the is selected dependency property.</summary>
    public static readonly DependencyProperty IsSelectedProperty = DependencyProperty.Register(nameof(IsSelected), typeof(bool), typeof(RibbonGalleryItem));

    /// <summary>Identifies the key tip dependency property.</summary>
    public static readonly DependencyProperty KeyTipProperty = DependencyProperty.Register(nameof(KeyTip), typeof(string), typeof(RibbonGalleryItem));

    /// <summary>Identifies the mouse over background dependency property.</summary>
    public static readonly DependencyProperty MouseOverBackgroundProperty = DependencyProperty.Register(nameof(MouseOverBackground), typeof(Brush), typeof(RibbonGalleryItem));

    /// <summary>Identifies the mouse over border brush dependency property.</summary>
    public static readonly DependencyProperty MouseOverBorderBrushProperty = DependencyProperty.Register(nameof(MouseOverBorderBrush), typeof(Brush), typeof(RibbonGalleryItem));

    /// <summary>Identifies the pressed background dependency property.</summary>
    public static readonly DependencyProperty PressedBackgroundProperty = DependencyProperty.Register(nameof(PressedBackground), typeof(Brush), typeof(RibbonGalleryItem));

    /// <summary>Identifies the pressed border brush dependency property.</summary>
    public static readonly DependencyProperty PressedBorderBrushProperty = DependencyProperty.Register(nameof(PressedBorderBrush), typeof(Brush), typeof(RibbonGalleryItem));

    /// <summary>Identifies the ribbon dependency property.</summary>
    public static readonly DependencyProperty RibbonProperty;

    /// <summary>Identifies the selected routed event.</summary>
    public static readonly RoutedEvent SelectedEvent =
        EventManager.RegisterRoutedEvent(nameof(Selected), RoutingStrategy.Bubble, typeof(RoutedEventHandler), typeof(RibbonGalleryItem));

    /// <summary>Identifies the tool tip description dependency property.</summary>
    public static readonly DependencyProperty ToolTipDescriptionProperty = DependencyProperty.Register(nameof(ToolTipDescription), typeof(string), typeof(RibbonGalleryItem));

    /// <summary>Identifies the tool tip footer description dependency property.</summary>
    public static readonly DependencyProperty ToolTipFooterDescriptionProperty =
        DependencyProperty.Register(nameof(ToolTipFooterDescription), typeof(string), typeof(RibbonGalleryItem));

    /// <summary>Identifies the tool tip footer image source dependency property.</summary>
    public static readonly DependencyProperty ToolTipFooterImageSourceProperty =
        DependencyProperty.Register(nameof(ToolTipFooterImageSource), typeof(ImageSource), typeof(RibbonGalleryItem));

    /// <summary>Identifies the tool tip footer title dependency property.</summary>
    public static readonly DependencyProperty ToolTipFooterTitleProperty = DependencyProperty.Register(nameof(ToolTipFooterTitle), typeof(string), typeof(RibbonGalleryItem));

    /// <summary>Identifies the tool tip image source dependency property.</summary>
    public static readonly DependencyProperty ToolTipImageSourceProperty = DependencyProperty.Register(nameof(ToolTipImageSource), typeof(ImageSource), typeof(RibbonGalleryItem));

    /// <summary>Identifies the tool tip title dependency property.</summary>
    public static readonly DependencyProperty ToolTipTitleProperty = DependencyProperty.Register(nameof(ToolTipTitle), typeof(string), typeof(RibbonGalleryItem));

    /// <summary>Identifies the unselected routed event.</summary>
    public static readonly RoutedEvent UnselectedEvent =
        EventManager.RegisterRoutedEvent(nameof(Unselected), RoutingStrategy.Bubble, typeof(RoutedEventHandler), typeof(RibbonGalleryItem));

    /// <summary>Stores the key that writes the is highlighted dependency property.</summary>
    private static readonly DependencyPropertyKey IsHighlightedPropertyKey =
        DependencyProperty.RegisterReadOnly(nameof(IsHighlighted), typeof(bool), typeof(RibbonGalleryItem), new(default(bool)));

    /// <summary>Stores the key that writes the is pressed dependency property.</summary>
    private static readonly DependencyPropertyKey IsPressedPropertyKey =
        DependencyProperty.RegisterReadOnly(nameof(IsPressed), typeof(bool), typeof(RibbonGalleryItem), new(default(bool)));

    /// <summary>Stores the key that writes the ribbon dependency property.</summary>
    private static readonly DependencyPropertyKey RibbonPropertyKey =
        DependencyProperty.RegisterReadOnly(nameof(Ribbon), typeof(Ribbon), typeof(RibbonGalleryItem), new(default(Ribbon)));

    /// <summary>Initializes static members of the <see cref="RibbonGalleryItem"/> class.</summary>
    static RibbonGalleryItem()
    {
        IsHighlightedProperty = IsHighlightedPropertyKey.DependencyProperty;
        IsPressedProperty = IsPressedPropertyKey.DependencyProperty;
        RibbonProperty = RibbonPropertyKey.DependencyProperty;
    }

    /// <summary>Occurs when the selected event is raised.</summary>
    public event RoutedEventHandler Selected
    {
        add => AddHandler(SelectedEvent, value);
        remove => RemoveHandler(SelectedEvent, value);
    }

    /// <summary>Occurs when the unselected event is raised.</summary>
    public event RoutedEventHandler Unselected
    {
        add => AddHandler(UnselectedEvent, value);
        remove => RemoveHandler(UnselectedEvent, value);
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

    /// <summary>Gets a value indicating whether is highlighted applies.</summary>
    public bool IsHighlighted
    {
        get => (bool)GetValue(IsHighlightedProperty);
    }

    /// <summary>Gets a value indicating whether is pressed applies.</summary>
    public bool IsPressed
    {
        get => (bool)GetValue(IsPressedProperty);
    }

    /// <summary>Gets or sets a value indicating whether is selected applies.</summary>
    public bool IsSelected
    {
        get => (bool)GetValue(IsSelectedProperty);
        set => SetValue(IsSelectedProperty, value);
    }

    /// <summary>Gets or sets the key tip.</summary>
    public string KeyTip
    {
        get => (string)GetValue(KeyTipProperty);
        set => SetValue(KeyTipProperty, value);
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

    /// <summary>Gets the ribbon.</summary>
    public Ribbon Ribbon
    {
        get => (Ribbon)GetValue(RibbonProperty);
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

    /// <summary>Responds to the selected notification.</summary>
    /// <param name="e">The e.</param>
    protected internal virtual void OnSelected(RoutedEventArgs e) => RaiseEvent(e);

    /// <summary>Responds to the unselected notification.</summary>
    /// <param name="e">The e.</param>
    protected internal virtual void OnUnselected(RoutedEventArgs e) => RaiseEvent(e);

    /// <summary>Responds to the activating key tip notification.</summary>
    /// <param name="e">The e.</param>
    protected virtual void OnActivatingKeyTip(ActivatingKeyTipEventArgs e) =>
        throw new NotSupportedException("RibbonGalleryItem.OnActivatingKeyTip is not implemented by RPF yet.");

    /// <summary>Responds to the create automation peer notification.</summary>
    /// <returns>The automation peer.</returns>
    protected override AutomationPeer OnCreateAutomationPeer() => new RibbonGalleryItemAutomationPeer(this);

    /// <summary>Responds to the key tip accessed notification.</summary>
    /// <param name="e">The e.</param>
    protected virtual void OnKeyTipAccessed(KeyTipAccessedEventArgs e) => throw new NotSupportedException("RibbonGalleryItem.OnKeyTipAccessed is not implemented by RPF yet.");
}

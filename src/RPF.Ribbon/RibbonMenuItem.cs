// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;
using System.Windows.Automation.Peers;
using System.Windows.Media;

namespace System.Windows.Controls.Ribbon;

#nullable disable annotations

/// <summary>Represents the ribbon menu item.</summary>
[SuppressMessage("Design", "SST2318", Justification = "Each method raises the routed event carried by its own event data.")]
public class RibbonMenuItem : MenuItem
{
    /// <summary>Identifies the can add to quick access tool bar directly dependency property.</summary>
    public static readonly DependencyProperty CanAddToQuickAccessToolBarDirectlyProperty =
        DependencyProperty.Register(nameof(CanAddToQuickAccessToolBarDirectly), typeof(bool), typeof(RibbonMenuItem));

    /// <summary>Identifies the can user resize horizontally dependency property.</summary>
    public static readonly DependencyProperty CanUserResizeHorizontallyProperty =
        DependencyProperty.Register(nameof(CanUserResizeHorizontally), typeof(bool), typeof(RibbonMenuItem));

    /// <summary>Identifies the can user resize vertically dependency property.</summary>
    public static readonly DependencyProperty CanUserResizeVerticallyProperty = DependencyProperty.Register(nameof(CanUserResizeVertically), typeof(bool), typeof(RibbonMenuItem));

    /// <summary>Identifies the checked background dependency property.</summary>
    public static readonly DependencyProperty CheckedBackgroundProperty = DependencyProperty.Register(nameof(CheckedBackground), typeof(Brush), typeof(RibbonMenuItem));

    /// <summary>Identifies the checked border brush dependency property.</summary>
    public static readonly DependencyProperty CheckedBorderBrushProperty = DependencyProperty.Register(nameof(CheckedBorderBrush), typeof(Brush), typeof(RibbonMenuItem));

    /// <summary>Identifies the drop down height dependency property.</summary>
    public static readonly DependencyProperty DropDownHeightProperty = DependencyProperty.Register(nameof(DropDownHeight), typeof(double), typeof(RibbonMenuItem));

    /// <summary>Identifies the has gallery dependency property.</summary>
    public static readonly DependencyProperty HasGalleryProperty;

    /// <summary>Identifies the image source dependency property.</summary>
    public static readonly DependencyProperty ImageSourceProperty = DependencyProperty.Register(nameof(ImageSource), typeof(ImageSource), typeof(RibbonMenuItem));

    /// <summary>Identifies the is drop down positioned left dependency property.</summary>
    public static readonly DependencyProperty IsDropDownPositionedLeftProperty;

    /// <summary>Identifies the key tip dependency property.</summary>
    public static readonly DependencyProperty KeyTipProperty = DependencyProperty.Register(nameof(KeyTip), typeof(string), typeof(RibbonMenuItem));

    /// <summary>Identifies the mouse over background dependency property.</summary>
    public static readonly DependencyProperty MouseOverBackgroundProperty = DependencyProperty.Register(nameof(MouseOverBackground), typeof(Brush), typeof(RibbonMenuItem));

    /// <summary>Identifies the mouse over border brush dependency property.</summary>
    public static readonly DependencyProperty MouseOverBorderBrushProperty = DependencyProperty.Register(nameof(MouseOverBorderBrush), typeof(Brush), typeof(RibbonMenuItem));

    /// <summary>Identifies the pressed background dependency property.</summary>
    public static readonly DependencyProperty PressedBackgroundProperty = DependencyProperty.Register(nameof(PressedBackground), typeof(Brush), typeof(RibbonMenuItem));

    /// <summary>Identifies the pressed border brush dependency property.</summary>
    public static readonly DependencyProperty PressedBorderBrushProperty = DependencyProperty.Register(nameof(PressedBorderBrush), typeof(Brush), typeof(RibbonMenuItem));

    /// <summary>Identifies the quick access tool bar id dependency property.</summary>
    public static readonly DependencyProperty QuickAccessToolBarIdProperty = DependencyProperty.Register(nameof(QuickAccessToolBarId), typeof(object), typeof(RibbonMenuItem));

    /// <summary>Identifies the quick access tool bar image source dependency property.</summary>
    public static readonly DependencyProperty QuickAccessToolBarImageSourceProperty =
        DependencyProperty.Register(nameof(QuickAccessToolBarImageSource), typeof(ImageSource), typeof(RibbonMenuItem));

    /// <summary>Identifies the ribbon dependency property.</summary>
    public static readonly DependencyProperty RibbonProperty;

    /// <summary>Identifies the tool tip description dependency property.</summary>
    public static readonly DependencyProperty ToolTipDescriptionProperty = DependencyProperty.Register(nameof(ToolTipDescription), typeof(string), typeof(RibbonMenuItem));

    /// <summary>Identifies the tool tip footer description dependency property.</summary>
    public static readonly DependencyProperty ToolTipFooterDescriptionProperty =
        DependencyProperty.Register(nameof(ToolTipFooterDescription), typeof(string), typeof(RibbonMenuItem));

    /// <summary>Identifies the tool tip footer image source dependency property.</summary>
    public static readonly DependencyProperty ToolTipFooterImageSourceProperty =
        DependencyProperty.Register(nameof(ToolTipFooterImageSource), typeof(ImageSource), typeof(RibbonMenuItem));

    /// <summary>Identifies the tool tip footer title dependency property.</summary>
    public static readonly DependencyProperty ToolTipFooterTitleProperty = DependencyProperty.Register(nameof(ToolTipFooterTitle), typeof(string), typeof(RibbonMenuItem));

    /// <summary>Identifies the tool tip image source dependency property.</summary>
    public static readonly DependencyProperty ToolTipImageSourceProperty = DependencyProperty.Register(nameof(ToolTipImageSource), typeof(ImageSource), typeof(RibbonMenuItem));

    /// <summary>Identifies the tool tip title dependency property.</summary>
    public static readonly DependencyProperty ToolTipTitleProperty = DependencyProperty.Register(nameof(ToolTipTitle), typeof(string), typeof(RibbonMenuItem));

    /// <summary>
    /// Identifies the property that tells whether the item, or a gallery in the item, is the current selection of the ribbon menu. The change
    /// callback and the use of the property are part of the port of the menu item, which is not ported yet.
    /// </summary>
    internal static readonly DependencyProperty RibbonIsSelectedProperty =
        DependencyProperty.Register("RibbonIsSelected", typeof(bool), typeof(RibbonMenuItem), new FrameworkPropertyMetadata(false));

    /// <summary>Stores the key that writes the has gallery dependency property.</summary>
    private static readonly DependencyPropertyKey HasGalleryPropertyKey =
        DependencyProperty.RegisterReadOnly(nameof(HasGallery), typeof(bool), typeof(RibbonMenuItem), new(default(bool)));

    /// <summary>Stores the key that writes the is drop down positioned left dependency property.</summary>
    private static readonly DependencyPropertyKey IsDropDownPositionedLeftPropertyKey =
        DependencyProperty.RegisterReadOnly(nameof(IsDropDownPositionedLeft), typeof(bool), typeof(RibbonMenuItem), new(default(bool)));

    /// <summary>Stores the key that writes the ribbon dependency property.</summary>
    private static readonly DependencyPropertyKey RibbonPropertyKey =
        DependencyProperty.RegisterReadOnly(nameof(Ribbon), typeof(Ribbon), typeof(RibbonMenuItem), new(default(Ribbon)));

    /// <summary>Initializes static members of the <see cref="RibbonMenuItem"/> class.</summary>
    static RibbonMenuItem()
    {
        HasGalleryProperty = HasGalleryPropertyKey.DependencyProperty;
        IsDropDownPositionedLeftProperty = IsDropDownPositionedLeftPropertyKey.DependencyProperty;
        RibbonProperty = RibbonPropertyKey.DependencyProperty;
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

    /// <summary>Gets or sets the drop down height.</summary>
    public double DropDownHeight
    {
        get => (double)GetValue(DropDownHeightProperty);
        set => SetValue(DropDownHeightProperty, value);
    }

    /// <summary>Gets a value indicating whether has gallery applies.</summary>
    public bool HasGallery
    {
        get => (bool)GetValue(HasGalleryProperty);
    }

    /// <summary>Gets or sets the image source.</summary>
    public ImageSource ImageSource
    {
        get => (ImageSource)GetValue(ImageSourceProperty);
        set => SetValue(ImageSourceProperty, value);
    }

    /// <summary>Gets a value indicating whether is drop down positioned left applies.</summary>
    public bool IsDropDownPositionedLeft
    {
        get => (bool)GetValue(IsDropDownPositionedLeftProperty);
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

    /// <summary>Gets or sets the quick access tool bar id.</summary>
    public object QuickAccessToolBarId
    {
        get => GetValue(QuickAccessToolBarIdProperty);
        set => SetValue(QuickAccessToolBarIdProperty, value);
    }

    /// <summary>Gets or sets the quick access tool bar image source.</summary>
    public ImageSource QuickAccessToolBarImageSource
    {
        get => (ImageSource)GetValue(QuickAccessToolBarImageSourceProperty);
        set => SetValue(QuickAccessToolBarImageSourceProperty, value);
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

    /// <summary>Gets or sets the panel that hosts the items, recorded by the panel itself.</summary>
    internal Primitives.RibbonMenuItemsPanel InternalItemsHost { get; set; }

    /// <summary>
    /// Closes the submenu when the left key is pressed in it. The conditions of WPF, which depend on the popup of the item, are part of the port of the
    /// menu item, which is not ported yet: until then the submenu is closed whenever it is open.
    /// </summary>
    /// <param name="originalSource">The element that got the key.</param>
    /// <returns>True when the key was handled.</returns>
    internal bool HandleLeftKeyDown(DependencyObject originalSource)
    {
        if (originalSource is null || !IsSubmenuOpen)
        {
            return false;
        }

        _ = Focus();
        IsSubmenuOpen = false;
        return true;
    }

    /// <summary>Responds to the activating key tip notification.</summary>
    /// <param name="e">The e.</param>
    protected virtual void OnActivatingKeyTip(ActivatingKeyTipEventArgs e) => throw new NotSupportedException("RibbonMenuItem.OnActivatingKeyTip is not implemented by RPF yet.");

    /// <summary>Responds to the create automation peer notification.</summary>
    /// <returns>The automation peer.</returns>
    protected override AutomationPeer OnCreateAutomationPeer() => new RibbonMenuItemAutomationPeer(this);

    /// <summary>Responds to the key tip accessed notification.</summary>
    /// <param name="e">The e.</param>
    protected virtual void OnKeyTipAccessed(KeyTipAccessedEventArgs e) => throw new NotSupportedException("RibbonMenuItem.OnKeyTipAccessed is not implemented by RPF yet.");
}

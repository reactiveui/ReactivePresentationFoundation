// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Windows.Controls.Ribbon/Microsoft/Windows/Controls/Ribbon/RibbonSplitMenuItem.cs.
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;

namespace System.Windows.Controls.Ribbon;

#nullable disable annotations

/// <summary>
/// A menu item of the ribbon whose header is a button of its own and whose submenu opens from an arrow beside it, so the item can be clicked or checked
/// and open its submenu independently.
/// </summary>
[TemplatePart(Name = ArrowButtonTemplatePart, Type = typeof(RibbonToggleButton))]
[TemplatePart(Name = HeaderButtonTemplatePart, Type = typeof(RibbonButton))]
[TemplatePart(Name = SideBarBorderTemplatePartName, Type = typeof(Border))]
public partial class RibbonSplitMenuItem : RibbonMenuItem
{
    /// <summary>Identifies the <see cref="DropDownToolTipTitle"/> dependency property.</summary>
    public static readonly DependencyProperty DropDownToolTipTitleProperty =
        RibbonSplitButton.DropDownToolTipTitleProperty.AddOwner(typeof(RibbonSplitMenuItem), new FrameworkPropertyMetadata(OnDropDownToolTipPropertyChanged));

    /// <summary>Identifies the <see cref="DropDownToolTipDescription"/> dependency property.</summary>
    public static readonly DependencyProperty DropDownToolTipDescriptionProperty =
        RibbonSplitButton.DropDownToolTipDescriptionProperty.AddOwner(typeof(RibbonSplitMenuItem), new FrameworkPropertyMetadata(OnDropDownToolTipPropertyChanged));

    /// <summary>Identifies the <see cref="DropDownToolTipImageSource"/> dependency property.</summary>
    public static readonly DependencyProperty DropDownToolTipImageSourceProperty =
        RibbonSplitButton.DropDownToolTipImageSourceProperty.AddOwner(typeof(RibbonSplitMenuItem), new FrameworkPropertyMetadata(OnDropDownToolTipPropertyChanged));

    /// <summary>Identifies the <see cref="DropDownToolTipFooterTitle"/> dependency property.</summary>
    public static readonly DependencyProperty DropDownToolTipFooterTitleProperty =
        RibbonSplitButton.DropDownToolTipFooterTitleProperty.AddOwner(typeof(RibbonSplitMenuItem), new FrameworkPropertyMetadata(OnDropDownToolTipPropertyChanged));

    /// <summary>Identifies the <see cref="DropDownToolTipFooterDescription"/> dependency property.</summary>
    public static readonly DependencyProperty DropDownToolTipFooterDescriptionProperty =
        RibbonSplitButton.DropDownToolTipFooterDescriptionProperty.AddOwner(typeof(RibbonSplitMenuItem), new FrameworkPropertyMetadata(OnDropDownToolTipPropertyChanged));

    /// <summary>Identifies the <see cref="DropDownToolTipFooterImageSource"/> dependency property.</summary>
    public static readonly DependencyProperty DropDownToolTipFooterImageSourceProperty =
        RibbonSplitButton.DropDownToolTipFooterImageSourceProperty.AddOwner(typeof(RibbonSplitMenuItem), new FrameworkPropertyMetadata(OnDropDownToolTipPropertyChanged));

    /// <summary>Identifies the <see cref="HeaderQuickAccessToolBarId"/> dependency property.</summary>
    public static readonly DependencyProperty HeaderQuickAccessToolBarIdProperty = RibbonSplitButton.HeaderQuickAccessToolBarIdProperty.AddOwner(typeof(RibbonSplitMenuItem));

    /// <summary>Identifies the <see cref="HeaderKeyTip"/> dependency property.</summary>
    public static readonly DependencyProperty HeaderKeyTipProperty = RibbonSplitButton.HeaderKeyTipProperty.AddOwner(typeof(RibbonSplitMenuItem));

    /// <summary>The name of the template part that is the button of the header.</summary>
    private const string HeaderButtonTemplatePart = "PART_HeaderButton";

    /// <summary>The name of the template part that is the toggle button that opens the submenu.</summary>
    private const string ArrowButtonTemplatePart = "PART_ArrowToggleButton";

    /// <summary>The name of the border behind the header button, which shows the highlight of the left part.</summary>
    private const string HighlightLeftBorderName = "HighlightLeftBorder";

    /// <summary>The name of the border behind the arrow button, which shows the highlight of the right part.</summary>
    private const string HighlightRightBorderName = "HighlightRightBorder";

    /// <summary>A private read/write property that follows the pressed state of the header button, which swallows the mouse down that presses the item.</summary>
    private static readonly DependencyProperty IsPressedInternalProperty =
        DependencyProperty.Register(nameof(IsPressedInternal), typeof(bool), typeof(RibbonSplitMenuItem), new FrameworkPropertyMetadata(false, OnIsPressedInternalChanged));

    /// <summary>The button of the header whose click clicks the item.</summary>
    private ButtonBase _headerButton;

    /// <summary>The toggle button that opens the submenu.</summary>
    private RibbonToggleButton _partArrowButton;

    /// <summary>The button of the header the pressed state follows.</summary>
    private ButtonBase _partHeaderButton;

    /// <summary>The border behind the header button.</summary>
    private Border _highlightLeftBorder;

    /// <summary>The border behind the arrow button.</summary>
    private Border _highlightRightBorder;

    /// <summary>Initializes static members of the <see cref="RibbonSplitMenuItem"/> class.</summary>
    static RibbonSplitMenuItem()
    {
        var ownerType = typeof(RibbonSplitMenuItem);
        DefaultStyleKeyProperty.OverrideMetadata(ownerType, new FrameworkPropertyMetadata(ownerType));
        BorderThicknessProperty.OverrideMetadata(ownerType, new FrameworkPropertyMetadata(default(Thickness), OnBorderThicknessChanged));
        IsCheckedProperty.OverrideMetadata(ownerType, new FrameworkPropertyMetadata(OnIsCheckedChanged));
        DefaultControlStyle.RegisterStyle(ownerType, CreateDefaultStyle());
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

    /// <summary>Gets the toggle button that opens the submenu.</summary>
    internal RibbonToggleButton ArrowToggleButton => _partArrowButton;

    /// <summary>Gets the button of the header.</summary>
    internal ButtonBase HeaderButton => _partHeaderButton;

    /// <summary>Gets a value indicating whether the item opens a submenu: it has items, whether or not it is checkable.</summary>
    internal override bool CanOpenSubMenu => HasItems;

    /// <summary>
    /// Gets a value indicating whether the item is enabled as far as the element itself is concerned. The command does not disable the whole item: the header
    /// button follows the command and shows its own state.
    /// </summary>
    protected override bool IsEnabledCore => true;

    /// <summary>Gets or sets the pressed state the header button reports.</summary>
    private bool IsPressedInternal
    {
        get => (bool)GetValue(IsPressedInternalProperty);
        set => SetValue(IsPressedInternalProperty, value);
    }

    /// <summary>Finds the parts of the template and gives them what depends on the item.</summary>
    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        _headerButton?.Click -= OnHeaderClicked;
        _headerButton = GetTemplateChild(HeaderButtonTemplatePart) as ButtonBase;
        _headerButton?.Click += OnHeaderClicked;
        _partArrowButton = GetTemplateChild(ArrowButtonTemplatePart) as RibbonToggleButton;
        _highlightLeftBorder = GetTemplateChild(HighlightLeftBorderName) as Border;
        _highlightRightBorder = GetTemplateChild(HighlightRightBorderName) as Border;
        SetIsPressedBinding();
        SetBorderThickness();
    }

    /// <summary>Keeps the popups above open when the arrow is clicked.</summary>
    /// <param name="e">The event data.</param>
    internal override void OnDismissPopup(RibbonDismissPopupEventArgs e)
    {
        if (ReferenceEquals(e.OriginalSource, _partArrowButton))
        {
            // Clicking on the arrow should not dismiss the parent popup.
            e.Handled = true;
            return;
        }

        base.OnDismissPopup(e);
    }

    /// <summary>Fires the command on Enter instead of opening the submenu.</summary>
    /// <param name="e">The event data.</param>
    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (HasItems && e.Key == Key.Enter)
        {
            OnClick();
            e.Handled = true;
            return;
        }

        base.OnKeyDown(e);
    }

    /// <summary>Places the key tip of the item at its arrow, and the key tip of the header at the side bar.</summary>
    /// <param name="e">The event data.</param>
    protected override void OnActivatingKeyTip(ActivatingKeyTipEventArgs e)
    {
        if (ReferenceEquals(e.OriginalSource, this))
        {
            if (!CanOpenSubMenu)
            {
                e.KeyTipVisibility = Visibility.Collapsed;
                return;
            }

            e.KeyTipHorizontalPlacement = KeyTipHorizontalPlacement.KeyTipCenterAtTargetCenter;
            e.KeyTipVerticalPlacement = KeyTipVerticalPlacement.KeyTipTopAtTargetCenter;
            e.KeyTipHorizontalOffset = 0;
            e.KeyTipVerticalOffset = 0;
            e.PlacementTarget = ArrowToggleButton;
            return;
        }

        if (!ReferenceEquals(e.OriginalSource, HeaderButton))
        {
            return;
        }

        e.KeyTipHorizontalPlacement = KeyTipHorizontalPlacement.KeyTipLeftAtTargetCenter;
        e.KeyTipVerticalPlacement = KeyTipVerticalPlacement.KeyTipTopAtTargetCenter;
        e.KeyTipHorizontalOffset = 0;
        e.KeyTipVerticalOffset = 0;
        e.PlacementTarget = SideBarBorder;
    }

    /// <summary>Opens the submenu and moves into it when the key tip of the item is accessed; the key tip of the header is handled by the header button.</summary>
    /// <param name="e">The event data.</param>
    protected override void OnKeyTipAccessed(KeyTipAccessedEventArgs e)
    {
        if (!ReferenceEquals(e.OriginalSource, this))
        {
            return;
        }

        e.Handled = true;
        if (!CanOpenSubMenu)
        {
            return;
        }

        FocusOrSelect();
        IsSubmenuOpen = true;
        _ = RibbonHelper.NavigateToNextMenuItemOrGallery(this, -1, BringIndexIntoView);
        if (RibbonHelper.TryGetChild(Popup) is not { } popupChild)
        {
            return;
        }

        KeyTipService.SetIsKeyTipScope(popupChild, true);
        e.TargetKeyTipScope = popupChild;
    }

    /// <summary>Coerces the tooltip of the arrow button when a property of its tooltip changes.</summary>
    /// <param name="d">The item.</param>
    /// <param name="e">The event data.</param>
    private static void OnDropDownToolTipPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ((RibbonSplitMenuItem)d)._partArrowButton?.CoerceValue(ToolTipProperty);

    /// <summary>Follows the checked state in the header button when it is a toggle button.</summary>
    /// <param name="d">The item.</param>
    /// <param name="e">The event data.</param>
    private static void OnIsCheckedChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not RibbonSplitMenuItem { _headerButton: RibbonToggleButton toggleButton } splitMenuItem)
        {
            return;
        }

        toggleButton.IsChecked = splitMenuItem.IsChecked;
    }

    /// <summary>Gives the item the pressed state of the header button.</summary>
    /// <param name="sender">The item.</param>
    /// <param name="e">The event data.</param>
    private static void OnIsPressedInternalChanged(DependencyObject sender, DependencyPropertyChangedEventArgs e)
    {
        var splitMenuItem = (RibbonSplitMenuItem)sender;
        splitMenuItem.IsPressed = splitMenuItem.IsPressedInternal;
    }

    /// <summary>Gives the highlight borders the border thickness of the item when it changes.</summary>
    /// <param name="sender">The item.</param>
    /// <param name="e">The event data.</param>
    private static void OnBorderThicknessChanged(DependencyObject sender, DependencyPropertyChangedEventArgs e) => ((RibbonSplitMenuItem)sender).SetBorderThickness();

    /// <summary>Clicks the item when the header button was clicked.</summary>
    /// <param name="sender">The header button.</param>
    /// <param name="e">The event data.</param>
    private void OnHeaderClicked(object sender, RoutedEventArgs e) => OnClick();

    /// <summary>Makes the item pressed while the header button is pressed.</summary>
    private void SetIsPressedBinding()
    {
        if (_partHeaderButton is not null)
        {
            BindingOperations.ClearBinding(this, IsPressedInternalProperty);
        }

        _partHeaderButton = GetTemplateChild(HeaderButtonTemplatePart) as ButtonBase;

        // The header button swallows the mouse down, so the item does not become pressed by itself.
        if (_partHeaderButton is null)
        {
            return;
        }

        _ = SetBinding(IsPressedInternalProperty, new Binding(nameof(IsPressed)) { Source = _partHeaderButton });
    }

    /// <summary>Gives the left border no right edge and the right border no left edge.</summary>
    private void SetBorderThickness()
    {
        _highlightLeftBorder?.BorderThickness = new(BorderThickness.Left, BorderThickness.Top, 0, BorderThickness.Bottom);
        _highlightRightBorder?.BorderThickness = new(0, BorderThickness.Top, BorderThickness.Right, BorderThickness.Bottom);
    }
}

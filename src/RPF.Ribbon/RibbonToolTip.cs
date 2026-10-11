// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Windows.Controls.Ribbon/Microsoft/Windows/Controls/Ribbon/RibbonToolTip.cs.
using System.Windows.Automation.Peers;
using System.Windows.Controls.Primitives;
using System.Windows.Media;

namespace System.Windows.Controls.Ribbon;

#nullable disable annotations

/// <summary>
/// The tooltip of a ribbon control: a title, a description and an image, and a footer with the same three. The tooltip of a control in
/// a ribbon group opens below the ribbon instead of at the mouse pointer.
/// </summary>
public partial class RibbonToolTip : ToolTip
{
    /// <summary>Identifies the <see cref="Ribbon"/> dependency property.</summary>
    public static readonly DependencyProperty RibbonProperty = RibbonControlService.RibbonProperty.AddOwner(typeof(RibbonToolTip));

    /// <summary>Identifies the <see cref="Title"/> dependency property.</summary>
    public static readonly DependencyProperty TitleProperty =
        DependencyProperty.Register(nameof(Title), typeof(string), typeof(RibbonToolTip), new FrameworkPropertyMetadata(OnToolTipHeaderPropertyChanged));

    /// <summary>Identifies the <see cref="Description"/> dependency property.</summary>
    public static readonly DependencyProperty DescriptionProperty =
        DependencyProperty.Register(nameof(Description), typeof(string), typeof(RibbonToolTip), new FrameworkPropertyMetadata(OnToolTipHeaderPropertyChanged));

    /// <summary>Identifies the <see cref="ImageSource"/> dependency property.</summary>
    public static readonly DependencyProperty ImageSourceProperty =
        DependencyProperty.Register(nameof(ImageSource), typeof(ImageSource), typeof(RibbonToolTip), new FrameworkPropertyMetadata(OnToolTipHeaderPropertyChanged));

    /// <summary>Identifies the <see cref="HasHeader"/> dependency property.</summary>
    public static readonly DependencyProperty HasHeaderProperty;

    /// <summary>Identifies the <see cref="FooterTitle"/> dependency property.</summary>
    public static readonly DependencyProperty FooterTitleProperty =
        DependencyProperty.Register(nameof(FooterTitle), typeof(string), typeof(RibbonToolTip), new UIPropertyMetadata(OnToolTipFooterPropertyChanged));

    /// <summary>Identifies the <see cref="FooterDescription"/> dependency property.</summary>
    public static readonly DependencyProperty FooterDescriptionProperty =
        DependencyProperty.Register(nameof(FooterDescription), typeof(string), typeof(RibbonToolTip), new UIPropertyMetadata(OnToolTipFooterPropertyChanged));

    /// <summary>Identifies the <see cref="FooterImageSource"/> dependency property.</summary>
    public static readonly DependencyProperty FooterImageSourceProperty =
        DependencyProperty.Register(nameof(FooterImageSource), typeof(ImageSource), typeof(RibbonToolTip), new UIPropertyMetadata(OnToolTipFooterPropertyChanged));

    /// <summary>Identifies the <see cref="HasFooter"/> dependency property.</summary>
    public static readonly DependencyProperty HasFooterProperty;

    /// <summary>Identifies the <see cref="IsPlacementTargetInRibbonGroup"/> dependency property.</summary>
    public static readonly DependencyProperty IsPlacementTargetInRibbonGroupProperty;

    /// <summary>The key of the <see cref="HasHeader"/> dependency property.</summary>
    private static readonly DependencyPropertyKey HasHeaderPropertyKey =
        DependencyProperty.RegisterReadOnly(nameof(HasHeader), typeof(bool), typeof(RibbonToolTip), new UIPropertyMetadata(false));

    /// <summary>The key of the <see cref="HasFooter"/> dependency property.</summary>
    private static readonly DependencyPropertyKey HasFooterPropertyKey =
        DependencyProperty.RegisterReadOnly(nameof(HasFooter), typeof(bool), typeof(RibbonToolTip), new UIPropertyMetadata(false));

    /// <summary>The key of the <see cref="IsPlacementTargetInRibbonGroup"/> dependency property.</summary>
    private static readonly DependencyPropertyKey IsPlacementTargetInRibbonGroupPropertyKey =
        DependencyProperty.RegisterReadOnly(nameof(IsPlacementTargetInRibbonGroup), typeof(bool), typeof(RibbonToolTip), new UIPropertyMetadata(false));

    /// <summary>The popup the tooltip is shown in, once it was found.</summary>
    private Popup _popup;

    /// <summary>Initializes static members of the <see cref="RibbonToolTip"/> class.</summary>
    static RibbonToolTip()
    {
        var ownerType = typeof(RibbonToolTip);
        HasHeaderProperty = HasHeaderPropertyKey.DependencyProperty;
        HasFooterProperty = HasFooterPropertyKey.DependencyProperty;
        IsPlacementTargetInRibbonGroupProperty = IsPlacementTargetInRibbonGroupPropertyKey.DependencyProperty;
        DefaultStyleKeyProperty.OverrideMetadata(ownerType, new FrameworkPropertyMetadata(ownerType));
        IsOpenProperty.OverrideMetadata(ownerType, new FrameworkPropertyMetadata(null, CoerceIsOpen));
        PlacementTargetProperty.OverrideMetadata(ownerType, new FrameworkPropertyMetadata(OnPlacementTargetPropertyChanged));
        DefaultControlStyle.RegisterStyle(ownerType, CreateDefaultStyle());
    }

    /// <summary>Initializes a new instance of the <see cref="RibbonToolTip"/> class.</summary>
    public RibbonToolTip()
    {
        Loaded += OnLoaded;
        CustomPopupPlacementCallback = PlaceRibbonToolTip;
    }

    /// <summary>Gets the ribbon of the control the tooltip is shown for.</summary>
    public Ribbon Ribbon
    {
        get => RibbonControlService.GetRibbon(this);
        private set => RibbonControlService.SetRibbon(this, value);
    }

    /// <summary>Gets or sets the title of the tooltip.</summary>
    public string Title
    {
        get => (string)GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    /// <summary>Gets or sets the description below the title.</summary>
    public string Description
    {
        get => (string)GetValue(DescriptionProperty);
        set => SetValue(DescriptionProperty, value);
    }

    /// <summary>Gets or sets the image beside the description.</summary>
    public ImageSource ImageSource
    {
        get => (ImageSource)GetValue(ImageSourceProperty);
        set => SetValue(ImageSourceProperty, value);
    }

    /// <summary>Gets a value indicating whether the tooltip has a title, a description or an image.</summary>
    public bool HasHeader
    {
        get => (bool)GetValue(HasHeaderProperty);
        internal set => SetValue(HasHeaderPropertyKey, value);
    }

    /// <summary>Gets or sets the title of the footer.</summary>
    public string FooterTitle
    {
        get => (string)GetValue(FooterTitleProperty);
        set => SetValue(FooterTitleProperty, value);
    }

    /// <summary>Gets or sets the description in the footer.</summary>
    public string FooterDescription
    {
        get => (string)GetValue(FooterDescriptionProperty);
        set => SetValue(FooterDescriptionProperty, value);
    }

    /// <summary>Gets or sets the image in the footer.</summary>
    public ImageSource FooterImageSource
    {
        get => (ImageSource)GetValue(FooterImageSourceProperty);
        set => SetValue(FooterImageSourceProperty, value);
    }

    /// <summary>Gets a value indicating whether the footer has a title, a description or an image.</summary>
    public bool HasFooter
    {
        get => (bool)GetValue(HasFooterProperty);
        internal set => SetValue(HasFooterPropertyKey, value);
    }

    /// <summary>Gets a value indicating whether the tooltip is shown for a control inside a ribbon group, which places it below the ribbon.</summary>
    public bool IsPlacementTargetInRibbonGroup
    {
        get => (bool)GetValue(IsPlacementTargetInRibbonGroupProperty);
        internal set => SetValue(IsPlacementTargetInRibbonGroupPropertyKey, value);
    }

    /// <inheritdoc/>
    protected override AutomationPeer OnCreateAutomationPeer() => new RibbonToolTipAutomationPeer(this);

    /// <summary>Takes the ribbon of the new placement target.</summary>
    /// <param name="d">The tooltip.</param>
    /// <param name="e">The change.</param>
    private static void OnPlacementTargetPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ((RibbonToolTip)d).Ribbon = e.NewValue is UIElement target ? RibbonControlService.GetRibbon(target) : null;

    /// <summary>Updates whether the tooltip has a header.</summary>
    /// <param name="d">The tooltip.</param>
    /// <param name="e">The change.</param>
    private static void OnToolTipHeaderPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var toolTip = (RibbonToolTip)d;
        toolTip.HasHeader = !string.IsNullOrEmpty(toolTip.Title) || !string.IsNullOrEmpty(toolTip.Description) || toolTip.ImageSource is not null;
    }

    /// <summary>Updates whether the tooltip has a footer.</summary>
    /// <param name="d">The tooltip.</param>
    /// <param name="e">The change.</param>
    private static void OnToolTipFooterPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var toolTip = (RibbonToolTip)d;
        toolTip.HasFooter = !string.IsNullOrEmpty(toolTip.FooterTitle) || !string.IsNullOrEmpty(toolTip.FooterDescription) || toolTip.FooterImageSource is not null;
    }

    /// <summary>Finds out, when the tooltip is about to open, whether its placement target is inside a ribbon group.</summary>
    /// <param name="d">The tooltip.</param>
    /// <param name="value">Whether the tooltip is to be open.</param>
    /// <returns>The same value.</returns>
    private static object CoerceIsOpen(DependencyObject d, object value)
    {
        if (value is not true)
        {
            return value;
        }

        var toolTip = (RibbonToolTip)d;
        var placementTarget = toolTip.PlacementTarget;
        var ribbonGroup = FindRibbonGroup(placementTarget);
        var isToolTipForRibbonGroup = ribbonGroup is not null &&
            (ReferenceEquals(placementTarget, ribbonGroup) ||
                (VisualTreeHelper.GetChildrenCount(ribbonGroup) > 0 && ReferenceEquals(placementTarget, VisualTreeHelper.GetChild(ribbonGroup, 0))));
        toolTip.IsPlacementTargetInRibbonGroup =
            ribbonGroup is not null && (!isToolTipForRibbonGroup || !RibbonControlService.GetIsInQuickAccessToolBar(ribbonGroup));
        return value;
    }

    /// <summary>Finds the ribbon group an element is in, also when the element is in the popup of a collapsed group.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The ribbon group; null when the element is in none.</returns>
    private static RibbonGroup FindRibbonGroup(DependencyObject element)
    {
        while (element is not null)
        {
            if (element is RibbonGroup ribbonGroup)
            {
                return ribbonGroup;
            }

            if (VisualTreeHelper.GetParent(element) is not { } visualParent)
            {
                return (LogicalTreeHelper.GetParent(element) as Popup)?.TemplatedParent as RibbonGroup;
            }

            element = visualParent;
        }

        return null;
    }

    /// <summary>Places the tooltip below its target, or below the ribbon for a target in a ribbon group, and above when there is no room below.</summary>
    /// <param name="popupSize">The size of the tooltip.</param>
    /// <param name="targetSize">The size of the placement target.</param>
    /// <param name="offset">The offset of the popup, which is not used.</param>
    /// <returns>The preferred placement followed by the fallback.</returns>
    private CustomPopupPlacement[] PlaceRibbonToolTip(Size popupSize, Size targetSize, Point offset)
    {
        var belowOffsetY = 0.0;
        var aboveOffsetY = 0.0;
        var offsetX = FlowDirection == FlowDirection.LeftToRight ? 0.0 : -popupSize.Width;
        if (IsPlacementTargetInRibbonGroup)
        {
            PlaceOutsideRibbon(popupSize, ref belowOffsetY, ref aboveOffsetY);
        }
        else if (PlacementTarget is FrameworkElement)
        {
            belowOffsetY = targetSize.Height;
            aboveOffsetY = -popupSize.Height;
        }

        return [new(new(offsetX, belowOffsetY), PopupPrimaryAxis.Horizontal), new(new(offsetX, aboveOffsetY), PopupPrimaryAxis.Horizontal)];
    }

    /// <summary>Computes the vertical offsets that put the tooltip below or above the ribbon of its placement target.</summary>
    /// <param name="popupSize">The size of the tooltip.</param>
    /// <param name="belowOffsetY">The offset from the target to the place below the ribbon.</param>
    /// <param name="aboveOffsetY">The offset from the target to the place above the ribbon.</param>
    private void PlaceOutsideRibbon(Size popupSize, ref double belowOffsetY, ref double aboveOffsetY)
    {
        if (PlacementTarget is not { } placementTarget)
        {
            return;
        }

        Ribbon ribbon = null;
        DependencyObject rootElement = null;
        for (DependencyObject element = placementTarget; element is not null && ribbon is null; element = VisualTreeHelper.GetParent(element))
        {
            ribbon = element as Ribbon;
            rootElement = ribbon is null ? element : rootElement;
        }

        // Without a ribbon the root of the tree stands in for it, with a gap of one pixel.
        var additionalOffset = ribbon is null ? 1.0 : 0.0;
        if ((ribbon ?? rootElement as FrameworkElement) is not { } reference || reference.TransformToDescendant(placementTarget) is not MatrixTransform transform)
        {
            return;
        }

        var transformGroup = new GeneralTransformGroup();
        transformGroup.Children.Add(transform);
        transformGroup.Children.Add(new MatrixTransform(RibbonHelper.GetTransformToDevice(reference)));
        _ = transformGroup.TryTransform(default, out var leftTop);
        _ = transformGroup.TryTransform(new(reference.ActualWidth, reference.ActualHeight), out var rightBottom);
        belowOffsetY = rightBottom.Y + additionalOffset;
        aboveOffsetY = leftTop.Y - popupSize.Height - additionalOffset;
    }

    /// <summary>Finds the popup of the tooltip, to fade it in and out.</summary>
    /// <param name="sender">The tooltip.</param>
    /// <param name="e">The event data.</param>
    private void OnLoaded(object sender, RoutedEventArgs e) => RibbonHelper.FindAndHookPopup(this, ref _popup);
}

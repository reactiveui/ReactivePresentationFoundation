// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Windows.Controls.Ribbon/Microsoft/Windows/Controls/Ribbon/RibbonHelper.cs.
using System.Windows.Automation;
using System.Windows.Controls.Primitives;

namespace System.Windows.Controls.Ribbon;

#nullable disable annotations

/// <summary>
/// The lists of the properties that are copied to the copy of a control that is added to the quick access toolbar. They are in a type of their own,
/// so that the types of the controls initialize only when a control is copied.
/// </summary>
internal static class RibbonCloneProperties
{
    /// <summary>The automation properties that are copied.</summary>
    internal static readonly IReadOnlyList<DependencyProperty> PeerProperties =
    [
        AutomationProperties.AcceleratorKeyProperty,
        AutomationProperties.AccessKeyProperty,
        AutomationProperties.AutomationIdProperty,
        AutomationProperties.HelpTextProperty,
        AutomationProperties.IsColumnHeaderProperty,
        AutomationProperties.IsRequiredForFormProperty,
        AutomationProperties.IsRowHeaderProperty,
        AutomationProperties.ItemStatusProperty,
        AutomationProperties.ItemTypeProperty,
        AutomationProperties.LabeledByProperty,
        AutomationProperties.NameProperty,
    ];

    /// <summary>The properties of a framework element that are copied.</summary>
    internal static readonly IReadOnlyList<DependencyProperty> FrameworkElementProperties =
    [
        FrameworkElement.DataContextProperty,
        FrameworkElement.BindingGroupProperty,
    ];

    /// <summary>The properties of a control that are copied.</summary>
    internal static readonly IReadOnlyList<DependencyProperty> ControlProperties =
    [
        Control.BackgroundProperty,
        Control.BorderBrushProperty,
        Control.BorderThicknessProperty,
        Control.ForegroundProperty,
        Control.FontFamilyProperty,
        Control.FontSizeProperty,
        Control.FontStretchProperty,
        Control.FontStyleProperty,
        Control.FontWeightProperty,
    ];

    /// <summary>The properties of a content control that are copied.</summary>
    internal static readonly IReadOnlyList<DependencyProperty> ContentControlProperties =
    [
        ContentControl.ContentProperty,
        ContentControl.ContentStringFormatProperty,
        ContentControl.ContentTemplateProperty,
        ContentControl.ContentTemplateSelectorProperty,
    ];

    /// <summary>The properties of a button that are copied.</summary>
    internal static readonly IReadOnlyList<DependencyProperty> ButtonProperties =
    [
        ButtonBase.CommandProperty,
        ButtonBase.CommandParameterProperty,
        ButtonBase.CommandTargetProperty,
    ];

    /// <summary>The properties of a toggle button that are copied.</summary>
    internal static readonly IReadOnlyList<DependencyProperty> ToggleButtonProperties = [ToggleButton.IsCheckedProperty];

    /// <summary>The properties of an items control that are copied.</summary>
    internal static readonly IReadOnlyList<DependencyProperty> ItemsControlProperties =
    [
        ItemsControl.ItemBindingGroupProperty,
        ItemsControl.ItemContainerStyleProperty,
        ItemsControl.ItemContainerStyleSelectorProperty,
        ItemsControl.ItemsPanelProperty,
        ItemsControl.ItemsSourceProperty,
        ItemsControl.ItemStringFormatProperty,
        ItemsControl.ItemTemplateProperty,
        ItemsControl.ItemTemplateSelectorProperty,
        ItemsControl.DisplayMemberPathProperty,
        ItemsControl.AlternationCountProperty,
    ];

    /// <summary>The properties of an items control with a header that are copied.</summary>
    internal static readonly IReadOnlyList<DependencyProperty> HeaderedItemsControlProperties =
    [
        HeaderedItemsControl.HeaderProperty,
        HeaderedItemsControl.HeaderStringFormatProperty,
        HeaderedItemsControl.HeaderTemplateProperty,
        HeaderedItemsControl.HeaderTemplateSelectorProperty,
    ];

    /// <summary>The properties all ribbon controls share that are copied.</summary>
    internal static readonly IReadOnlyList<DependencyProperty> RibbonControlProperties =
    [
        RibbonControlService.LabelProperty,
        RibbonControlService.SmallImageSourceProperty,
        RibbonControlService.LargeImageSourceProperty,
        RibbonControlService.ToolTipTitleProperty,
        RibbonControlService.ToolTipDescriptionProperty,
        RibbonControlService.ToolTipImageSourceProperty,
        RibbonControlService.ToolTipFooterTitleProperty,
        RibbonControlService.ToolTipFooterDescriptionProperty,
        RibbonControlService.ToolTipFooterImageSourceProperty,
        RibbonControlService.QuickAccessToolBarIdProperty,
        RibbonControlService.QuickAccessToolBarControlSizeDefinitionProperty,
        RibbonControlService.CanAddToQuickAccessToolBarDirectlyProperty,
    ];

    /// <summary>The brushes of ribbon controls that are copied.</summary>
    internal static readonly IReadOnlyList<DependencyProperty> RibbonBrushProperties =
    [
        RibbonControlService.MouseOverBackgroundProperty,
        RibbonControlService.MouseOverBorderBrushProperty,
        RibbonControlService.PressedBackgroundProperty,
        RibbonControlService.PressedBorderBrushProperty,
        RibbonControlService.FocusedBackgroundProperty,
        RibbonControlService.FocusedBorderBrushProperty,
        RibbonControlService.CheckedBackgroundProperty,
        RibbonControlService.CheckedBorderBrushProperty,
        RibbonControlService.CornerRadiusProperty,
    ];

    /// <summary>The properties of a ribbon menu button that are copied.</summary>
    internal static readonly IReadOnlyList<DependencyProperty> RibbonMenuButtonProperties =
    [
        RibbonMenuButton.DropDownHeightProperty,
        RibbonMenuButton.CanUserResizeHorizontallyProperty,
        RibbonMenuButton.CanUserResizeVerticallyProperty,
    ];

    /// <summary>The properties of a ribbon split button that are copied.</summary>
    internal static readonly IReadOnlyList<DependencyProperty> RibbonSplitButtonProperties =
    [
        RibbonSplitButton.IsCheckableProperty,
        RibbonSplitButton.IsCheckedProperty,
        RibbonSplitButton.DropDownToolTipTitleProperty,
        RibbonSplitButton.DropDownToolTipDescriptionProperty,
        RibbonSplitButton.DropDownToolTipImageSourceProperty,
        RibbonSplitButton.DropDownToolTipFooterTitleProperty,
        RibbonSplitButton.DropDownToolTipFooterDescriptionProperty,
        RibbonSplitButton.DropDownToolTipFooterImageSourceProperty,
        RibbonSplitButton.HeaderQuickAccessToolBarIdProperty,
        RibbonSplitButton.CommandProperty,
        RibbonSplitButton.CommandParameterProperty,
        RibbonSplitButton.CommandTargetProperty,
        RibbonSplitButton.LabelPositionProperty,
    ];

    /// <summary>The properties of a ribbon menu item that are copied.</summary>
    internal static readonly IReadOnlyList<DependencyProperty> RibbonMenuItemProperties =
    [
        RibbonMenuItem.CommandProperty,
        RibbonMenuItem.CommandParameterProperty,
        RibbonMenuItem.CommandTargetProperty,
        RibbonMenuItem.ImageSourceProperty,
        RibbonMenuItem.QuickAccessToolBarImageSourceProperty,
        RibbonMenuItem.IsCheckableProperty,
        RibbonMenuItem.IsCheckedProperty,
        RibbonMenuItem.CanUserResizeHorizontallyProperty,
        RibbonMenuItem.CanUserResizeVerticallyProperty,
        RibbonMenuItem.DropDownHeightProperty,
        RibbonMenuItem.StaysOpenOnClickProperty,
    ];

    /// <summary>The properties of a ribbon split menu item that are copied.</summary>
    internal static readonly IReadOnlyList<DependencyProperty> RibbonSplitMenuItemProperties =
    [
        RibbonSplitMenuItem.DropDownToolTipTitleProperty,
        RibbonSplitMenuItem.DropDownToolTipDescriptionProperty,
        RibbonSplitMenuItem.DropDownToolTipImageSourceProperty,
        RibbonSplitMenuItem.DropDownToolTipFooterTitleProperty,
        RibbonSplitMenuItem.DropDownToolTipFooterDescriptionProperty,
        RibbonSplitMenuItem.DropDownToolTipFooterImageSourceProperty,
        RibbonSplitMenuItem.HeaderQuickAccessToolBarIdProperty,
    ];

    /// <summary>The properties of a ribbon gallery that are copied.</summary>
    internal static readonly IReadOnlyList<DependencyProperty> RibbonGalleryProperties =
    [
        RibbonGallery.CanUserFilterProperty,
        RibbonGallery.CategoryStyleProperty,
        RibbonGallery.CategoryTemplateProperty,
        RibbonGallery.CommandParameterProperty,
        RibbonGallery.CommandProperty,
        RibbonGallery.CommandTargetProperty,
        RibbonGallery.FilterItemContainerStyleProperty,
        RibbonGallery.FilterItemContainerStyleSelectorProperty,
        RibbonGallery.FilterItemTemplateProperty,
        RibbonGallery.FilterItemTemplateSelectorProperty,
        RibbonGallery.FilterMenuButtonStyleProperty,
        RibbonGallery.FilterPaneContentProperty,
        RibbonGallery.FilterPaneContentTemplateProperty,
        RibbonGallery.GalleryItemStyleProperty,
        RibbonGallery.GalleryItemTemplateProperty,
        RibbonGallery.IsSharedColumnSizeScopeProperty,
        RibbonGallery.IsSynchronizedWithCurrentItemProperty,
        RibbonGallery.MaxColumnCountProperty,
        RibbonGallery.MinColumnCountProperty,
        RibbonGallery.PreviewCommandParameterProperty,
        RibbonGallery.SelectedItemProperty,
        RibbonGallery.SelectedValuePathProperty,
        RibbonGallery.SelectedValueProperty,
    ];

    /// <summary>The properties of a ribbon gallery category that are copied.</summary>
    internal static readonly IReadOnlyList<DependencyProperty> RibbonGalleryCategoryProperties =
    [
        RibbonGalleryCategory.HeaderVisibilityProperty,
        RibbonGalleryCategory.IsSharedColumnSizeScopeProperty,
        RibbonGalleryCategory.MaxColumnCountProperty,
        RibbonGalleryCategory.MinColumnCountProperty,
    ];

    /// <summary>The properties of a ribbon gallery item that are copied.</summary>
    internal static readonly IReadOnlyList<DependencyProperty> RibbonGalleryItemProperties = [RibbonGalleryItem.IsSelectedProperty];

    /// <summary>The properties of a ribbon group that are copied.</summary>
    internal static readonly IReadOnlyList<DependencyProperty> RibbonGroupProperties = [RibbonGroup.GroupSizeDefinitionsProperty];

    /// <summary>The properties of a text box that are copied.</summary>
    internal static readonly IReadOnlyList<DependencyProperty> TextBoxProperties = [TextBox.TextProperty];

    /// <summary>The properties of a ribbon combo box that are copied.</summary>
    internal static readonly IReadOnlyList<DependencyProperty> RibbonComboBoxProperties =
    [
        RibbonComboBox.IsEditableProperty,
        RibbonComboBox.IsReadOnlyProperty,
        RibbonComboBox.StaysOpenOnEditProperty,
        RibbonComboBox.TextProperty,
    ];

    /// <summary>The properties of scrolling that are copied.</summary>
    internal static readonly IReadOnlyList<DependencyProperty> ScrollProperties =
    [
        ScrollViewer.HorizontalScrollBarVisibilityProperty,
        ScrollViewer.VerticalScrollBarVisibilityProperty,
        ScrollViewer.CanContentScrollProperty,
        ScrollViewer.IsDeferredScrollingEnabledProperty,
    ];
}

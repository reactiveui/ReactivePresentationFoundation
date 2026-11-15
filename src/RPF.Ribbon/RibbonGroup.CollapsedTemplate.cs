// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Windows.Controls.Ribbon/Themes/Generic.xaml.
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using Microsoft.Windows.Themes;

namespace System.Windows.Controls.Ribbon;

#nullable disable annotations

/// <content>Builds the template of a collapsed group: a toggle button that opens a popup with the controls of the group.</content>
public partial class RibbonGroup
{
    /// <summary>The number of rows of the grid of the drop down.</summary>
    private const int PopupRows = 2;

    /// <summary>The distance between the drop down and the button.</summary>
    private const double PopupTopMargin = 1.5;

    /// <summary>The space above the items in the drop down.</summary>
    private const double PopupItemsTopMargin = 3.5;

    /// <summary>The margin of the button of a collapsed group.</summary>
    private static readonly Thickness ToggleButtonMargin = new(0, 3, 0, 0);

    /// <summary>The margin of the controls in the drop down.</summary>
    private static readonly Thickness PopupItemsMargin = new(2, PopupItemsTopMargin, 2, 0);

    /// <summary>The margin of the header in the drop down.</summary>
    private static readonly Thickness PopupHeaderMargin = new(2, 0, 2, 1);

    /// <summary>Creates the template of a collapsed group, with the triggers for the disabled state, the shadow, the quick access toolbar and the high contrast colors.</summary>
    /// <returns>The template.</returns>
    private static ControlTemplate CreateCollapsedTemplate()
    {
        var template = new ControlTemplate(typeof(RibbonGroup)) { Factory = CreateCollapsedTemplateTree };
        template.Triggers.Add(TemplateTree.CreateMultiDataTrigger(
            [(SystemParametersProxy.CreateHighContrastBinding(), false), (TemplateTree.SelfBinding(BackgroundProperty), Brushes.Transparent)],
            new Setter(Border.BackgroundProperty, TemplateTree.TemplatedParentBinding(RibbonProperty, BackgroundProperty), PopupBorderName)));
        template.Triggers.Add(TemplateTree.CreateTrigger(IsEnabledProperty, false, new Setter(TextElement.ForegroundProperty, DisabledForeground, MainGridName)));
        template.Triggers.Add(TemplateTree.CreateHighContrastTrigger(
            new Setter(TextElement.ForegroundProperty, new DynamicResourceExtension(SystemColors.MenuTextBrushKey), MainGridName),
            new Setter(Border.BackgroundProperty, Brushes.Transparent, HotBackgroundBorderTemplatePartName),
            new Setter(Popup.PopupAnimationProperty, PopupAnimation.None, PopupTemplatePartName),
            new Setter(Border.BorderBrushProperty, new DynamicResourceExtension(SystemColors.ControlDarkBrushKey), PopupBorderName),
            new Setter(Border.BackgroundProperty, new DynamicResourceExtension(SystemColors.ControlBrushKey), PopupBorderName),
            new Setter(SystemDropShadowChrome.CornerRadiusProperty, default(CornerRadius), ShadowName)));
        template.Triggers.Add(new Trigger
        {
            SourceName = PopupTemplatePartName,
            Property = Popup.HasDropShadowProperty,
            Value = true,
            Setters =
            {
                new Setter(MarginProperty, new Thickness(0, 0, ShadowSize, ShadowSize), ShadowName),
                new Setter(SystemDropShadowChrome.ColorProperty, ShadowColor, ShadowName),
            },
        });
        template.Triggers.Add(new Trigger
        {
            SourceName = PopupTemplatePartName,
            Property = Popup.IsOpenProperty,
            Value = false,
            Setters = { new Setter(Popup.PopupAnimationProperty, PopupAnimation.None, PopupTemplatePartName) },
        });
        template.Triggers.Add(TemplateTree.CreateTrigger(
            IsInQuickAccessToolBarProperty,
            true,
            new Setter(HeightProperty, QuickAccessToolBarPopupHeight, PopupGridTemplatePartName),
            new Setter(StyleProperty, new DynamicResourceExtension(QuickAccessToolBarToggleButtonStyleKey), CollapsedDropDownButtonTemplatePartName),
            new Setter(MarginProperty, default(Thickness), CollapsedDropDownButtonTemplatePartName)));
        template.Triggers.Add(TemplateTree.CreateTrigger(IsDropDownOpenProperty, true, new Setter(ToolTipService.IsEnabledProperty, false, MainGridName)));
        template.Triggers.Add(CreateDisabledHighContrastTrigger());
        return template;
    }

    /// <summary>Builds the tree of the template of a collapsed group.</summary>
    /// <param name="owner">The group.</param>
    /// <returns>The root of the tree.</returns>
    private static Grid CreateCollapsedTemplateTree(Control owner)
    {
        var mainGrid = new Grid();
        var names = TemplateTree.CreateNames(mainGrid);
        _ = TemplateTree.Named(names, MainGridName, mainGrid);

        var toggle = TemplateTree.Named(names, CollapsedDropDownButtonTemplatePartName, new RibbonToggleButton());
        toggle.SetTemplateValue(MarginProperty, ToggleButtonMargin);
        toggle.SetTemplateResourceReference(StyleProperty, CollapsedToggleButtonStyleKey);
        TemplateTree.Bind(toggle, ContentControl.ContentProperty, owner, HeaderProperty);
        TemplateTree.Bind(toggle, ContentControl.ContentTemplateProperty, owner, HeaderTemplateProperty);
        TemplateTree.Bind(toggle, ContentControl.ContentTemplateSelectorProperty, owner, HeaderTemplateSelectorProperty);
        TemplateTree.Bind(toggle, ContentControl.ContentStringFormatProperty, owner, HeaderStringFormatProperty);
        TemplateTree.Bind(toggle, BackgroundProperty, owner, BackgroundProperty);
        TemplateTree.Bind(toggle, RibbonToggleButton.LargeImageSourceProperty, owner, LargeImageSourceProperty);
        TemplateTree.Bind(toggle, RibbonToggleButton.SmallImageSourceProperty, owner, SmallImageSourceProperty);
        _ = toggle.SetTemplateBinding(
            ToggleButton.IsCheckedProperty,
            new Binding { RelativeSource = new(RelativeSourceMode.TemplatedParent), Path = new(IsDropDownOpenProperty), Mode = BindingMode.TwoWay });
        _ = mainGrid.Children.Add(toggle);
        _ = mainGrid.Children.Add(CreatePopup(owner, names, toggle));
        return mainGrid;
    }

    /// <summary>Builds the popup that shows the controls of the collapsed group.</summary>
    /// <param name="owner">The group.</param>
    /// <param name="names">The name scope of the tree.</param>
    /// <param name="placementTarget">The button the popup opens below.</param>
    /// <returns>The popup.</returns>
    private static Popup CreatePopup(Control owner, NameScope names, FrameworkElement placementTarget)
    {
        var popup = TemplateTree.Named(names, PopupTemplatePartName, new Popup
        {
            AllowsTransparency = true,
            Placement = PlacementMode.Bottom,
            PlacementTarget = placementTarget,
            Focusable = false,
        });
        popup.SetTemplateResourceReference(Popup.PopupAnimationProperty, SystemParameters.MenuPopupAnimationKey);
        _ = popup.SetTemplateBinding(
            Popup.IsOpenProperty,
            new Binding { RelativeSource = new(RelativeSourceMode.TemplatedParent), Path = new(IsDropDownOpenProperty), Mode = BindingMode.TwoWay });

        var shadow = TemplateTree.Named(names, ShadowName, new SystemDropShadowChrome
        {
            SnapsToDevicePixels = true,
            Focusable = true,
            FocusVisualStyle = null,
        });
        shadow.SetTemplateValue(SystemDropShadowChrome.CornerRadiusProperty, new CornerRadius(Corner));
        shadow.SetTemplateValue(SystemDropShadowChrome.ColorProperty, Colors.Transparent);
        KeyTipService.SetIsKeyTipScope(shadow, true);
        RenderOptions.SetClearTypeHint(shadow, ClearTypeHint.Enabled);
        shadow.Child = CreatePopupGrid(owner, names);
        popup.Child = shadow;
        return popup;
    }

    /// <summary>Builds the grid of the drop down: the border, the highlight, the controls and the header.</summary>
    /// <param name="owner">The group.</param>
    /// <param name="names">The name scope of the tree.</param>
    /// <returns>The grid.</returns>
    private static Grid CreatePopupGrid(Control owner, NameScope names)
    {
        var grid = TemplateTree.Named(names, PopupGridTemplatePartName, new Grid { Margin = new(0, PopupTopMargin, 0, 0) });
        _ = grid.SetTemplateBinding(HeightProperty, TemplateTree.TemplatedParentBinding(ActualHeightProperty));
        grid.RowDefinitions.Add(new());
        grid.RowDefinitions.Add(new() { Height = GridLength.Auto, MinHeight = HeaderRowMinHeight });

        var border = TemplateTree.Named(names, PopupBorderName, new Border { BorderThickness = new(1) });
        TemplateTree.Bind(border, Border.BackgroundProperty, owner, BackgroundProperty);
        _ = border.SetTemplateBinding(Border.BorderBrushProperty, TemplateTree.TemplatedParentBinding(RibbonProperty, BorderBrushProperty));
        Grid.SetRowSpan(border, PopupRows);
        _ = grid.Children.Add(border);

        var hot = TemplateTree.Named(names, HotBackgroundBorderTemplatePartName, new Border
        {
            Opacity = 0,
            CornerRadius = new(Corner),
            BorderThickness = new(1),
            SnapsToDevicePixels = true,
        });
        TemplateTree.Bind(hot, Border.BackgroundProperty, owner, MouseOverBackgroundProperty);
        TemplateTree.Bind(hot, Border.BorderBrushProperty, owner, MouseOverBorderBrushProperty);
        Grid.SetRowSpan(hot, PopupRows);
        _ = grid.Children.Add(hot);

        var itemsHost = CreateItemsHost(names, PopupItemsMargin);
        var presenter = (ItemsPresenter)names.FindName(ItemsPresenterTemplatePartName);
        KeyboardNavigation.SetTabNavigation(presenter, KeyboardNavigationMode.Cycle);
        KeyboardNavigation.SetDirectionalNavigation(presenter, KeyboardNavigationMode.Cycle);
        presenter.SnapsToDevicePixels = true;
        Grid.SetIsSharedSizeScope(presenter, true);
        _ = grid.Children.Add(itemsHost);
        _ = grid.Children.Add(CreateHeaderHost(names, PopupHeaderMaxHeight, 1, PopupHeaderMargin));
        return grid;
    }
}

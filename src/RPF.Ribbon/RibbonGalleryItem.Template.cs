// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Windows.Controls.Ribbon/Themes/Generic.xaml.
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Media;

namespace System.Windows.Controls.Ribbon;

#nullable disable annotations

/// <content>Builds the default style of the gallery item, which WPF reads from its theme dictionary.</content>
public partial class RibbonGalleryItem
{
    /// <summary>The name of the grid around the item.</summary>
    private const string MainGridName = "MainGrid";

    /// <summary>The name of the border that shows the state of the item.</summary>
    private const string OuterBorderName = "OuterBorder";

    /// <summary>The name of the border inside the outer one that lights a selected item the mouse is over.</summary>
    private const string InnerBorderName = "InnerBorder";

    /// <summary>The name of the border that lies over the item while it is pressed.</summary>
    private const string PressedStateOverlayName = "PressedStateOverlay";

    /// <summary>The radius of the corners of the borders.</summary>
    private const double Corner = 2;

    /// <summary>The opacity of a disabled item.</summary>
    private const double DisabledOpacity = 0.5;

    /// <summary>The margin of the content.</summary>
    private const double ContentMargin = 2;

    /// <summary>The tint that lies over a pressed item.</summary>
    private static readonly Brush PressedOverlayBrush = TemplateTree.CreateFrozenBrush(Color.FromArgb(0x30, 0xFF, 0xFF, 0xFF));

    /// <summary>The foreground of a disabled item, darker than the usual disabled foreground because the opacity lightens it.</summary>
    private static readonly Brush DisabledForeground = TemplateTree.CreateFrozenBrush(Color.FromArgb(0xFF, 0x3F, 0x3F, 0x3F));

    /// <summary>Creates the default style: the brushes of the states come from the ribbon and the alignment of the content from the gallery.</summary>
    /// <returns>The style.</returns>
    private static Style CreateDefaultStyle()
    {
        var style = new Style(typeof(RibbonGalleryItem));
        style.Setters.Add(new Setter(BackgroundProperty, Brushes.Transparent));
        style.Setters.Add(new Setter(BorderBrushProperty, Brushes.Transparent));
        style.Setters.Add(new Setter(BorderThicknessProperty, new Thickness(1)));
        style.Setters.Add(new Setter(FocusVisualStyleProperty, null));
        style.Setters.Add(new Setter(MouseOverBorderBrushProperty, TemplateTree.RibbonValue(Ribbon.MouseOverBorderBrushProperty)));
        style.Setters.Add(new Setter(MouseOverBackgroundProperty, TemplateTree.RibbonValue(Ribbon.MouseOverBackgroundProperty)));
        style.Setters.Add(new Setter(PressedBorderBrushProperty, TemplateTree.RibbonValue(Ribbon.PressedBorderBrushProperty)));
        style.Setters.Add(new Setter(PressedBackgroundProperty, TemplateTree.RibbonValue(Ribbon.PressedBackgroundProperty)));
        style.Setters.Add(new Setter(CheckedBorderBrushProperty, TemplateTree.RibbonValue(Ribbon.CheckedBorderBrushProperty)));
        style.Setters.Add(new Setter(CheckedBackgroundProperty, TemplateTree.RibbonValue(Ribbon.CheckedBackgroundProperty)));
        TemplateTree.AddToolTipTiming(style);
        style.Setters.Add(new Setter(FocusableProperty, true));
        style.Setters.Add(new Setter(HorizontalContentAlignmentProperty, CreateItemsControlBinding(HorizontalContentAlignmentProperty)));
        style.Setters.Add(new Setter(VerticalContentAlignmentProperty, CreateItemsControlBinding(VerticalContentAlignmentProperty)));
        style.Setters.Add(new Setter(PaddingProperty, default(Thickness)));
        style.Setters.Add(new Setter(TemplateProperty, CreateDefaultTemplate()));
        return style;
    }

    /// <summary>Creates a binding to a property of the nearest items control above the element the binding is evaluated for.</summary>
    /// <param name="property">The property of the items control.</param>
    /// <returns>The binding.</returns>
    private static Binding CreateItemsControlBinding(DependencyProperty property) =>
        new() { RelativeSource = new(RelativeSourceMode.FindAncestor, typeof(ItemsControl), 1), Path = new(property) };

    /// <summary>Creates the default template with the triggers for the states and the high contrast colors of the item.</summary>
    /// <returns>The template.</returns>
    private static ControlTemplate CreateDefaultTemplate()
    {
        var template = new ControlTemplate(typeof(RibbonGalleryItem)) { Factory = CreateTemplateTree };
        AddDisabledAndHighlightTriggers(template.Triggers);
        AddPressedAndSelectedTriggers(template.Triggers);
        return template;
    }

    /// <summary>Adds the triggers for the disabled and the highlighted item, with their high contrast counterparts.</summary>
    /// <param name="triggers">The triggers of the template.</param>
    private static void AddDisabledAndHighlightTriggers(TriggerCollection triggers)
    {
        triggers.Add(TemplateTree.CreateTrigger(
            IsEnabledProperty,
            false,
            new Setter(OpacityProperty, DisabledOpacity),
            new Setter(TextElement.ForegroundProperty, DisabledForeground, MainGridName)));
        triggers.Add(TemplateTree.CreateHighContrastTrigger(
            new Setter(TextElement.ForegroundProperty, new DynamicResourceExtension(SystemColors.MenuTextBrushKey), MainGridName),
            new Setter(Border.BackgroundProperty, Brushes.Transparent, OuterBorderName),
            new Setter(Border.BorderBrushProperty, Brushes.Transparent, OuterBorderName),
            new Setter(Border.CornerRadiusProperty, default(CornerRadius), OuterBorderName),
            new Setter(Border.CornerRadiusProperty, default(CornerRadius), PressedStateOverlayName)));
        triggers.Add(TemplateTree.CreateMultiTrigger(
            [(IsHighlightedProperty, true), (IsPressedProperty, false)],
            new Setter(Border.BackgroundProperty, TemplateTree.TemplatedParentBinding(MouseOverBackgroundProperty), OuterBorderName),
            new Setter(Border.BorderBrushProperty, TemplateTree.TemplatedParentBinding(MouseOverBorderBrushProperty), OuterBorderName)));
        triggers.Add(TemplateTree.CreateMultiDataTrigger(
            [(TemplateTree.SelfBinding(IsHighlightedProperty), true), (SystemParametersProxy.CreateHighContrastBinding(), true)],
            new Setter(Border.BackgroundProperty, new DynamicResourceExtension(SystemColors.HighlightBrushKey), OuterBorderName),
            new Setter(Border.BorderBrushProperty, new DynamicResourceExtension(SystemColors.ControlLightBrushKey), OuterBorderName),
            new Setter(TextElement.ForegroundProperty, new DynamicResourceExtension(SystemColors.HighlightTextBrushKey), MainGridName)));
    }

    /// <summary>Adds the triggers for the pressed and the selected item, with their high contrast counterparts.</summary>
    /// <param name="triggers">The triggers of the template.</param>
    private static void AddPressedAndSelectedTriggers(TriggerCollection triggers)
    {
        triggers.Add(TemplateTree.CreateTrigger(
            IsPressedProperty,
            true,
            new Setter(Border.BackgroundProperty, TemplateTree.TemplatedParentBinding(PressedBackgroundProperty), OuterBorderName),
            new Setter(Border.BorderBrushProperty, TemplateTree.TemplatedParentBinding(PressedBorderBrushProperty), OuterBorderName),
            new Setter(Border.BackgroundProperty, PressedOverlayBrush, PressedStateOverlayName)));
        triggers.Add(TemplateTree.CreateMultiDataTrigger(
            [(TemplateTree.SelfBinding(IsPressedProperty), true), (SystemParametersProxy.CreateHighContrastBinding(), true)],
            new Setter(Border.BackgroundProperty, new DynamicResourceExtension(SystemColors.HighlightBrushKey), OuterBorderName),
            new Setter(Border.BorderBrushProperty, new DynamicResourceExtension(SystemColors.ControlDarkBrushKey), OuterBorderName),
            new Setter(Border.BackgroundProperty, PressedOverlayBrush, PressedStateOverlayName),
            new Setter(TextElement.ForegroundProperty, new DynamicResourceExtension(SystemColors.HighlightTextBrushKey), MainGridName)));
        triggers.Add(TemplateTree.CreateTrigger(
            IsSelectedProperty,
            true,
            new Setter(Border.BackgroundProperty, TemplateTree.TemplatedParentBinding(CheckedBackgroundProperty), OuterBorderName),
            new Setter(Border.BorderBrushProperty, TemplateTree.TemplatedParentBinding(CheckedBorderBrushProperty), OuterBorderName)));
        triggers.Add(TemplateTree.CreateMultiDataTrigger(
            [(TemplateTree.SelfBinding(IsSelectedProperty), true), (SystemParametersProxy.CreateHighContrastBinding(), true)],
            new Setter(Border.BackgroundProperty, new DynamicResourceExtension(SystemColors.HighlightBrushKey), OuterBorderName),
            new Setter(Border.BorderBrushProperty, new DynamicResourceExtension(SystemColors.ControlDarkBrushKey), OuterBorderName),
            new Setter(TextElement.ForegroundProperty, new DynamicResourceExtension(SystemColors.HighlightTextBrushKey), MainGridName)));
        triggers.Add(TemplateTree.CreateMultiTrigger(
            [(IsHighlightedProperty, true), (IsSelectedProperty, true)],
            new Setter(Border.BackgroundProperty, TemplateTree.CheckedMiddleHighlight, InnerBorderName)));
        triggers.Add(TemplateTree.CreateMultiDataTrigger(
            [(TemplateTree.SelfBinding(IsSelectedProperty), true), (TemplateTree.SelfBinding(IsHighlightedProperty), true), (SystemParametersProxy.CreateHighContrastBinding(), true)],
            new Setter(Border.BackgroundProperty, Brushes.Transparent, InnerBorderName),
            new Setter(Border.BorderBrushProperty, new DynamicResourceExtension(SystemColors.ControlDarkBrushKey), InnerBorderName),
            new Setter(Border.BackgroundProperty, new DynamicResourceExtension(SystemColors.HighlightBrushKey), OuterBorderName),
            new Setter(Border.BorderBrushProperty, new DynamicResourceExtension(SystemColors.ControlLightBrushKey), OuterBorderName),
            new Setter(TextElement.ForegroundProperty, new DynamicResourceExtension(SystemColors.HighlightTextBrushKey), MainGridName)));
        triggers.Add(TemplateTree.CreateMultiDataTrigger(
            [(TemplateTree.SelfBinding(IsEnabledProperty), false), (SystemParametersProxy.CreateHighContrastBinding(), true)],
            new Setter(TextElement.ForegroundProperty, new DynamicResourceExtension(SystemColors.GrayTextBrushKey), MainGridName)));
    }

    /// <summary>Builds the tree of the default template: the content inside two borders, with a third one over them that shows a press.</summary>
    /// <param name="owner">The item.</param>
    /// <returns>The root of the tree.</returns>
    private static Grid CreateTemplateTree(Control owner)
    {
        var mainGrid = new Grid { SnapsToDevicePixels = true };
        var names = TemplateTree.CreateNames(mainGrid);
        _ = TemplateTree.Named(names, MainGridName, mainGrid);

        var outerBorder = TemplateTree.Named(names, OuterBorderName, new Border());
        outerBorder.SetTemplateValue(Border.CornerRadiusProperty, new CornerRadius(Corner));
        TemplateTree.Bind(outerBorder, Border.BackgroundProperty, owner, BackgroundProperty);
        TemplateTree.Bind(outerBorder, Border.BorderBrushProperty, owner, BorderBrushProperty);
        TemplateTree.Bind(outerBorder, Border.BorderThicknessProperty, owner, BorderThicknessProperty);
        TemplateTree.Bind(outerBorder, Border.PaddingProperty, owner, PaddingProperty);

        var innerBorder = TemplateTree.Named(names, InnerBorderName, new Border());
        innerBorder.SetTemplateValue(Border.CornerRadiusProperty, new CornerRadius(Corner));
        innerBorder.SetTemplateValue(Border.BackgroundProperty, Brushes.Transparent);
        innerBorder.SetTemplateValue(Border.BorderBrushProperty, Brushes.Transparent);
        TemplateTree.Bind(innerBorder, Border.BorderThicknessProperty, owner, BorderThicknessProperty);

        var presenter = new ContentPresenter { Margin = new(ContentMargin), RecognizesAccessKey = true };
        TemplateTree.Bind(presenter, HorizontalAlignmentProperty, owner, HorizontalContentAlignmentProperty);
        TemplateTree.Bind(presenter, VerticalAlignmentProperty, owner, VerticalContentAlignmentProperty);
        innerBorder.Child = presenter;
        outerBorder.Child = innerBorder;
        _ = mainGrid.Children.Add(outerBorder);

        var overlay = TemplateTree.Named(
            names,
            PressedStateOverlayName,
            new Border { HorizontalAlignment = HorizontalAlignment.Stretch, VerticalAlignment = VerticalAlignment.Stretch });
        overlay.SetTemplateValue(Border.CornerRadiusProperty, new CornerRadius(Corner));
        _ = mainGrid.Children.Add(overlay);
        return mainGrid;
    }
}
